---
title: Larong RPG (single-player)
description: Single-player na RPG para sa mga world na may HP, XP, mga level at gold, tumataas na kailangang XP sa bawat level at pag-save gamit ang FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Puwedeng gawing pundasyon ng isang RPG ang simpleng halimbawang ito. May tatlong button para sa mga aksiyon (Attack, Heal, Rest), apat na label para sa mga stat (HP, Level, XP, Gold), awtomatikong pag-level up kapag umabot sa takdang XP at pag-save gamit ang `FileStorage`. Nakalaan ang storage sa bawat world, pero hiwalay ang laman ng file para sa bawat lokal na client. Kaya may sariling save ang bawat manlalaro. Puwedeng dagdagan ng mga sagupaan sa kalaban, inventory at mga quest ang larong nakabatay sa state na sinusubaybayan na nito. Sa world lamang ito gumagana dahil kailangan nito ang `FileStorage`. Sa prop, walang epekto ang mga tawag para mag-save.

## Pag-set up ng scene [#scene-setup]

Gumawa ng Canvas sa world na may apat na TMP label (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) at isang `statusLabel` para ipakita ang resulta ng aksiyon.

Magdagdag ng tatlong button para sa gameplay (Attack, Heal at Rest) at ikabit ang mga ito sa `OnAttackClicked`, `OnHealClicked` at `OnRestClicked`. Magdagdag din ng button na Reset na nakakabit sa `OnResetClicked`. Ang apat na method ay `public` at may `[ExternallyVisible]`.

Ilagay ang component na `RpgGame` sa isang GameObject sa world, i-drag ang lahat ng label sa mga field nito at itakda ang `Save File Name` (default na `rpg-save.bin`).

## Format ng save file [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

25 byte ang save. Isinusulat ito gamit ang `BufferWriter` at ipinapasa bilang `w.Span` sa `FileStorage.WriteFile`. Binabasa naman ito gamit ang `new BufferReader(file.Bytes)`, kaya iisang tawag sa `FileStorage` ang kailangan sa bawat pag-save at pag-load.

## Pagtaas ng kailangang XP sa bawat level [#level-up-curve]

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

Sa bawat pag-level up, nadaragdagan nang 10 ang max HP, napupuno ang HP at tumataas nang 50 ang XP na kailangan para sa susunod na level. Iangkop ang mga bilang sa laro. Mahalaga ang loop na `while` kapag sapat ang malaking bonus na XP para makalampas sa ilang takdang bilang sa iisang tawag, dahil nailalapat ang bawat level.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Sa halimbawang ito, nagse-save sa bawat pindot ng button dahil napakaliit ng gastos (25 byte isang beses sa bawat pindot). Sa pangkalahatan, mag-save lamang kapag may mahalagang pagbabago sa state at huwag magbasa o magsulat sa `Update`. Ang pag-save sa bawat frame ay nagsusulat sa disk sa bawat frame, na kumakain ng oras para sa frame at ng budget sa oras ng script. Laki lamang ng mga file ang binibilang sa quota, kaya hindi ito mapupuno sa paulit-ulit na pagsulat ng iisang maliit na file. Huwag ding tawagin ang `FileStorage.GetTotalSize()` sa bawat pag-save para suriin ang quota. Mabibigo ang pagsulat na lalampas sa quota at iuulat ng `catch` ang error.

Sinusuri ng `StorageReady()` ang `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Humihingi ng pahintulot kapag kulang ang alinman sa dalawa dahil kailangan ang pareho upang makagawa ng save file sa kasalukuyang build ng laro (tingnan ang [Storage ng file](../../file-storage.md#differences-in-the-current-game-build)).

Kung sira, nawawala o iba ang bersiyon ng save, magsimula ulit sa umpisa. Mawawala ang progreso ng user, pero malalaro pa rin ang laro.

Gumamit ng mga primitive na type para sa state. Maliit ang espasyong kailangan ng `int` at `byte` kapag pino-pack gamit ang `BufferWriter`, kaya iwasan ang mga custom na class na puwedeng i-serialize maliban kung talagang napapadali ng mga ito ang paggawa ng content. Itago ang HP bilang integer sa halip na `float` para maiwasan ang mga bug sa precision at makatipid ng mga byte. Panatilihing snapshot ang save sa halip na gumamit ng format na lumalaki nang walang hanggan (halimbawa, "idagdag ang bawat aksiyon sa dulo"), at kunin ang history mula sa mga event o hiwalay na log. Hindi magagamit ang mga serializer na umaasa sa reflection gaya ng `Newtonsoft.Json` dahil naka-off ang reflection maliban kung pipiliin ang Enable Reflection sa `CCK Wasm Project Descriptor`. Karaniwang ginagamit ang `BufferWriter` at `BufferReader`.

Para sa mga random na roll, gamitin ang `UnityEngine.Random.Range(...)` nang nakasulat ang buong namespace dahil kasama rin sa `using System;` ang `System.Random`.

## Pagsubok sa script [#test-it]

1. Gamitin ang Build & Test sa builder ng CCK at tanggapin ang prompt para sa pahintulot nang naka-on ang File Storage at Read User Files.
2. Pindutin ang Attack nang ilang beses hanggang mag-level up, saka ang Heal at Rest.
3. Sumali muli sa world. Ibinabalik mula sa save ang level, XP at gold ng manlalaro.
4. Pindutin ang Reset para magsimula ulit. Para muling makita ang prompt para sa pahintulot, burahin ang `WasmPermissions.json` ng world gaya ng nakasaad sa [05: Notepad na may storage ng file](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validator ng Script [#validator]

I-paste ang `RpgGame.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Sa **Avatar** o **Prop**, itinuturo ng validator na para lamang sa world ang `FileStorage` at `WorldPermissions`.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Inventory | Gumamit ng array na `int[] itemIds` o `byte[] itemCounts`. I-serialize ang haba at saka ang mga byte. |
| Mga kalaban | Gumamit ng loop na may awtoridad gaya ng sa `TurnBasedGame`, kung saan ang world ang "may-ari" at ang logic ng NPC ang "kalaban". |
| Mga quest | Gumamit ng array na `byte[] questFlags` kung saan binabaligtad ang mga partikular na bit kapag pumulot ng item o bumisita sa isang lokasyon. |
| Multiplayer | Ipinapakita sa [RPG na naka-sync sa network](networked-rpg.md) kung paano palawakin ang halimbawang ito bilang multiplayer na RPG sa iisang world na pinagsasaluhan ng mga manlalaro. |

## Buong source code [#full-source]

Puwede ring i-download ang script bilang [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

## Mga kaugnay na pahina [#related]

Nasa [Storage ng file](../../file-storage.md) ang dokumentasyon ng API para sa pag-save, at nasa [BufferReader at BufferWriter](../../api/buffer-reader-writer.md) ang paliwanag sa pag-pack ng binary data. Katulad ang paraan ng pag-save at pag-load na nakabatay sa oras sa [Larong idle](idle.md).
