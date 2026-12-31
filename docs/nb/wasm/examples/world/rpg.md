---
title: Rollespill (én spiller)
description: Et rollespill for én spiller i en verden, med HP, XP, nivåer, gull, stigende XP-krav og lagring via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Dette er et enkelt rammeverk du kan bygge et rollespill på. Spillet har tre handlingsknapper (Attack, Heal, Rest), fire tekstfelt for figurverdier (HP, Level, XP, Gold), automatisk nivåøkning når XP passerer en terskel, og lagring med `FileStorage`. Lagringen er knyttet til verdenen, men filinnholdet er lokalt på hver klient, slik at hver spiller har sin egen lagringsfil. Du kan bygge videre på spilltilstanden med fiendemøter, inventar og oppdrag. Spillet fungerer bare i verdener fordi det trenger `FileStorage`. I en prop har lagringskallene ingen virkning.

## Sceneoppsett [#scene-setup]

Opprett en Canvas i verdenen med fire TMP-tekstfelt (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) og et felt, `statusLabel`, for tilbakemelding på handlinger.

Legg til de tre handlingsknappene Attack, Heal og Rest, og koble dem til henholdsvis `OnAttackClicked`, `OnHealClicked` og `OnRestClicked`. Legg også til en Reset-knapp som kobles til `OnResetClicked`. Alle fire metodene er `public` og har attributtet `[ExternallyVisible]`.

Legg en `RpgGame`-komponent på et GameObject i verdenen, dra inn alle tekstfeltene og angi `Save File Name` (standardverdien er `rpg-save.bin`).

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

Lagringsfilen er på 25 byte. Skriptet skriver dataene med en `BufferWriter`, sender dem som `w.Span` til `FileStorage.WriteFile` og leser dem tilbake med `new BufferReader(file.Bytes)`. Både lagring og innlasting krever dermed bare ett kall til `FileStorage` per operasjon.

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

For hver nivåøkning får figuren 10 ekstra i maksimal HP, HP fylles opp, og kravet til neste nivå øker med 50 XP. Tilpass tallene til spillet ditt. Hvis en stor XP-bonus passerer flere terskler i ett kall, sørger `while`-løkken for at hver nivåøkning blir gjennomført.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

I dette eksemplet utløser hvert knappetrykk en lagring, siden det er snakk om svært lite data (25 byte per klikk). Som hovedregel bør du bare lagre ved vesentlige endringer i tilstanden, og unngå all lesing og skriving i `Update`. Lagring for hvert bilde medfører skriving til disk for hvert bilde, noe som øker tiden det tar å behandle hvert bilde og bruker av skriptets tidsbudsjett. Lagringskvoten gjelder bare filstørrelsene, så å skrive over den samme lille filen fyller aldri opp kvoten. Unngå også å kalle `FileStorage.GetTotalSize()` ved hver lagring for å sjekke kvoten. En skriveoperasjon som ville overskredet kvoten, mislykkes, og `catch` melder fra om det.

`StorageReady()` sjekker både `FileStorageApiAllowed` og `FileStorageReadRawFiles`, og skriptet ber om tillatelse hvis en av dem mangler, fordi gjeldende spillbuild krever begge for å opprette lagringsfilen (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

Start spillet på nytt hvis lagringsfilen er skadet, mangler eller har en annen versjon. Spilleren mister framdriften, men kan fortsatt spille.

Bruk primitive typer i spilltilstanden. `int` og `byte` kan pakkes kompakt med `BufferWriter`, så unngå egendefinerte klasser som kan serialiseres, med mindre de gjør skriptet vesentlig enklere å skrive. Lagre HP som heltall i stedet for `float` for å unngå presisjonsfeil og spare plass. Lagre tilstanden som et øyeblikksbilde, slik at filen ikke kan vokse uten grenser (for eksempel ved å legge til hver handling). Hent historikken fra hendelser eller egne logger. Serialiseringskode som bruker refleksjon, for eksempel `Newtonsoft.Json`, fungerer ikke med mindre du krysser av for Enable Reflection i en `CCK Wasm Project Descriptor`. Vanligvis bruker du `BufferWriter` og `BufferReader`.

Bruk `UnityEngine.Random.Range(...)` med hele navnerommet når du trekker tilfeldige tall, fordi `using System;` også gjør `System.Random` tilgjengelig.

## Testing [#test-it]

1. Bruk Build & Test i CCKs byggeverktøy og godta forespørselen om tillatelser med File Storage og Read User Files aktivert.
2. Trykk på Attack noen ganger til du går opp i nivå, og deretter på Heal og Rest.
3. Gå inn i verdenen på nytt. Nivå, XP og gull gjenopprettes fra lagringsfilen.
4. Trykk på Reset for å starte på nytt. Hvis du vil se forespørselen om tillatelser igjen, sletter du verdenens `WasmPermissions.json` som beskrevet i [05: Notisblokk med fillagring](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validering [#validator]

Lim inn `RpgGame.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Under **Avatar** eller **Prop** markerer validatoren `FileStorage` og `WorldPermissions` som forbeholdt verdener.

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Inventar | Bruk en tabell som `int[] itemIds` eller `byte[] itemCounts`. Serialiser lengden etterfulgt av bytene. |
| Fiender | Bruk en løkke for trekkbehandling som i `TurnBasedGame`, der «eieren» med styringsrett er verdenen og «fienden» er NPC-logikken. |
| Oppdrag | Bruk en tabell som `byte[] questFlags`, der bestemte biter skifter verdi når spilleren plukker opp en gjenstand eller besøker et sted. |
| Flerspiller | [Rollespill over nettverk](networked-rpg.md) viser hvordan du kan utvide eksemplet til et rollespill for flere spillere i samme verden. |

## Fullstendig kildekode [#full-source]

Du kan også laste ned [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

## Videre lesning [#related]

[Fillagring](../../file-storage.md) beskriver lagrings-API-et, og [BufferReader og BufferWriter](../../api/buffer-reader-writer.md) forklarer hvordan du pakker binærdata. [Spill med passiv framdrift](idle.md) bruker et lignende mønster for lagring og innlasting, med tid som grunnlag for framdriften.
