---
title: Rollespill (én spiller)
description: Et rollespill for én spiller i en verden, med HP, XP, nivåer og gull. XP-kravet stiger for hvert nivå, og spillet lagrer framdriften med FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Dette eksemplet gir deg et grunnlag for å lage et rollespill. De tre knappene Attack, Heal og Rest utløser handlinger, mens fire tekstfelt viser figurverdiene HP, Level, XP og Gold. Figuren går automatisk opp i nivå når XP passerer en terskel, og skriptet lagrer framdriften med `FileStorage`. Lagringen er knyttet til verdenen, men hver klient har sitt eget filinnhold, slik at hver spiller har en egen lagringsfil.

Du kan bygge videre på tilstanden skriptet allerede holder styr på, med fiendemøter, inventar og oppdrag. Skriptet kjører i en verden, først og fremst fordi det trenger `FileStorage`.

## Sceneoppsett [#scene-setup]

Legg til en Canvas-komponent i verdenen med fire TMP-tekstfelt for figurverdiene (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) og tekstfeltet `statusLabel` for tilbakemeldinger på handlingene.

Legg til de tre handlingsknappene Attack, Heal og Rest, og koble dem i samme rekkefølge til `OnAttackClicked`, `OnHealClicked` og `OnRestClicked`. Legg også til knappen Reset, og koble den til `OnResetClicked`. Alle fire metodene er `public` og har attributtet `[ExternallyVisible]`.

Legg til `RpgGame`-komponenten på verdenens rotobjekt, koble til alle tekstfeltene og angi `saveFileName`, som har standardverdien `rpg-save.bin`.

## Lagringsformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Lagringsfilen er på 25 byte. Ved lagring pakker skriptet dataene med en `BufferWriter` og sender dem som `w.Span` til `FileStorage.WriteFile`. Ved innlasting leser det dataene med `new BufferReader(file.Bytes)`. Både lagring og innlasting krever dermed ett vertskall til `FileStorage` per operasjon.

## XP-krav og nivåøkning [#level-up-curve]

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

For hvert nye nivå øker skriptet den maksimale HP-verdien med 10, fyller opp figurens HP og hever kravet til neste nivå med 50 XP. Tilpass tallene til spillet ditt. Hvis en stor XP-bonus gjør at figuren passerer flere terskler i ett kall, sørger `while`-løkken for at figuren går opp i nivå for hver terskel den passerer.

## Råd om lagring og skripting [#tips-and-common-mistakes]

I dette eksemplet lagrer skriptet spillet ved hvert knappetrykk, siden hver lagring bare krever 25 byte. Lagre som hovedregel bare når tilstanden endrer seg på en måte som har betydning for spillet. Unngå all lesing og skriving i `Update`, for lagring ved hvert bilde overskrider raskt kvoten uten å tilføre noe. Det er heller ingen grunn til å kalle `FileStorage.GetTotalSize()` ved hver lagring for å sjekke kvoten. Hvis en skriveoperasjon ville overskride kvoten, mislykkes den, og `catch` melder fra.

`StorageReady()` sjekker både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, og skriptet ber om tillatelse hvis en av dem mangler. Gjeldende spillbuild krever begge for å opprette lagringsfilen, som beskrevet under [Fillagring](../../file-storage.md#differences-in-the-current-game-build).

La spillet starte på nytt hvis lagringsfilen er skadet, mangler eller har en annen versjon. Da kan spilleren fortsette å spille, selv om framdriften går tapt.

Bruk primitive typer i spilltilstanden. `BufferWriter` pakker `int` og `byte` kompakt, så egendefinerte klasser som kan serialiseres, er bare verdt å bruke hvis de gjør skriptet vesentlig enklere å skrive. Lagre HP som heltall for å spare plass og unngå presisjonsfeil som kan oppstå med `float`.

Lagre tilstanden som et øyeblikksbilde for å unngå at filen vokser uten grenser, noe som for eksempel kan skje hvis du legger til hver handling. Bygg opp historikken fra hendelser eller egne logger. Siden modulen slår av refleksjon som standard, fungerer ikke serialiseringskode som bruker refleksjon, som `Newtonsoft.Json`. Bruk vanligvis `BufferWriter` og `BufferReader`.

Skriv hele navnerommet når du trekker et tilfeldig tall med `UnityEngine.Random.Range(...)`, siden `using System;` også gjør `System.Random` tilgjengelig.

## Kontroll i validatoren [#validator]

Velg konteksten **World** i [validatoren](../../validator.mdx) og lim inn `RpgGame.cs`. Hvis du velger **Avatar** eller **Prop**, markerer validatoren `FileStorage` og `WorldPermissions` som tilgjengelige bare i verdener.

## Utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Inventar | Bruk `int[] itemIds` eller `byte[] itemCounts` som tabell. Serialiser først tabellens lengde, deretter bytene. |
| Fiender | Bruk en løkke for trekkbehandling som i `TurnBasedGame`, med verdenen som «eier» med styringsrett og NPC-logikken som «fiende». |
| Oppdrag | La bestemte biter i tabellen `byte[] questFlags` skifte verdi når spilleren plukker opp en gjenstand eller besøker et sted. |
| Flerspiller | [Rollespill over nettverk](networked-rpg.md) viser hvordan eksemplet kan utvides slik at flere kan spille i samme verden. |

## Fullstendig kildekode [#full-source]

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

## Videre lesing [#related]

[Fillagring](../../file-storage.md) beskriver API-et for lagring, mens [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) viser hvordan binære data pakkes. [Spill med passiv framdrift](idle.md) lagrer og laster inn på lignende vis, med tid som grunnlag for framdriften.
