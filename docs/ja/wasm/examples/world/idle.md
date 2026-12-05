---
title: 放置ゲーム
description: プレイヤーが離れている間も資源が増え、FileStorage で状態を保存できるワールド向けの放置ゲームです。
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

この放置ゲームでは、プレイヤーがワールドにいない間も資源が毎秒 `perSecond` ずつ増えます。プレイヤーが戻ってきたときに、保存した UNIX 時刻（ミリ秒）から不在中に増えた分を計算します。状態のシリアライズと読み戻しには `BufferWriter` と `BufferReader` を使い、コンパクトなバイナリ形式で `FileStorage` に保存します。そのため、`FileStorageApiAllowed` ワールド権限が必要で、現行のゲームビルドでは `FileStorageReadRawFiles` も必要です。`FileStorage` と `WorldPermissions` はワールド専用のバインディングなので、このスクリプトはワールドでのみ動きます。

## シーンの設定

ワールド内の Canvas に `resourceLabel` と `statusLabel`（どちらも TMP）、および Save、Load、Reset の３つのボタンを用意してください。ボタンはそれぞれ、`[ExternallyVisible]` を付けた `OnSaveClicked`、`OnLoadClicked`、`OnResetClicked` に接続します。

ワールドのルートに `Idle` コンポーネントを追加し、TMP を対応するフィールドに割り当ててください。`perSecond` に毎秒増える量を設定し、`saveFileName` には毎回同じ保存先を指定してください（既定値は `idle-save.bin`）。

## セーブデータの形式

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

セーブデータは１件あたり１７バイトです。データを詰める処理はゲスト側のコードだけで動くので、ホストを呼び出すのは、保存時の `FileStorage.WriteFile(saveFileName, w.Span)` と読み込み時の `FileStorage.ReadFile` がそれぞれ１回ずつです。

## 不在中の進行

資源の量だけでなく、いつの値か分かるように `(resources, lastTickUnixMs)` をまとめて保存します。読み込み時には、スクリプトが次の処理を行います。

1. 保存した `(resources, lastTickUnixMs)` を読み込みます。
2. `offlineSeconds = (now - lastTickUnixMs) / 1000` を計算します。
3. `resources += offlineSeconds * perSecond` で不在中に増えた分を加算します。
4. `lastTickUnixMs = now` を設定します。

以降は、プレイヤーがオンラインの間の進行だけを `Update` ループで処理し、前回の更新からの経過時間に応じてリアルタイムに資源を増やします。

## ヒントとよくあるミス

実際の時刻を取得するには `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` を使ってください。モジュールは WASI 経由で時刻を読み取るので、サンドボックス内でも正しい UTC 時刻を取得できます。`Time.time` はシーンを読み込むとリセットされ、プレイヤーが離れている間は進まないので、ここでは使えません。

保存は、ボタンを押したとき、アップグレードしたとき、ゲームを終了するときなど、個別のイベントに合わせて行ってください。`FileStorage.WriteFile` はファイル全体を書き直すホスト呼び出しで、容量上限もあるので、毎フレーム保存しないでください。

セーブデータの先頭にバージョンを示す１バイトを置いてください。この１バイトがあれば、データの構造を変えても、古いセーブデータを失わずに、プレイヤーの操作なしで新形式へ移行できます。JSON は避けてください。リフレクションを使うシリアライザーは、モジュールで既定で無効になっているリフレクションを必要とします。１７バイトのバイナリデータのほうが、テキストを解析するよりずっと軽量です。資源の量は `double` か整数型で保持してください。`float` は値が約１６００万を超えると精度が落ちます。

ファイルにアクセスする前には毎回 `StorageReady()` を呼び、`FileStorageApiAllowed` と `FileStorageReadRawFiles` の両方を確認してください。これで初回起動時やユーザーが許可しなかった場合でも、ゲームを遊べます。初めて遊ぶプレイヤーにはセーブデータがないので、`FileExists` でファイルの有無を確認し、なければ初期状態から始めてください。現行のゲームビルドで存在しないファイルを `ReadFile` で開くと、空の `CVRFile` が返る代わりに例外が発生します。現行のゲームビルドでセーブファイルを作成するには両方のフラグが必要なため、どちらかが欠けていれば権限をリクエストします（[ファイルストレージ](../../file-storage.md#differences-in-the-current-game-build)を参照）。

## バリデーター

[バリデーター](../../validator.mdx) に `Idle.cs` を貼り付け、**World** コンテキストを選択してください。**Avatar** または **Prop** を選ぶと、`FileStorage` と `WorldPermissions` がワールド専用だと指摘されます。

## 応用

| 応用例 | 実装方法 |
| --- | --- |
| 複数種類の資源 | 最初の１バイトに種類数を入れ、そのあとに種類ごとの `(tag, value)` の組を詰めます。 |
| 手動クリックで資源を増やす | [クリッカーゲーム](clicker.md)と組み合わせます。`OnClicked` で一定量を加算し、`Update` でも時間経過に応じて少しずつ増やします。 |
| `perSecond` に倍率をかけるアップグレード | 購入済みのアップグレードのレベルを `int[]` に保存し、読み込み時に毎秒の増加量を計算し直します。 |
| ランキング | ときどき `resources` を `Networking.SendMessage` で配信し、各エントリーに送信元の `GetUsername()` で取得した名前を表示します。 |

## ソースコード全文

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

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
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## 関連ページ

[ファイルストレージ](../../file-storage.md)では保存用 API を、[ワールド権限](../../world-permissions.md)では権限の確認ダイアログの流れを、[BufferReader と BufferWriter](../../api/buffer-reader-writer.md) ではデータをバイナリ形式に詰める方法を説明します。
