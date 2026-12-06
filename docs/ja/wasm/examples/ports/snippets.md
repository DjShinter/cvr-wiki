---
title: UdonSharp サンプルコードの移植例
description: "立方体の回転からビヘイビアー間の通信まで、VRChat のドキュメントにある短い UdonSharp のコード例を 6 つ取り上げ、それぞれの CVR WASM 版を紹介します。"
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

VRChat のワールドスクリプト入門でよく使われる 6 つの UdonSharp サンプルを取り上げ、移植元のコードと CVR WASM 版を並べて、どこを変更するかを説明します。

## 1. 立方体の回転 [#1-spinning-cube]

立方体を Y 軸の周りに毎秒 90 度回転させます。回転処理はそのまま使え、移植で変わるのは基底クラスだけなので、6 つの例の中で最も簡単に移植できます。まず、移植元の UdonSharp コードを示します。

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

CVR WASM でも回転の処理は同じです。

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

基底クラスを `UdonSharpBehaviour` から `WasmBehaviour` に変更します。バインダーが同じクラスの残りの定義を生成するため、クラスの宣言には `partial` が必要です。

ソースコードは [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs) で確認できます。

## 2. プレイヤーの移動設定 [#2-player-settings]

この例は現在、ほぼ同じ形で移植できます。VRChat のワールドスクリプトでは、`VRCPlayerApi` の `SetJumpImpulse`、`SetWalkSpeed`、`SetRunSpeed`、`SetGravityStrength` を使ってプレイヤーの移動を調整します。CVR では `LocalPlayer.CharacterController` でローカルプレイヤーのキャラクターコントローラーを取得し、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity` を呼び出せます。走行速度を個別に設定するメソッドはありません。移植版では `OnDestroy` でコントローラーの設定を元に戻します。比較のため、UdonSharp での呼び出しを示します。

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM で元の動作に最も近い実装は次のとおりです。

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` には、プレイヤーの姿勢を重力の向きに合わせる方法を `int` で指定します。値はゲーム側の `GravitySystem.PlayerAlignmentMode` に対応し、`Auto`（0）、`Disabled`（1）、`Instantly`（2）、`Custom`（3）の 4 種類です。

ソースコードは [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs) で確認できます。

## 3. インタラクト時の非アクティブ化 [#3-interact]

クリックされたゲームオブジェクトを非アクティブにする例です。UdonSharp では、クリック時の処理を次のように書きます。

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM では、クリック時に呼び出すメソッドを用意します。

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

CVR にはオーバーライドできる `Interact()` がないため、ゲームオブジェクトに CCK の `CVRInteractable` を追加し、`OnInteractDown` アクションに `MethodCall` 操作を設定します。その UnityEvent の呼び出し先には `OnInteracted` を指定します。呼び出し先のメソッドは `public` で宣言し、`[ExternallyVisible]` を付ける必要があります。永続呼び出しが WASM ゲストに届く仕組みは [UnityEvent の参照先の付け替え](../../unity-events-rewiring.md) で確認できます。

ソースコードは [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs) で確認できます。

## 4. プレイヤーのテレポート [#4-teleport-player]

クリックをきっかけに、ローカルプレイヤーを指定した Transform にテレポートさせます。UdonSharp での実装は次のとおりです。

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

CVR WASM では次のメソッドをクリック時に呼び出します。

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

`Networking.LocalPlayer.TeleportTo(...)` の呼び出しを `LocalPlayer.CharacterController.TeleportTo(...)` に置き換えます。CVR の引数で指定するのは、移動の補間、地面への再スナップ、現在の速度の維持をそれぞれ行うかどうかです。スポーン時の向きを指定する引数はありません。「インタラクト時の非アクティブ化」と同じ手順で、`CVRInteractable` から呼び出すように設定します。

ソースコードは [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs) で確認できます。

## 5. プレイヤー一覧の取得 [#5-get-players]

インスタンス内のプレイヤー全員を列挙する例です。UdonSharp では次のように配列を用意します。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM では、取得した配列をそのまま使えます。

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

配列の用意と各要素の扱い方には、次の違いがあります。

| UdonSharp | CVR WASM |
| --- | --- |
| 呼び出し側で最大人数分の配列を確保 | `Player.GetAllPlayers()` が現在の人数分の新しい `Player[]` を返す |
| `.displayName` プロパティ | `.GetUsername()` メソッド |
| null の要素を手動で読み飛ばす | 空の要素はないが、念のために確認してもほとんど負荷はかからない |

ローカルプレイヤーを除いた一覧が必要な場合は、`Player.GetRemotePlayers()` を使います。

ソースコードは [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs) で確認できます。

## 6. ビヘイビアー間の通信 [#6-cross-behaviour-communication]

Udon の例で扱うのは、別のビヘイビアーのフィールドの読み取りとメソッドの呼び出し、全員への配信、オーナーだけへの送信です。WASM ではフィールドの読み取りとメソッドの呼び出しに通常の C# の構文を使い、配信と送信はネットワーク通信として明示的に記述します。CVR でオーナーに相当する送信先は、スクリプトが更新権限を持つプレイヤーとして選びます。

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` ／ `.SetProgramVariable(...)` | `other.publicBoolean`（両方のビヘイビアーが同じ WASM モジュールにあるので、フィールドに直接アクセス） |
| `SendCustomEvent("RunMethod")` ／ `other.SendCustomEvent(...)` | `RunMethod()` ／ `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` と１バイトのタグ |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

移植版では `CommsExample` と `AnotherExample` の 2 つのビヘイビアーを 1 つのファイルにまとめています。どちらも `Networking.OnReceiveMessage` を購読し、メッセージの先頭 1 バイトをタグとして処理を振り分けます。`CommsExample.DoStuff()` が `MSG_NETWORK_EVENT_STUFF` を配信すると、受信側の `NetworkEventStuff()` は `other.publicBoolean` を変更して `other.RunMethod()` を呼び出し、更新権限を持つプレイヤーに `MSG_DO_OWNER_STUFF` を送ります。CVR にはオブジェクトごとのオーナーがなく、現行のゲームビルドでは `Networking.GetInstanceOwner()` も実際のプレイヤーを返しません。そこで `GetAuthority()` は、どのクライアントでも同じプレイヤーが選ばれるよう、`Player.GetAllPlayers()` で取得した中からネットワーク ID が最も小さいプレイヤーを選びます。この方式の詳細は [ネットワーク通信](/wasm/networking#authority-patterns) で確認できます。

モジュールではリフレクションが既定で無効になっているため、名前でメソッドを探す処理は使えません。受信側でタグとメソッドの対応をコードに記述する必要があり、その分 Udon 版よりコードが長くなります。送信するメッセージは `BufferWriter` で組み立て、受信した側では `BufferReader` で読み取ります。

ソースコードは [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs) で確認できます。
