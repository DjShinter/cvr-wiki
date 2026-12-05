---
title: Larong RPG (single-player)
description: Single-player na RPG sa world na may HP, XP, mga level at gold, papataas na XP na kailangan sa bawat level at mga save gamit ang FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Puwede mong gawing pundasyon ng sarili mong RPG ang halimbawang ito. May tatlong button para sa aksiyon (Attack, Heal, Rest), apat na label ng stats (HP, Level, XP, Gold), awtomatikong pag-level up kapag umabot sa takdang XP, at mga save gamit ang `FileStorage`. May sariling storage ang bawat world, pero hiwalay ang laman ng mga file sa bawat lokal na client, kaya may sariling save ang bawat manlalaro. Puwede kang magdagdag ng mga laban sa kalaban, inventory at mga quest gamit ang state na sinusubaybayan na ng script. Tumatakbo ito sa world, pangunahin dahil kailangan nito ang `FileStorage`.

## Pag-set up ng scene

Gumawa ng Canvas sa world na may apat na TMP label (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) at isang `statusLabel` para ipakita ang resulta ng aksiyon.

Magdagdag ng tatlong button para sa laro (Attack, Heal at Rest) at ikabit ang mga ito sa `OnAttackClicked`, `OnHealClicked` at `OnRestClicked`. Magdagdag din ng Reset button na nakakabit sa `OnResetClicked`. Lahat ng apat na method ay `public` at may `[ExternallyVisible]`.

Idagdag ang `RpgGame` component sa root ng world, ikabit ang lahat ng label at itakda ang `saveFileName` (ang default ay `rpg-save.bin`).

## Format ng save

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

25 byte ang save. Isinusulat ito gamit ang `BufferWriter`, ipinapasa bilang `w.Span` sa `FileStorage.WriteFile` at binabasa gamit ang `new BufferReader(file.Bytes)`. Kaya tig-isang tawag lang sa host ang kailangan ng `FileStorage` sa bawat pag-save o pag-load.

## Curve ng pag-level up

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

Sa bawat pag-level up, tataas nang 10 ang max HP, mapupuno ulit ang HP at madaragdagan nang 50 ang XP na kailangan para sa susunod na level. Baguhin ang mga bilang ayon sa laro mo. Kapag sapat ang isang malaking bonus na XP para sa sunod-sunod na pag-level up sa isang tawag lang, tinitiyak ng loop na `while` na walang malalaktawang level.

## Mga tip at karaniwang pagkakamali

Nagse-save sa bawat pindot ng button dahil maliit lang ang isinusulat, 25 byte bawat click. Sa pangkalahatan, mag-save lang kapag may mahalagang pagbabago sa state. Iwasang magbasa o magsulat sa `Update` dahil mabilis maubos ang quota kung magsa-save ka sa bawat frame, kahit walang kailangang i-save. Hindi mo rin kailangang tawagin ang `FileStorage.GetTotalSize()` para tingnan ang quota sa bawat save. Kapag lalampas sa quota ang isusulat, mabibigo ang write at iuulat iyon ng `catch`.

Parehong sinusuri ng `StorageReady()` ang `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Humihingi ito ng pahintulot kapag may kulang na kahit isa, dahil kailangan ang dalawa para makagawa ng save file ang kasalukuyang build ng laro (tingnan ang [Storage ng File](../../file-storage.md#differences-in-the-current-game-build)).

Kapag sira, nawawala o iba ang bersyon ng save, magsimula ulit sa umpisa. Mawawala ang progreso ng user, pero makakapaglaro pa rin siya.

Gumamit ng mga primitive na type para sa state. Kaunting byte lang ang kailangan para i-pack ang `int` at `byte` gamit ang `BufferWriter`. Gumamit lang ng custom na class na puwedeng i-serialize kung talagang mas madali itong gamitin sa paggawa ng laro. Gumamit ng integer para sa HP para makatipid sa bytes at maiwasan ang mga bug sa precision ng `float`. I-save ang kasalukuyang snapshot para hindi patuloy na lumaki ang file gaya ng mangyayari kung idaragdag mo rito ang bawat aksiyon. Kung kailangan mo ang history, kunin iyon mula sa mga event o hiwalay na log. Naka-disable bilang default ang reflection sa module, kaya hindi magagamit ang mga serializer na umaasa rito gaya ng `Newtonsoft.Json`. Karaniwang ginagamit ang `BufferWriter` at `BufferReader`.

Kapag kailangan mong mag-roll ng random na value, gamitin ang `UnityEngine.Random.Range(...)` kasama ang buong namespace. Isinasama rin kasi ng `using System;` ang `System.Random`.

## Validator

I-paste ang `RpgGame.cs` sa [validator](../../validator.mdx) gamit ang context na **World**. Kung **Avatar** o **Prop** ang pipiliin mo, ifa-flag nito ang `FileStorage` at `WorldPermissions` bilang para lang sa world.

## Mga puwedeng idagdag

| Puwedeng idagdag | Paano |
| --- | --- |
| Inventory | Gumamit ng array na `int[] itemIds` o `byte[] itemCounts`. I-serialize muna ang haba, saka ang mga byte. |
| Mga kalaban | Gumamit ng loop ng may awtoridad gaya ng nasa `TurnBasedGame`. Ang world ang gaganap na may-ari at ang logic ng NPC ang gaganap na kalaban. |
| Mga quest | Gumamit ng array na `byte[] questFlags`. Baguhin ang mga kaukulang bit kapag pumulot ng item o pumunta sa isang lokasyon ang manlalaro. |
| Multiplayer | Ipinapakita sa [RPG na Naka-sync sa Network](networked-rpg.md) kung paano ito gawing multiplayer na RPG sa iisang world. |

## Buong source code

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

## Kaugnay na mga page

Nasa [Storage ng File](../../file-storage.md) ang API para sa pag-save. Tingnan ang [BufferReader at BufferWriter](../../api/buffer-reader-writer.md) para sa pag-pack ng binary data. Gumagamit ang [Larong Idle](idle.md) ng kahawig na paraan ng pag-save at pag-load na nakabatay sa oras.
