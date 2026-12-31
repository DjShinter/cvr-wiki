---
title: Spill med passiv framdrift
description: Et spill for verdener der spilleren tjener ressurser også mens vedkommende er borte, og der FileStorage lagrer spilltilstanden.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

I dette spillet øker ressursmengden med `perSecond` per sekund, selv når spilleren ikke er i verdenen. Når spilleren kommer tilbake, beregner skriptet framdriften i mellomtiden ut fra et lagret Unix-tidsstempel i millisekunder. Skriptet bruker `BufferWriter` og `BufferReader` til å pakke tilstanden i et kompakt binærformat og lagrer den med `FileStorage`. Det krever verdenstillatelsen `FileStorageApiAllowed` og i gjeldende spillbuild også `FileStorageReadRawFiles`. Spillet fungerer bare i verdener fordi `FileStorage` og `WorldPermissions` er forbeholdt verdensskript. I en prop har kallene ingen virkning.

## Sceneoppsett [#scene-setup]

1. Opprett en Canvas i verdenskoordinater med to `TextMeshProUGUI`-tekstfelt, ett for ressursmengden og ett for statusmeldinger.
2. Legg til tre knapper, Save, Load og Reset, og koble On Click () for hver av dem til henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnResetClicked`.
3. Legg til en `Idle`-komponent på et GameObject i verdenen, dra tekstfeltene til `Resource Label` og `Status Label`, angi ønsket opptjeningstakt i `Per Second` og behold samme verdi i `Save File Name` (standardverdien er `idle-save.bin`). Hvis du endrer filnavnet senere, starter spillet med en ny lagringsfil.

## Lagringsformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Hver lagringsfil tar 17 byte. Skriptet pakker dataene selv, så det trengs bare én filoperasjon av typen `FileStorage.WriteFile(saveFileName, w.Span)` ved lagring og ett kall til `FileStorage.ReadFile` ved innlasting.

## Framdrift utenfor verdenen [#offline-progress]

Lagre `(resources, lastTickUnixMs)` sammen, slik at både ressursmengden og tidspunktet for den lagrede verdien er kjent. Ved innlasting gjør skriptet følgende.

1. Les inn det lagrede paret `(resources, lastTickUnixMs)`.
2. Beregn antall sekunder siden lagring med `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Legg til ressursene som er opptjent i mellomtiden, med `resources += offlineSeconds * perSecond`.
4. Sett `lastTickUnixMs = now`.

Deretter trenger `Update`-løkken bare å håndtere opptjeningen mens spilleren er inne i verdenen, ved å legge til ressurser i sanntid ut fra tiden siden forrige oppdatering.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

Hent klokketiden med `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, som gir faktisk UTC-tid i skript. `Time.time` teller fra spillet startet og tar derfor ikke høyde for tiden spilleren var borte.

Lagre ved bestemte hendelser som et knappetrykk eller en oppgradering. Unngå å lagre for hvert bilde. `FileStorage.WriteFile` skriver hele filen på nytt, og filen inngår i lagringskvoten. Skript mottar aldri `OnApplicationQuit`, så en lagringsknapp eller automatisk lagring med noen minutters mellomrom er et trygt valg.

Legg inn én byte med versjonsnummer først i lagringsfilen. Da kan du konvertere gamle lagringsfiler automatisk når du endrer formatet, uten å miste dem. Unngå JSON. Serialiseringskode som bruker refleksjon, krever at du krysser av for Enable Reflection i en `CCK Wasm Project Descriptor`, og det er langt mindre krevende å håndtere 17 byte med binærdata enn å tolke tekst. Lagre ressursmengden som `double` eller med en heltallstype, fordi `float` mister presisjon når verdien overstiger omtrent 16 millioner.

Bruk `StorageReady()` til å kontrollere både `FileStorageApiAllowed` og `FileStorageReadRawFiles` før hver filoperasjon. Da fungerer spillet også i en ny verden eller hvis spilleren avslår tillatelsen. Håndter også tilfellet der filen mangler. Første gang en spiller starter spillet, finnes det ingen lagringsfil. Sjekk derfor `FileExists` og start fra begynnelsen hvis filen mangler. I gjeldende spillbuild kaster `ReadFile` da et unntak i stedet for å returnere en tom `CVRFile`. Skriptet ber om tillatelse hvis ett av flaggene mangler, fordi begge kreves for å opprette lagringsfilen i gjeldende spillbuild (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

## Testing [#test-it]

1. Bruk Build & Test i CCKs byggeverktøy. Godta forespørselen om tillatelser med File Storage og Read User Files aktivert, og følg med på at ressursmengden øker.
2. Trykk på Save, forlat verdenen, vent et minutt og kom tilbake. Ressursmengden inkluderer opptjeningen mens du var borte.
3. Trykk på Reset for å slette lagringsfilen. Hvis du vil se forespørselen om tillatelser på nytt, sletter du verdenens `WasmPermissions.json` som beskrevet i [05: Notisblokk med fillagring](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validering [#validator]

Lim inn `Idle.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Under **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som forbeholdt verdener.

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Flere ressurstyper | Pakk antallet typer i én byte, etterfulgt av ett `(tag, value)`-par per type. |
| Opptjening med klikk | Kombiner med [Klikkespill](clicker.md). `OnClicked` legger til en fast mengde mens `Update` sørger for den løpende opptjeningen. |
| Oppgraderinger som multipliserer `perSecond` | Lagre de kjøpte nivåene i en tabell av typen `int[]`, og beregn opptjeningstakten på nytt ved innlasting. |
| Resultatliste | Send `resources` til alle med jevne mellomrom via `Networking.SendMessage`, og merk hver oppføring med avsenderens `GetUsername()`. |

## Fullstendig kildekode [#full-source]

Du kan også laste ned [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

[Fillagring](../../file-storage.md) beskriver lagrings-API-et, [Verdenstillatelser](../../world-permissions.md) forklarer hvordan forespørselen om tillatelser fungerer, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) viser hvordan du pakker binærdata.
