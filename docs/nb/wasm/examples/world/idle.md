---
title: Spill med passiv framdrift
description: Et spill for verdener som samler ressurser mens spilleren er borte, og lagrer tilstanden med FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

I dette spillet samler du `perSecond` ressurser per sekund, også når du er ute av verdenen. Når du kommer tilbake, regner skriptet ut hvor mye du har tjent mens du var borte. Det bruker et lagret Unix-tidsstempel i millisekunder. Skriptet bruker `BufferWriter` og `BufferReader` til å skrive og lese en kompakt binær lagringsfil med `FileStorage`. Derfor trenger det verdenstillatelsen `FileStorageApiAllowed`, og i gjeldende spillbygg også `FileStorageReadRawFiles`. Skriptet kjører bare i verdener, siden `FileStorage` og `WorldPermissions` bare har bindinger der.

## Sceneoppsett

Lag et Canvas i verdenen med `resourceLabel` (TMP), `statusLabel` (TMP) og tre knapper (Save, Load og Reset). Koble knappene til metodene merket med `[ExternallyVisible]`: `OnSaveClicked`, `OnLoadClicked` og `OnResetClicked`.

Legg en `Idle`-komponent på verdensroten, koble TMP-feltene og sett `perSecond` til antallet ressurser du vil gi per sekund. Bruk en fast filsti i `saveFileName` (standard er `idle-save.bin`).

## Lagringsformat

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Det blir 17 byte per lagring. Pakkingen skjer i gjestekoden. De eneste vertskallene er ett kall til `FileStorage.WriteFile(saveFileName, w.Span)` når du lagrer, og ett til `FileStorage.ReadFile` når du laster inn.

## Framdrift mens spilleren er borte

Lagre `(resources, lastTickUnixMs)` sammen, slik at du vet når den lagrede ressursmengden ble målt. Ved innlasting gjør skriptet følgende.

1. Les det lagrede paret `(resources, lastTickUnixMs)`.
2. Regn ut `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Legg til ressursene med `resources += offlineSeconds * perSecond`.
4. Sett `lastTickUnixMs = now`.

Deretter regner `Update`-løkka ut hvor mange ressurser som er opptjent siden forrige oppdatering, så lenge spilleren er inne i verdenen.

## Tips og vanlige feil

Bruk `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` for å lese klokka. Modulen leser klokka via WASI, så UTC-tiden er riktig inne i sandkassa. `Time.time` nullstilles når en scene lastes inn, og går ikke videre mens spilleren er borte.

Lagre når spilleren trykker på en knapp, kjøper en oppgradering eller avslutter spillet. Du trenger ikke lagre ved hvert bilde. `FileStorage.WriteFile` er et vertskall som skriver hele filen på nytt og er underlagt en kvote.

Legg en versjonsbyte først i lagringsfilen. Med den ene byten kan du migrere gamle lagringsfiler automatisk når du endrer formatet. Serialiseringskode for JSON som bygger på refleksjon, krever at du slår på refleksjon i modulen. Den binære lagringsfilen på 17 byte er også langt billigere å lese enn tekst. Lagre ressursmengden i en `double` eller en heltallstype, siden en `float` mister presisjon når verdien passerer omtrent 16 millioner.

Kall `StorageReady()` før hver filoperasjon. Den sjekker både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, så spillet fungerer også i en ny verden eller når brukeren avslår tillatelsen. Håndter også at filen kan mangle. Første gang noen spiller, finnes det ingen lagringsfil. Sjekk derfor `FileExists` og start fra bunnen av. I gjeldende spillbygg kaster `ReadFile` et unntak hvis filen mangler, i stedet for å returnere en tom `CVRFile`. Skriptet ber om tillatelse hvis ett av flaggene mangler, siden gjeldende spillbygg krever begge for å opprette lagringsfilen (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

## Validator

Lim inn `Idle.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Med **Avatar** eller **Prop** får du beskjed om at `FileStorage` og `WorldPermissions` er forbeholdt verdener.

## Bygg videre

| Utvidelse | Slik gjør du det |
| --- | --- |
| Flere ressurstyper | Pakk antallet typer i én byte, fulgt av ett `(tag, value)`-par per type. |
| Ressurser fra klikk | Kombiner med [Klikkespill](clicker.md). `OnClicked` gir en fast mengde ved hvert klikk, og `Update` fortsetter å samle ressurser over tid. |
| Oppgraderinger som ganger opp `perSecond` | Lagre kjøpte oppgraderingsnivåer i en `int[]` og regn ut raten på nytt ved innlasting. |
| Resultatliste | Send `resources` til alle med `Networking.SendMessage` med jevne mellomrom. Bruk avsenderens `GetUsername()` som navn på hver oppføring. |

## Full kildekode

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

## Relatert

[Fillagring](../../file-storage.md) forklarer lagrings-API-et, [Verdenstillatelser](../../world-permissions.md) viser hvordan du ber om tillatelse, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) viser hvordan du pakker binærdata.
