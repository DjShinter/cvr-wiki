---
title: RPG voor één speler
description: Een RPG voor één speler in een wereld, met HP, XP, niveaus, goud, oplopende XP-drempels en opslag via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Dit voorbeeld geeft je een basis om een RPG op te bouwen. Het heeft drie actieknoppen (Attack, Heal en Rest) en vier labels voor statistieken (HP, Level, XP en Gold). Het niveau gaat automatisch omhoog zodra je genoeg XP hebt en het spel slaat je voortgang op via `FileStorage`. De opslag is gekoppeld aan de wereld, maar de bestandsinhoud is lokaal op elke client. Zo heeft elke speler een eigen opslagbestand. Je kunt voortbouwen op de bestaande speltoestand met gevechten, een inventaris en missies. Het script draait in een wereld, vooral omdat het `FileStorage` nodig heeft.

## De scène instellen

Maak een Canvas in de wereld met vier TMP-labels (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) en een `statusLabel` voor het resultaat van acties.

Voeg drie actieknoppen toe (Attack, Heal en Rest) en koppel ze respectievelijk aan `OnAttackClicked`, `OnHealClicked` en `OnRestClicked`. Koppel ook een knop Reset aan `OnResetClicked`. Alle vier de methoden zijn `public` en hebben het attribuut `[ExternallyVisible]`.

Zet de component `RpgGame` op het hoofdobject van de wereld, koppel alle labels en stel `saveFileName` in (standaard `rpg-save.bin`).

## Bestandsindeling

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Het opslagbestand is 25 bytes groot. Het script schrijft de gegevens met een `BufferWriter`, geeft ze als `w.Span` door aan `FileStorage.WriteFile` en leest ze terug met `new BufferReader(file.Bytes)`. Opslaan en laden kosten zo elk één hostaanroep naar `FileStorage`.

## XP per niveau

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

Bij elk nieuw niveau stijgt je maximale HP met 10, wordt je HP volledig aangevuld en heb je 50 XP meer nodig voor het volgende niveau. Pas de getallen aan je spel aan. Als een grote XP-bonus in één aanroep meerdere drempelwaarden overschrijdt, verwerkt de `while`-lus elk niveau.

## Tips en veelgemaakte fouten

In dit voorbeeld slaat elke druk op een knop de voortgang op, want 25 bytes per klik kost weinig. Sla in het algemeen alleen op bij relevante wijzigingen in de speltoestand. Lees en schrijf nooit in `Update`. Met één schrijfactie per frame zit je snel aan je quotum zonder dat het iets oplevert. Roep ook niet bij elke schrijfactie `FileStorage.GetTotalSize()` aan om het quotum te controleren. Een schrijfactie die het quotum zou overschrijden, mislukt en de `catch` meldt de fout.

`StorageReady()` controleert zowel `FileStorageApiAllowed` als `FileStorageReadRawFiles`. Als een van beide ontbreekt, vraagt het script om toestemming. In de huidige build zijn beide rechten namelijk nodig om het opslagbestand aan te maken (zie [Bestandsopslag](../../file-storage.md#differences-in-the-current-game-build)).

Begin opnieuw als het opslagbestand beschadigd is, ontbreekt of een ander versienummer heeft. De speler verliest dan de voortgang en kan het spel weer vanaf het begin spelen.

Gebruik primitieve waarden voor de speltoestand. Waarden van het type `int` en `byte` nemen weinig ruimte in als je ze met `BufferWriter` opslaat. Gebruik eigen serialiseerbare klassen alleen als ze het maken van het spel echt makkelijker maken. Bewaar HP als een geheel getal, want zo vermijd je precisiefouten door een `float` en bespaar je bytes. Bewaar een momentopname van de voortgang. Een bestand waaraan je elke actie toevoegt, blijft groeien. Haal het verloop uit gebeurtenissen of afzonderlijke logbestanden. De module schakelt reflectie standaard uit. Serializers die daarvan afhangen, zoals `Newtonsoft.Json`, vallen dus af. Gebruik hiervoor doorgaans `BufferWriter` en `BufferReader`.

Gebruik voor willekeurige waarden `UnityEngine.Random.Range(...)` met de volledige naamruimte. Via `using System;` is namelijk ook `System.Random` beschikbaar.

## Scriptvalidator

Plak `RpgGame.cs` in de [scriptvalidator](../../validator.mdx) en kies **World** als context. Met **Avatar** of **Prop** meldt de validator dat `FileStorage` en `WorldPermissions` alleen in werelden beschikbaar zijn.

## Uitbreidingen

| Uitbreiding | Aanpak |
| --- | --- |
| Inventaris | Gebruik een array `int[] itemIds` of `byte[] itemCounts`. Serialiseer eerst de lengte en dan de bytes. |
| Vijanden | Volg de beheerlogica van `TurnBasedGame`, waarbij de wereld het beheer voert en NPC-logica de vijand bestuurt. |
| Missies | Gebruik een array `byte[] questFlags`. Zet bepaalde bits om als de speler een voorwerp oppakt of een locatie bezoekt. |
| Multiplayer | [RPG met netwerksynchronisatie](networked-rpg.md) laat zien hoe je er een RPG voor meerdere spelers in dezelfde wereld van maakt. |

## Volledige broncode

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

## Zie ook

[Bestandsopslag](../../file-storage.md) beschrijft de opslag-API. In [BufferReader en BufferWriter](../../api/buffer-reader-writer.md) lees je hoe je binaire gegevens compact opslaat. Het [Idle-spel](idle.md) gebruikt een vergelijkbare aanpak voor opslaan en laden, met tijd als uitgangspunt.
