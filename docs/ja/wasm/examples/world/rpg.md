---
title: RPG（1 人用）
description: HP、XP、レベル、所持金を管理し、レベルに応じて必要な XP が増加する仕組みと FileStorage による保存を備えた、ワールド向けの 1 人用 RPG です。
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

RPG の土台となる最小構成のサンプルです。行動を選ぶ 3 つのボタン（Attack、Heal、Rest）と、能力値を表示する 4 つのラベル（HP、Level、XP、Gold）があります。XP がしきい値に達すると自動でレベルアップし、`FileStorage` で進行状況を保存できます。保存領域はワールドごとに分かれ、ファイルの内容はローカルクライアントごとに独立しているので、プレイヤーごとにセーブデータを持てます。このサンプルで管理している状態をもとに、敵との遭遇や所持品、クエストなどの機能を追加できます。`FileStorage` が必要なのでワールドでのみ動作し、プロップで保存用の API を呼び出しても何も起きません。

## シーンの設定 [#scene-setup]

ワールド内に Canvas を作成し、4 つの TMP ラベル（`hpLabel`、`levelLabel`、`xpLabel`、`goldLabel`）と、行動の結果を表示する `statusLabel` を用意します。

Attack、Heal、Rest の 3 つの操作ボタンを追加して、それぞれ `OnAttackClicked`、`OnHealClicked`、`OnRestClicked` を呼び出すように設定します。Reset ボタンも追加し、`OnResetClicked` を呼び出すように設定します。4 つのメソッドはいずれも `public` で、`[ExternallyVisible]` が付いています。

ワールド内のゲームオブジェクトに `RpgGame` コンポーネントを追加し、すべてのラベルをドラッグして割り当て、`Save File Name`（既定値は `rpg-save.bin`）を設定します。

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

セーブデータのサイズは 25 バイトです。`BufferWriter` でデータを組み立て、`w.Span` として `FileStorage.WriteFile` に渡し、読み込み時は `new BufferReader(file.Bytes)` で読み取ります。保存と読み込みはそれぞれ 1 回の `FileStorage` の呼び出しで済みます。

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

レベルアップするたびに最大 HP が 10 増えて HP が全回復し、次のレベルに必要な XP が 50 増えます。数値はゲームに合わせて調整します。`while` ループを使うことで、一度に大量の XP を獲得して複数のしきい値を超えても、各レベルのレベルアップが適用されます。

## 実装上の注意点 [#tips-and-common-mistakes]

このサンプルではボタンを押すたびに保存します。1 クリックにつき 25 バイトと処理の負荷が小さいためです。通常は保存が必要な状態の変化があったときだけ書き込み、`Update` では読み書きしません。毎フレーム保存するとそのたびにディスクへの書き込みが発生し、フレームの処理時間とスクリプトに許された計算時間を消費します。容量上限の対象はファイルサイズだけなので、同じ小さなファイルを繰り返し書き直しても容量は埋まりません。保存のたびに `FileStorage.GetTotalSize()` を呼び出して容量上限を確認する必要もありません。上限を超える書き込みは失敗し、`catch` で通知します。

`StorageReady()` は `FileStorageApiAllowed` と `FileStorageReadRawFiles` の両方を確認します。現行のゲームビルドでは両方がそろわないとセーブファイルを作成できないため、どちらかが欠けていれば権限をリクエストします（[ファイルストレージ](../../file-storage.md#differences-in-the-current-game-build)を参照）。

セーブデータが破損している場合や、ファイルがない場合、バージョンが異なる場合は初期状態から始めます。ユーザーの進行状況は失われますが、引き続きプレイできます。

状態の保持にはプリミティブ型を使います。`int` や `byte` は `BufferWriter` で小さくまとめられるので、シリアライズ可能な独自クラスは制作の手間を大きく減らせる場合に限って使います。HP を整数で保持すると、`float` の精度に起因する不具合を避け、データ量も抑えられます。セーブデータは現在の状態のスナップショットとして保持し、無制限に大きくなる形式（例えば行動のたびに追記する形式）は避けます。履歴はイベントや別のログから取得します。`Newtonsoft.Json` のようにリフレクションに依存するシリアライザーは、`CCK Wasm Project Descriptor` で Enable Reflection を有効にしない限りリフレクションが無効なので使えません。通常は `BufferWriter` と `BufferReader` を使います。

乱数を生成するときは `UnityEngine.Random.Range(...)` のように名前空間まで指定します。`using System;` があると `System.Random` も参照できるためです。

## 動作確認 [#test-it]

1. CCK のビルダーで Build & Test を実行し、権限の確認ダイアログで File Storage と Read User Files を有効にして許可します。
2. レベルアップするまで Attack を何度か押し、そのあと Heal と Rest を押します。
3. ワールドに再参加します。レベル、XP、所持金がセーブデータから復元されます。
4. Reset を押して初期状態に戻します。権限の確認ダイアログを再表示するには、[05：ファイルストレージに保存するメモ帳](../05-file-storage-notepad.md#where-the-note-is-saved)の説明に従って、ワールドの `WasmPermissions.json` を削除します。

## バリデーター [#validator]

[バリデーター](../../validator.mdx)に `RpgGame.cs` を貼り付け、コンテキストに **World** を選択します。**Avatar** または **Prop** を選ぶと、`FileStorage` と `WorldPermissions` がワールド専用であるという診断が表示されます。

## 拡張例 [#extending-it]

| 拡張 | 実装方法 |
| --- | --- |
| 所持品 | `int[] itemIds` または `byte[] itemCounts` の配列を使い、配列の長さに続けてデータのバイト列をシリアライズします。 |
| 敵 | `TurnBasedGame` と同じように更新権限を持つ側で進行を処理し、「オーナー」に当たるのはワールド、「敵」に当たるのは NPC のロジックとします。 |
| クエスト | `byte[] questFlags` の配列を使い、アイテムを拾ったときや場所を訪れたときに対応するビットを反転させます。 |
| マルチプレイヤー | ワールドを共有する複数人向けの RPG への拡張方法は[ネットワーク同期 RPG](networked-rpg.md)で確認できます。 |

## ソースコード全文 [#full-source]

[/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs) からもダウンロードできます。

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

保存用の API は[ファイルストレージ](../../file-storage.md)、バイナリ形式へのデータのまとめ方は [BufferReader と BufferWriter](../../api/buffer-reader-writer.md) で確認できます。[放置ゲーム](idle.md)では、経過時間を使って同様の保存と読み込みの仕組みを実装しています。
