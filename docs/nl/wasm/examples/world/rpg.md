---
title: RPG voor één speler
description: Een RPG voor één speler in een wereld, met HP, XP, niveaus, goud, oplopende XP-drempels en opslag via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Dit voorbeeld biedt een eenvoudige basis voor een RPG. Het bevat drie actieknoppen (Attack, Heal, Rest), vier labels voor statistieken (HP, Level, XP, Gold), automatische niveauverhoging zodra de XP een drempel bereikt en opslag via `FileStorage`. De opslag is gekoppeld aan de wereld, maar de bestandsinhoud is lokaal per client, zodat elke speler een eigen opslagbestand heeft. Ontmoetingen met vijanden, een inventaris en missies kunnen voortbouwen op de bestaande speltoestand. Het voorbeeld werkt alleen in een wereld vanwege de afhankelijkheid van `FileStorage`. In een prop hebben de opslagaanroepen geen effect.

## Scèneconfiguratie [#scene-setup]

Maak een Canvas in de wereld met vier TMP-labels (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) en een `statusLabel` voor het resultaat van acties.

Voeg drie actieknoppen toe (Attack, Heal en Rest) en koppel ze in die volgorde aan `OnAttackClicked`, `OnHealClicked` en `OnRestClicked`. Voeg ook een knop Reset toe die `OnResetClicked` aanroept. Alle vier de methoden zijn `public` en hebben het attribuut `[ExternallyVisible]`.

Plaats de component `RpgGame` op een GameObject in de wereld, sleep alle labels naar de component en stel `Save File Name` in (standaard `rpg-save.bin`).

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

Het opslagbestand beslaat 25 bytes. Het script bouwt de binaire gegevens op met een `BufferWriter`, geeft ze als `w.Span` door aan `FileStorage.WriteFile` en leest ze terug met `new BufferReader(file.Bytes)`. Zo volstaat per opslag- of laadbewerking één aanroep naar `FileStorage`.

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

Bij elk nieuw niveau stijgt de maximale HP met 10, wordt de HP volledig aangevuld en stijgt de XP-drempel voor het volgende niveau met 50. Pas de waarden aan het spel aan. De `while`-lus zorgt ervoor dat ook bij een grote XP-bonus die in één aanroep meerdere drempels overschrijdt, alle niveauverhogingen worden toegepast.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

In dit voorbeeld wordt na elke druk op een knop opgeslagen, omdat de bewerking weinig kost (25 bytes per klik). Sla in het algemeen alleen op bij relevante wijzigingen in de speltoestand en lees of schrijf nooit in `Update`. Elke schrijfbewerking naar schijf kost tijd, waardoor opslaan per frame ten koste gaat van de beschikbare frametijd en het tijdsbudget van het script. Het opslagquotum telt alleen de bestandsgroottes, dus herhaaldelijk hetzelfde kleine bestand herschrijven vult het quotum niet. Roep ook niet bij elke opslagbewerking `FileStorage.GetTotalSize()` aan om het quotum te controleren. Een schrijfbewerking die het quotum zou overschrijden mislukt en de `catch` meldt de fout.

`StorageReady()` controleert zowel `FileStorageApiAllowed` als `FileStorageReadRawFiles`. Zodra een van beide rechten ontbreekt, vraagt het script toestemming, omdat de huidige build beide vereist om het opslagbestand aan te maken (zie [Bestandsopslag](../../file-storage.md#differences-in-the-current-game-build)).

Begin met de oorspronkelijke waarden als het opslagbestand beschadigd is, ontbreekt of een ander versienummer heeft. De voortgang van de speler gaat dan verloren, maar het spel blijft speelbaar.

Bewaar de speltoestand in primitieve typen. `int` en `byte` laten zich compact opslaan met `BufferWriter`. Gebruik daarom alleen eigen serialiseerbare klassen als die het ontwikkelen van het spel echt vereenvoudigen. Bewaar HP als geheel getal in plaats van als `float` om precisiefouten te voorkomen en bytes te besparen. Sla steeds een momentopname op en vermijd een formaat dat onbeperkt groeit (bijvoorbeeld door elke actie toe te voegen) en leid het spelverloop af uit gebeurtenissen of afzonderlijke logbestanden. Serializers die op reflectie steunen, zoals `Newtonsoft.Json`, vallen af zolang reflectie uitstaat. Die is alleen aan te zetten via Enable Reflection op een `CCK Wasm Project Descriptor`. De gebruikelijke aanpak is `BufferWriter` en `BufferReader`.

Gebruik voor willekeurige worpen `UnityEngine.Random.Range(...)` met de volledige naamruimte, omdat `using System;` ook `System.Random` beschikbaar maakt.

## Testprocedure [#test-it]

1. Gebruik Build & Test in de builder van de CCK en accepteer het toestemmingsverzoek met File Storage en Read User Files ingeschakeld.
2. Druk enkele keren op Attack tot het niveau stijgt en daarna op Heal en Rest.
3. Betreed de wereld opnieuw. Het niveau, de XP en het goud worden hersteld uit het opslagbestand.
4. Druk op Reset om opnieuw te beginnen. Verwijder het bestand `WasmPermissions.json` van de wereld om het toestemmingsverzoek opnieuw te zien, zoals beschreven in [05: Kladblok met bestandsopslag](../05-file-storage-notepad.md#where-the-note-is-saved).

## Scriptvalidator [#validator]

Plak `RpgGame.cs` in de [scriptvalidator](../../validator.mdx) en kies de context **World**. Bij **Avatar** of **Prop** merkt de validator `FileStorage` en `WorldPermissions` aan als API's die alleen in werelden beschikbaar zijn.

## Uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Inventaris | Gebruik een array `int[] itemIds` of `byte[] itemCounts`. Serialiseer de lengte gevolgd door de bytes. |
| Vijanden | Gebruik een lus zoals in `TurnBasedGame`, waarin de wereld de rol van eigenaar vervult en de vijand door NPC-logica wordt bestuurd. |
| Missies | Gebruik een array `byte[] questFlags` waarin specifieke bits omslaan zodra de speler een voorwerp oppakt of een locatie bezoekt. |
| Multiplayer | [RPG met netwerksynchronisatie](networked-rpg.md) laat zien hoe dit voorbeeld uit te breiden is tot een RPG voor meerdere spelers in een gedeelde wereld. |

## Volledige broncode [#full-source]

Het script is ook te downloaden via [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

[Bestandsopslag](../../file-storage.md) beschrijft de opslag-API en [BufferReader en BufferWriter](../../api/buffer-reader-writer.md) de binaire indeling. Het [idle-spel](idle.md) gebruikt een vergelijkbaar opslag- en laadpatroon voor voortgang op basis van tijd.
