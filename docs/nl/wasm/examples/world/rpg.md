---
title: RPG voor één speler
description: Een RPG voor één speler in een wereld, met HP, XP, niveaus en goud. De XP-drempel loopt per niveau op en het spel bewaart de voortgang via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Dit voorbeeld vormt de basis voor een RPG met drie actieknoppen (Attack, Heal en Rest) en vier labels voor de statistieken (HP, Level, XP en Gold). Zodra de speler de XP-drempel bereikt, gaat het niveau automatisch omhoog. Het script bewaart de voortgang via `FileStorage`. De opslag is aan de wereld gekoppeld, maar elke client bewaart de inhoud van het bestand lokaal, zodat iedere speler een eigen opslagbestand heeft. Gevechten met vijanden, een inventaris en missies kunnen voortbouwen op de speltoestand die het script al bijhoudt. Het script draait in een wereld, vooral omdat het afhankelijk is van `FileStorage`.

## Scèneconfiguratie [#scene-setup]

Voeg aan de wereld een Canvas toe met vier TMP-labels voor de statistieken (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) en een `statusLabel` om het resultaat van acties te tonen.

Maak de actieknoppen Attack, Heal en Rest en koppel ze in die volgorde aan `OnAttackClicked`, `OnHealClicked` en `OnRestClicked`. Voeg daarnaast een knop Reset toe die `OnResetClicked` aanroept. De vier methoden zijn gedeclareerd als `public` en dragen het attribuut `[ExternallyVisible]`.

Voeg de component `RpgGame` toe aan het hoofdobject van de wereld en koppel alle labels aan die component. Stel vervolgens `saveFileName` in, met `rpg-save.bin` als standaardwaarde.

## Indeling van het opslagbestand [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Voor het opslagbestand van 25 bytes bouwt het script de gegevens op met een `BufferWriter` en geeft het de buffer als `w.Span` door aan `FileStorage.WriteFile`. Bij het laden leest het de bestandsinhoud uit met `new BufferReader(file.Bytes)`. Zo is voor elke opslag- of laadbewerking één hostaanroep naar `FileStorage` nodig.

## Oplopende XP-drempels [#level-up-curve]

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

Telkens als de speler een niveau stijgt, verhoogt het script de maximale HP met 10, vult het de HP aan tot het nieuwe maximum en verhoogt het de volgende drempel met 50 XP. Stem deze waarden af op het spel. De `while`-lus verwerkt ook alle tussenliggende niveaus wanneer één aanroep genoeg bonus-XP oplevert om meerdere drempels te passeren.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Het voorbeeld slaat de voortgang na elke klik op, omdat een schrijfbewerking van 25 bytes weinig kost. Sla doorgaans alleen op bij relevante wijzigingen in de speltoestand en lees of schrijf nooit in `Update`. Opslaan bij elk frame heeft geen nut en overschrijdt al snel het opslagquotum. Roep ook `FileStorage.GetTotalSize()` niet bij elke opslagbewerking aan om het quotum te controleren. Zodra een schrijfbewerking het quotum zou overschrijden, mislukt de bewerking en meldt de `catch` de fout.

Het script controleert met `StorageReady()` de rechten `FileStorageApiAllowed` en `FileStorageReadRawFiles` en vraagt toestemming zodra een van beide ontbreekt. De huidige build van het spel vereist beide rechten om het opslagbestand te kunnen aanmaken (zie [Bestandsopslag](../../file-storage.md#differences-in-the-current-game-build)).

Begin opnieuw wanneer het opslagbestand ontbreekt, beschadigd is of een ander versienummer heeft. De voortgang gaat dan verloren, maar het spel blijft speelbaar.

Houd de speltoestand bij met primitieve waarden. De typen `int` en `byte` laten zich met `BufferWriter` compact opslaan. Gebruik zelfgedefinieerde serialiseerbare klassen alleen als die het maken van het spel echt vereenvoudigen. Sla HP op als een geheel getal om bytes te besparen en precisiefouten door een `float` te voorkomen. Bewaar een momentopname van de voortgang en leid het spelverloop af uit gebeurtenissen of aparte logbestanden, want een opslagbestand waaraan elke actie wordt toegevoegd, blijft onbeperkt groeien. Omdat de module reflectie standaard uitschakelt, vallen serializers zoals `Newtonsoft.Json` af. De gebruikelijke aanpak is opslag met `BufferWriter` en `BufferReader`.

Gebruik bij willekeurige worpen `UnityEngine.Random.Range(...)` met de volledige naamruimte, omdat `using System;` ook `System.Random` beschikbaar maakt.

## Scriptvalidator [#validator]

Valideer het script door `RpgGame.cs` in de [scriptvalidator](../../validator.mdx) te plakken en de context **World** te kiezen. Bij **Avatar** en **Prop** merkt de validator `FileStorage` en `WorldPermissions` aan als API's die alleen in werelden beschikbaar zijn.

## Uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Inventaris | Gebruik een array `int[] itemIds` of `byte[] itemCounts` en serialiseer de lengte, gevolgd door de bytes. |
| Vijanden | Volg het patroon van `TurnBasedGame`. Laat daarbij de wereld de speltoestand bepalen en NPC-logica de vijand besturen. |
| Missies | Houd de missievoortgang bij in een array `byte[] questFlags` en wijzig de bijbehorende bits wanneer de speler een voorwerp oppakt of een locatie bezoekt. |
| Multiplayer | [RPG met netwerksynchronisatie](networked-rpg.md) laat zien hoe dit voorbeeld kan worden uitgebreid tot een RPG voor meerdere spelers in een gedeelde wereld. |

## Volledige broncode [#full-source]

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

## Verwante onderwerpen [#related]

De opslag-API staat beschreven in [Bestandsopslag](../../file-storage.md). [BufferReader en BufferWriter](../../api/buffer-reader-writer.md) behandelt het compact opslaan van binaire gegevens. Het [Idle-spel](idle.md) gebruikt een vergelijkbaar patroon om op tijd gebaseerde voortgang op te slaan en te laden.
