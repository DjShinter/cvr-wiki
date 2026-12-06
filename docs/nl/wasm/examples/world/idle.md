---
title: Idle-spel
description: Een idle-spel voor werelden waarin spelers ook tijdens hun afwezigheid grondstoffen verzamelen. Het spel bewaart de toestand met FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

In dit idle-spel komen er elke seconde `perSecond` grondstoffen bij, ook als de speler niet in de wereld is. Bij terugkomst berekent het script de offline voortgang aan de hand van een opgeslagen Unix-tijdstempel in milliseconden. Het script gebruikt `BufferWriter` en `BufferReader` om de toestand in een compact binair formaat te schrijven en te lezen. Opslaan via `FileStorage` vereist het wereldrecht `FileStorageApiAllowed` en in de huidige build ook `FileStorageReadRawFiles`. Het script draait uitsluitend in werelden, omdat de bindings voor `FileStorage` en `WorldPermissions` alleen daar beschikbaar zijn.

## Scèneconfiguratie [#scene-setup]

Maak in de wereld een Canvas met twee TMP-labels, `resourceLabel` en `statusLabel`, en de drie knoppen Save, Load en Reset. Koppel die knoppen in dezelfde volgorde aan de met `[ExternallyVisible]` gemarkeerde methoden `OnSaveClicked`, `OnLoadClicked` en `OnResetClicked`.

Plaats de component `Idle` op het hoofdobject van de wereld, koppel de TMP-velden en stel met `perSecond` in hoeveel grondstoffen er per seconde bijkomen. Kies voor `saveFileName` een vast pad. De standaardwaarde is `idle-save.bin`.

## Indeling van het opslagbestand [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Een opslagbestand neemt zo 17 bytes in beslag. Omdat de gastmodule de binaire indeling zelf verzorgt, is er per bewerking maar één hostaanroep nodig. Bij het opslaan is dat `FileStorage.WriteFile(saveFileName, w.Span)` en bij het laden `FileStorage.ReadFile`.

## Offline voortgang [#offline-progress]

Sla `(resources, lastTickUnixMs)` samen op, zodat bij het laden bekend is hoeveel grondstoffen er waren en op welk moment die stand gold. Het script doorloopt bij het laden de volgende stappen.

1. Lees `(resources, lastTickUnixMs)` uit het opslagbestand.
2. Bereken `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Tel met `resources += offlineSeconds * perSecond` de grondstoffen erbij die tijdens de afwezigheid zijn opgebouwd.
4. Werk het tijdstempel bij met `lastTickUnixMs = now`.

Zolang de speler daarna online is, telt `Update` in realtime de grondstoffen bij die sinds de vorige update zijn opgebouwd.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Gebruik `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` om de werkelijke tijd te meten. De module leest de klok via WASI, zodat de UTC-tijd ook in de sandbox klopt. `Time.time` is hiervoor ongeschikt, omdat die klok bij het laden van een scène opnieuw begint en tijdens de afwezigheid van de speler niet doorloopt.

Sla alleen op bij afzonderlijke gebeurtenissen, bijvoorbeeld bij een druk op een knop, een upgrade of het afsluiten van het spel. Opslaan bij elk frame is ongeschikt, omdat de hostaanroep `FileStorage.WriteFile` het hele bestand herschrijft en onder een opslagquotum valt.

Begin het opslagbestand met een versiebyte, zodat ook na een wijziging van de indeling oudere bestanden ongemerkt kunnen worden geconverteerd en de voortgang behouden blijft. Gebruik een binair formaat zonder JSON, want serializers die op reflectie steunen werken niet wanneer reflectie in de module standaard uitstaat. Bovendien kost het verwerken van 17 bytes aan binaire gegevens veel minder dan het ontleden van tekst. Bewaar de voorraad als `double` of als geheel getal, omdat een `float` boven ongeveer 16 miljoen aan precisie verliest.

Voer een bestandsbewerking alleen uit als `StorageReady()` bevestigt dat de gebruiker de rechten `FileStorageApiAllowed` en `FileStorageReadRawFiles` heeft verleend. Zo blijft het spel ook werken in een nieuwe wereld of als de gebruiker toestemming weigert. Controleer bovendien met `FileExists` of er al een opslagbestand is en begin met een lege stand als iemand voor het eerst speelt. Een ontbrekend bestand levert in de huidige build geen lege `CVRFile` op, want `ReadFile` geeft in dat geval een uitzondering. Vraag toestemming zodra een van beide rechten ontbreekt, omdat de huidige build ze allebei nodig heeft om het opslagbestand aan te maken. Zie [Bestandsopslag](../../file-storage.md#differences-in-the-current-game-build) voor die vereisten.

## Scriptvalidator [#validator]

Plak `Idle.cs` in de [scriptvalidator](../../validator.mdx) en selecteer de context **World**. Bij **Avatar** of **Prop** meldt de validator dat `FileStorage` en `WorldPermissions` uitsluitend in werelden beschikbaar zijn.

## Uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere soorten grondstoffen | Geef het aantal soorten in één byte op en schrijf daarna voor elke soort één paar `(tag, value)`. |
| Extra opbrengst per klik | Combineer het idle-spel met [Klikspel](clicker.md). `OnClicked` voegt per klik een hoeveelheid grondstoffen toe, terwijl `Update` de voorraad ook zonder invoer laat groeien. |
| Upgrades als vermenigvuldigingsfactor voor `perSecond` | Sla de gekochte niveaus op in een `int[]` en bereken bij het laden de opbrengst per seconde opnieuw. |
| Ranglijst | Stuur `resources` af en toe naar alle spelers via `Networking.SendMessage` en vermeld bij elke stand de gebruikersnaam die `GetUsername()` voor de afzender teruggeeft. |

## Volledige broncode [#full-source]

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

## Verwante onderwerpen [#related]

[Bestandsopslag](../../file-storage.md) behandelt de opslag-API en [Wereldrechten](../../world-permissions.md) beschrijft hoe het toestemmingsverzoek verloopt. [BufferReader en BufferWriter](../../api/buffer-reader-writer.md) laat zien hoe de binaire gegevens worden opgebouwd.
