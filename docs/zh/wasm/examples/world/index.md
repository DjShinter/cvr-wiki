---
title: 世界上下文示例
description: "介绍世界中的 WASM 脚本比道具脚本多了哪些能力、还有哪些限制，并列出所有游戏示例。"
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

世界脚本可以使用完整的绑定集合。除了道具可用的接口，还包括 `FileStorage`（需要权限）、`WorldPermissions`、`WorldSettings`、`World` 以及世界专用的 Unity 类型。只要目标对象属于已加载的世界场景，对它的写入就能通过作用域检查。大多数游戏适合放在世界中，因为它们需要持久化存储，以及由权威端管理的共享状态。

## 世界脚本能做什么

世界脚本可以做道具脚本能做的所有事，还可以通过 `LocalPlayer.CharacterController` 移动本地玩家并调整移动参数，例如使用 `TeleportTo`、`SetPosition`、`SetVelocity`、`AddForce`、`LaunchCharacter`、`SetImmobilized`、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity` 和 `IgnoreCollision` 等方法。调用 `LocalPlayer.Respawn()` 可以让玩家重生。

用 `FileStorage` 按世界保存数据。它需要 `FileStorageApiAllowed`，在当前游戏版本中创建文件还需要 `FileStorageReadRawFiles`。用 `WorldPermissions.Request(...)` 向用户请求访问身份信息、使用 HTTP 或使用存储的权限。`WorldSettings.SetPropVisibility` 和 `WorldSettings.SetPlayerVisibility` 可以使用。CCK 存根里的其他 `WorldSettings` 方法（`SetPropUsability`、`SetPenVisibility`、`SetPenUsability`）尚无宿主绑定，调用后不会产生效果。世界脚本也可以读取 `World.GetCurrentWorld().Name` 和 `ContentId`。

你可以读写世界场景中的 Transform（作用域为 `Self`），使用 `Portal.SetPosition` 和 `SetRotation` 调整传送门的位置和朝向，也可以使用 `Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader` 和 `RenderParams`。

用 `CVRInput.Set*` 写入输入时，把调用放在 `OnInputReady()` 方法里。世界虚拟机会在该事件结束后立即把输入值写回游戏。如果没有这个方法，就不会写回。

## 世界脚本的限制

远端角色属于外部内容，修改其层级中的对象无法通过作用域检查。每个客户端也只能移动自己的本地玩家。要让另一名玩家移动，给对方发消息，由对方客户端移动其本地玩家。

世界脚本无法创建传送门或生成道具。访问文件系统和网络也只能通过 `FileStorage`、`Networking` 及 HTTP 权限允许的接口。`[DefaultExecutionOrder]` 只控制同一个虚拟机内脚本行为的执行顺序，所以你无法通过它改变脚本相对于 Unity 或 CVR 系统的执行顺序。

## 常用写法

在 `Start` 中请求一次权限，再在 `OnWorldPermissionsChanged` 中重新检查。

分数、回合或游戏阶段等共享状态应由一名玩家担任权威端。当前游戏版本中的 `Networking.GetInstanceOwner()` 不会返回有效玩家，因此让每个客户端从 `Player.GetAllPlayers()` 中选出网络 ID 最小的玩家，各端就能选中同一人。辅助方法见[网络通信](/wasm/networking#authority-patterns)。收到消息时，每次都要确认发送者是预期的权威端，可以是按上述规则选出的玩家，也可以是你指定的某位玩家。用 `BufferWriter` 打包消息，用 `BufferReader` 读取。一个字节的消息标签加几个基本类型的值，比 JSON 更紧凑，编码结果也更可控。

`FileStorage.WriteFile` 会重写整个文件。只在需要记录进度的事件发生时保存，或用防抖计时器合并短时间内的多次保存，避免每帧都写。HUD 也一样，只在状态变化时更新 TMP 文本。玩法结束后，用 `LocalPlayer.CharacterController.Reset()` 或 `ResetOverrideGravity()` 撤销对玩家设置的修改。

## 常见错误

避免每帧执行开销无上限的工作，例如搜索玩家列表或创建临时对象。宿主每次调用模块都受 epoch 时间预算限制（当前游戏版本中，世界虚拟机为 50 毫秒）。一旦超时，虚拟机就会触发 WASM 陷阱。如何控制开销见[性能](/wasm/performance/)。

`OnApplicationQuit` 和其他禁用事件不会分发，Unity 的 `[RuntimeInitializeOnLoadMethod]` 也不会执行你的代码。使用 `Start` 或 CCK 的 `[WasmRuntimeInitializeOnLoadMethod]`。

`Time.time` 会随场景重置，无法用来读取实际时间。跨会话计时请用 `DateTimeOffset.UtcNow`。

## 本节示例

| 示例 | 演示内容 |
|---------|---------------|
| [点击游戏](/wasm/examples/world/clicker/) | 通过单个按钮累计计数，达到阈值时解锁对象。 |
| [放置游戏](/wasm/examples/world/idle/) | 随时间生成资源，并补算离线进度。 |
| [视觉小说](/wasm/examples/world/visual-novel/) | 对话分支树与逐字显示。 |
| [回合制游戏](/wasm/examples/world/turn-based/) | 双人棋盘游戏，由一个权威端验证每一步。 |
| [角色扮演游戏](/wasm/examples/world/rpg/) | 单人角色属性、升级和存读档。 |
| [联网角色扮演游戏](/wasm/examples/world/networked-rpg/) | 多人版，由一个权威端管理队伍。 |

## 相关文档

[权限](/wasm/permissions/)介绍了访问模型，[世界权限](/wasm/world-permissions/)列出了需要用户授权的功能。存档见[文件存储](/wasm/file-storage/)，跨客户端收发消息见[网络通信](/wasm/networking/)。
