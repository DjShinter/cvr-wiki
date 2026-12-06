---
title: Rollspel för en spelare
description: Rollspel för en spelare i en värld, med HP, XP, nivåer och guld samt stigande XP-krav och sparfiler via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Exemplet ger en enkel grund för ett rollspel med tre åtgärdsknappar (Attackera, Läk och Vila) och fyra etiketter för spelvärden (HP, Nivå, XP och Guld). Spelaren går automatiskt upp i nivå när XP når nästa tröskelvärde, och spelet sparar framstegen med `FileStorage`. Lagringen är knuten till världen, men filinnehållet finns lokalt hos varje klient, så varje spelare har en egen sparfil. Det tillstånd som skriptet redan håller reda på kan användas som grund för möten med fiender, föremålslistor och uppdrag. Skriptet körs i en värld främst för att få tillgång till `FileStorage`.

## Scenkonfiguration [#scene-setup]

Skapa en Canvas i världen med fyra TMP-etiketter för spelvärdena (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) och en `statusLabel` som visar resultatet av spelarens åtgärder.

Lägg till åtgärdsknapparna Attackera, Läk och Vila och koppla dem till `OnAttackClicked`, `OnHealClicked` respektive `OnRestClicked`. Lägg också till knappen Återställ och koppla den till `OnResetClicked`. Samtliga fyra metoder är `public` och har attributet `[ExternallyVisible]`.

Lägg komponenten `RpgGame` på världens rotobjekt, koppla varje etikett till motsvarande fält och ange `saveFileName`, som har standardvärdet `rpg-save.bin`.

## Sparfilens format [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Sparfilen är 25 byte stor. Skriptet skriver först data till en `BufferWriter` och skickar sedan innehållet som `w.Span` till `FileStorage.WriteFile`. Vid inläsning tolkar skriptet filens innehåll med `new BufferReader(file.Bytes)`. Därmed räcker det med ett värdanrop till `FileStorage` per sparning eller inläsning.

## XP-krav per nivå [#level-up-curve]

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

Varje nivåhöjning ökar max-HP med 10, fyller på HP till det nya maxvärdet och höjer XP-kravet för nästa nivå med 50. Värdena kan anpassas efter spelet. Om en stor XP-bonus räcker för att passera flera tröskelvärden i samma anrop ser `while`-loopen till att alla nivåhöjningar genomförs.

## Råd och vanliga misstag [#tips-and-common-mistakes]

I exemplet sparar skriptet vid varje knapptryckning eftersom det bara behöver skriva 25 byte per klick. I regel ska spelet bara spara när tillståndet ändras på ett sätt som har betydelse för spelet. Inga filer ska läsas eller skrivas i `Update`, eftersom en sparning per bildruta snabbt överskrider lagringskvoten utan att tillföra något. Det behövs heller ingen kvotkontroll med `FileStorage.GetTotalSize()` vid varje sparning. Om en skrivning skulle överskrida kvoten misslyckas den, och `catch` rapporterar felet.

`StorageReady()` kontrollerar både `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Om någon av behörigheterna saknas skickar skriptet en begäran, eftersom båda krävs för att skapa sparfilen i den aktuella spelbuilden. Det beskrivs närmare under [Fillagring](../../file-storage.md#differences-in-the-current-game-build).

Om sparfilen är skadad, saknas eller har ett annat versionsnummer går spelet fortfarande att spela, men spelaren får börja om utan sina sparade framsteg.

Tillståndet bör lagras med primitiva typer eftersom `int` och `byte` tar liten plats när de packas med `BufferWriter`. Egna serialiserbara klasser är bara motiverade om de förenklar arbetet med spelet. Genom att lagra HP som ett heltal sparar skriptet utrymme och undviker precisionsfel som kan uppstå med `float`. När sparfilen består av en ögonblicksbild av tillståndet växer den inte obegränsat, vilket den skulle kunna göra om varje åtgärd lades till. Historiken kan i stället återskapas från händelser eller separata loggar. Serialiserare som bygger på reflektion, exempelvis `Newtonsoft.Json`, fungerar inte eftersom reflektion som standard är avstängd i modulen. Vanligtvis används `BufferWriter` och `BufferReader`.

För slumptal används `UnityEngine.Random.Range(...)` med hela namnrymden utskriven, eftersom `using System;` också gör `System.Random` tillgänglig.

## Skriptvalideraren [#validator]

Välj kontexten **World** i [Skriptvalideraren](../../validator.mdx) och klistra in `RpgGame.cs`. Med **Avatar** eller **Prop** anger valideraren att `FileStorage` och `WorldPermissions` bara fungerar i världar.

## Möjliga utökningar [#extending-it]

| Utökning | Tillvägagångssätt |
| --- | --- |
| Föremålslista | Lagra föremålen i en array, `int[] itemIds` eller `byte[] itemCounts`, och serialisera först arrayens längd och sedan innehållet som byte. |
| Fiender | Låt modellen för draghantering i `TurnBasedGame` styra hur åtgärder behandlas, med världen som ägare och NPC-logik som styr motståndaren. |
| Uppdrag | Lagra uppdragsflaggorna i `byte[] questFlags` och ändra de aktuella bitarna när spelaren plockar upp ett föremål eller besöker en plats. |
| Flerspelarläge | Exemplet [Nätverkssynkroniserat rollspel](networked-rpg.md) visar hur spelet kan utökas så att flera spelare kan spela i samma värld. |

## Fullständig källkod [#full-source]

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

## Vidare läsning [#related]

[Fillagring](../../file-storage.md) beskriver API:t för sparfiler, och [BufferReader och BufferWriter](../../api/buffer-reader-writer.md) visar hur binärdata packas. [Idle-spelet](idle.md) använder en liknande modell för sparning och inläsning, där framstegen beräknas utifrån tid.
