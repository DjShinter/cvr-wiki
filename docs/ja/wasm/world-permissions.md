---
title: ワールド権限
description: ユーザー ID へのアクセス、ファイルストレージの利用と容量上限、HTTP 接続先のドメインなど、CVR のワールドスクリプトからユーザーに要求できる追加の権限を解説します。
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

ワールドスクリプトには、ユーザーが許可して初めて使える機能があります。スクリプトは `WorldPermissions.Request(...)` で実際のユーザー ID へのアクセス、ファイルストレージの利用と容量上限、生ファイルの読み取り、接続先となる HTTPS ドメインの一覧を要求し、ユーザーは権限設定ページでその内容を確認します。ユーザーが決めた権限設定は、ローカルのアプリケーションデータフォルダーにある `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` にワールドごとに保存されます。この API が組み込まれているのはワールド用リンカーだけなので、プロップやアバターからは利用できません。

## 権限の項目 [#the-permission-set]

ゲスト側では、`WasmScripting.WorldPermissions` がワールド権限をまとめて扱う型です。ゲストが `WasmScripting.WorldPermissions` で指定する権限は、ホスト側では `WasmWorldPermissions` で表します。

| フィールド | ゲスト側の既定値 | 効果 |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | この権限がなければ、`Player.GetUserId()` は `Guid.Empty` を文字列として返します。`GetUsername()` にこの制限はありません。 |
| `FileStorageApiAllowed` | `false` | この権限がなければ、`FileStorage` の呼び出しはすべて例外をスローします。 |
| `FileStorageReadRawFiles` | `false` | 読み取り時にストレージデータが見つからなければ、ユーザーがワールドの `LocalStorage` フォルダーに置いた通常のファイルを読み取れます。現行のゲームビルドでは、新規ファイルを作成する際にも必要です。[ファイルストレージ](file-storage.md#differences-in-the-current-game-build)を参照してください。 |
| `FileStorageStorageLimit` | `4194304`（4 MB） | バイト単位の容量上限です。 |
| `HttpApiAllowed` | `false` | 値は保存され、配信されます。このビルドには HTTP のホストバインディングがありません。 |
| `HttpAllowedDomains` | なし | 各項目は `https://` で始めてください。それ以外の場合、要求時に「only https protocol is allowed in http api」という例外が発生します。 |

表に示すのはゲスト側の既定値です。保存済みの設定ファイルがないワールドでは、ホストは新しい `WasmWorldPermissions` を使います。ユーザーが要求を適用するまで、フラグはすべてオフで、容量上限は 0 のままです。

## 権限の要求と適用の流れ [#request-flow]

1. ユーザーが作成したワールドの読み込みで `CVRGameEventSystem.World.OnWorldLoad` が発火すると、`WorldPermissionsManager` は `WasmPermissions.json` を読み込みます。ファイルがなければ空の既定設定を使います。いずれの場合も `OnPermissionsChanged` を発火させ、そのセッションですでに権限の確認ダイアログを表示したかどうかを示すフラグをリセットします。`OnWorldPermissionsChanged` を定義しているワールド VM には、この時点の権限設定が届きます。
2. スクリプトから `WorldPermissions.Request(permissions)` を呼び出して、権限を要求します。この呼び出しは、ワールド用リンカーだけにバインドされたモジュール `CVR` のホスト関数 `WorldPermissions_fn_Request_1(structPtr)` に渡ります。ホスト関数はゲストメモリから `WorldPermissionsMarshalStruct` を読み取り、ホスト側で扱える形に変換します。
3. `RequestNewPermissions` が権限設定ページを開くのは、セッション中にまだ権限の確認ダイアログを表示しておらず、要求された権限を `IsContentsSame` で比較した結果、現在の設定と異なる場合に限られます。このため、ワールドの読み込み 1 回につき、ユーザーに要求を提示できるのは最大 1 回です。
4. `WasmPermissionsPage` で要求の内容を確認します。画面には各フラグを切り替えるトグル、容量上限を調整するスライダー、要求に含まれるドメインの読み取り専用テキスト、ストレージフォルダーを開くボタン、Apply ボタンが表示されます。
5. Apply を押して権限設定を適用します。`AcceptPermissions` が設定を `WasmPermissions.json` に書き込みます。保存対象が現在読み込んでいるワールドであれば、`OnPermissionsChanged` を発火させ、`CurrentPermissions` を新しい設定に差し替えます。
6. VM がゲスト側のエクスポート `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` を呼び出すと、ゲストは `OnWorldPermissionsChanged` を定義するすべてのビヘイビアーにイベントを配信します。この通知を購読するのはワールド VM に限られます。

## 容量上限のスライダー [#storage-slider]

`WasmPermissionsPage` のスライダーでは、容量上限を 1 KB から 16 GB（`17179869184` バイト）までの 46 段階で設定できます。

## ファイルの保存先 [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

パスの `{worldId}` には、公開されたワールドの ID が入ります。保存先の構成については、[ファイルストレージ](file-storage.md)で確認できます。

## アクセスチェックとの関係 [#relation-to-access-checks]

ワールド権限は、[権限とアクセス制御](permissions.md)で扱うコンテンツ種別ごとのリンカーの分離と、オーナーやスコープに基づくアクセスチェックに加えて適用されます。プロップ用リンカーには `FileStorage` の関数が一つもないため、ワールド権限を使ってプロップやアバターにファイルストレージの利用を許可することはできません。

## 現在の権限設定の取得 [#reading-the-current-state]

ゲスト API の `WorldPermissions.CurrentPermissions` を参照すると、現在の権限設定を取得できます。通常は権限を一度だけ要求し、`OnWorldPermissionsChanged` で設定の変更に対応します。このイベントは、ワールドを読み込んだときにも一度発火するため、その時点で保存済みの設定を受け取れます。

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

## 実装の参照先 [#source]

| 型 | 役割 |
|------|------|
| `WasmWorldPermissions` | ホスト側の権限設定です。 |
| `WorldPermissionsManager` | 設定の読み込みと保存、セッションごとに一度だけ行う権限の確認を担当します。 |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1` を提供します。 |
| `WorldPermissionsMarshalStruct` | ゲストとホストの間でやり取りする構造体です。`https://` をチェックします。 |
| `WasmPermissionsPage` | 権限の設定画面と、スライダーで選べる値を定義します。 |
| `WasmScripting.WorldPermissions` | ゲスト側の API です。 |

## 関連ページ [#related]

[権限とアクセス制御](permissions.md)では常に適用されるチェックを、[ファイルストレージ](file-storage.md)では許可を得ると利用できる API を解説しています。同じインスタンス内で[ネットワーク通信](networking.md)を行う場合、ワールド権限を要求する必要はありません。
