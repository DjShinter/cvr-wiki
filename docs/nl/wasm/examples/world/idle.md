---
title: Idle-spel
description: Een idle-spel voor werelden waarin je ook tijdens je afwezigheid grondstoffen verzamelt en dat de toestand bewaart met FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

In dit idle-spel krijg je `perSecond` grondstoffen per seconde, ook als je niet in de wereld bent. Als je terugkomt, berekent het spel je offline voortgang aan de hand van een opgeslagen Unix-tijdstempel in milliseconden. Het script gebruikt `BufferWriter` en `BufferReader` om de toestand in een compact binair formaat te schrijven en te lezen. Voor bestandsopslag via `FileStorage` heb je het wereldrecht `FileStorageApiAllowed` nodig en in de huidige build ook `FileStorageReadRawFiles`. Het script draait alleen in werelden, want alleen daar zijn `FileStorage` en `WorldPermissions` gebonden.

## De scène instellen

Maak een Canvas in de wereld met `resourceLabel` (TMP), `statusLabel` (TMP) en drie knoppen (Save, Load en Reset). Koppel ze aan de methoden met `[ExternallyVisible]`, in die volgorde `OnSaveClicked`, `OnLoadClicked` en `OnResetClicked`.

Voeg een `Idle`-component toe aan het hoofdobject van de wereld, koppel de TMP-velden en stel met `perSecond` in hoeveel grondstoffen je per seconde krijgt. Geef `saveFileName` een vast pad (standaard `idle-save.bin`).

## Bestandsindeling

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Dat is 17 bytes per opslagbestand. Het inpakken gebeurt in de gastmodule. De enige hostaanroepen zijn één keer `FileStorage.WriteFile(saveFileName, w.Span)` bij het opslaan en één keer `FileStorage.ReadFile` bij het laden.

## Offline voortgang

Bewaar `(resources, lastTickUnixMs)` samen. Zo weet je bij het laden hoeveel grondstoffen de speler had en wanneer die stand is opgeslagen. Bij het laden doet het script het volgende.

1. Lees de opgeslagen `(resources, lastTickUnixMs)`.
2. Bereken `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Tel de grondstoffen erbij op met `resources += offlineSeconds * perSecond`.
4. Stel `lastTickUnixMs = now` in.

Daarna hoeft `Update` alleen de voortgang bij te houden terwijl de speler online is. De grondstoffen lopen in realtime op vanaf de laatste update.

## Tips en veelgemaakte fouten

Gebruik voor de werkelijke tijd `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. De module leest de klok via WASI, dus de UTC-tijd klopt ook in de sandbox. `Time.time` begint opnieuw als de scène wordt geladen en loopt niet door als de speler weg is.

Sla alleen op bij afzonderlijke gebeurtenissen, zoals een klik op een knop, een upgrade of het afsluiten van het spel. `FileStorage.WriteFile` is een hostaanroep die het hele bestand herschrijft en onder een quotum valt.

Zet een versiebyte vooraan in het opslagbestand. Zo kun je oude bestanden automatisch omzetten als de indeling wijzigt en blijft de voortgang behouden. Kies hier voor een binair formaat. Serializers die reflectie gebruiken, werken standaard niet in de module, en 17 bytes aan binaire gegevens verwerken kost veel minder dan tekst ontleden. Bewaar grondstoffen in een `double` of een geheel getal, want een `float` verliest precisie boven ongeveer 16 miljoen.

Controleer vóór elke bestandsaanroep met `StorageReady()` of `FileStorageApiAllowed` en `FileStorageReadRawFiles` beide zijn verleend. Zo blijft het spel ook werken in een nieuwe wereld of als de gebruiker weigert. Houd ook rekening met een ontbrekend bestand. Wie voor het eerst speelt, heeft nog geen opslagbestand. Controleer dit met `FileExists` en begin zo nodig met een lege stand. Bij een ontbrekend bestand verwacht je misschien een lege `CVRFile`, maar in de huidige build geeft `ReadFile` een uitzondering. Vraag de rechten aan zodra een van beide ontbreekt, want de huidige build heeft ze allebei nodig om het opslagbestand te maken (zie [Bestandsopslag](../../file-storage.md#differences-in-the-current-game-build)).

## Scriptvalidator

Plak `Idle.cs` in de [scriptvalidator](../../validator.mdx) met de context **World**. Kies je **Avatar** of **Prop**, dan meldt de validator dat `FileStorage` en `WorldPermissions` alleen in werelden beschikbaar zijn.

## Uitbreiden

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere soorten grondstoffen | Schrijf het aantal soorten in één byte, gevolgd door één paar `(tag, value)` per soort. |
| Grondstoffen verdienen met klikken | Combineer dit met het [klikspel](clicker.md). `OnClicked` telt er in één keer wat bij, terwijl `Update` de grondstoffen vanzelf laat oplopen. |
| Upgrades die `perSecond` vermenigvuldigen | Bewaar de gekochte upgradeniveaus in een `int[]` en bereken bij het laden opnieuw hoeveel grondstoffen je per seconde krijgt. |
| Ranglijst | Stuur `resources` af en toe naar iedereen met `Networking.SendMessage` en zet bij elke vermelding de gebruikersnaam uit `GetUsername()` van de afzender. |

## Volledige broncode

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Zie ook

[Bestandsopslag](../../file-storage.md) behandelt de opslag-API, [Wereldrechten](../../world-permissions.md) legt uit hoe je rechten aanvraagt en [Buffer Reader en Writer](../../api/buffer-reader-writer.md) laat zien hoe je binaire gegevens verpakt.
