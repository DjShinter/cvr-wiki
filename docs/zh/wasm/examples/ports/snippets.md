---
title: UdonSharp 代码片段移植对照
description: "对照 VRChat 文档中的六段 UdonSharp 示例与相应的 CVR WASM 写法，涵盖旋转立方体、跨脚本行为通信等常见用法。"
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

这六段代码是 VRChat 世界脚本入门时常见的 UdonSharp 示例。每个示例都将原版与 CVR WASM 移植版对照，说明移植时要调整哪些写法。

## 1. 旋转立方体 [#1-spinning-cube]

立方体以每秒 90 度的速度绕 Y 轴旋转。这是六个示例中最容易移植的一个，旋转逻辑可以直接沿用，只需替换基类。以下是 UdonSharp 原版。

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

CVR WASM 移植版沿用相同的旋转逻辑。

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

将基类从 `UdonSharpBehaviour` 换成 `WasmBehaviour`，并将类声明为 `partial`，以便和绑定层生成的另一部分合并。

移植版源码见 [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs)。

## 2. 玩家移动设置 [#2-player-settings]

这个示例现在几乎可以原样移植。VRChat 世界脚本调用 `SetJumpImpulse`、`SetWalkSpeed`、`SetRunSpeed` 和 `SetGravityStrength` 来调整玩家的跳跃、移动和重力设置，这四个方法都由 `VRCPlayerApi` 提供。CVR 通过 `LocalPlayer.CharacterController` 提供对本地角色控制器的访问，可调用 `SetJumpImpulse`、`SetMaxWalkSpeed` 和 `SetOverrideGravity`，但无法单独设置奔跑速度。移植版还会在 `OnDestroy` 中重置控制器。以下代码供对照，展示了 UdonSharp 的调用方式。

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

以下是 CVR WASM 中最接近原版的实现。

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

`SetOverrideGravity` 的重力对齐模式参数类型为 `int`，对应游戏中 `GravitySystem.PlayerAlignmentMode` 的四个取值，分别为 `Auto`（0）、`Disabled`（1）、`Instantly`（2）和 `Custom`（3）。

移植版源码见 [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs)。

## 3. 点击交互 [#3-interact]

此示例在玩家点击游戏对象时将其停用。以下是 UdonSharp 写法。

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

在 CVR WASM 中，由以下方法停用对象。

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

CVR 没有可重写的 `Interact()`，因此需要在对象上添加 CCK 的 `CVRInteractable`，为 `OnInteractDown` 动作配置 `MethodCall` 操作，再将该操作的 UnityEvent 绑定到 `OnInteracted`。作为 UnityEvent 的调用目标，该方法必须声明为 `public` 并标注 `[ExternallyVisible]`。持久化调用如何进入 WASM 模块，详见[Unity 事件重新绑定](../../unity-events-rewiring.md)。

移植版源码见 [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs)。

## 4. 玩家传送 [#4-teleport-player]

玩家点击后，脚本会按指定 Transform 的位置和朝向传送本地玩家。以下是 UdonSharp 实现。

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

CVR WASM 通过以下方法执行传送。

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

将 `Networking.LocalPlayer.TeleportTo(...)` 替换为 `LocalPlayer.CharacterController.TeleportTo(...)`。CVR 的传送方法不接收出生朝向模式参数，可以分别设置是否插值、是否重新贴合地面以及是否保留当前速度。沿用上一节的交互配置，通过 `CVRInteractable` 绑定点击事件。

移植版源码见 [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs)。

## 5. 实例玩家列表 [#5-get-players]

此示例会枚举当前实例中的所有玩家。UdonSharp 中的写法如下。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM 中，获取列表后即可遍历玩家。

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

两种 API 在数组分配、取名方式和空值处理上有所区别。

| UdonSharp | CVR WASM |
| --- | --- |
| 调用方按实例的人数上限预先分配数组 | `Player.GetAllPlayers()` 返回新建的 `Player[]`，数组长度与实际人数一致 |
| 读取 `.displayName` 属性 | 调用 `.GetUsername()` 方法 |
| 遍历时显式跳过空值 | 返回的数组没有空槽，保留空值检查的成本也很低 |

仅需列出远端玩家时，调用 `Player.GetRemotePlayers()` 即可排除本地玩家。

移植版源码见 [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs)。

## 6. 跨脚本行为通信 [#6-cross-behaviour-communication]

Udon 示例展示了四种通信方式，分别是读取另一个脚本行为的字段、调用其方法、向所有玩家广播，以及仅向所有者发送。在 CVR 中，最后一种方式的接收方是脚本选出的权威端。字段读取和方法调用可以直接使用普通的 C# 语法，后两种则仍需显式发送网络消息。

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean`（两个脚本行为同属一个 WASM 模块，可以直接访问字段） |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | 调用 `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)`，载荷中带一个字节的消息标签 |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

移植版在同一个文件里定义了两个脚本行为（`CommsExample`、`AnotherExample`）。两者都订阅 `Networking.OnReceiveMessage`，收到消息后都根据首字节的消息标签选择处理方法。`CommsExample.DoStuff()` 广播 `MSG_NETWORK_EVENT_STUFF`，接收端随后通过 `NetworkEventStuff()` 修改 `other.publicBoolean`、调用 `other.RunMethod()`，再向权威端发送 `MSG_DO_OWNER_STUFF`。CVR 没有为每个对象指定所有者的机制，当前游戏版本的 `Networking.GetInstanceOwner()` 也不会返回有效玩家，所以 `GetAuthority()` 会从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家作为权威端，各客户端由此选中同一人。此做法详见[网络通信](/wasm/networking#authority-patterns)。

WASM 模块默认关闭反射，无法按方法名查找，所以脚本必须自行将单字节的消息标签映射到相应的方法，代码也就比 Udon 版多一些。发送端用 `BufferWriter` 组装消息，接收端用 `BufferReader` 读取消息。

移植版源码见 [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs)。
