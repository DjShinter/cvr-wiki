---
title: Passivt spil
description: Et spil til verdener, hvor ressourcerne også stiger, mens spilleren er væk, og FileStorage gemmer spillets tilstand.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Spilleren optjener `perSecond` ressourcer pr. sekund, også uden for verdenen. Når spilleren vender tilbage, beregner scriptet optjeningen i mellemtiden ud fra et gemt Unix-tidsstempel i millisekunder. Scriptet bruger `BufferWriter` og `BufferReader` til at pakke og læse tilstanden i et kompakt binært format og gemmer filen med `FileStorage`. Det kræver verdenstilladelsen `FileStorageApiAllowed` og i det aktuelle klientbuild også `FileStorageReadRawFiles`. Scriptet kræver en verdenskontekst, da `FileStorage` og `WorldPermissions` kun har bindinger i verdener.

## Sceneopsætning [#scene-setup]

Opret et Canvas i verdenen med TMP-felterne `resourceLabel` og `statusLabel` samt knapperne »Gem«, »Indlæs« og »Nulstil«. Knyt knapperne til henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnResetClicked`, som alle har attributten `[ExternallyVisible]`.

Tilføj komponenten `Idle` til verdenens rodobjekt, og tilknyt TMP-felterne. Angiv, hvor mange ressourcer spillet skal tilføje pr. sekund, i `perSecond`, og vælg en fast sti i `saveFileName` (standardstien er `idle-save.bin`).

## Gemmefilens format [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Hver gemmefil fylder 17 byte. Hele pakningen sker i gæstekoden, så scriptet kun foretager ét værtskald til `FileStorage.WriteFile(saveFileName, w.Span)` ved lagring og ét til `FileStorage.ReadFile` ved indlæsning.

## Fremskridt offline [#offline-progress]

Ved at gemme `(resources, lastTickUnixMs)` samlet har scriptet både den gemte beholdning og det tidspunkt, den gælder for. Scriptet bruger dem sådan ved indlæsning.

1. Scriptet læser det gemte par `(resources, lastTickUnixMs)`.
2. Det beregner, hvor længe spilleren har været væk, med `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Det lægger de optjente ressourcer til beholdningen med `resources += offlineSeconds * perSecond`.
4. Det opdaterer tidsstemplet med `lastTickUnixMs = now`.

Derefter skal `Update` kun tilføje ressourcer, mens spilleren er online. Her stiger beholdningen i realtid ud fra den tid, der er gået siden sidste opdatering.

## Implementering og typiske fejl [#tips-and-common-mistakes]

Brug `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` til at hente det faktiske klokkeslæt. Modulet læser uret via WASI, så UTC-tiden også er korrekt inde i sandboxen. `Time.time` kan ikke bruges til formålet, fordi den nulstilles, når scenen indlæses, og står stille, mens spilleren er væk.

Gem kun ved enkeltstående hændelser, f.eks. ved et knaptryk, en opgradering eller når spilleren afslutter spillet. Et kald til `FileStorage.WriteFile` skriver hele filen om og er underlagt en kvote, så scriptet skal undgå at skrive for hvert billede.

Læg en versionsbyte først i gemmefilen, så scriptet automatisk kan migrere gamle gemmefiler og bevare deres data, når formatet ændres. Brug et binært format, da de 17 byte kræver langt mindre arbejde at læse end JSON-tekst, og de refleksionsbaserede JSON-serialisatorer kræver refleksion, som modulet som standard har slået fra. Brug `double` eller en heltalstype til ressourcebeholdningen, fordi en `float` mister præcision over ca. 16 millioner.

Lad `StorageReady()` afgøre, om scriptet må tilgå en fil, hver gang det vil læse eller skrive. Funktionen kontrollerer både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, så spillet stadig virker, når verdenen er ny, eller spilleren afslår anmodningen. Første gang en spiller åbner spillet, er der endnu ingen gemmefil. Kontrollér derfor med `FileExists`, om filen findes, og start spillet fra begyndelsen, hvis den mangler. I det aktuelle klientbuild udløser `ReadFile` en undtagelse ved en manglende fil frem for at returnere en tom `CVRFile`. Scriptet anmoder om tilladelse, hvis blot ét af flagene mangler, fordi det aktuelle klientbuild kræver begge flag for at oprette en gemmefil (se [fillager](../../file-storage.md#differences-in-the-current-game-build)).

## Validering [#validator]

Indsæt `Idle.cs` i [validatoren](../../validator.mdx), og vælg **World**. Hvis du vælger **Avatar** eller **Prop**, markerer validatoren `FileStorage` og `WorldPermissions` som funktioner, der er forbeholdt verdener.

## Udvidelser af eksemplet [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Flere ressourcetyper | Gem først antallet af typer i én byte, og skriv derefter ét `(tag, value)`-par pr. type. |
| Ressourcer ved klik | Kombinér eksemplet med [Klikspil](clicker.md), så `OnClicked` lægger en portion ressourcer til med det samme, mens `Update` fortsætter den løbende optjening. |
| Opgraderinger, der ganger `perSecond` med en faktor | Gem de købte niveauer i et `int[]`, og beregn den nye optjening pr. sekund ved indlæsning. |
| Rangliste | Send `resources` til alle med mellemrum via `Networking.SendMessage`, og navngiv hver post med værdien fra afsenderens `GetUsername()`. |

## Komplet kildekode [#full-source]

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

## Relaterede sider [#related]

Siden om [fillager](../../file-storage.md) beskriver API'et til lagring, mens [verdenstilladelser](../../world-permissions.md) gennemgår forløbet, når et script beder om tilladelse. Siden om [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) viser, hvordan scripts pakker binære data.
