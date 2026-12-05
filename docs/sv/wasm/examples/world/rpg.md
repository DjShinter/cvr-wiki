---
title: Rollspel för en spelare
description: Ett rollspel för en spelare i en värld, med HP, XP, nivåer, guld, en nivåkurva och sparfiler via FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Det här är ett enkelt rollspel som du kan bygga vidare på. Det har tre åtgärdsknappar (Attackera, Läk och Vila), fyra etiketter för spelvärden (HP, Nivå, XP och Guld) och automatiska nivåhöjningar när XP når ett tröskelvärde. Spelet sparar med `FileStorage`. Lagringen är knuten till världen och filinnehållet är lokalt för varje klient, så varje spelare har sin egen sparfil. Du kan bygga fiendemöten, föremålslistor och uppdrag kring det tillstånd som skriptet redan håller reda på. Skriptet körs i en värld framför allt för att det behöver `FileStorage`.

## Förbered scenen

Skapa en Canvas i världen med fyra TMP-etiketter (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) och en `statusLabel` som visar vad åtgärderna gav för resultat.

Lägg till de tre spelknapparna Attackera, Läk och Vila och koppla dem till `OnAttackClicked`, `OnHealClicked` respektive `OnRestClicked`. Lägg till knappen Återställ och koppla den till `OnResetClicked`. Alla fyra metoderna är `public` och har attributet `[ExternallyVisible]`.

Lägg till komponenten `RpgGame` på världens rotobjekt, koppla alla etiketter och ange `saveFileName` (standardvärdet är `rpg-save.bin`).

## Sparformat

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Spardatan tar 25 byte. Skriptet skriver den med en `BufferWriter`, skickar den som `w.Span` till `FileStorage.WriteFile` och läser tillbaka den med `new BufferReader(file.Bytes)`. Varje sparning och varje inläsning kräver därmed ett värdanrop till `FileStorage`.

## Nivåkurva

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

Varje nivåhöjning ökar max-HP med 10, fyller på HP helt och höjer kravet för nästa nivå med 50 XP. Anpassa siffrorna till ditt spel. `while`-loopen behövs när en stor XP-bonus passerar flera tröskelvärden i ett enda anrop, så att spelaren får alla nivåhöjningar.

## Tips och vanliga misstag

Här sparar skriptet vid varje knapptryckning eftersom det bara skriver 25 byte per klick. Spara i regel bara när tillståndet ändras på ett sätt som har betydelse för spelet. Undvik att läsa eller skriva i `Update`. En sparning per bildruta fyller snabbt lagringskvoten utan att tillföra något. Du behöver heller inte anropa `FileStorage.GetTotalSize()` varje gång du sparar. Om skrivningen skulle överskrida kvoten misslyckas den och `catch` rapporterar felet.

`StorageReady()` kontrollerar både `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Skriptet begär behörighet om någon av dem saknas, eftersom det aktuella spelbygget behöver båda för att skapa sparfilen (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

Börja om från början om sparfilen är skadad, saknas eller har ett annat versionsnummer. Spelaren förlorar sina framsteg men kan fortsätta spela.

Lagra tillståndet i primitiva typer. `int` och `byte` kan packas kompakt med `BufferWriter`, så använd egna serialiserbara klasser bara om de gör spelet lättare att bygga. Lagra HP som ett heltal för att spara byte och undvika precisionsfel från `float`. Spara en ögonblicksbild av det aktuella tillståndet. Om du lägger till varje åtgärd i sparfilen kan den växa utan gräns. Använd händelser eller separata loggar för att få fram historiken. Serialiserare som bygger på reflektion, till exempel `Newtonsoft.Json`, fungerar inte eftersom modulen stänger av reflektion som standard. Använd i regel `BufferWriter` och `BufferReader`.

Använd `UnityEngine.Random.Range(...)` med hela namnrymden när du behöver slumptal, eftersom `using System;` även gör `System.Random` tillgänglig.

## Skriptvalideraren

Klistra in `RpgGame.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. I **Avatar** och **Prop** markerar valideraren att `FileStorage` och `WorldPermissions` bara fungerar i världar.

## Bygg vidare

| Utökning | Så gör du |
| --- | --- |
| Föremålslista | Använd en array av typen `int[] itemIds` eller `byte[] itemCounts`. Serialisera längden först och sedan innehållet som byte. |
| Fiender | Använd en loop för skrivrätt enligt samma modell som `TurnBasedGame`. Världen är ägare och fienden styrs av NPC-logik. |
| Uppdrag | Använd en array av typen `byte[] questFlags` och ändra vissa bitar när spelaren plockar upp ett föremål eller besöker en plats. |
| Flerspelarläge | [Nätverkssynkroniserat rollspel](networked-rpg.md) visar hur du bygger vidare till ett rollspel för flera spelare i samma värld. |

## Fullständig källkod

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

## Se även

[Fillagring](../../file-storage.md) beskriver API:t för att spara och [BufferReader och BufferWriter](../../api/buffer-reader-writer.md) visar hur du packar binärdata. [Idle-spelet](idle.md) sparar och läser in på ett liknande sätt och använder tid för att räkna ut framsteg.
