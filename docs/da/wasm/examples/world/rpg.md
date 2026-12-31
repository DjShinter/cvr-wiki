---
title: Rollespil for én spiller
description: Et rollespil for én spiller i en verden, med HP, XP, niveauer, guld, stigende XP-krav og gemmefiler via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Eksemplet er et enkelt rollespil, som du kan bygge videre på. Det har tre handlingsknapper (Attack, Heal, Rest), fire tekstfelter til spilværdier (HP, Level, XP, Gold), automatisk niveaustigning, når XP når en grænse, og gemmefiler via `FileStorage`. Lageret er knyttet til den enkelte verden, men filindholdet er lokalt på hver klient, så hver spiller har sin egen gemmefil. Du kan bygge møder med fjender, inventar og opgaver op omkring den tilstand, som scriptet allerede holder styr på. Spillet fungerer kun i en verden, fordi det kræver `FileStorage`. I en prop har kaldene til lagring ingen virkning.

## Sceneopsætning [#scene-setup]

Opret et Canvas i verdenen med fire TMP-tekstfelter (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) samt `statusLabel` til visning af handlingernes resultat.

Tilføj tre handlingsknapper (Attack, Heal og Rest), og knyt dem til `OnAttackClicked`, `OnHealClicked` og `OnRestClicked`. Tilføj desuden en Reset-knap, der er knyttet til `OnResetClicked`. Alle fire metoder er `public` og har attributten `[ExternallyVisible]`.

Placér komponenten `RpgGame` på et GameObject i verdenen, træk alle tekstfelterne ind i komponenten, og angiv `Save File Name` (standardværdien er `rpg-save.bin`).

## Gemmefilens format [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Gemmefilen fylder 25 byte. Scriptet skriver dataene med en `BufferWriter`, sender dem som `w.Span` til `FileStorage.WriteFile` og læser dem igen med `new BufferReader(file.Bytes)`. Hver lagring og hver indlæsning kræver således ét kald til `FileStorage`.

## XP-krav ved niveaustigning [#level-up-curve]

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

Ved hver niveaustigning øges det maksimale antal livspoint med 10, spilleren får fyldt sine livspoint op, og XP-kravet til det næste niveau stiger med 50. Tilpas tallene til spillet. `while`-løkken er vigtig, når en stor XP-bonus overskrider flere grænser i samme kald, da spilleren dermed får tildelt alle de nye niveauer.

## Tips og typiske fejl [#tips-and-common-mistakes]

Her gemmer scriptet ved hvert knaptryk, fordi det kun koster 25 byte pr. klik. Gem som hovedregel kun ved væsentlige ændringer i tilstanden, og læs eller skriv aldrig i `Update`. Lagring for hvert billede betyder, at scriptet skriver til disken ved hvert billede, hvilket koster tid i hvert billede og bruger af scriptets tidsbudget. Kun filstørrelserne tæller med i kvoten, så gentagne overskrivninger af den samme lille fil opbruger den aldrig. Undlad også at kontrollere kvoten med `FileStorage.GetTotalSize()` ved hver lagring. Et skriveforsøg, der ville overskride kvoten, mislykkes, og `catch` rapporterer fejlen.

`StorageReady()` kontrollerer både `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Scriptet anmoder om tilladelse, hvis mindst ét af flagene mangler, fordi det aktuelle klientbuild kræver begge for at oprette gemmefilen (se [fillager](../../file-storage.md#differences-in-the-current-game-build)).

Start forfra, hvis gemmefilen er beskadiget, mangler eller har en anden version. Spilleren mister sine fremskridt, men kan stadig spille.

Brug primitive typer til tilstanden. `int` og `byte` kan pakkes kompakt med `BufferWriter`, så undgå brugerdefinerede serialiserbare klasser, medmindre de letter arbejdet med at udvikle spillet. Gem HP som et heltal frem for en `float` for at undgå præcisionsfejl og spare byte. Gem et øjebliksbillede, så filen ikke vokser uden grænse (f.eks. ved at tilføje hver handling til filen). Brug hændelser eller særskilte logfiler til at danne historikken. Serialisering baseret på refleksion, f.eks. med `Newtonsoft.Json`, er udelukket, da refleksion er slået fra, medmindre Enable Reflection er markeret på en `CCK Wasm Project Descriptor`. Den gængse fremgangsmåde er at bruge `BufferWriter` og `BufferReader`.

Brug `UnityEngine.Random.Range(...)` med det fulde navnerum til at trække tilfældige værdier, da `using System;` også gør `System.Random` tilgængelig.

## Test af spillet [#test-it]

1. Brug Build & Test i CCK's builder, og acceptér anmodningen om tilladelse med File Storage og Read User Files slået til.
2. Tryk på Attack nogle gange, indtil du stiger i niveau, og derefter på Heal og Rest.
3. Vend tilbage til verdenen. Niveauet, XP og guldet indlæses igen fra gemmefilen.
4. Tryk på Reset for at starte forfra. Slet verdenens `WasmPermissions.json` for at få vist anmodningen om tilladelse igen som beskrevet i [05: Notesblok med fillager](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validering [#validator]

Indsæt `RpgGame.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Under **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som forbeholdt verdener.

## Udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Inventar | Brug et array som `int[] itemIds` eller `byte[] itemCounts`. Serialisér først længden og derefter indholdet som byte. |
| Fjender | Brug en løkke med styring som i `TurnBasedGame`, hvor verdenen har rollen som ejer, og NPC-logikken har rollen som fjende. |
| Opgaver | Brug et array som `byte[] questFlags`, hvor bestemte bit skifter værdi, når spilleren samler en genstand op eller besøger et sted. |
| Flerspiller | [Netværksbaseret rollespil](networked-rpg.md) viser, hvordan du kan udvide spillet til et rollespil for flere spillere i en fælles verden. |

## Komplet kildekode [#full-source]

Kildekoden kan også hentes som [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Relaterede sider [#related]

Siden om [fillager](../../file-storage.md) beskriver API'et til gemmefiler, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) gennemgår pakning af binære data. [Passivt spil](idle.md) bruger en tilsvarende fremgangsmåde til lagring og indlæsning baseret på tid.
