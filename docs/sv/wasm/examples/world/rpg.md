---
title: Rollspel för en spelare
description: Ett rollspel för en spelare i en värld med HP, XP, nivåer och guld, stigande XP-krav och sparfiler via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Det här exemplet ger en enkel grund för ett rollspel med tre åtgärdsknappar (Attackera, Läk och Vila), fyra etiketter för spelvärden (HP, Nivå, XP och Guld), automatiska nivåhöjningar när XP passerar ett tröskelvärde och sparning med `FileStorage`. Lagringen är knuten till världen, men filinnehållet finns lokalt på varje klient så att alla spelare har varsin sparfil. Det befintliga speltillståndet kan byggas ut med fiendemöten, föremålslistor och uppdrag. Spelet fungerar bara i en värld eftersom det behöver `FileStorage`. I en prop har sparanropen ingen effekt.

## Scenkonfiguration [#scene-setup]

Skapa en Canvas i världen med fyra TMP-etiketter (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) samt en `statusLabel` som visar resultatet av åtgärderna.

Lägg till tre spelknappar (Attackera, Läk och Vila) kopplade till `OnAttackClicked`, `OnHealClicked` respektive `OnRestClicked` samt knappen Återställ kopplad till `OnResetClicked`. Alla fyra metoder är `public` och har attributet `[ExternallyVisible]`.

Placera komponenten `RpgGame` på ett GameObject i världen, dra in samtliga etiketter och ange `Save File Name` (standardvärdet är `rpg-save.bin`).

## Sparformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Sparfilen upptar 25 byte. Uppgifterna skrivs med en `BufferWriter`, skickas som `w.Span` till `FileStorage.WriteFile` och läses tillbaka med `new BufferReader(file.Bytes)`. Det räcker alltså med ett anrop till `FileStorage` per sparning eller inläsning.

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

Varje nivåhöjning ökar max-HP med 10, fyller på HP och höjer XP-kravet för nästa nivå med 50. Anpassa värdena efter spelet. Om en stor XP-bonus passerar flera tröskelvärden i samma anrop ser `while`-loopen till att alla nivåhöjningar genomförs.

## Råd och vanliga misstag [#tips-and-common-mistakes]

Här sparar skriptet vid varje knapptryckning eftersom kostnaden är mycket liten (25 byte per klick). I regel bör sparning bara ske vid betydelsefulla tillståndsändringar. Läs eller skriv aldrig filer i `Update`, eftersom sparning i varje bildruta innebär att spelet skriver till disk i varje bildruta. Det tar tid från bildrutans bearbetning och förbrukar skriptets tidsbudget. Lagringskvoten räknar bara filstorlekar, så upprepade skrivningar till samma lilla fil fyller aldrig kvoten. Undvik också att anropa `FileStorage.GetTotalSize()` vid varje sparning för att kontrollera kvoten. En skrivning som skulle överskrida kvoten misslyckas och `catch` rapporterar felet.

`StorageReady()` kontrollerar både `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Behörighet begärs när någon av dem saknas, eftersom båda krävs för att skapa sparfilen i den aktuella spelbuilden (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

Börja med ett nytt tillstånd om sparfilen är skadad, saknas eller har en annan version. Spelarens framsteg går förlorade, men spelet går fortfarande att spela.

Lagra tillståndet med primitiva typer. `int` och `byte` tar liten plats när de packas med `BufferWriter`, så egna serialiserbara klasser behövs bara om de verkligen underlättar utvecklingen. Lagra HP som ett heltal i stället för en `float` för att undvika precisionsfel och spara utrymme. Låt sparfilen vara en ögonblicksbild av tillståndet så att den inte växer obegränsat, vilket skulle kunna ske om varje åtgärd lades till. Historiken kan hämtas från händelser eller separata loggar. Reflektionsbaserade serialiserare som `Newtonsoft.Json` är olämpliga eftersom reflektion är avstängd såvida Enable Reflection inte är markerat i en `CCK Wasm Project Descriptor`. Vanligtvis används `BufferWriter` och `BufferReader`.

För slumptal används `UnityEngine.Random.Range(...)` med hela namnrymden utskriven, eftersom `using System;` även gör `System.Random` tillgänglig.

## Testning [#test-it]

1. Använd Build & Test i CCK:s byggverktyg och godkänn behörighetsförfrågan med File Storage och Read User Files aktiverade.
2. Tryck på Attackera tills spelaren går upp i nivå, sedan på Läk och Vila.
3. Anslut till världen igen. Spelarens nivå, XP och guld återställs från sparfilen.
4. Tryck på Återställ för att börja om. Ta bort världens `WasmPermissions.json` enligt [05: Anteckningsblock med fillagring](../05-file-storage-notepad.md#where-the-note-is-saved) för att visa behörighetsförfrågan igen.

## Skriptvalideraren [#validator]

Klistra in `RpgGame.cs` i [skriptvalideraren](../../validator.mdx) med kontexten **World**. Med **Avatar** eller **Prop** markerar valideraren att `FileStorage` och `WorldPermissions` bara fungerar i världar.

## Utökningar [#extending-it]

| Utökning | Tillvägagångssätt |
| --- | --- |
| Föremålslista | Använd en array, `int[] itemIds` eller `byte[] itemCounts`. Serialisera längden följd av innehållet som byte. |
| Fiender | Använd en loop för skrivrätt enligt modellen i `TurnBasedGame`, där världen är ägare och NPC-logiken styr fienden. |
| Uppdrag | Använd en `byte[] questFlags` där vissa bitar ändras när spelaren plockar upp ett föremål eller besöker en plats. |
| Flerspelarläge | [Nätverkssynkroniserat rollspel](networked-rpg.md) visar hur flera spelare kan spela tillsammans i samma värld. |

## Fullständig källkod [#full-source]

Källkoden finns också att ladda ned som [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

[Fillagring](../../file-storage.md) beskriver API:t för sparning och [BufferReader och BufferWriter](../../api/buffer-reader-writer.md) visar hur binärdata packas. [Idle-spelet](idle.md) använder en liknande modell för sparning och inläsning som bygger på tid.
