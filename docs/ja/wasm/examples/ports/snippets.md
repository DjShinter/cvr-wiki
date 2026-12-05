---
title: UdonSharp のコード例の移植
description: "立方体の回転からビヘイビアー間の通信まで、VRChat のドキュメントにある６つの短い UdonSharp のコード例と、その CVR WASM 版を紹介します。"
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

VRChat のワールドスクリプトを学ぶときに最初によく目にする UdonSharp のコード例６つです。それぞれのオリジナルと CVR WASM 版を並べ、移植で変わる点を説明します。

## 1. 立方体の回転

立方体を Y 軸まわりに毎秒９０度回します。処理はそのままで、基底クラスの差し替えだけで済むので、この中で最も簡単に移植できます。UdonSharp のオリジナルは次のとおりです。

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

CVR WASM 版は次のとおりです。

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

`UdonSharpBehaviour` を `WasmBehaviour` に変更します。バインダーがクラス定義の残りの部分を生成するため、クラスには `partial` が必要です。

ソースコードは [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs) にあります。

## 2. プレイヤー設定

このコード例は現在、ほぼそのまま移植できます。VRChat のワールドスクリプトでは、`VRCPlayerApi` の `SetJumpImpulse`、`SetWalkSpeed`、`SetRunSpeed`、`SetGravityStrength` でプレイヤーの動作を調整します。CVR ではローカルプレイヤーのキャラクターコントローラーを `LocalPlayer.CharacterController` で取得し、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity` を使えます。走る速さを個別に設定するセッターはありません。また、移植版では `OnDestroy` でコントローラーをリセットします。UdonSharp での呼び出し方は次のとおりです。

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM で最も近い処理は次のとおりです。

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

`SetOverrideGravity` には姿勢を重力に合わせるモードを `int` で渡します。ゲーム側の `GravitySystem.PlayerAlignmentMode` の値は `Auto`（０）、`Disabled`（１）、`Instantly`（２）、`Custom`（３）です。

ソースコードは [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs) にあります。

## 3. インタラクト

GameObject をクリックすると、そのオブジェクトが非アクティブになります。UdonSharp では次のように書きます。

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM では次のように書きます。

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

CVR にはオーバーライドできる `Interact()` がありません。オブジェクトに CCK の `CVRInteractable` を追加し、`OnInteractDown` アクションに `MethodCall` 操作を設定してください。その UnityEvent の呼び出し先を `OnInteracted` にし、メソッドは `public` にして `[ExternallyVisible]` を付けます。永続呼び出しが WASM ゲストに届く仕組みは [UnityEvent の接続の書き換え](../../unity-events-rewiring.md) で説明します。

ソースコードは [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs) にあります。

## 4. プレイヤーのテレポート

クリックすると、ローカルプレイヤーを指定の Transform にテレポートさせます。UdonSharp では次のように書きます。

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

`Networking.LocalPlayer.TeleportTo(...)` を `LocalPlayer.CharacterController.TeleportTo(...)` に置き換えます。CVR にはスポーン時の向きを指定する引数がありません。移動を補間するか、地面にスナップし直すか、現在の速度を維持するかを指定できます。「インタラクト」の例と同じように、`CVRInteractable` から呼び出すように設定してください。

ソースコードは [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs) にあります。

## 5. プレイヤーの取得

インスタンスにいる全員を一覧にします。UdonSharp では次のように書きます。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM では次のように書きます。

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

違いは次のとおりです。

| UdonSharp | CVR WASM |
| --- | --- |
| 呼び出し側で最大人数分の配列を確保 | `Player.GetAllPlayers()` が現在の人数分の新しい `Player[]` を返す |
| `.displayName` プロパティ | `.GetUsername()` メソッド |
| null の要素を手動で読み飛ばす | 空の要素はないが、念のために確認してもほとんど負荷はかからない |

自分以外の全員を取得するには、`Player.GetRemotePlayers()` を使ってください。

ソースコードは [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs) にあります。

## 6. ビヘイビアー間の通信

Udon の例では、別のビヘイビアーのフィールドを読み取る、そのメソッドを呼ぶ、全員に配信する、オーナーにだけ送るという４つの処理を扱います。CVR では、オーナーの役割を担う更新権限を持つプレイヤーをスクリプトで選びます。WASM では最初の２つを通常の C# で書けます。残りの２つはスクリプトで明示的に通信処理を書きます。

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` ／ `.SetProgramVariable(...)` | `other.publicBoolean`（両方のビヘイビアーが同じ WASM モジュールにあるので、フィールドに直接アクセス） |
| `SendCustomEvent("RunMethod")` ／ `other.SendCustomEvent(...)` | `RunMethod()` ／ `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` と１バイトのタグ |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

移植版では２つのビヘイビアー（`CommsExample` と `AnotherExample`）を１つのファイルにまとめています。それぞれが `Networking.OnReceiveMessage` を購読し、先頭の１バイトのタグで処理を振り分けます。`CommsExample.DoStuff()` が `MSG_NETWORK_EVENT_STUFF` を配信し、受信すると `NetworkEventStuff()` が `other.publicBoolean` を変更して `other.RunMethod()` を呼び出し、更新権限を持つプレイヤーに `MSG_DO_OWNER_STUFF` を送ります。CVR にはオブジェクトごとのオーナーがなく、現行のゲームビルドでは `Networking.GetInstanceOwner()` から実際のプレイヤーを取得できません。そのため、`GetAuthority()` は `Player.GetAllPlayers()` からネットワーク ID が最も小さいプレイヤーを選びます。どのクライアントでも同じプレイヤーが選ばれます（詳しくは [ネットワーク通信](/wasm/networking#authority-patterns) を参照）。

Udon 版よりコードは長くなりますが、この振り分け処理が必要です。モジュールでは既定でリフレクションが無効なので、名前でメソッドを探す代わりに、タグに対応するメソッドをスクリプトで決めます。メッセージの書き込みには `BufferWriter`、読み取りには `BufferReader` を使います。

ソースコードは [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs) にあります。
