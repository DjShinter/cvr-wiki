---
title: コミュニティサンプル
description: CVR のクリエイターが公開した WASM プロジェクトと、各サンプルで学べること、現行の CCK でビルドするための修正点を紹介します。
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

CVR のテストコミュニティでクリエイターが共有した WASM プロジェクトを紹介します。各サンプルで学べることと、現行の CCK 4.0.3-Preview.2-WASM に合わせて更新が必要な呼び出しをまとめています。古いスクリプトで修正が必要な箇所は、ほとんどの場合共通です。プロパティだったメンバーはメソッドに変わり（`Player.Username` は `GetUsername()`）、`BufferReaderWriter` は `BufferWriter` と `BufferReader` に分かれました。ローカルプレイヤーの移動操作は `LocalPlayer.CharacterController` に移っています。

## 移行時に確認する API

| 旧 API | 現行 API |
| --- | --- |
| `player.Username`、`player.UserId` | `player.GetUsername()`、`player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` ＋ `Write` ＋ `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` ＋ `Write` ＋ `Networking.SendMessage(w, ...)` または `w.Span` |
| `new BufferReaderWriter(message)` ＋ `Read` | `new BufferReader(message)` ＋ `Read` |
| `LocalPlayer.GetPosition()`／`GetRotation()` | `LocalPlayer.CharacterController.GetPosition()`／`GetRotation()` |
| `LocalPlayer.SetPosition(p)`、`SetVelocity`、`SetImmobilized`、`SignalDiscontinuity` | `LocalPlayer.CharacterController` の同名メソッド（`SetPosition` は `updateGround` フラグを受け取ります） |

`LocalPlayer.PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera()`、`Respawn()` は引き続き `LocalPlayer` にあります。

## GB Emulator

| 項目 | 値 |
| --- | --- |
| ワールド ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| ソース | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM フォルダー | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| 使い方 | 上記のフォルダーに `.gb` ファイルを入れてください。ゲーム内で `Insert` キーを押すたびに、検出された ROM が順に切り替わります。 |

WASM スクリプト内で動作する Game Boy エミュレーターです。CPU のエミュレーション、PPU による描画、MBC3 マッパー、ゲームパッドの入力割り当てまで実装されています。ランタイムでどこまで処理できるかが分かるサンプルです。

`FileStorage.GetFiles()` で ROM を探し、生ファイルとして読み取ります。この読み取りはワールド専用で、`FileStorageReadRawFiles` 権限が必要です。`Update` 内で毎フレーム CPU をエミュレートし、エポックによる呼び出し 1 回あたりの時間制限（現行のゲームビルドではワールドの VM で 50 ms）に収めています。液晶画面は `Texture2D` に描画します。

時間の計測には `System.Diagnostics.Stopwatch` を使います。バリデーターは `System.Diagnostics` を禁止された名前空間として扱います。これは `Process` が含まれるためです。`Stopwatch` はタイマーなので、Stopwatch しか使っていない場合、この警告は誤検知とみなせます。

ビルド前に、上の表で API の移行箇所を確認してください。ワールドは `FileStorageApiAllowed` と `FileStorageReadRawFiles` を要求し、ユーザーの許可を得る必要があります。リポジトリの `Assets/test_UdonProgramSources/` というフォルダー名は、以前の Udon（VRChat）版からスクリプトを移植した名残です。

## Optime GBA

ソースは https://github.com/Exterrata/CVROptimeGBA です。

Optime GBA エミュレーターの移植版です。同梱の `Proxies/` フォルダーには、手書きの `WasmBehaviour` と `ExternallyVisibleAttribute`、型のシム（`Avatar`、`AvatarPoint`、`BufferReadWriter`、`FileStorage`、`LocalPlayer`、`Networking`、`Player`、`Prop`、`World`）が入っています。いずれも CCK にスタブが用意される前に作られたものです。

同梱の `Proxies/WasmBehaviour.cs` は、実行時にリフレクションを使って `TriggerScriptEvent` を振り分けます。そのため `CCKWasmProjectDescriptor.enableReflection = true` が必要で、コンパイル後の `.wasm` が大きくなります。

現行の CCK に移行する場合は、`Proxies/` を削除し、イベントの振り分けを CCK のソースジェネレーターとスタブに任せてください。モジュールが小さくなり、リフレクションを無効にしたまま使えます。`BufferReadWriter` シムは `BufferWriter` と `BufferReader` に置き換え、エミュレーター内のプロパティへのアクセス（`player.Username` など）は `Get*()` メソッドの呼び出しに変えてください。

このサンプルは以前の CCK 向けに公開されたため、現行の CCK でビルドするには上記の修正が必要です。

## Example Gimmicks World

| 項目 | 値 |
| --- | --- |
| ワールド ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| ソースパッケージ | `WasmExamplesWorld.unitypackage`（ProBuilder、TextMeshPro、最新の WASM 対応 CCK が必要です） |

プレイヤーの `join`、`leave`、`respawn` イベントをログに記録し、ネットワーク経由のテキストチャットを備えたワールドです。プロップを持ち上げて回転、縮小させてから `Prop.Destroy()` を呼び出す廃棄エリアや、ローカルプレイヤーを鏡のように映すクローンもあります。このほか、縮尺を補正するカメラを備えたワールド内のミニワールドや、ログ出力の簡単な工夫も入っています。

パッケージ内の 7 本のスクリプトのうち、4 本は現行の CCK に合わせて少し修正する必要があります。

### パッケージ内のスクリプト

| スクリプト | 状態 | 補足 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | そのまま使用可 | 中身のない目印用のビヘイビアーです。修正する処理はありません。 |
| `NetworkManager.cs` | 要修正 | `sender.Username` を `sender.GetUsername()` に変更してください。この呼び出しに権限は不要です。`GetUserId()` にだけ `AccessUserIdentity` が必要です。 |
| `PlayerClone.cs` | 要修正 | `LocalPlayer.GetPosition()` と `GetRotation()` は `LocalPlayer.CharacterController` に移りました。`GetPlaySpaceScale()` はそのまま使えます。 |
| `PropDestroyer.cs` | 要修正 | `prop.RootTransform` を `prop.GetRootTransform()` に変更してください。 |
| `SimpleLogger.cs` | ほぼそのまま使用可 | `System.IO.Path.GetFileNameWithoutExtension(filePath)` は文字列を操作するだけですが、バリデーターは `System.IO.Path` を禁止対象として報告します。`LastIndexOf` を使う短い補助メソッドに置き換えると、この警告を解消できます。 |
| `SmallWorld.cs` | そのまま使用可 | すでに `GetPlaySpaceScale()` を使っています。 |
| `TextWall.cs` | 要修正 | `player.Username` は 4 か所（`AddGlobalUserText`、`AddPlayerJoinedMessage`、`AddPlayerLeftMessage`、`AddPlayerRespawnedMessage`）にあります。すべて `player.GetUsername()` に置き換えてください。 |

### 現行の CCK に合わせた修正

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

`PlayerClone.cs` の例は呼び出し方を示しています。変数名はパッケージ内のものと異なる場合があります。`BufferReaderWriter` でネットワークメッセージを組み立てているスクリプトがあれば、このページの最初の表にあるバッファー関連の変更も適用してください。

### サンドボックスのバリデーターでの確認

未修正の `TextWall.cs` を[スクリプトバリデーター](validator.mdx)に貼り付けると、`` `Player.Username` not found `` が 4 件表示され、最も近い候補として `GetUsername` が示されます。情報メッセージの `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned` も表示されます。修正後に残るのは、イベントについての情報メッセージだけです。

## シンプルな許可リスト

ユーザー ID の許可リストを使い、GameObject の表示やコールバックの実行を制限する例です。報酬アイテムや管理者用のオーバーレイ、開発者にだけ見せるデバッグパネルなどに使えます。

### 投稿時のコード（旧 CCK 向け）

投稿時のコードは旧プロパティの `Player.UserId` を使っているため、現行の CCK ではコンパイルできません。

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

このプロパティは `GetUserId()` に変わりました。引き続き `AccessUserIdentity` ワールド権限が必要です。許可がないと、ゲームは実際の ID の代わりにすべてゼロの GUID（`00000000-0000-0000-0000-000000000000`）を返します。ワールドは先にこの権限を要求してください。

### 修正版（現行の CCK 向け）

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

投稿時の `UserId` はメソッドの `GetUserId()` に変わりました。`WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` を一度呼び出して許可を得ると、`GetUserId()` はゼロだけの GUID の代わりに実際の ID を返します。ユーザーが権限の確認ダイアログで許可すると、`OnWorldPermissionsChanged()` で許可リストを再確認します。拒否した場合は、メッセージを出さずに許可リストの対象外として扱います。ID が null、空文字列、すべてゼロのいずれかなら、ログを出力せずに処理を打ち切ります。

### 別のスクリプトから利用する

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

`Whitelist.IsWhitelisted` は最初の確認結果を保持します。別のスクリプトは、フレームごとにバインディングを呼び出さずにその結果を読み取れます。

## 権限の確認

ここで比較する呼び出しのうち、権限が必要なのは許可リストの例だけです。Example Gimmicks World の `NetworkManager` と `TextWall` が呼び出す `GetUsername()` は、権限なしで使えます。許可リストの例は `GetUserId()` を使うため、`AccessUserIdentity` が必要です。許可がない場合はすべてゼロの GUID が返るので、ワールドからこのフラグを要求してください。要求から承認までの流れは[ワールド権限](world-permissions.md)を参照してください。

## 関連ページ

上のスクリプトを[スクリプトバリデーター](validator.mdx)に貼り付けると、現行の CCK でどのようなエラーが出るか確認できます。プロパティが `Get*()` メソッドになった理由は [API の規約](api-conventions.md)、各 API の移行時期は [CCK の変更履歴](changelog/index.md)を参照してください。上のサンプルで使うプレイヤー、プロップ、ネットワークのイベントは[イベント](events.md)で説明しています。
