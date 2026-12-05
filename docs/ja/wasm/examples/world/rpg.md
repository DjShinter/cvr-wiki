---
title: RPG（１人用）
description: HP、XP、レベル、所持金を管理する、ワールド向けの１人用 RPG です。レベルごとに必要な XP が増え、FileStorage に進行状況を保存します。
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

RPG の土台として使える、小さなサンプルです。「Attack」「Heal」「Rest」の３つの行動ボタンと、「HP」「Level」「XP」「Gold」の４つの能力値ラベルがあります。XP がしきい値に達すると自動でレベルアップし、進行状況は `FileStorage` に保存します。ファイルの保存領域はワールドごとに分かれ、ファイルの中身はローカルクライアントごとに独立しているため、プレイヤーごとにセーブデータを持てます。すでに管理している状態をもとに、敵との遭遇、所持品、クエストを追加できます。主に `FileStorage` が必要なため、このスクリプトはワールドで実行します。

## シーンの設定

ワールド内に Canvas を作成し、４つの TMP ラベル（`hpLabel`、`levelLabel`、`xpLabel`、`goldLabel`）と、行動の結果を表示する `statusLabel` を用意してください。

「Attack」「Heal」「Rest」の３つのボタンを追加し、それぞれ `OnAttackClicked`、`OnHealClicked`、`OnRestClicked` に接続してください。「Reset」ボタンも追加し、`OnResetClicked` に接続します。４つのメソッドはすべて `public` で、`[ExternallyVisible]` が付いています。

ワールドのルートに `RpgGame` コンポーネントを追加し、各ラベルを対応するフィールドに割り当ててください。`saveFileName` にはセーブファイル名を指定します。既定値は `rpg-save.bin` です。

## セーブデータの形式

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

セーブデータは２５バイトです。`BufferWriter` に書き込んだデータを `w.Span` として `FileStorage.WriteFile` に渡し、読み込んだファイルの内容は `new BufferReader(file.Bytes)` で取り出します。保存と読み込みに必要な `FileStorage` のホスト呼び出しは、それぞれ１回です。

## レベルアップに必要な XP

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

レベルが１つ上がるたびに最大 HP が１０増え、HP が全回復し、次のレベルに必要な XP が５０増えます。数値はゲームに合わせて調整してください。１回の処理で大量の XP を獲得して複数のしきい値を超えた場合も、`while` ループですべてのレベルアップを順に適用します。

## ヒントとよくあるミス

この例では１クリックにつき２５バイトしか書き込まないため、ボタンを押すたびに保存します。通常は、保存する意味のある状態の変化が起きたときにだけ保存してください。`Update` でファイルを読み書きすると毎フレーム処理が走り、毎フレーム保存すればすぐに容量上限に達します。保存のたびに `FileStorage.GetTotalSize()` で容量を確認する必要もありません。上限を超える書き込みは失敗し、`catch` で報告されます。

`StorageReady()` は `FileStorageApiAllowed` と `FileStorageReadRawFiles` の両方を確認し、どちらかが欠けていれば権限をリクエストします。現行のゲームビルドでは、両方がそろわないとセーブファイルを作成できないためです（[ファイルストレージ](../../file-storage.md#differences-in-the-current-game-build)を参照）。

セーブデータが壊れている場合、見つからない場合、バージョンが異なる場合は、初期状態から始めてください。それまでの進行状況は失われますが、ゲームは引き続き遊べます。

状態は基本型で保持してください。`int` や `byte` は `BufferWriter` で小さく詰めて保存できるので、制作作業が楽になる場合にだけシリアライズ可能な独自クラスを使ってください。HP は整数値で保持すると、`float` の精度に起因する不具合を避け、保存サイズも抑えられます。行動を逐一追記するような際限なく大きくなる形式は避け、セーブデータには現在の状態のスナップショットを保存してください。履歴が必要なら、イベントや別のログから取得します。モジュールではリフレクションが既定で無効なので、`Newtonsoft.Json` のようなリフレクションに依存するシリアライザーは使えません。通常は `BufferWriter` と `BufferReader` を使います。

乱数を使うときは、名前空間まで書いて `UnityEngine.Random.Range(...)` を呼び出してください。`using System;` を書くと `System.Random` も参照できるようになるためです。

## バリデーター

[バリデーター](../../validator.mdx) に `RpgGame.cs` を貼り付け、**World** コンテキストを選択してください。**Avatar** または **Prop** を選ぶと、`FileStorage` と `WorldPermissions` がワールド専用だと指摘されます。

## 応用

| 拡張 | 実装方法 |
| --- | --- |
| 所持品 | `int[] itemIds` または `byte[] itemCounts` の配列を使います。配列の長さに続けてデータのバイト列をシリアライズしてください。 |
| 敵 | `TurnBasedGame` と同じように、更新権限を持つ側で進行を処理します。「オーナー」に当たるのはワールドで、「敵」の行動は NPC のロジックで決めます。 |
| クエスト | `byte[] questFlags` 配列を使い、アイテムを拾ったときや特定の場所を訪れたときに、対応するビットを切り替えます。 |
| マルチプレイヤー | 同じワールドで複数人が遊べるようにする方法は [ネットワーク同期 RPG](networked-rpg.md) を参照してください。 |

## ソースコード全文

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

## 関連ページ

保存用 API は [ファイルストレージ](../../file-storage.md)、データをバイナリ形式に詰める方法は [BufferReader と BufferWriter](../../api/buffer-reader-writer.md) を参照してください。[放置ゲーム](idle.md) でも同様の方法で保存と読み込みを行い、経過時間を使って進行状況を更新します。
