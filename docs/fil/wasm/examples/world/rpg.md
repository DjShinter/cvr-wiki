---
title: Single-player na RPG
description: Single-player na RPG para sa mga world na may HP, XP, mga level at gold. Tumataas sa bawat level ang kailangang XP, at nase-save ang progreso gamit ang FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Panimulang balangkas para sa isang RPG ang halimbawang ito. May tatlong button para sa mga aksiyon (Attack, Heal, Rest) at apat na label para sa mga stat (HP, Level, XP, Gold). Awtomatikong nagle-level up ang manlalaro kapag naabot ang kailangang XP, at ginagamit ang `FileStorage` sa pag-save ng progreso. May sariling storage ang bawat world, pero hiwalay para sa bawat lokal na client ang laman ng mga file, kaya may sariling save ang bawat manlalaro. Magagamit ang state na sinusubaybayan ng script bilang batayan ng mga sagupaan sa mga kalaban, inventory at mga quest. Sa world tumatakbo ang script, pangunahin dahil kailangan nito ang `FileStorage`.

## Pag-set up ng scene [#scene-setup]

Gumawa ng Canvas sa world na may apat na TMP label (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) at isang `statusLabel` na magpapakita ng resulta ng bawat aksiyon.

Magdagdag ng mga button na Attack, Heal at Rest, at ikabit ang mga ito sa `OnAttackClicked`, `OnHealClicked` at `OnRestClicked`, ayon sa pagkakasunod. Ikabit naman ang button na Reset sa `OnResetClicked`. Ang apat na method na ito ay `public` at may `[ExternallyVisible]`.

Sa root ng world, idagdag ang component na `RpgGame`, ikabit ang lahat ng label, at itakda ang `saveFileName` (ang default na value ay `rpg-save.bin`).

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

Gumagamit ang script ng `BufferWriter` upang buuin ang 25 byte ng save, saka ipinapasa ang data bilang `w.Span` sa `FileStorage.WriteFile`. Binabasa naman ang data gamit ang `new BufferReader(file.Bytes)`, kaya iisang tawag sa host ang kailangan ng `FileStorage` sa bawat pag-save o pag-load.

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

Sa bawat pag-level up, nadaragdagan nang 10 ang max HP, napupuno ang HP, at tumataas nang 50 ang XP na kailangan para sa susunod na level. Iangkop ang mga bilang sa disenyo ng laro. Tinitiyak ng loop na `while` na mailalapat ang mga pagbabago sa bawat level kapag sapat ang malaking bonus na XP para umabot sa ilang magkakasunod na level sa iisang tawag.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Sa halimbawang ito, nagse-save ang script sa bawat pindot ng button dahil 25 byte lamang ang isinusulat kada pindot. Sa pangkalahatan, mag-save lamang kapag may mahalagang pagbabago sa state. Huwag magbasa o magsulat sa `Update`, dahil mabilis lalampas sa quota ang pag-save sa bawat frame at wala namang pakinabang ang ganoong kadalas na pag-save. Hindi rin kailangang tawagin ang `FileStorage.GetTotalSize()` sa bawat pag-save para suriin ang quota. Kapag lalampas sa quota ang isusulat, mabibigo ang pagsulat at iuulat ng `catch` ang error.

Parehong sinusuri ng `StorageReady()` ang `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Humihingi ito ng pahintulot kapag kulang ang alinman sa dalawa, dahil kailangan pareho para makagawa ng save file sa kasalukuyang build ng laro. Tingnan ang [Storage ng File](../../file-storage.md#differences-in-the-current-game-build).

Kung sira o nawawala ang save file, o kung iba ang bersiyon nito, magsimula muli sa umpisa. Mawawala ang progreso ng user, pero malalaro pa rin ang laro.

Gumamit ng mga primitive na type para sa state. Kaunting espasyo ang kailangan para sa `int` at `byte` kapag pino-pack gamit ang `BufferWriter`, kaya gumamit lamang ng custom na class na puwedeng i-serialize kung talagang napapadali nito ang pagbuo ng laro. Itago ang HP bilang integer upang makatipid sa espasyo at maiwasan ang mga bug sa precision ng `float`. I-save ang kasalukuyang snapshot upang hindi lumaki nang walang hanggan ang file, gaya ng mangyayari kung idinaragdag dito ang bawat aksiyon. Mula sa mga event o hiwalay na log kunin ang history. Naka-disable bilang default ang reflection sa module, kaya hindi magagamit ang mga serializer na umaasa rito, gaya ng `Newtonsoft.Json`. Karaniwang ginagamit ang `BufferWriter` at `BufferReader`.

Para sa random na roll, gamitin ang `UnityEngine.Random.Range(...)` na nakasulat ang buong namespace, dahil kasama rin sa `using System;` ang `System.Random`.

## Validator ng Script [#validator]

I-paste ang `RpgGame.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Sa context na **Avatar** o **Prop**, ipa-flag ng validator ang `FileStorage` at `WorldPermissions` bilang para lamang sa world.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Inventory | Gumamit ng array na `int[] itemIds` o `byte[] itemCounts`. I-serialize ang haba ng array, saka ang mga byte. |
| Mga kalaban | Gumamit ng loop ng may awtoridad gaya ng nasa `TurnBasedGame`. Magsisilbing may-ari ang world, at ang logic ng NPC ang magsisilbing kalaban. |
| Mga quest | Gumamit ng array na `byte[] questFlags` at baligtarin ang mga kaukulang bit kapag pumulot ng item o bumisita sa isang lokasyon ang manlalaro. |
| Multiplayer | Ipinapakita sa [RPG na naka-sync sa network](networked-rpg.md) kung paano gawing multiplayer ang RPG sa iisang world na pinagsasaluhan ng mga manlalaro. |

## Buong source code [#full-source]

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

Nasa [Storage ng File](../../file-storage.md) ang dokumentasyon ng API para sa pag-save, at nasa [BufferReader at BufferWriter](../../api/buffer-reader-writer.md) ang paliwanag sa pag-pack ng binary data. Gumagamit ang [Larong idle](idle.md) ng katulad na paraan ng pag-save at pag-load na nakabatay sa oras.
