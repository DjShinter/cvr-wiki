---
title: UdonSharp 代码片段移植示例
description: "将 VRChat 文档中的六个 UdonSharp 短例子与对应的 CVR WASM 移植版并排展示，涵盖从旋转立方体到跨脚本行为通信的常见写法。"
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

这里收录了学习 VRChat 世界脚本时常见的六段 UdonSharp 代码。每段都附有对应的 CVR WASM 移植版，并说明改了哪些地方。

## 1. 旋转立方体

立方体绕 Y 轴以每秒 90 度的速度旋转。这个例子只需更换基类，是这组里最容易移植的。UdonSharp 原版如下。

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

对应的 CVR WASM 写法如下。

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

将 `UdonSharpBehaviour` 换成 `WasmBehaviour`。类必须声明为 `partial`，因为绑定层会生成这个类的另一部分。

源码见 [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs)。

## 2. 玩家设置

这个例子现在几乎可以直接移植。VRChat 世界脚本通过 `SetJumpImpulse`、`SetWalkSpeed`、`SetRunSpeed` 和 `SetGravityStrength` 调整玩家设置，这些方法都在 `VRCPlayerApi` 上。CVR 通过 `LocalPlayer.CharacterController` 开放本地角色控制器，提供 `SetJumpImpulse`、`SetMaxWalkSpeed` 和 `SetOverrideGravity`，但没有单独设置奔跑速度的方法。移植版还会在 `OnDestroy` 中重置控制器。UdonSharp 的调用如下。

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM 中最接近的写法如下。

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

`SetOverrideGravity` 接收一个 `int` 作为对齐模式。游戏中的 `GravitySystem.PlayerAlignmentMode` 取值为 `Auto`（0）、`Disabled`（1）、`Instantly`（2）和 `Custom`（3）。

源码见 [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs)。

## 3. 交互

点击 GameObject 会将它停用。UdonSharp 写法如下。

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

对应的 CVR WASM 写法如下。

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

CVR 不提供 `Interact()` 重写方法。把 CCK 的 `CVRInteractable` 加到对象上，配置 `OnInteractDown` 动作和 `MethodCall` 操作，再将该操作的 UnityEvent 指向 `OnInteracted`。这个方法必须声明为 `public` 并标注 `[ExternallyVisible]`。[Unity 事件重新绑定](../../unity-events-rewiring.md) 介绍了持久化调用如何传到 WASM 模块。

源码见 [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs)。

## 4. 传送玩家

点击后，将本地玩家传送到指定的 Transform。UdonSharp 写法如下。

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

对应的 CVR WASM 写法如下。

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

将 `Networking.LocalPlayer.TeleportTo(...)` 换成 `LocalPlayer.CharacterController.TeleportTo(...)`。CVR 没有用于指定生成朝向的参数，你可以选择是否插值、是否重新贴合地面，以及是否保留当前速度。和交互示例一样，通过 `CVRInteractable` 接入。

源码见 [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs)。

## 5. 获取玩家

这个例子会列出实例中的所有玩家。UdonSharp 写法如下。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

对应的 CVR WASM 写法如下。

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

两种写法的差异见下表。

| UdonSharp | CVR WASM |
| --- | --- |
| 调用方按人数上限分配数组 | `Player.GetAllPlayers()` 返回一个新建的 `Player[]`，长度刚好等于实际人数 |
| `.displayName` 属性 | `.GetUsername()` 方法 |
| 手动跳过空值 | 数组没有空槽，保留一次空值检查的开销也很小 |

如果你只想获取其他玩家，使用 `Player.GetRemotePlayers()`。

源码见 [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs)。

## 6. 跨脚本行为通信

Udon 示例展示了四种写法：读取另一个脚本行为的字段、调用它的方法、向所有人广播，以及只向所有者发送消息。在 CVR 中，由你的脚本选出权威端来承担最后一种角色。前两种在 WASM 中用普通 C# 写法即可，网络消息仍需显式发送。

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean`（直接访问字段，两个脚本行为在同一个 WASM 模块中） |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` 加一个消息标签字节 |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

移植版把两个脚本行为（`CommsExample`、`AnotherExample`）放在同一个文件里。两者都订阅 `Networking.OnReceiveMessage`，根据消息开头的标签字节分发。`CommsExample.DoStuff()` 广播 `MSG_NETWORK_EVENT_STUFF`。收到后，`NetworkEventStuff()` 修改 `other.publicBoolean`，调用 `other.RunMethod()`，再向权威端发送 `MSG_DO_OWNER_STUFF`。CVR 没有逐对象的所有者，当前游戏版本中的 `Networking.GetInstanceOwner()` 也不会返回有效玩家。因此，`GetAuthority()` 从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家，各客户端都会选中同一人。详见 [网络通信](/wasm/networking#authority-patterns)。

这种必要的分发逻辑让移植版比 Udon 版多了一些代码。模块默认关闭反射，所以你需要在自己的代码里把消息标签字节映射到相应的方法。用 `BufferWriter` 组装消息，用 `BufferReader` 读取消息。

源码见 [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs)。
