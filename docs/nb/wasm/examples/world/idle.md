---
title: Spill med passiv framdrift
description: Et spill for verdener der ressursene øker mens spilleren er borte, og der FileStorage lagrer spilltilstanden.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

I dette spillet øker ressursmengden med `perSecond` per sekund, også når spilleren er ute av verdenen. Når spilleren kommer tilbake, bruker skriptet et lagret Unix-tidsstempel i millisekunder til å regne ut hvor mye som er opptjent i mellomtiden. Skriptet bruker `BufferWriter` og `BufferReader` til å skrive og lese en kompakt binær lagringsfil via `FileStorage`. Det krever verdenstillatelsen `FileStorageApiAllowed` og i gjeldende spillbuild også `FileStorageReadRawFiles`. Skriptet kjører bare i verdener, der både `FileStorage` og `WorldPermissions` har bindinger.

## Sceneoppsett [#scene-setup]

Opprett et GameObject med en Canvas-komponent i verdenen og legg til TMP-tekstfeltene `resourceLabel` og `statusLabel` samt knappene «Lagre», «Last inn» og «Nullstill». Koble knappene til metodene som er merket med `[ExternallyVisible]`, henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnResetClicked`.

Legg til en `Idle`-komponent på verdenens rotobjekt og koble til TMP-feltene. Angi ønsket ressursøkning per sekund i `perSecond`, og gi `saveFileName` en fast filsti. Standardverdien er `idle-save.bin`.

## Lagringsformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

En lagringsfil tar 17 byte. Gjestekoden pakker dataene selv, så skriptet trenger bare ett vertskall til `FileStorage.WriteFile(saveFileName, w.Span)` ved lagring og ett til `FileStorage.ReadFile` ved innlasting.

## Framdrift utenfor verdenen [#offline-progress]

Ved å lagre `(resources, lastTickUnixMs)` som et par bevarer skriptet både ressursmengden og tidspunktet den gjelder for. Skriptet regner ut framdriften ved innlasting.

1. Les inn det lagrede paret `(resources, lastTickUnixMs)`.
2. Beregn antall sekunder siden lagring med `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Øk ressursmengden med det som er opptjent i mellomtiden, ved å kjøre `resources += offlineSeconds * perSecond`.
4. Oppdater tidsstempelet med `lastTickUnixMs = now`.

Deretter trenger `Update`-løkken bare å regne ut opptjeningen mens spilleren er inne i verdenen. Den legger til ressursene fortløpende ut fra tiden siden forrige oppdatering.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

Bruk `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` for å hente klokketiden. Modulen leser klokken via WASI og får dermed riktig UTC-tid i sandkassen. `Time.time` egner seg ikke til dette, fordi verdien nullstilles når en scene lastes inn og står stille mens spilleren er borte.

Lagre bare ved enkelthendelser, for eksempel ved et knappetrykk eller en oppgradering, eller når spilleren avslutter. Ved lagring for hvert bilde ville vertskallet `FileStorage.WriteFile` hver gang skrevet hele filen på nytt. Kallet er dessuten underlagt en lagringskvote.

Legg én byte med versjonsnummer først i lagringsfilen, slik at du kan konvertere gamle lagringsfiler automatisk når du endrer formatet, uten at spillerne mister dem. Unngå JSON. Serialiseringskode som bruker refleksjon, forutsetter at refleksjon er slått på, og i modulen er det som standard slått av. Det er dessuten langt mindre krevende å lese 17 byte med binærdata enn å tolke tekst. Lagre ressursmengden som `double` eller bruk en heltallstype, fordi `float` mister presisjon når verdien passerer om lag 16 millioner.

Bruk `StorageReady()` før hver filoperasjon og fortsett bare hvis kontrollen lykkes. Metoden sjekker både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, slik at spillet fortsatt fungerer i en ny verden eller hvis brukeren avslår tillatelsen. Første gang en spiller starter, finnes det ingen lagringsfil. Sjekk derfor `FileExists`, slik at spilleren kan starte fra begynnelsen hvis filen mangler. I gjeldende spillbuild kaster `ReadFile` et unntak ved forsøk på å lese en fil som mangler. Kallet returnerer altså ingen tom `CVRFile`. Skriptet ber om tillatelse hvis minst ett av flaggene mangler, siden gjeldende spillbuild krever begge for å opprette filen. Se [Fillagring](../../file-storage.md#differences-in-the-current-game-build).

## Validering [#validator]

Lim inn `Idle.cs` i [validatoren](../../validator.mdx) og velg konteksten **World**. Hvis du velger **Avatar** eller **Prop**, markerer validatoren at `FileStorage` og `WorldPermissions` bare er tilgjengelige i verdener.

## Mulige utvidelser [#extending-it]

| Utvidelse | Fremgangsmåte |
| --- | --- |
| Flere ressurstyper | Skriv antallet typer som én byte, etterfulgt av ett `(tag, value)`-par for hver type. |
| Opptjening med klikk | Kombiner med [Klikkespill](clicker.md), slik at `OnClicked` legger til en fast mengde for hvert klikk mens `Update` fortsetter å øke ressursmengden over tid. |
| Oppgraderinger som multipliserer `perSecond` | Lagre de kjøpte oppgraderingsnivåene i en tabell av typen `int[]`, og beregn ressursøkningen på nytt ved innlasting. |
| Resultatliste | Send `resources` til alle fra tid til annen med `Networking.SendMessage`, og merk hver oppføring med avsenderens brukernavn fra `GetUsername()`. |

## Full kildekode [#full-source]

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

## Videre lesning [#related]

[Fillagring](../../file-storage.md) beskriver lagrings-API-et, [Verdenstillatelser](../../world-permissions.md) forklarer hvordan skriptet ber om tillatelse, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) viser hvordan skript pakker binærdata.
