---
title: Rollespill (én spiller)
description: Et rollespill for én spiller i en verden, med HP, XP, nivåer, gull, en kurve for nivåøkning og lagring med FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Dette er et enkelt grunnlag du kan bygge et rollespill videre på. Det har tre handlingsknapper (Attack, Heal og Rest), fire tekstfelt for figurverdier (HP, Level, XP og Gold), automatisk nivåøkning når XP passerer en terskel, og lagring med `FileStorage`. Lagringen er knyttet til verdenen, og innholdet i fila er lokalt for hver klient, slik at hver spiller har sin egen lagringsfil. Du kan bygge møter med fiender, inventar og oppdrag rundt tilstanden skriptet allerede holder styr på. Det kjører i en verden, først og fremst fordi det trenger `FileStorage`.

## Sceneoppsett

Opprett et Canvas i verdenen med fire TMP-tekstfelt (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) og et `statusLabel` for tilbakemelding på handlinger.

Legg til knappene Attack, Heal og Rest og koble dem til henholdsvis `OnAttackClicked`, `OnHealClicked` og `OnRestClicked`. Koble også en Reset-knapp til `OnResetClicked`. Alle fire metodene er `public` og merket med `[ExternallyVisible]`.

Legg `RpgGame`-komponenten på rotobjektet i verdenen, koble til alle tekstfeltene og angi `saveFileName` (standardverdi `rpg-save.bin`).

## Lagringsformat

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Lagringsfila tar 25 byte. Skriptet skriver dataene med en `BufferWriter`, sender dem som `w.Span` til `FileStorage.WriteFile` og leser dem tilbake med `new BufferReader(file.Bytes)`. Hver lagring og hver innlasting koster dermed ett vertskall til `FileStorage`.

## Kurve for nivåøkning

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

For hvert nye nivå øker maks HP med 10, HP fylles opp, og kravet til neste nivå øker med 50 XP. Tilpass tallene til spillet ditt. Hvis en stor XP-bonus passerer flere terskler i ett kall, sørger `while`-løkka for at spilleren får alle nivåøkningene.

## Tips og vanlige feil

I dette eksemplet lagrer hvert knappetrykk spillet. Det koster lite, bare 25 byte per trykk. Lagre som regel bare når viktige deler av tilstanden endrer seg. Unngå lesing og skriving i `Update`. Lagring ved hvert bilde bruker raskt opp kvoten uten å gi noe igjen. Du trenger heller ikke kalle `FileStorage.GetTotalSize()` hver gang du lagrer for å sjekke kvoten. Hvis skrivingen ville overskride kvoten, feiler den, og `catch` melder fra.

`StorageReady()` sjekker både `FileStorageApiAllowed` og `FileStorageReadRawFiles`. Skriptet ber om tillatelse hvis en av dem mangler, fordi gjeldende spillbygg krever begge for å opprette lagringsfila (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

Start på nytt hvis lagringsfila er skadet, mangler eller har en annen versjon. Spilleren mister framdriften, men kan fortsatt spille.

Bruk primitive typer til tilstanden. `BufferWriter` pakker `int` og `byte` kompakt, så bruk bare egendefinerte klasser som kan serialiseres hvis de gjør skriptet lettere å skrive. Lagre HP som heltall for å unngå presisjonsfeil og spare plass sammenlignet med `float`. Lagre et øyeblikksbilde av tilstanden, slik at fila ikke vokser uten grenser. Det kan den gjøre hvis du føyer til hver handling. Bruk hendelser eller egne logger for å bygge opp historikken. Serialiseringskode som bruker refleksjon, som `Newtonsoft.Json`, fungerer ikke fordi modulen slår av refleksjon som standard. Bruk `BufferWriter` og `BufferReader`.

Bruk `UnityEngine.Random.Range(...)` med hele navnerommet når du trekker et tilfeldig tall. `using System;` gjør også `System.Random` tilgjengelig.

## Validator

Lim inn `RpgGame.cs` i [validatoren](../../validator.mdx) med konteksten **World**. I **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som forbeholdt verdener.

## Utvidelser

| Utvidelse | Framgangsmåte |
| --- | --- |
| Inventar | Bruk en tabell med `int[] itemIds` eller `byte[] itemCounts`. Serialiser lengden først og deretter bytene. |
| Fiender | Bruk en løkke som i `TurnBasedGame`, der verdenen er «eieren» og NPC-logikken spiller rollen som «fienden». |
| Oppdrag | Bruk en `byte[] questFlags`-tabell der bestemte biter endres når spilleren plukker opp en gjenstand eller besøker et sted. |
| Flerspiller | [Rollespill over nettverk](networked-rpg.md) viser hvordan du kan utvide eksemplet til et rollespill for flere spillere i samme verden. |

## Fullstendig kildekode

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

## Relatert

[Fillagring](../../file-storage.md) dokumenterer API-et for lagring, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) beskriver hvordan du pakker binære data. [Spill med passiv framdrift](idle.md) bruker en lignende måte å lagre og laste inn på, med tid som grunnlag for framdriften.
