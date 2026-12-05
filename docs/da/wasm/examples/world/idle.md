---
title: Passivt spil
description: Et spil til verdener, hvor du optjener ressourcer, mens du er væk, og tilstanden gemmes med FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

I dette passive spil optjener du `perSecond` ressourcer pr. sekund, også når du er væk fra verdenen. Når du kommer tilbage, beregner scriptet dine fremskridt, mens du var væk, ud fra et gemt Unix-tidsstempel i millisekunder. Scriptet pakker tilstanden i et kompakt binært format med `BufferWriter` og `BufferReader` og gemmer den med `FileStorage`. Derfor skal det have verdenstilladelsen `FileStorageApiAllowed` og i det aktuelle klientbuild også `FileStorageReadRawFiles`. Scriptet kan kun køre i en verden, fordi `FileStorage` og `WorldPermissions` kun har bindinger dér.

## Opsætning af scenen

Du skal bruge et Canvas i verdenen med `resourceLabel` (TMP) og `statusLabel` (TMP) samt tre knapper (Save, Load og Reset). Knyt dem i samme rækkefølge til metoderne med `[ExternallyVisible]`, `OnSaveClicked`, `OnLoadClicked` og `OnResetClicked`.

Tilføj en `Idle`-komponent til verdens rodobjekt, tilknyt TMP-felterne, og sæt `perSecond` til det antal ressourcer, spilleren skal optjene pr. sekund. Sæt `saveFileName` til en fast sti (standardværdien er `idle-save.bin`).

## Gemmeformat

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Det fylder 17 byte pr. gemmefil. Pakningen foregår i gæstekoden. De eneste værtskald er derfor ét kald til `FileStorage.WriteFile(saveFileName, w.Span)`, når du gemmer, og ét kald til `FileStorage.ReadFile`, når du indlæser.

## Fremskridt offline

Gem `(resources, lastTickUnixMs)` samlet, så du både har ressourcebeholdningen og tidspunktet, den blev gemt på. Ved indlæsning gør scriptet følgende.

1. Læs det gemte `(resources, lastTickUnixMs)`.
2. Beregn `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Læg de optjente ressourcer til med `resources += offlineSeconds * perSecond`.
4. Sæt `lastTickUnixMs = now`.

Derefter skal `Update` kun håndtere fremskridt, mens spilleren er online. Ressourcerne optjenes i realtid ud fra tiden siden sidste opdatering.

## Tips og almindelige fejl

Brug `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` til at måle faktisk forløbet tid. Modulet læser uret gennem WASI, så UTC-tiden også er korrekt i sandboxen. `Time.time` nulstilles, når en scene indlæses, og går ikke videre, mens spilleren er væk.

Gem ved enkeltstående hændelser, f.eks. et knaptryk, en opgradering eller når spilleren afslutter spillet. Undgå at gemme for hvert billede. `FileStorage.WriteFile` er et værtskald med en kvote, og det skriver hele filen om.

Læg en versionsbyte først i gemmefilen. Den gør det muligt at migrere gamle gemmefiler automatisk, når du ændrer formatet. Brug det binære format på 17 byte, som er langt billigere at læse end tekst. Desuden kræver refleksionsbaseret JSON-serialisering refleksion, som modulet som standard har slået fra. Gem ressourcerne i en `double` eller en heltalstype, fordi en `float` mister præcision, når værdien kommer over ca. 16 millioner.

Kontrollér `StorageReady()` før al filadgang. Funktionen tjekker både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, så spillet stadig virker i en ny verden, eller hvis spilleren siger nej. Håndtér også, at filen kan mangle. En spiller, der spiller for første gang, har ingen gemmefil. Tjek derfor `FileExists`, og start fra begyndelsen, hvis filen mangler. I det aktuelle klientbuild kaster `ReadFile` en undtagelse, hvis filen mangler, i stedet for at returnere en tom `CVRFile`. Scriptet beder om tilladelse, hvis et af flagene mangler, for i det aktuelle klientbuild kræver det begge at oprette en gemmefil. Se [fillager](../../file-storage.md#differences-in-the-current-game-build).

## Validator

Indsæt `Idle.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Under **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som funktioner, der kun virker i verdener.

## Sådan kan du udvide eksemplet

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Flere ressourcetyper | Skriv antallet af typer i én byte efterfulgt af ét `(tag, value)`-par pr. type. |
| Manuelle klik giver også ressourcer | Kombinér med [Klikspil](clicker.md). Lad `OnClicked` tilføje en portion ressourcer, mens `Update` fortsætter den løbende optjening. |
| Opgraderinger, der ganger `perSecond` op | Gem de købte niveauer som et `int[]`, og beregn optjeningen pr. sekund igen ved indlæsning. |
| Rangliste | Send `resources` til alle af og til via `Networking.SendMessage`, og vis afsenderens `GetUsername()` ved hver post. |

## Hele kildekoden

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

## Relaterede sider

Se [fillager](../../file-storage.md) for API'en til at gemme data, [verdenstilladelser](../../world-permissions.md) for forløbet, når du beder om tilladelse, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) for pakning af binære data.
