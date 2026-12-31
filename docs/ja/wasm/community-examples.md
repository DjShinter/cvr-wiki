---
title: コミュニティの WASM サンプル
description: CVR のクリエイターが共有した WASM プロジェクトの実装例と、現行の CCK でビルドするために必要な修正を紹介します。
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

CVR のテストコミュニティで公開された WASM プロジェクトについて、実装の見どころと現行の CCK（4.0.3-Preview.2-WASM）に合わせて更新する必要がある呼び出しを紹介します。古いスクリプトで動作しなくなる箇所は、多くのプロジェクトで共通しています。プロパティとして提供されていたメンバーはメソッドに変わり（`Player.Username` は現在の `GetUsername()`）、`BufferReaderWriter` は `BufferWriter` と `BufferReader` に分かれました。ローカルプレイヤーの移動を操作する API は `LocalPlayer.CharacterController` に移りました。

## 移行時に確認する API の変更点 [#api-moves-to-check]

| 旧 API | 現行 API |
| --- | --- |
| `player.Username`、`player.UserId` | `player.GetUsername()`、`player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` または `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()`／`GetRotation()` | `LocalPlayer.CharacterController.GetPosition()`／`GetRotation()` |
| `LocalPlayer.SetPosition(p)`、`SetVelocity`、`SetImmobilized`、`SignalDiscontinuity` | `LocalPlayer.CharacterController` の同名メソッド（`SetPosition` には `updateGround` フラグを渡します） |

`LocalPlayer.PlayerObject`、`GetPlaySpaceScale()`、`GetPlaySpaceOffset()`、`SetHeadHiddenCamera()`、`Respawn()` は引き続き `LocalPlayer` で利用できます。

## GB Emulator [#gb-emulator]

| 項目 | 値 |
| --- | --- |
| ワールド ID | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| ソース | https://github.com/NotAKidoS/chilloutvr-gameboy |
| ROM フォルダー | 現行のゲームビルドでは `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` です。ワールドの権限ページにある Open Storage Folder ボタンで開けます。 |
| 使い方 | 上記のフォルダーに `.gb` ファイルを入れます。ゲーム内で `Insert` キーを押すたびに、検出された ROM を順に切り替えられます。 |

Game Boy のエミュレーターを丸ごと WASM スクリプティングで動かした例です。CPU のエミュレーション、PPU による描画、MBC3 マッパー、ゲームパッドの入力割り当てが実装されており、ランタイムでどの程度の処理が可能かを知る参考になります。

`FileStorage.GetFiles()` で ROM を探し、プレイヤー自身のファイルとして読み込みます。この操作はワールドでのみ利用でき、Read User Files 権限（`FileStorageReadRawFiles`）が必要です。CPU のエミュレーションは、ワールドの計算時間の上限（呼び出し 1 回あたり最大 200 ms、1 秒あたり約 200 ms。[制限](limits.md#compute-budget)を参照）に収まるように、毎フレーム `Update` 内で実行します。液晶画面は `Texture2D` に描画します。

時間の計測には、スクリプト内でビルドして実行できる `System.Diagnostics.Stopwatch` を使っています。ただし、バリデーターは依然として `using System.Diagnostics;` をエラー `CVR0002` として報告するため、検証に失敗します。`System.Diagnostics.Stopwatch` と完全修飾名で記述し、`using` を省くと、このエラーは報告されなくなります。

ビルドの前に、冒頭の表で示した API の変更点を確認します。ワールドでは `FileStorageApiAllowed` と `FileStorageReadRawFiles` の両方を要求し、許可を得る必要があります。リポジトリ内に `Assets/test_UdonProgramSources/` というフォルダーが残っているのは、以前の Udon（VRChat）移植版をもとにスクリプトを作ったためです。

## Optime GBA [#optime-gba]

ソース： https://github.com/Exterrata/CVROptimeGBA

Optime GBA エミュレーターの移植版です。独自の `Proxies/` フォルダーに、手書きで実装した `WasmBehaviour`、`ExternallyVisibleAttribute`、各型のシム（`Avatar`、`AvatarPoint`、`BufferReadWriter`、`FileStorage`、`LocalPlayer`、`Networking`、`Player`、`Prop`、`World`）が含まれています。すべて CCK にスタブが用意されるより前に書かれたものです。

同梱の `Proxies/WasmBehaviour.cs` では、実行時のリフレクションで `TriggerScriptEvent` の呼び出し先を決めています。そのため `CCKWasmProjectDescriptor.enableReflection = true` が必要になり、コンパイルした `.wasm` のサイズが大きくなります。

現行の CCK に移行する際は `Proxies/` を削除し、CCK のソースジェネレーターとスタブでイベントの振り分けを処理します。これでモジュールのサイズを抑えられ、リフレクションを無効にしたまま動かせます。`BufferReadWriter` のシムは `BufferWriter` と `BufferReader` に置き換え、エミュレーターのコードでプロパティを参照している箇所（例：`player.Username`）は `Get*()` メソッドの呼び出しに変更します。

公開されているコードは古いバージョンのため、現行の CCK で問題なくビルドできるようにするには、この改修が必要です。

## Example Gimmicks World [#example-gimmicks-world]

| 項目 | 値 |
| --- | --- |
| ワールド ID | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| ソースパッケージ | `WasmExamplesWorld.unitypackage`（ProBuilder、TextMeshPro、最新の WASM 対応 CCK が必要です） |

プレイヤーの `join`、`leave`、`respawn` イベントをログに記録し、ネットワーク経由でテキストチャットができるワールドです。プロップを持ち上げ、回転させて縮小したあとに `Prop.Destroy()` を呼び出す廃棄エリアや、鏡のようにローカルプレイヤーを描画するクローンがあります。ほかにも、ワールドの中に縮小したワールドを置き、カメラでスケールを補正するミニワールドや、ログ出力の簡単な工夫がいくつかあります。

パッケージには 7 本のスクリプトがあり、うち 4 本には現行の CCK に合わせた小規模な修正が必要です。

### 同梱スクリプト [#scripts-in-the-package]

| スクリプト | 状態 | 補足 |
| --- | --- | --- |
| `CameraDepthHelper.cs` | そのまま使用可 | 目印として使う空のビヘイビアーなので、互換性に影響する処理はありません。 |
| `NetworkManager.cs` | 要修正 | `sender.Username` を `sender.GetUsername()` に変更します。この呼び出しには権限が要らず、`GetUserId()` にのみ `AccessUserIdentity` が必要です。 |
| `PlayerClone.cs` | 要修正 | `LocalPlayer.GetPosition()` と `GetRotation()` は `LocalPlayer.CharacterController` に移りました。`GetPlaySpaceScale()` は引き続き使えます。 |
| `PropDestroyer.cs` | 要修正 | `prop.RootTransform` を `prop.GetRootTransform()` に置き換えます。 |
| `SimpleLogger.cs` | ほぼそのまま使用可 | `System.IO.Path.GetFileNameWithoutExtension(filePath)` は文字列を処理するだけで、問題なくビルドできます。ただし、バリデーターは `System.IO.Path` をエラー `CVR0003` として報告します。`LastIndexOf` を使った短い補助メソッドに置き換えるとエラーを解消できます。 |
| `SmallWorld.cs` | そのまま使用可 | すでに `GetPlaySpaceScale()` を利用しています。 |
| `TextWall.cs` | 要修正 | `player.Username` を参照する 4 か所（`AddGlobalUserText`、`AddPlayerJoinedMessage`、`AddPlayerLeftMessage`、`AddPlayerRespawnedMessage`）をすべて `player.GetUsername()` に変更します。 |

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

`PlayerClone.cs` の例は呼び出し方を示すもので、実際のパッケージとは変数名が異なる場合があります。ネットワークメッセージを組み立てる際にも `BufferReaderWriter` を利用している場合は、ページ冒頭の表に従ってバッファー関連の呼び出しも修正します。

### サンドボックスでの検証結果 [#cross-reference-against-the-sandbox-validator]

未修正の `TextWall.cs` を[スクリプトバリデーター](validator.mdx)に貼り付けると、参照箇所 4 か所で `CS1061` ('Player' does not contain a definition for 'Username') が発生し、コンパイルに失敗します。また、情報メッセージ `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned` が表示されます。修正後に表示されるのは、イベントに関するこの情報メッセージだけです。

## ユーザー ID による簡易許可リスト [#simple-whitelist]

登録されたユーザー ID に限り、GameObject を有効にしたりコールバックを実行したりする簡単な実装例です。報酬アイテム、管理者用オーバーレイ、開発者だけに表示するデバッグパネルなどに応用できます。

### 投稿時のコード（旧 API） [#original-snippet-outdated]

もとの投稿では旧プロパティ `Player.UserId` が使われているため、現行の CCK ではコンパイルできません。

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

現在は `GetUserId()` メソッドになっており、引き続きワールド権限 `AccessUserIdentity` が必要です。この権限がないと、ゲームは実際の ID の代わりに全桁がゼロの GUID（`00000000-0000-0000-0000-000000000000`）を返すため、ワールドは事前に権限を要求する必要があります。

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

もとのコードから `UserId` を `GetUserId()` メソッドに変更し、`WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` を一度呼び出して許可を得ると、`GetUserId()` から全桁がゼロの GUID に代わって実際の ID を取得できます。プレイヤーが権限の確認ダイアログで承認すると、`OnWorldPermissionsChanged()` で次のフレームに照合するよう予約します。このイベントの呼び出し中は `GetUserId()` がまだ変更前の選択内容に基づく値を返すためです。プレイヤーが拒否すると、特に通知せず許可リスト未登録として扱います。null、空文字列、全桁ゼロの GUID を確認し、その場合はすぐに処理を終了するため、ログに大量のメッセージが出ることもありません。

### 別のスクリプトからの利用 [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` に照合結果がキャッシュされるため、別のスクリプトからも結果が届くまで毎フレーム、少ない処理負荷で確認できます。

## 許可リストの権限要件 [#permissions-reminder]

権限が必要になるのは許可リストの実装例だけです。Example Gimmicks World の `NetworkManager` と `TextWall` で呼び出す `GetUsername()` は権限なしで使えます。許可リストで使う `GetUserId()` には `AccessUserIdentity` が必要です。許可されていないと全桁がゼロの GUID が返るため、ワールドからこのフラグを指定して権限を要求します。[ワールド権限](world-permissions.md)では、プレイヤーに何が表示されるか、一部の権限だけが許可された場合の挙動、確認ダイアログを再テストする方法を解説しています。

## 関連ページ [#related]

上記のスクリプトを[スクリプトバリデーター](validator.mdx)に貼り付けると、現行の CCK に照らして発生するエラーを確認できます。プロパティが `Get*()` メソッドに変更された理由は [API の規約](api-conventions.md)、各 API の移行時期は [CCK の変更履歴](changelog/index.md)を参照します。サンプルで使用したプレイヤー、プロップ、ネットワーク通信に関するイベントは[イベント](events.md)で解説しています。
