---
title: コミュニティの WASM サンプル
description: CVR のクリエイターが共有した WASM プロジェクトを取り上げ、実装の見どころと現行の CCK でビルドするための修正点を紹介します。
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

CVR のテストコミュニティでクリエイターが共有した WASM プロジェクトを取り上げ、各サンプルで学べることと、現行の CCK（4.0.3-Preview.2-WASM）でビルドするために書き換える呼び出しを紹介します。古いスクリプトで修正が必要な箇所は、多くの場合共通しています。`Player.Username` のようなプロパティは `GetUsername()` のようなメソッドに変わり、`BufferReaderWriter` は `BufferWriter` と `BufferReader` に分かれました。また、ローカルプレイヤーを動かす処理は `LocalPlayer.CharacterController` に移りました。

## 移行時に確認する API の変更点 [#api-moves-to-check]

| 旧 API | 現行 API |
| --- | --- |
| `player.Username`、`player.UserId` | `player.GetUsername()`、`player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` ＋ `Write` ＋ `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` ＋ `Write` ＋ `Networking.SendMessage(w, ...)` または `w.Span` |
| `new BufferReaderWriter(message)` ＋ `Read` | `new BufferReader(message)` ＋ `Read` |
| `LocalPlayer.GetPosition()`／`GetRotation()` | `LocalPlayer.CharacterController.GetPosition()`／`GetRotation()` |
| `LocalPlayer.SetPosition(p)`、`SetVelocity`、`SetImmobilized`、`SignalDiscontinuity` | `LocalPlayer.CharacterController` の同名メソッド（`SetPosition` は `updateGround` フラグを受け取ります） |

`LocalPlayer.PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera()`、`Respawn()` は、移行後も `LocalPlayer` から利用できます。

## GB Emulator [#gb-emulator]

| 項目 | 値 |
| --- | --- |
| ワールド ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| ソース | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM フォルダー | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| 使い方 | 上記のフォルダーに `.gb` ファイルを入れてください。ゲーム内で `Insert` キーを押すたびに、検出された ROM が順に切り替わります。 |

Game Boy エミュレーター全体を WASM スクリプト内で動かすサンプルです。CPU のエミュレーション、PPU による描画、MBC3 マッパー、ゲームパッドの入力割り当てまで、WASM ランタイムでどこまで処理できるかが分かります。

ROM は `FileStorage.GetFiles()` で探し、ファイルの内容をそのまま読み込みます。生ファイルの読み取りはワールドでのみ利用でき、`FileStorageReadRawFiles` 権限が必要です。`Update` では呼び出し 1 回あたりのエポックによる時間制限（現行のゲームビルドではワールドの VM で 50 ms）に収まるよう、フレームごとに CPU をエミュレートします。液晶画面の表示は `Texture2D` に描画します。

実行時間の計測には `System.Diagnostics.Stopwatch` を使います。バリデーターが `System.Diagnostics` を禁止された名前空間として扱うのは、`Process` が含まれているためです。この名前空間で使っているのが時間を測るだけの `Stopwatch` であれば、警告は誤検知とみなせます。

ビルド前に、冒頭の表と照らし合わせて API の呼び出しを確認します。ワールドが ROM を読み込むには、`FileStorageApiAllowed` と `FileStorageReadRawFiles` を要求し、許可を得る必要があります。リポジトリの `Assets/test_UdonProgramSources/` という名前は、以前の Udon（VRChat）向け移植版からスクリプトを流用した名残です。

## Optime GBA [#optime-gba]

移植版のソースコードは https://github.com/Exterrata/CVROptimeGBA で公開されています。

Optime GBA エミュレーターの移植版には独自の `Proxies/` フォルダーがあり、手書きの `WasmBehaviour` と `ExternallyVisibleAttribute`、各型のシム（`Avatar`、`AvatarPoint`、`BufferReadWriter`、`FileStorage`、`LocalPlayer`、`Networking`、`Player`、`Prop`、`World`）が入っています。いずれも CCK にスタブが用意される前に実装されたものです。

同梱の `Proxies/WasmBehaviour.cs` は、実行時にリフレクションを使って `TriggerScriptEvent` の呼び出し先を決めます。そのため `CCKWasmProjectDescriptor.enableReflection = true` に設定する必要があり、コンパイル後の `.wasm` のサイズが大幅に増えます。

現行の CCK に移行する場合は、`Proxies/` を削除して、イベントの振り分けを CCK のソースジェネレーターとスタブに任せます。これによりモジュールが小さくなり、リフレクションも無効のままで動作します。また、`BufferReadWriter` のシムは `BufferWriter` と `BufferReader` に置き換え、エミュレーターのコードでプロパティを参照している箇所（`player.Username` など）は `Get*()` メソッドを使うように書き換えます。

公開されているサンプルは以前の実装なので、現行の CCK でビルドするには上記の書き換えが必要です。

## Example Gimmicks World [#example-gimmicks-world]

| 項目 | 値 |
| --- | --- |
| ワールド ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| ソースパッケージ | `WasmExamplesWorld.unitypackage`（ProBuilder、TextMeshPro、最新の WASM 対応 CCK が必要です） |

プレイヤーの `join`、`leave`、`respawn` イベントをログに記録するワールドで、ネットワーク経由のテキストチャットも使えます。プロップを持ち上げて回転させ、縮小したあとに `Prop.Destroy()` を呼び出す廃棄エリアのほか、ローカルプレイヤーを鏡のように映すクローンもあります。ワールドを縮小したミニワールドにはスケールを補正するカメラがあり、ログ出力の簡単な工夫もいくつか盛り込まれています。

パッケージに含まれる 7 本のスクリプトのうち、現行の CCK に合わせて手を加える必要があるのは 4 本です。

### 同梱スクリプト [#scripts-in-the-package]

| スクリプト | 状態 | 補足 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | そのまま使用可 | 中身のない目印用のビヘイビアーです。修正する処理はありません。 |
| `NetworkManager.cs` | 要修正 | `sender.Username` を `sender.GetUsername()` に変更してください。この呼び出しに権限は不要です。`GetUserId()` にだけ `AccessUserIdentity` が必要です。 |
| `PlayerClone.cs` | 要修正 | `LocalPlayer.GetPosition()` と `GetRotation()` は `LocalPlayer.CharacterController` に移りました。`GetPlaySpaceScale()` はそのまま使えます。 |
| `PropDestroyer.cs` | 要修正 | `prop.RootTransform` を `prop.GetRootTransform()` に変更してください。 |
| `SimpleLogger.cs` | ほぼそのまま使用可 | `System.IO.Path.GetFileNameWithoutExtension(filePath)` は文字列を操作するだけですが、バリデーターは `System.IO.Path` を禁止対象として報告します。`LastIndexOf` を使う短い補助メソッドに置き換えると、この警告を解消できます。 |
| `SmallWorld.cs` | そのまま使用可 | すでに `GetPlaySpaceScale()` を使っています。 |
| `TextWall.cs` | 要修正 | `player.Username` は 4 か所（`AddGlobalUserText`、`AddPlayerJoinedMessage`、`AddPlayerLeftMessage`、`AddPlayerRespawnedMessage`）にあります。すべて `player.GetUsername()` に置き換えてください。 |

### 現行の CCK で必要な修正 [#required-edits-for-current-cck]

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

`PlayerClone.cs` の差分はメソッドの呼び出し方を示したもので、パッケージ内の変数名とは異なる場合があります。ネットワークメッセージの組み立てにも `BufferReaderWriter` を使っているスクリプトでは、冒頭の表にあるバッファー関連の変更も適用します。

### サンドボックスでの検証結果 [#cross-reference-against-the-sandbox-validator]

修正前の `TextWall.cs` を[スクリプトバリデーター](validator.mdx)に貼り付けると、`` `Player.Username` not found `` が 4 件報告され、最も近い候補として `GetUsername` が示されます。これに加えて `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned` という情報メッセージが表示されますが、修正後はイベントを知らせるこのメッセージだけが残ります。

## ユーザー ID による簡易許可リスト [#simple-whitelist]

許可リストに登録されたユーザー ID に限り、ゲームオブジェクトの表示やコールバックの実行を許可する例です。報酬アイテムや管理者向けのオーバーレイ、開発者にだけ表示するデバッグパネルなどに使えます。

### 投稿時のコード（旧 API） [#original-snippet-outdated]

投稿時のコードには旧プロパティ `Player.UserId` への参照があるため、現行の CCK ではこのままコンパイルできません。

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

現行の API ではこのプロパティが `GetUserId()` メソッドに変わり、引き続き `AccessUserIdentity` のワールド権限が必要です。許可されていない場合、ゲームは実際の ID の代わりにすべての桁がゼロの GUID（`00000000-0000-0000-0000-000000000000`）を返すため、ワールドは先にこの権限を要求する必要があります。

### 現行の CCK 向けの修正版 [#fixed-version-current-cck]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

投稿時に参照していた `UserId` は、修正版では `GetUserId()` メソッドの呼び出しに置き換えています。`WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` を一度呼び出し、権限の確認ダイアログでユーザーが許可すると、`GetUserId()` はすべての桁がゼロの GUID に代わって実際の ID を返し、`OnWorldPermissionsChanged()` で許可リストと照合し直します。ユーザーが拒否した場合は、メッセージを表示せず、許可リストに登録されていないものとして扱います。ID が null、空文字列、またはすべての桁がゼロの GUID なら、その時点でチェックを打ち切り、不要なログの出力を抑えます。

### 別のスクリプトからの利用 [#consuming-from-another-script]

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` に最初の照合結果をキャッシュしているため、別のスクリプトは毎フレームバインディングを呼び出さずに結果を読み取れます。

## 許可リストの権限要件 [#permissions-reminder]

Example Gimmicks World と許可リストの例のうち、ユーザー情報の取得にワールド権限が必要なのは許可リストの例だけです。Example Gimmicks World の `NetworkManager` と `TextWall` が呼び出す `GetUsername()` は権限を要求せずに使えます。一方、許可リストの例で使う `GetUserId()` は `AccessUserIdentity` がなければすべての桁がゼロの GUID を返すため、ワールドからこのフラグを指定して権限を要求する必要があります。要求から承認までの流れは[ワールド権限](world-permissions.md)で確認できます。

## 関連ページ [#related]

上記のスクリプトを[スクリプトバリデーター](validator.mdx)に貼り付けると、現行の CCK を基準にどのようなエラーが出るかを確認できます。プロパティが `Get*()` メソッドに変わった理由は [API の規約](api-conventions.md)、各 API の移行時期は [CCK の変更履歴](changelog/index.md)に記載されています。サンプルに登場するプレイヤー、プロップ、ネットワークの各イベントは[イベント](events.md)で扱っています。
