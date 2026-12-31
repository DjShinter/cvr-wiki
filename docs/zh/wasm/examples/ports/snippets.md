---
title: UdonSharp 代码片段移植对照
description: "VRChat 文档中的六个简短 UdonSharp 示例及其 CVR WASM 移植版，涵盖旋转立方体到跨脚本行为通信等用法。"
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

以下六段代码是学习 VRChat 世界脚本时常见的 UdonSharp 入门示例。每段都附有 CVR WASM 移植版以及移植时需要调整的地方。

## 1. 旋转立方体 [#1-spinning-cube]

立方体以每秒 90° 的速度绕 Y 轴旋转。这是最容易移植的示例，只需更换基类。UdonSharp 原版如下。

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

CVR WASM 版本如下。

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

将 `UdonSharpBehaviour` 换成 `WasmBehaviour`，并将类声明为 `partial`，因为 CCK 会在构建时生成该类的另一部分。

源码见 [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs)。

## 2. 玩家移动设置 [#2-player-settings]

这个示例现在几乎可以直接移植。VRChat 世界脚本调用 `SetJumpImpulse`、`SetWalkSpeed`、`SetRunSpeed` 和 `SetGravityStrength` 调整移动参数，这些方法均由 `VRCPlayerApi` 提供。CVR 通过 `LocalPlayer.CharacterController` 提供本地角色控制器，可调用 `SetJumpImpulse`、`SetMaxWalkSpeed` 和 `SetOverrideGravity`，但没有单独设置奔跑速度的方法。移植版还会在 `OnDestroy` 中重置控制器。UdonSharp 的调用方式如下，供对照。

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

CVR WASM 中最接近原版的写法如下。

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

`SetOverrideGravity` 接收 `int` 类型的对齐模式参数，`0` 表示 Auto，`1` 表示 Disabled，`2` 表示 Instantly，`3` 表示 Custom。最后一个参数是在 Custom 模式下使用的对齐速度。这些玩家移动设置适用于世界和道具脚本。玩法结束时调用 `LocalPlayer.CharacterController.Reset()`，恢复玩家的正常移动能力。

源码见 [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs)。

## 3. 点击交互 [#3-interact]

玩家点击游戏对象时，该对象会被停用。UdonSharp 写法如下。

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

CVR WASM 写法如下。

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

CVR 中没有可重写的 `Interact()` 方法。需要在对象上添加 CCK 的 `CVRInteractable`，为 `OnInteractDown` 动作配置 `MethodCall` 操作，将该操作的 UnityEvent 绑定到 `OnInteracted`。目标方法必须声明为 `public` 并标注 `[ExternallyVisible]`。[Unity 事件重新绑定](../../unity-events-rewiring.md)介绍了如何通过 Inspector 中的事件调用脚本方法。

源码见 [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs)。

## 4. 玩家传送 [#4-teleport-player]

点击后将本地玩家传送到指定 Transform 所在位置。UdonSharp 写法如下。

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

CVR WASM 写法如下。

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

将 `Networking.LocalPlayer.TeleportTo(...)` 替换为 `LocalPlayer.CharacterController.TeleportTo(...)`。CVR 的方法没有出生朝向参数，可以选择是否插值、重新贴合地面以及保留当前速度。参照点击交互示例，通过 `CVRInteractable` 绑定事件。

源码见 [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs)。

## 5. 实例玩家列表 [#5-get-players]

列出实例中的所有玩家。UdonSharp 写法如下。

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

CVR WASM 写法如下。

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

两种写法的区别如下。

| UdonSharp | CVR WASM |
| --- | --- |
| 调用方按人数上限分配数组 | `Player.GetAllPlayers()` 返回新建的 `Player[]`，长度与实际人数一致 |
| `.displayName` 属性 | `.GetUsername()` 方法 |
| 手动跳过空值 | 数组中没有空槽，但保留低开销的空值检查也无妨 |

如需列出本地玩家之外的所有玩家，使用 `Player.GetRemotePlayers()`。

源码见 [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs)。

## 6. 跨脚本行为通信 [#6-cross-behaviour-communication]

Udon 示例展示四种通信方式：读取其他脚本行为的字段、调用其方法、向所有玩家广播，以及向所有者发送消息（在 CVR 中由脚本选取权威端作为接收方）。在 WASM 中，前两种可直接采用普通 C# 写法，后两种仍需显式发送网络消息。

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean`（两个脚本行为位于同一 WASM 模块，直接访问字段即可） |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` 加上一个字节的消息标签 |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

移植版将两个脚本行为（`CommsExample`、`AnotherExample`）放在同一文件中。两者均订阅 `Networking.OnReceiveMessage`，根据消息首字节的标签选择处理方式。`CommsExample.DoStuff()` 广播 `MSG_NETWORK_EVENT_STUFF`，接收端通过 `NetworkEventStuff()` 修改 `other.publicBoolean`、调用 `other.RunMethod()`，再向权威端发送 `MSG_DO_OWNER_STUFF`。CVR 没有为每个对象分配所有者的机制，当前游戏版本的 `Networking.GetInstanceOwner()` 也不会返回有效玩家，因此 `GetAuthority()` 从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家，各客户端都会选中同一人（具体做法见[网络通信](/wasm/networking#authority-patterns)）。

这种写法比 Udon 版更繁琐，原因在于模块默认不支持反射。网络消息必须由脚本代码自行将单字节标签映射到对应方法。使用 `BufferWriter` 组装消息，使用 `BufferReader` 读取消息。

源码见 [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs)。

## 示例测试 [#testing-the-snippets]

每个示例都是世界脚本。将脚本添加到测试世界中的游戏对象上，配置所需的 `CVR Interactable` 或字段，然后在 CCK 构建工具中使用 Build & Test。旋转立方体、玩家移动设置、点击交互和传送示例可立即看到效果，玩家列表示例会写入游戏日志（参见[游戏日志](/logs/)）。跨脚本行为通信示例需要第二个客户端加入同一实例才能观察网络通信效果，因此需要上传世界。
