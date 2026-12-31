---
title: 放置ゲーム
description: ワールドを離れている間も資源が増え、状態を FileStorage に保存するワールド向けの放置ゲームです。
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

この放置ゲームでは、プレイヤーがワールドにいない間も毎秒 `perSecond` ずつ資源が増えます。ワールドに戻ると、保存したミリ秒単位の Unix タイムスタンプから不在中の進行を計算します。状態は `BufferWriter` と `BufferReader` で小さなバイナリ形式のセーブデータとして扱い、`FileStorage` に保存します。そのためワールド権限の `FileStorageApiAllowed` が必要で、現行のゲームビルドでは `FileStorageReadRawFiles` も必要です。`FileStorage` と `WorldPermissions` はワールド専用なので、このゲームはワールドでのみ動作します。プロップから呼び出しても何も起きません。

## シーンの設定 [#scene-setup]

1. ワールド空間に Canvas を作成し、資源とステータスメッセージを表示する `TextMeshProUGUI` を 1 つずつ用意します。
2. Save、Load、Reset の 3 つのボタンを追加し、それぞれの On Click () に `OnSaveClicked`、`OnLoadClicked`、`OnResetClicked` を設定します。
3. ワールド内のゲームオブジェクトに `Idle` コンポーネントを追加し、2 つのラベルを `Resource Label` と `Status Label` にドラッグします。`Per Second` で毎秒の増加量を設定します。あとから `Save File Name` を変更すると新しいセーブデータで始まるため、同じ名前（既定値は `idle-save.bin`）を使い続けます。

## セーブデータの形式 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

セーブデータ 1 件のサイズは 17 バイトです。スクリプト内でデータをまとめるので、ファイル操作は保存時の `FileStorage.WriteFile(saveFileName, w.Span)` と読み込み時の `FileStorage.ReadFile` が各 1 回で済みます。

## 不在中の進行 [#offline-progress]

資源の量だけでなく、その時点の時刻も `(resources, lastTickUnixMs)` として保存しておきます。読み込み時の処理は次のとおりです。

1. 保存した `(resources, lastTickUnixMs)` を読み取ります。
2. `offlineSeconds = (now - lastTickUnixMs) / 1000` で不在時間を秒単位で求めます。
3. `resources += offlineSeconds * perSecond` で不在中に増えた資源を加算します。
4. `lastTickUnixMs = now` で最終更新時刻を現在時刻に設定します。

以降の `Update` ループでは、プレイヤーがオンラインの間だけ進行を処理し、前回の更新からの経過時間に応じてリアルタイムに資源を増やします。

## 実装上の注意点 [#tips-and-common-mistakes]

実際の時刻には `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` を使います。スクリプト内でも正しい UTC 時刻が得られます。`Time.time` はゲームの起動からの経過時間なので、プレイヤーが離れていた時間は把握できず、この用途には適しません。

保存はボタン操作やアップグレードなどのイベントに合わせて行い、毎フレームは行いません。`FileStorage.WriteFile` はファイル全体を書き直し、ファイルの容量は上限の対象になります。スクリプトには `OnApplicationQuit` が届かないため、保存ボタンを用意するか、数分ごとに保存すると確実です。

セーブデータの先頭にバージョン番号を 1 バイトで記録します。この 1 バイトがあれば、データ形式を変更する際に古いセーブデータを失わずに自動で移行できます。JSON は避けます。リフレクションに依存するシリアライザーを使うには、`CCK Wasm Project Descriptor` の Enable Reflection を有効にする必要があり、17 バイトのバイナリデータの処理はテキストの解析よりも大幅に軽いためです。資源は `double` または整数型で保持します。`float` は値が約 1,600 万を超えると精度が落ちます。

ファイルへのアクセス前には必ず `StorageReady()` で `FileStorageApiAllowed` と `FileStorageReadRawFiles` の両方を確認します。これでワールドの初回起動時やユーザーが許可しなかった場合もゲームは動作します。ファイルがない場合にも対応します。初めて遊ぶプレイヤーにはセーブデータがないため、`FileExists` で確認し、存在しなければ初期状態から始めます。現行のゲームビルドでは、存在しないファイルを `ReadFile` で読み込むと、空の `CVRFile` が返る代わりに例外が発生します。またセーブファイルの作成には両方のフラグが必要なので、どちらかが欠けていれば権限をリクエストします（[ファイルストレージ](../../file-storage.md#differences-in-the-current-game-build)を参照）。

## 動作確認 [#test-it]

1. CCK のビルダーで Build & Test を実行します。権限の確認ダイアログで File Storage と Read User Files を有効にして許可し、資源が増えることを確認します。
2. Save を押してワールドから退出し、1 分待ってから戻ります。不在中に増えた資源も反映されます。
3. Reset を押してセーブデータを削除します。権限の確認ダイアログを再表示するには、[05：ファイルストレージに保存するメモ帳](../05-file-storage-notepad.md#where-the-note-is-saved)の説明に従って、ワールドの `WasmPermissions.json` を削除します。

## バリデーター [#validator]

[バリデーター](../../validator.mdx)に `Idle.cs` を貼り付け、コンテキストに **World** を選択します。**Avatar** または **Prop** を選ぶと、`FileStorage` と `WorldPermissions` がワールド専用であるという診断が表示されます。

## 拡張例 [#extending-it]

| 拡張 | 実装方法 |
| --- | --- |
| 複数種類の資源 | 種類数を 1 バイトで記録し、そのあとに種類ごとの `(tag, value)` の組を格納します。 |
| クリックでも資源を増やす | [クリッカーゲーム](clicker.md)と組み合わせます。`OnClicked` で一定量をまとめて加算し、`Update` で時間経過による増加を続けます。 |
| `perSecond` に倍率をかけるアップグレード | 購入済みのレベルを `int[]` に保存し、読み込み時に増加量を再計算します。 |
| ランキング | ときどき `resources` を `Networking.SendMessage` で配信し、各項目に送信元の `GetUsername()` で取得した名前を表示します。 |

## ソースコード全文 [#full-source]

[/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs) からもダウンロードできます。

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

## 関連ページ [#related]

保存用の API は[ファイルストレージ](../../file-storage.md)、権限の確認ダイアログの流れは[ワールド権限](../../world-permissions.md)、データをバイナリ形式にまとめる方法は [BufferReader と BufferWriter](../../api/buffer-reader-writer.md) で確認できます。
