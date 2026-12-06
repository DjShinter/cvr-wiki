---
title: RPG（1 人用）
description: HP、XP、レベル、所持金を管理するワールド向けの 1 人用 RPG です。レベルが上がるにつれて次のレベルに必要な XP が増え、進行状況は FileStorage に保存できます。
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

RPG の土台として使える最小構成のサンプルです。操作には「Attack」「Heal」「Rest」の 3 つのボタンを使い、能力値は「HP」「Level」「XP」「Gold」の 4 つのラベルに表示します。XP がしきい値に達すると自動でレベルアップし、進行状況は `FileStorage` に保存されます。

保存領域はワールド単位で分かれ、ファイルの内容はローカルクライアントごとに独立しているため、プレイヤーごとにセーブデータを持てます。このサンプルが管理する状態をもとに、敵との遭遇や所持品、クエストを追加できます。スクリプトをワールドで実行するのは、主に `FileStorage` を使うためです。

## シーンの設定 [#scene-setup]

ワールド内に Canvas を作成し、能力値を表示する 4 つの TMP ラベル（`hpLabel`、`levelLabel`、`xpLabel`、`goldLabel`）に加え、行動の結果を表示する `statusLabel` を用意します。

「Attack」「Heal」「Rest」の各ボタンを追加し、クリックするとそれぞれ `OnAttackClicked`、`OnHealClicked`、`OnRestClicked` が呼ばれるように設定します。「Reset」ボタンの呼び出し先は `OnResetClicked` です。4 つのメソッドはいずれも `public` で、`[ExternallyVisible]` が付いています。

ワールドのルートに `RpgGame` コンポーネントを追加して、すべてのラベルを対応するフィールドに割り当てます。セーブファイル名は `saveFileName` で指定し、既定値は `rpg-save.bin` です。

## セーブデータの形式 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

セーブデータのサイズは 25 バイトです。保存時は `BufferWriter` でデータを組み立て、`w.Span` として `FileStorage.WriteFile` に渡します。読み込み時は、取得したファイルの内容を `new BufferReader(file.Bytes)` で取り出します。セーブデータ本体の読み書きに必要な `FileStorage` のホスト呼び出しは、それぞれ 1 回です。

## レベルアップに必要な XP [#level-up-curve]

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

レベルが上がるたびに、最大 HP が 10 増えて HP が全回復し、次のレベルに必要な XP も 50 増えます。これらの数値はゲームに合わせて調整できます。一度に大量の XP を獲得して複数のしきい値に達しても、`while` ループで到達したレベルごとにレベルアップの処理を行います。

## 実装上の注意点 [#tips-and-common-mistakes]

このサンプルでは 1 回の書き込みが 25 バイトと小さいため、ボタンを押すたびに保存します。通常は、保存が必要な状態の変化があったときにだけ書き込み、`Update` ではファイルを読み書きしません。毎フレーム保存しても利点がなく、すぐに容量上限を超えるためです。保存のたびに `FileStorage.GetTotalSize()` で容量を確認する必要もありません。上限を超えると書き込みが失敗し、`catch` で失敗したことを通知します。

`StorageReady()` は、`FileStorageApiAllowed` と `FileStorageReadRawFiles` の両方が有効かどうかを確認します。現行のゲームビルドでセーブファイルを作成するには両方が必要なため、どちらかが欠けていれば権限をリクエストします。現行ビルドでの権限の扱いは [ファイルストレージ](../../file-storage.md#differences-in-the-current-game-build) で確認できます。

セーブデータに破損やバージョンの不一致がある場合や、ファイルが見つからない場合は、初期状態からゲームを始めます。それまでの進行状況は失われますが、プレイは可能です。

状態の保持には基本型を使います。`int` や `byte` なら `BufferWriter` でデータを小さくまとめられるため、シリアライズ可能な独自クラスは、制作の手間を減らせる場合に限って使います。HP を整数で持たせると、`float` の精度に起因する不具合を避けながら、データ量も抑えられます。

セーブデータには現在の状態のスナップショットを保存します。行動のたびに追記するとファイルが際限なく大きくなるため、履歴はイベントや別のログから取得します。モジュールではリフレクションが既定で無効なので、`Newtonsoft.Json` のようにリフレクションに依存するシリアライザーは使えません。通常は `BufferWriter` と `BufferReader` で読み書きします。

乱数を生成するときは `UnityEngine.Random.Range(...)` のように名前空間まで指定します。`using System;` があると `System.Random` も参照できるためです。

## バリデーター [#validator]

[バリデーター](../../validator.mdx) では、コンテキストに **World** を選び、`RpgGame.cs` を貼り付けます。**Avatar** または **Prop** を選ぶと、`FileStorage` と `WorldPermissions` はワールド専用であるという診断が表示されます。

## 拡張例 [#extending-it]

| 拡張 | 実装方法 |
| --- | --- |
| 所持品 | `int[] itemIds` または `byte[] itemCounts` の配列を使います。配列の長さに続けてデータのバイト列をシリアライズしてください。 |
| 敵 | `TurnBasedGame` と同じように、更新権限を持つ側で進行を処理します。「オーナー」に当たるのはワールドで、「敵」の行動は NPC のロジックで決めます。 |
| クエスト | `byte[] questFlags` 配列を使い、アイテムを拾ったときや特定の場所を訪れたときに、対応するビットを切り替えます。 |
| マルチプレイヤー | 同じワールドで複数人が遊べるようにする方法は [ネットワーク同期 RPG](networked-rpg.md) を参照してください。 |

## ソースコード全文 [#full-source]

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

## 関連ページ [#related]

保存用の API は [ファイルストレージ](../../file-storage.md)、データをバイナリ形式でまとめる方法は [BufferReader と BufferWriter](../../api/buffer-reader-writer.md) で確認できます。[放置ゲーム](idle.md) では、経過時間を使うゲームに同様の保存・読み込みの仕組みを組み込んでいます。
