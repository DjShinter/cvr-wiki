---
title: Idle-spel
description: Een idle-spel voor werelden dat ook tijdens de afwezigheid van spelers grondstoffen oplevert en de speltoestand bewaart met FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

In dit idle-spel groeit de voorraad grondstoffen met `perSecond` per seconde, ook wanneer de speler niet in de wereld is. Zodra de speler terugkeert, berekent het script de offline voortgang aan de hand van een opgeslagen Unix-tijdstempel in milliseconden. Het script gebruikt `BufferWriter` en `BufferReader` voor een compact binair opslagbestand via `FileStorage`. Daarvoor is het wereldrecht `FileStorageApiAllowed` nodig en in de huidige build ook `FileStorageReadRawFiles`. Het voorbeeld werkt alleen in werelden, omdat `FileStorage` en `WorldPermissions` uitsluitend daar beschikbaar zijn. In een prop hebben de aanroepen geen effect.

## Scèneconfiguratie [#scene-setup]

1. Maak een Canvas in het wereldcoördinatenstelsel met twee labels van het type `TextMeshProUGUI`, één voor de grondstoffen en één voor statusmeldingen.
2. Voeg de knoppen Save, Load en Reset toe. Koppel hun On Click () in die volgorde aan `OnSaveClicked`, `OnLoadClicked` en `OnResetClicked`.
3. Voeg de component `Idle` toe aan een GameObject in de wereld, sleep de labels naar `Resource Label` en `Status Label` en stel de opbrengst per seconde in bij `Per Second`. Behoud dezelfde waarde voor `Save File Name` (standaard `idle-save.bin`), want bij een latere wijziging begint het spel met een nieuw opslagbestand.

## Indeling van het opslagbestand [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Elk opslagbestand beslaat 17 bytes. Het script verzorgt zelf de binaire indeling, zodat slechts één bestandsbewerking nodig is voor het opslaan, `FileStorage.WriteFile(saveFileName, w.Span)`, en één voor het laden, `FileStorage.ReadFile`.

## Offline voortgang [#offline-progress]

Sla `(resources, lastTickUnixMs)` samen op, zodat ook het tijdstip van de opgeslagen voorraad bekend is. Bij het laden doorloopt het script de volgende stappen.

1. Lees de opgeslagen waarden `(resources, lastTickUnixMs)`.
2. Bereken `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Voeg de opbrengst toe met `resources += offlineSeconds * perSecond`.
4. Stel `lastTickUnixMs = now` in.

Daarna hoeft de `Update`-lus alleen de voortgang bij te houden terwijl de speler online is. De voorraad groeit dan in realtime vanaf de laatste update.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Gebruik `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` voor de werkelijke tijd. Deze methode geeft binnen scripts de actuele UTC-tijd. `Time.time` is hiervoor ongeschikt, omdat die klok vanaf het opstarten van het spel telt en geen rekening houdt met de afwezigheid van de speler.

Sla op bij afzonderlijke gebeurtenissen, zoals een druk op een knop of een upgrade. Doe dat nooit elk frame. `FileStorage.WriteFile` herschrijft het volledige bestand en valt onder het opslagquotum. Scripts ontvangen nooit `OnApplicationQuit`, dus een opslagknop of een automatische opslag om de paar minuten is een veilige keuze.

Begin het opslagbestand met een versiebyte. Met die ene byte kunnen oudere opslagbestanden na een wijziging van het schema ongemerkt worden geconverteerd, zonder verlies van voortgang. Laat JSON achterwege. Serializers die op reflectie steunen hebben reflectie nodig, die standaard uitstaat tenzij Enable Reflection is aangevinkt op een `CCK Wasm Project Descriptor`. De verwerking van 17 bytes aan binaire gegevens kost bovendien veel minder dan het ontleden van tekst. Bewaar de hoeveelheid grondstoffen als `double` of als geheel getal, omdat een `float` boven ongeveer 16 miljoen aan precisie verliest.

Voer elke bestandsbewerking alleen uit als `StorageReady()` beide rechten, `FileStorageApiAllowed` en `FileStorageReadRawFiles`, bevestigt. Zo blijft het spel bruikbaar in een nieuwe wereld of wanneer een speler toestemming weigert. Houd ook rekening met een ontbrekend bestand. Controleer bij een eerste bezoek met `FileExists` of er een opslagbestand bestaat en begin zo nodig met de beginwaarden. In de huidige build leidt `ReadFile` bij een ontbrekend bestand tot een uitzondering in plaats van een lege `CVRFile`. Het script vraagt toestemming zodra een van beide rechten ontbreekt, omdat de huidige build beide nodig heeft om een opslagbestand aan te maken (zie [Bestandsopslag](../../file-storage.md#differences-in-the-current-game-build)).

## Testprocedure [#test-it]

1. Gebruik Build & Test in de builder van de CCK. Accepteer het toestemmingsverzoek met File Storage en Read User Files ingeschakeld en controleer of de voorraad groeit.
2. Druk op Save, verlaat de wereld, wacht een minuut en keer terug. De voorraad bevat nu ook de opbrengst tijdens de afwezigheid.
3. Druk op Reset om het opslagbestand te verwijderen. Verwijder het bestand `WasmPermissions.json` van de wereld om het toestemmingsverzoek opnieuw te zien, zoals beschreven in [05: Kladblok met bestandsopslag](../05-file-storage-notepad.md#where-the-note-is-saved).

## Scriptvalidator [#validator]

Plak `Idle.cs` in de [scriptvalidator](../../validator.mdx) en selecteer de context **World**. Bij **Avatar** of **Prop** meldt de validator dat `FileStorage` en `WorldPermissions` alleen in werelden beschikbaar zijn.

## Uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere soorten grondstoffen | Schrijf het aantal soorten in één byte, gevolgd door één paar `(tag, value)` per soort. |
| Extra opbrengst per klik | Combineer dit voorbeeld met [Klikspel](clicker.md). `OnClicked` voegt in één keer een hoeveelheid toe, terwijl `Update` de passieve opbrengst blijft bijtellen. |
| Upgrades die `perSecond` vermenigvuldigen | Bewaar de gekochte niveaus in een `int[]` en bereken de opbrengst per seconde opnieuw bij het laden. |
| Ranglijst | Verstuur `resources` af en toe naar iedereen met `Networking.SendMessage` en zet bij elke stand de gebruikersnaam van de afzender via `GetUsername()`. |

## Volledige broncode [#full-source]

Het script is ook te downloaden via [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

[Bestandsopslag](../../file-storage.md) beschrijft de opslag-API, [Wereldrechten](../../world-permissions.md) het verloop van het toestemmingsverzoek en [BufferReader en BufferWriter](../../api/buffer-reader-writer.md) de binaire indeling van gegevens.
