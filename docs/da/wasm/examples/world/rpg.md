---
title: Rollespil for én spiller
description: Et rollespil for én spiller med HP, XP, niveauer, guld, stigende XP-krav og gemmefiler via FileStorage. Spillet kører i en verden.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Eksemplet giver et enkelt grundlag for et rollespil. Det har tre handlingsknapper (Attack, Heal og Rest) og fire tekstfelter til spilværdierne HP, Level, XP og Gold. Spilleren stiger automatisk i niveau, når XP når den næste grænse, og spillet gemmer fremskridtene med `FileStorage`. Lageret er knyttet til den enkelte verden, men filernes indhold gemmes lokalt på hver klient, så hver spiller har sin egen gemmefil. Du kan bruge den tilstand, som scriptet allerede holder styr på, som grundlag for møder med fjender, inventar og opgaver. Scriptet kører i en verden, først og fremmest fordi det kræver `FileStorage`.

## Opsætning af scenen [#scene-setup]

Opret et Canvas i verdenen med fire tekstfelter fra TextMeshPro (`hpLabel`, `levelLabel`, `xpLabel` og `goldLabel`) samt tekstfeltet `statusLabel`, der viser resultatet af spillerens handlinger.

Tilføj knapperne Attack, Heal og Rest, og knyt dem til henholdsvis `OnAttackClicked`, `OnHealClicked` og `OnRestClicked`. Tilføj også en knap med teksten Reset, som kalder `OnResetClicked`. Alle fire metoder er deklareret som `public` og markeret med `[ExternallyVisible]`.

Placér komponenten `RpgGame` på verdenens rodobjekt. Knyt alle tekstfelterne til komponenten, og angiv filnavnet i `saveFileName`, som har standardværdien `rpg-save.bin`.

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

Gemmefilen fylder 25 byte. Scriptet bruger `BufferWriter` til at pakke dataene og sender dem som `w.Span` til `FileStorage.WriteFile`. Ved indlæsning læser scriptet filens indhold med `new BufferReader(file.Bytes)`. Dermed kræver både lagring og indlæsning hver ét værtskald til `FileStorage`.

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

Når spilleren stiger i niveau, øges det maksimale antal livspoint med 10, og spilleren får livspoint op til det nye maksimum. Samtidig stiger XP-kravet til næste niveau med 50. Tilpas værdierne til dit spil. Hvis en stor XP-bonus bringer spilleren over flere XP-grænser i samme kald, sørger `while`-løkken for, at alle de nye niveauer bliver tildelt.

## Tips og almindelige fejl [#tips-and-common-mistakes]

I eksemplet gemmer scriptet ved hvert knaptryk, fordi det kun koster 25 byte pr. klik. Gem som hovedregel kun ved ændringer, der er værd at bevare, og læs eller skriv aldrig i `Update`, da lagring ved hvert billede hurtigt overskrider kvoten uden at gøre gavn. Undlad også at kontrollere kvoten med `FileStorage.GetTotalSize()` ved hver lagring. Hvis en skrivning ville overskride kvoten, afvises den, og `catch` rapporterer fejlen.

Med `StorageReady()` kontrollerer scriptet både `FileStorageApiAllowed` og `FileStorageReadRawFiles` og anmoder om tilladelse, hvis mindst ét af flagene mangler. Det aktuelle klientbuild kræver begge for at oprette gemmefilen, som beskrevet på siden om [fillager](../../file-storage.md#differences-in-the-current-game-build).

Lad spillet begynde forfra, hvis gemmefilen er beskadiget, mangler eller har en anden version. På den måde kan spilleren stadig spille, selv om de gemte fremskridt går tabt.

Brug primitive typer til tilstanden. Værdier af typen `int` og `byte` fylder kun lidt, når de pakkes med `BufferWriter`, så brug kun egne serialiserbare klasser, hvis de letter arbejdet med at bygge spillet. Gem HP som et heltal, så du undgår de præcisionsfejl og ekstra byte, som `float` kan medføre. Gem et øjebliksbillede af tilstanden, så filen ikke vokser uden grænse, som den ville gøre, hvis hver handling blev føjet til filen. Brug hændelser eller særskilte logfiler som grundlag for historikken. Serialisering med refleksion, f.eks. via `Newtonsoft.Json`, virker ikke, fordi modulet som standard har slået refleksion fra. Den gængse løsning er at bruge `BufferWriter` og `BufferReader`.

Brug `UnityEngine.Random.Range(...)` med det fulde navnerum til at trække tilfældige værdier, da `using System;` også gør `System.Random` tilgængelig.

## Validator [#validator]

Indsæt `RpgGame.cs` i [validatoren](../../validator.mdx), og vælg **World** som kontekst. Hvis du vælger **Avatar** eller **Prop**, markerer validatoren `FileStorage` og `WorldPermissions` som forbeholdt verdener.

## Udvidelser til eksemplet [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Inventar | Brug et array som `int[] itemIds` eller `byte[] itemCounts`, og serialisér først længden og derefter indholdet som byte. |
| Fjender | Brug en løkke med samme styring som i `TurnBasedGame`, hvor verdenen har ejerrollen, og NPC-logikken styrer fjenden. |
| Opgaver | Lad bestemte bit i et array som `byte[] questFlags` skifte værdi, når spilleren samler en genstand op eller besøger et sted. |
| Flerspiller | Eksemplet [Netværksbaseret rollespil](networked-rpg.md) viser en udvidelse til flere spillere i samme verden. |

## Hele kildekoden [#full-source]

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

Læs om API'et til gemmefiler under [Fillager](../../file-storage.md) og om pakning af binære data under [BufferReader og BufferWriter](../../api/buffer-reader-writer.md). Eksemplet [Passivt spil](idle.md) bruger en lignende fremgangsmåde til at gemme og indlæse fremskridt baseret på den tid, der er gået.
