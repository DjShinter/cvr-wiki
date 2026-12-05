---
title: ワールド権限
description: CVR のワールドスクリプトがユーザーに求められる追加の権限を説明します。ユーザー ID、ファイルストレージとその容量上限、HTTP 接続先のドメインなどが対象です。
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

ワールドスクリプトの一部の機能は、ユーザーの許可を得てから使えるようになります。スクリプトは `WorldPermissions.Request(...)` で実際のユーザー ID へのアクセス、ファイルストレージとその容量上限、生ファイルの読み取り、HTTPS ドメインの一覧を要求し、ユーザーは権限の設定ページで内容を確認します。設定はワールドごとに、ローカルのアプリケーションデータフォルダーにある `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` に保存されます。この API はワールド用リンカーにだけ存在するため、プロップやアバターからは使えません。

## 権限の項目

権限の設定を表す型は、ゲスト側では `WasmScripting.WorldPermissions`（`WasmScripting.WorldPermissions`）、ホスト側では `WasmWorldPermissions` です。

| フィールド | ゲスト側の既定値 | 効果 |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | この権限がなければ、`Player.GetUserId()` は `Guid.Empty` を文字列として返します。`GetUsername()` にこの制限はありません。 |
| `FileStorageApiAllowed` | `false` | この権限がなければ、`FileStorage` の呼び出しはすべて例外をスローします。 |
| `FileStorageReadRawFiles` | `false` | 読み取り時にストレージデータが見つからなければ、ユーザーがワールドの `LocalStorage` フォルダーに置いた通常のファイルを読み取れます。現行のゲームビルドでは、新規ファイルを作成する際にも必要です。[ファイルストレージ](file-storage.md#differences-in-the-current-game-build)を参照してください。 |
| `FileStorageStorageLimit` | `4194304`（4 MB） | バイト単位の容量上限です。 |
| `HttpApiAllowed` | `false` | 値は保存され、配信されます。このビルドには HTTP のホストバインディングがありません。 |
| `HttpAllowedDomains` | なし | 各項目は `https://` で始めてください。それ以外の場合、要求時に「only https protocol is allowed in http api」という例外が発生します。 |

上の既定値はゲスト側のものです。保存ファイルがないワールドの場合、ホストは新しい `WasmWorldPermissions` を使います。ユーザーが要求を適用するまでは、すべてのフラグがオフで、容量上限も 0 です。

## 権限を要求してから適用するまで

1. ワールドの読み込み。ユーザーが作成したワールドの `CVRGameEventSystem.World.OnWorldLoad` が発生すると、`WorldPermissionsManager` が `WasmPermissions.json` を読み込みます。保存ファイルがなければ空の設定を使い、いずれの場合も `OnPermissionsChanged` を発生させ、セッション中に要求を表示したかどうかを示すフラグをリセットします。`OnWorldPermissionsChanged` を定義するワールド VM は現在の設定を受け取ります。
2. 要求。スクリプトが `WorldPermissions.Request(permissions)` を呼び出します。これは、ワールド用リンカーにだけバインドされている、モジュール `CVR` のホスト関数 `WorldPermissions_fn_Request_1(structPtr)` です。ゲストメモリから `WorldPermissionsMarshalStruct` を読み取って変換します。
3. 比較。`RequestNewPermissions` は、このセッションで権限の確認ダイアログをまだ表示しておらず、要求が現在の設定と異なる場合（`IsContentsSame` で判定）にだけ設定ページを開きます。したがって、要求が表示されるのはワールドの読み込みにつき最大 1 回です。
4. 確認。`WasmPermissionsPage` には、各フラグのトグル、容量を設定するスライダー、読み取り専用のテキストで表示される要求先ドメイン、ストレージフォルダーを開くボタン、Apply ボタンが表示されます。
5. 保存。Apply を押すと、`AcceptPermissions` が `WasmPermissions.json` に書き込みます。保存先のワールドが今いるワールドなら、`OnPermissionsChanged` を発生させ、`CurrentPermissions` を更新します。
6. 配信。VM がゲスト側のエクスポート `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` を呼び出します。ゲストは `OnWorldPermissionsChanged` を定義しているすべてのビヘイビアーにイベントを配信します。この通知を購読するのはワールド VM だけです。

## 容量を設定するスライダー

`WasmPermissionsPage` のスライダーでは、1 KB から 16 GB（`17179869184` バイト）までの 46 段階から選べます。

## ディスク上のファイル

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` は公開済みワールドの ID です。保存先の構成は[ファイルストレージ](file-storage.md)を参照してください。

## アクセスチェックとの関係

ワールド権限は、[権限とアクセス制御](permissions.md)で説明しているリンカーの分離と、オーナーおよびスコープのアクセスチェックに加えて適用されます。プロップ用リンカーに `FileStorage` 関数が存在しないため、ワールド権限でプロップやアバターにファイルストレージへのアクセスを許可することはできません。

## 現在の設定を取得する

ゲスト API では `WorldPermissions.CurrentPermissions` から現在の権限設定を取得できます。通常は要求を一度だけ行い、`OnWorldPermissionsChanged` で変更に対応します。このイベントは読み込み時にも一度発生し、保存されている設定を受け取れます。

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## 参照元

| 型 | 役割 |
|------|------|
| `WasmWorldPermissions` | ホスト側の権限設定です。 |
| `WorldPermissionsManager` | 設定の読み込みと保存、セッションごとに一度だけ行う権限の確認を担当します。 |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1` を提供します。 |
| `WorldPermissionsMarshalStruct` | ゲストとホストの間でやり取りする構造体です。`https://` をチェックします。 |
| `WasmPermissionsPage` | 権限の設定画面と、スライダーで選べる値を定義します。 |
| `WasmScripting.WorldPermissions` | ゲスト側の API です。 |

## 関連ページ

常に適用されるチェックは[権限とアクセス制御](permissions.md)、権限を得ると使える API は[ファイルストレージ](file-storage.md)を参照してください。同じインスタンス内での[ネットワーク通信](networking.md)にワールド権限は不要です。
