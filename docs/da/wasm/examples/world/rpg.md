---
title: Rollespil for én spiller
description: Et rollespil for én spiller med HP, XP, niveauer, guld og stigende XP-krav. Det kører i en verden og gemmer med FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Her har du et enkelt rollespil, du kan bygge videre på. Du får tre handlingsknapper (Attack, Heal og Rest), fire tekstfelter til spilværdier (HP, Level, XP og Gold), automatisk niveaustigning, når du har nok XP, og gemmefiler i `FileStorage`. Lageret hører til verdenen, men filindholdet ligger på den lokale klient, så hver spiller har sin egen gemmefil. Du kan bygge fjendemøder, inventar og opgaver oven på den tilstand, scriptet allerede holder styr på. Scriptet kører i en verden, primært fordi det bruger `FileStorage`.

## Opsætning af scenen

Opret et Canvas i verdenen med fire TMP-tekstfelter (`hpLabel`, `levelLabel`, `xpLabel` og `goldLabel`) og `statusLabel` til at vise resultatet af handlinger.

Knyt de tre handlingsknapper (Attack, Heal og Rest) til henholdsvis `OnAttackClicked`, `OnHealClicked` og `OnRestClicked`. Tilføj også en Reset-knap, og knyt den til `OnResetClicked`. Alle fire metoder er `public` og `[ExternallyVisible]`.

Tilføj komponenten `RpgGame` til verdens rodobjekt, tilknyt alle tekstfelterne, og angiv `saveFileName` (standardværdien er `rpg-save.bin`).

## Gemmeformat

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Gemmefilen fylder 25 byte. Scriptet pakker dataene med `BufferWriter`, sender dem som `w.Span` til `FileStorage.WriteFile` og læser dem igen med `new BufferReader(file.Bytes)`. Hver lagring og hver indlæsning kræver dermed ét værtskald til `FileStorage`.

## XP-krav ved niveaustigning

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

Hver niveaustigning øger det maksimale antal livspoint med 10, giver spilleren fulde livspoint og hæver XP-kravet til næste niveau med 50. Tilpas tallene til dit spil. `while`-løkken sørger for, at spilleren får alle niveaustigningerne, hvis en stor XP-bonus udløser flere niveaustigninger i ét kald.

## Tips og almindelige fejl

Her gemmer scriptet ved hvert knaptryk, fordi det kun skriver 25 byte pr. klik. Gem normalt kun, når tilstanden ændrer sig på en måde, der har betydning. Undgå at læse eller skrive i `Update`, hvor du hurtigt bruger kvoten, hvis du gemmer ved hvert billede. Du behøver heller ikke kalde `FileStorage.GetTotalSize()` for at tjekke kvoten, hver gang du gemmer. Et forsøg på at skrive ud over kvoten mislykkes, og `catch` rapporterer fejlen.

`StorageReady()` kontrollerer både `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Scriptet beder om tilladelse, hvis et af flagene mangler, fordi det aktuelle klientbuild kræver begge for at oprette gemmefilen. Se [fillager](../../file-storage.md#differences-in-the-current-game-build).

Start forfra, hvis gemmefilen er beskadiget, mangler eller har en anden version. Spilleren mister sine fremskridt, men kan stadig spille.

Brug primitive typer til tilstanden. `int` og `byte` fylder kun lidt, når du pakker dem med `BufferWriter`. Brug kun brugerdefinerede klasser, der kan serialiseres, hvis det gør dit arbejde lettere. Gem HP som et heltal. Med `float` kan du få afrundingsfejl og bruge ekstra byte. Gem et øjebliksbillede af tilstanden, så filen ikke vokser uden grænse, som den ville gøre, hvis du tilføjede hver handling. Brug hændelser eller separate logfiler, hvis du har brug for historik. Refleksionsbaseret serialiseringskode som `Newtonsoft.Json` virker ikke, fordi modulet som standard har slået refleksion fra. Brug normalt `BufferWriter` og `BufferReader`.

Træk tilfældige værdier med `UnityEngine.Random.Range(...)`, og skriv hele navnerummet, fordi `using System;` også gør `System.Random` tilgængelig.

## Validator

Indsæt `RpgGame.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Under **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som funktioner, der kun virker i verdener.

## Sådan kan du udvide eksemplet

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Inventar | Brug et array som `int[] itemIds` eller `byte[] itemCounts`. Serialisér længden efterfulgt af de enkelte byte. |
| Fjender | Brug samme styringsforløb som i `TurnBasedGame`, hvor verdenen har ejerrollen, og NPC-logikken spiller modstanderen. |
| Opgaver | Brug et array som `byte[] questFlags`, hvor bestemte bit skifter værdi, når spilleren samler en genstand op eller besøger et sted. |
| Flerspiller | [Rollespil over netværket](networked-rpg.md) viser, hvordan du udvider eksemplet til et rollespil for flere spillere i samme verden. |

## Hele kildekoden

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

## Relaterede sider

[Fillager](../../file-storage.md) beskriver API'en til at gemme data, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) gennemgår binær pakning. [Passivt spil](idle.md) bruger en lignende fremgangsmåde til at gemme og indlæse tidsbaserede fremskridt.
