---
title: 放置ゲーム
description: ワールドにいない間も資源が増え、進行状況を FileStorage に保存するワールド向けの放置ゲームです。
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

この放置ゲームでは、プレイヤーがワールドを離れている間も、資源が 1 秒あたり `perSecond` ずつ増えます。プレイヤーが戻ると、保存しておいた Unix 時刻（ミリ秒単位）をもとに、不在中に増えた資源の量を計算します。状態は `BufferWriter` でコンパクトなバイナリ形式にまとめ、`BufferReader` で読み戻します。保存には `FileStorage` を使うため、ワールド権限の `FileStorageApiAllowed` が必要です。現行のゲームビルドでは `FileStorageReadRawFiles` も必要になります。`FileStorage` と `WorldPermissions` のバインディングはいずれもワールド専用なので、このスクリプトを実行できるのはワールドに限られます。

## シーンの設定 [#scene-setup]

ワールド内の Canvas に、TMP の `resourceLabel` と `statusLabel` を配置します。Save、Load、Reset の 3 つのボタンも配置し、`[ExternallyVisible]` を付けた `OnSaveClicked`、`OnLoadClicked`、`OnResetClicked` をそれぞれ対応するボタンから呼び出すように設定します。

ワールドのルートに `Idle` コンポーネントを追加し、2 つの TMP を対応するフィールドに割り当てます。`perSecond` には毎秒増える資源の量を、`saveFileName` には毎回同じ場所を使うよう固定のパスを指定します。既定のパスは `idle-save.bin` です。

## セーブデータの形式 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

セーブデータ 1 件のサイズは 17 バイトです。データをバイナリ形式にまとめる処理はゲスト側で完結するため、ホスト呼び出しは、保存時の `FileStorage.WriteFile(saveFileName, w.Span)` と読み込み時の `FileStorage.ReadFile` の各 1 回で済みます。

## 不在中の進行 [#offline-progress]

不在中に増えた資源を計算できるように、資源の量とその時点の時刻を `(resources, lastTickUnixMs)` として一緒に保存します。スクリプトはセーブデータを読み込むときに、次の順で不在中の進行を反映します。

1. セーブデータから `(resources, lastTickUnixMs)` を読み取ります。
2. `offlineSeconds = (now - lastTickUnixMs) / 1000` で不在だった時間を秒単位で求めます。
3. `resources += offlineSeconds * perSecond` で、不在中に増えた資源を加算します。
4. `lastTickUnixMs = now` で、最終更新時刻を現在の時刻に更新します。

不在中の進行を反映したあとは、`Update` ループでオンライン中の進行だけを扱い、前回の更新からの経過時間に応じて資源をリアルタイムで増やします。

## 実装の要点と注意点 [#tips-and-common-mistakes]

実際の時刻を取得するには `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` を使います。モジュールは WASI 経由で時刻を読み取るため、サンドボックス内でも正しい UTC 時刻を取得できます。`Time.time` はシーンを読み込むとリセットされ、プレイヤーの不在中は進まないため、この用途には適しません。

`FileStorage.WriteFile` はファイル全体を書き直すホスト呼び出しで、容量上限もあります。毎フレームは書き込まず、ボタン操作、アップグレード、ゲーム終了など、個々のイベントに合わせて保存します。

セーブデータの先頭にバージョン番号を 1 バイトで記録しておくと、保存形式を変更したときに、以前のデータを失わず、プレイヤーの操作も要さずに新しい形式へ移行できます。JSON のシリアライザーにはリフレクションに依存するものがあり、モジュールではリフレクションが既定で無効です。テキストの解析に比べて 17 バイトのバイナリデータを扱う方が大幅に軽いため、この例では JSON を避けます。資源の量は `double` または整数型で保持します。`float` では値が約 1,600 万を超えると精度が落ちるためです。

ファイルにアクセスする前には毎回 `StorageReady()` を呼び、`FileStorageApiAllowed` と `FileStorageReadRawFiles` がそろっている場合に限ってアクセスします。こうしておけば、ワールドの初回起動時やユーザーが許可しなかった場合も、ゲーム自体は動作します。初めて遊ぶプレイヤーにはセーブデータがないため、`FileExists` でファイルの有無を確かめ、存在しなければ初期状態から始めます。現行のゲームビルドで存在しないファイルを `ReadFile` で読み込むと、空の `CVRFile` は返らず、例外が発生します。また、現行のビルドでセーブファイルを作成するには両方のフラグが必要なので、どちらかが欠けていれば権限をリクエストします。詳細は[ファイルストレージ](../../file-storage.md#differences-in-the-current-game-build)で確認できます。

## バリデーターでの検証 [#validator]

[バリデーター](../../validator.mdx)に `Idle.cs` を貼り付け、コンテキストに **World** を選択します。**Avatar** または **Prop** で検証すると、`FileStorage` と `WorldPermissions` がワールド専用であることが指摘されます。

## 拡張例 [#extending-it]

| 応用例 | 実装方法 |
| --- | --- |
| 複数種類の資源 | 最初の１バイトに種類数を入れ、そのあとに種類ごとの `(tag, value)` の組を詰めます。 |
| 手動クリックで資源を増やす | [クリッカーゲーム](clicker.md)と組み合わせます。`OnClicked` で一定量を加算し、`Update` でも時間経過に応じて少しずつ増やします。 |
| `perSecond` に倍率をかけるアップグレード | 購入済みのアップグレードのレベルを `int[]` に保存し、読み込み時に毎秒の増加量を計算し直します。 |
| ランキング | ときどき `resources` を `Networking.SendMessage` で配信し、各エントリーに送信元の `GetUsername()` で取得した名前を表示します。 |

## ソースコード全文 [#full-source]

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

保存に使う API は[ファイルストレージ](../../file-storage.md)、権限の確認ダイアログが表示される流れは[ワールド権限](../../world-permissions.md)で確認できます。データをバイナリ形式にまとめる方法は [BufferReader と BufferWriter](../../api/buffer-reader-writer.md) に掲載されています。
