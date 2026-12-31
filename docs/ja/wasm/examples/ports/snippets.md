---
title: UdonSharp サンプルコードの移植例
description: "立方体の回転からビヘイビアー間の通信まで、VRChat のドキュメントにある 6 つの短い UdonSharp サンプルと CVR WASM への移植例を紹介します。"
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

VRChat のワールドスクリプティングを学ぶ際によく使われる 6 つの UdonSharp サンプルです。それぞれ CVR WASM への移植例とともに、変更点を示します。

## 1. 立方体の回転 [#1-spinning-cube]

立方体を Y 軸の周りに毎秒 90 度回転させます。変更するのは基底クラスだけなので、ここで紹介する例の中で最も簡単に移植できます。移植元の UdonSharp コードは次のとおりです。

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

CVR WASM 版は次のようになります。

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

`UdonSharpBehaviour` を `WasmBehaviour` に変更します。ビルド時に CCK がクラスの残りの定義を生成するため、クラスには `partial` を付ける必要があります。

ソースコードは [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs) で確認できます。

## 2. プレイヤーの移動設定 [#2-player-settings]

現在はこの例もほぼそのまま移植できます。VRChat のワールドスクリプトでは `VRCPlayerApi` の `SetJumpImpulse`、`SetWalkSpeed`、`SetRunSpeed`、`SetGravityStrength` で移動を調整します。CVR では `LocalPlayer.CharacterController` でローカルプレイヤーのキャラクターコントローラーにアクセスし、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity` を使えます。走行速度を個別に設定するメソッドはありません。移植版では `OnDestroy` でコントローラーをリセットします。比較用の UdonSharp コードは次のとおりです。

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM で最も近い動作を実現するコードは次のとおりです。

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` ではプレイヤーの向きを重力に合わせる方法を `int` で指定します。`0` は Auto、`1` は Disabled、`2` は Instantly、`3` は Custom です。最後の引数は Custom で使う向きの調整速度です。これらの移動設定はワールドとプロップのスクリプトで使えます。ゲームプレイの終了時に `LocalPlayer.CharacterController.Reset()` を呼び出すと、プレイヤーは通常の移動に戻ります。

ソースコードは [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs) で確認できます。

## 3. インタラクト時の非アクティブ化 [#3-interact]

ゲームオブジェクトをクリックすると非アクティブになります。UdonSharp では次のように書きます。

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM では次のとおりです。

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

CVR には `Interact()` のオーバーライドがありません。オブジェクトに CCK の `CVRInteractable` を追加し、`OnInteractDown` アクションの `MethodCall` 操作にある UnityEvent で `OnInteracted` を指定します。このメソッドは `public` で宣言し、`[ExternallyVisible]` を付ける必要があります。Inspector で設定したイベントからメソッドを呼び出す仕組みは [UnityEvent の参照先の付け替え](../../unity-events-rewiring.md) で確認できます。

ソースコードは [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs) で確認できます。

## 4. プレイヤーのテレポート [#4-teleport-player]

クリックするとローカルプレイヤーが指定した Transform へテレポートします。UdonSharp の場合は次のとおりです。

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

CVR WASM では次のように書きます。

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

`Networking.LocalPlayer.TeleportTo(...)` は `LocalPlayer.CharacterController.TeleportTo(...)` に置き換えます。CVR にはスポーン時の向きを指定する引数がありません。移動を補間するか、地面に再接地するか、現在の速度を維持するかを指定します。インタラクト時の例と同様に、`CVRInteractable` を通じて呼び出します。

ソースコードは [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs) で確認できます。

## 5. プレイヤーの取得 [#5-get-players]

インスタンス内の全プレイヤーを列挙します。UdonSharp の場合は次のとおりです。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM では次のようになります。

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

主な違いは次のとおりです。

| UdonSharp | CVR WASM |
| --- | --- |
| 呼び出し側が人数の上限に合わせて配列を確保 | `Player.GetAllPlayers()` が実際の人数に合った新しい `Player[]` を返す |
| プロパティ `.displayName` | メソッド `.GetUsername()` |
| null の要素を手動でスキップ | 空の要素はないが、念のためチェックを入れても負荷は小さい |

ローカルプレイヤーを除く全員を取得するには `Player.GetRemotePlayers()` を使います。

ソースコードは [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs) で確認できます。

## 6. ビヘイビアー間の通信 [#6-cross-behaviour-communication]

Udon の例では、別のビヘイビアーのフィールドの読み取り、メソッドの呼び出し、全員への配信、オーナー宛ての送信（CVR ではスクリプトが選ぶ更新権限を持つプレイヤーへの送信）の 4 種類を取り上げます。WASM では最初の 2 つを通常の C# で書けます。ネットワーク通信は明示的に記述します。

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean`（通常のフィールドアクセス。同じ WASM モジュール内に両方のビヘイビアーがある） |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` と 1 バイトのタグ |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

移植版では 2 つのビヘイビアー（`CommsExample`、`AnotherExample`）を 1 ファイルにまとめています。両方とも `Networking.OnReceiveMessage` を購読し、先頭の 1 バイトのタグに応じて処理を振り分けます。`CommsExample.DoStuff()` が `MSG_NETWORK_EVENT_STUFF` を配信すると、受信時に `NetworkEventStuff()` が `other.publicBoolean` を変更し、`other.RunMethod()` を呼び出したうえで、更新権限を持つプレイヤーに `MSG_DO_OWNER_STUFF` を送信します。CVR にはオブジェクト単位のオーナーがなく、現在のゲームビルドでは `Networking.GetInstanceOwner()` から実際のプレイヤーを取得できません。そこで `GetAuthority()` は `Player.GetAllPlayers()` からネットワーク ID が最小のプレイヤーを選びます。こうすれば全クライアントで同じプレイヤーが選ばれます（詳しくは[ネットワーク通信](/wasm/networking#authority-patterns)を参照）。

Udon 版よりコードは長くなりますが、省略できない処理です。モジュールでは既定でリフレクションを使えないため、メソッド名を検索する代わりに、スクリプト内で 1 バイトのタグとメソッドを対応付けて受信時の処理を振り分けます。メッセージの作成には `BufferWriter`、読み取りには `BufferReader` を使います。

ソースコードは [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs) で確認できます。

## サンプルの動作確認 [#testing-the-snippets]

各サンプルはワールドスクリプトです。テスト用ワールドのゲームオブジェクトに追加し、必要な `CVR Interactable` やフィールドを設定して、CCK のビルダーで Build & Test を実行します。立方体の回転、プレイヤーの移動設定、インタラクト、テレポートはすぐに動作を確認でき、プレイヤーの取得ではゲームログに出力されます（[ゲームログ](/logs/)を参照）。ビヘイビアー間の通信のうちネットワーク通信の部分を確認するには、同じインスタンスに 2 つ目のクライアントが必要なので、ワールドをアップロードします。
