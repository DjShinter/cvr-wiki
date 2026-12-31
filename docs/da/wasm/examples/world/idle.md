---
title: Passivt spil
description: Et passivt spil til verdener, hvor spilleren også optjener ressourcer, mens vedkommende er væk, og tilstanden gemmes med FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

I dette passive spil stiger ressourcebeholdningen med `perSecond` pr. sekund, også mens spilleren er væk fra verdenen. Når spilleren vender tilbage, beregner scriptet fremskridtene offline ud fra et gemt Unix-tidsstempel i millisekunder. Scriptet pakker tilstanden i en kompakt binær gemmefil med `BufferWriter` og `BufferReader` og gemmer den med `FileStorage`. Det kræver verdenstilladelsen `FileStorageApiAllowed` og i det aktuelle klientbuild også `FileStorageReadRawFiles`. Spillet fungerer kun i en verden, da `FileStorage` og `WorldPermissions` er forbeholdt verdener. I en prop har kaldene ingen virkning.

## Sceneopsætning [#scene-setup]

1. Opret et Canvas i verdensrummet med to tekstfelter af typen `TextMeshProUGUI`, ét til ressourcerne og ét til statusbeskeder.
2. Tilføj tre knapper, Save, Load og Reset, og knyt deres On Click () til henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnResetClicked`.
3. Tilføj komponenten `Idle` til et GameObject i verdenen, træk tekstfelterne ind i `Resource Label` og `Status Label`, angiv den ønskede optjening pr. sekund i `Per Second`, og behold samme værdi i `Save File Name` (standardværdien er `idle-save.bin`). En senere ændring af filnavnet medfører, at spillet opretter en ny gemmefil.

## Gemmefilens format [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Hver gemmefil fylder 17 byte. Scriptet står selv for at pakke dataene, så de eneste filoperationer er ét kald til `FileStorage.WriteFile(saveFileName, w.Span)` ved lagring og ét til `FileStorage.ReadFile` ved indlæsning.

## Fremskridt offline [#offline-progress]

Gem `(resources, lastTickUnixMs)` samlet, så det også fremgår, hvornår den gemte beholdning blev opgjort. Ved indlæsning gør scriptet følgende.

1. Scriptet læser de gemte værdier `(resources, lastTickUnixMs)`.
2. Det beregner tiden offline med `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Det tilføjer de optjente ressourcer med `resources += offlineSeconds * perSecond`.
4. Det opdaterer tidsstemplet med `lastTickUnixMs = now`.

Derefter skal `Update` kun håndtere optjeningen, mens spilleren er online. Ressourcerne tilføjes løbende ud fra den tid, der er gået siden sidste opdatering.

## Tips og typiske fejl [#tips-and-common-mistakes]

Brug `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` til at hente det faktiske klokkeslæt, da scripts her får den aktuelle UTC-tid. `Time.time` tæller fra spillets start og kan derfor ikke medregne den tid, hvor spilleren var væk.

Gem ved enkelte hændelser som et knaptryk eller en opgradering. Undgå lagring for hvert billede. `FileStorage.WriteFile` skriver hele filen om, og filen tæller med i lagerkvoten. Scripts modtager aldrig `OnApplicationQuit`, så brug en gemmeknap eller gem med få minutters mellemrum.

Læg en versionsbyte først i gemmefilen. Med den ene byte kan scriptet automatisk overføre data fra gamle gemmefiler til det nye format, når du ændrer det. Undgå JSON. Serialisering baseret på refleksion kræver, at Enable Reflection er slået til på en `CCK Wasm Project Descriptor`, og det kræver langt mindre arbejde at læse 17 binære byte end at fortolke tekst. Brug en `double` eller en heltalstype til ressourcebeholdningen, fordi en `float` mister præcision ved værdier over ca. 16 millioner.

Kontrollér `StorageReady()` før enhver filoperation. Funktionen kontrollerer både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, så spillet også fungerer i en ny verden eller for en spiller, der har afslået anmodningen. Tag også højde for manglende filer. Når spilleren åbner spillet første gang, findes der endnu ingen gemmefil. Kontrollér derfor med `FileExists`, om filen findes, og start med en tom beholdning, hvis den mangler. I det aktuelle klientbuild udløser `ReadFile` en undtagelse, hvis filen mangler, frem for at returnere en tom `CVRFile`. Scriptet anmoder om tilladelse, hvis mindst ét af flagene mangler, da begge kræves for at oprette gemmefilen i det aktuelle klientbuild (se [fillager](../../file-storage.md#differences-in-the-current-game-build)).

## Test af spillet [#test-it]

1. Brug Build & Test i CCK's builder. Acceptér anmodningen om tilladelse med File Storage og Read User Files slået til, og se, hvordan ressourcetallet stiger.
2. Tryk på Save, forlad verdenen, vent et minut, og vend tilbage. Ressourcebeholdningen omfatter nu også optjeningen, mens du var væk.
3. Tryk på Reset for at slette gemmefilen. Slet verdenens `WasmPermissions.json` for at få vist anmodningen om tilladelse igen som beskrevet i [05: Notesblok med fillager](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validering [#validator]

Indsæt `Idle.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Under **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som forbeholdt verdener.

## Udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Flere ressourcetyper | Pak antallet af typer i én byte efterfulgt af ét `(tag, value)`-par pr. type. |
| Optjening ved klik | Kombinér med [Klikspil](clicker.md). `OnClicked` tilføjer et engangsbeløb, mens `Update` sørger for den løbende passive optjening. |
| Opgraderinger, der øger `perSecond` med en faktor | Gem de købte niveauer i et `int[]`, og beregn optjeningen pr. sekund igen ved indlæsning. |
| Rangliste | Send jævnligt `resources` til alle med `Networking.SendMessage`, og angiv afsenderens `GetUsername()` ved hver post. |

## Komplet kildekode [#full-source]

Kildekoden kan også hentes som [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

Siden om [fillager](../../file-storage.md) gennemgår API'et til lagring, [verdenstilladelser](../../world-permissions.md) beskriver forløbet ved anmodninger om tilladelse, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) forklarer pakning af binære data.
