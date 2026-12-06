---
title: 世界脚本示例
description: "介绍世界 WASM 脚本在道具脚本的基础上增加的功能和仍受限制的操作，并汇总游戏示例。"
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

世界脚本可使用全部绑定，包括道具脚本可用的接口、需授权的 `FileStorage`、`WorldPermissions`、`WorldSettings`、`World`，以及仅对世界开放的 Unity 类型。只要目标对象属于已加载的世界场景，修改该对象时就能通过作用域检查。大多数游戏适合在世界中实现，因为它们需要持久化存储，也需要由权威端管理共享状态。

## 世界脚本的可用功能 [#what-world-scripts-can-do]

除了道具脚本的全部功能，世界脚本还可通过 `LocalPlayer.CharacterController` 移动本地玩家或调整移动设置，可以调用 `TeleportTo`、`SetPosition`、`SetVelocity`、`AddForce`、`LaunchCharacter`、`SetImmobilized`、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity` 和 `IgnoreCollision` 等方法。需要让本地玩家重生时，可调用 `LocalPlayer.Respawn()`。

通过 `FileStorage` 可按世界保存数据，使用该接口需要 `FileStorageApiAllowed`，在当前游戏版本中创建文件还需要 `FileStorageReadRawFiles`。脚本可调用 `WorldPermissions.Request(...)`，向用户申请访问身份信息、发起 HTTP 请求或使用存储的权限。`WorldSettings.SetPropVisibility` 和 `WorldSettings.SetPlayerVisibility` 已可使用，而 CCK 存根中的其他 `WorldSettings` 方法（`SetPropUsability`、`SetPenVisibility`、`SetPenUsability`）尚无宿主绑定，调用后不会生效。脚本还可以读取 `World.GetCurrentWorld().Name` 和 `ContentId`。

世界场景中的 Transform 属于 `Self` 作用域，世界脚本可读取和修改这些 Transform，也能用 `Portal.SetPosition` 和 `SetRotation` 调整传送门的位置与朝向。可用接口还包括 `Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader` 和 `RenderParams`。

要用 `CVRInput.Set*` 写入输入值，应在 `OnInputReady()` 方法内调用。世界虚拟机会在该事件结束后立即将输入值写回游戏，未定义该方法时则不会写回。

## 世界脚本的限制 [#what-world-scripts-still-cannot-do]

远端 avatar 属于外部内容，因此修改其层级中的对象无法通过作用域检查。客户端也只能移动本地玩家。需要让另一名玩家移动时，应向对方发送消息，由对方的客户端执行移动。

世界脚本不能创建传送门或生成道具，文件系统和网络也只能通过 `FileStorage`、`Networking` 或 HTTP 权限开放的接口访问。由于 `[DefaultExecutionOrder]` 只对同一虚拟机内的脚本行为排序，脚本相对于 Unity 或 CVR 系统的执行顺序也无法借此调整。

## 常用实现方式 [#patterns-that-work]

在 `Start` 中发起一次权限请求，随后通过 `OnWorldPermissionsChanged` 重新检查授权状态。

分数、回合或游戏阶段等共享状态应由担任权威端的一名玩家统一管理。当前游戏版本的 `Networking.GetInstanceOwner()` 不会返回有效玩家，可让每个客户端从 `Player.GetAllPlayers()` 的结果中选择网络 ID 最小的玩家，从而在各端选出同一人。示例辅助方法见[网络通信](/wasm/networking#authority-patterns)。无论权威端是按此规则选出还是由脚本指定，每次收到消息都要核对发送者是否为预期的权威端。用 `BufferWriter` 打包消息、用 `BufferReader` 读取。采用一个字节的消息标签和少量基本类型的值，比 JSON 占用的空间更小，编码结果也更确定。

由于 `FileStorage.WriteFile` 每次都会重写整个文件，应在需要记录进度的事件发生时保存，或用防抖计时器合并短时间内的多次保存请求，避免每帧写入。HUD 也应只在状态变化时更新 TMP 文本。玩法结束后，调用 `LocalPlayer.CharacterController.Reset()` 或 `ResetOverrideGravity()` 恢复本地玩家的设置。

## 常见错误 [#common-mistakes]

避免在每帧执行开销没有上限的操作，例如搜索玩家列表或创建临时对象。宿主每次调用模块都有 epoch 时间预算，当前游戏版本中的世界虚拟机为 50 毫秒。用完预算便会触发 WASM 陷阱，控制执行开销的方法见[性能](/wasm/performance/)。

运行时不会分发 `OnApplicationQuit` 等禁用事件，Unity 的 `[RuntimeInitializeOnLoadMethod]` 也不会运行脚本代码。应改用 `Start` 或 CCK 的 `[WasmRuntimeInitializeOnLoadMethod]`。

`Time.time` 会随场景重置，不能作为实际时间使用，因此跨会话计时应使用 `DateTimeOffset.UtcNow`。

## 游戏示例 [#included-in-this-book]

| 游戏 | 演示内容 |
|---------|---------------|
| [点击游戏](/wasm/examples/world/clicker/) | 点击同一个按钮累积计数，达到各个阈值后解锁相应对象。 |
| [放置游戏](/wasm/examples/world/idle/) | 资源随时间累积，离线进度在玩家返回时补算。 |
| [视觉小说](/wasm/examples/world/visual-novel/) | 使用分支树组织对话，并逐字显示对话文本。 |
| [回合制游戏](/wasm/examples/world/turn-based/) | 两名玩家在棋盘上对弈，每次落子均由同一个权威端验证。 |
| [角色扮演游戏](/wasm/examples/world/rpg/) | 在单人游戏中管理角色属性、升级、保存和加载进度。 |
| [联网角色扮演游戏](/wasm/examples/world/networked-rpg/) | 在多人游戏中，由同一个权威端管理队伍。 |

## 相关文档 [#related]

脚本的访问模型见[权限](/wasm/permissions/)，需由用户授权的功能见[世界权限](/wasm/world-permissions/)。保存游戏数据可参考[文件存储](/wasm/file-storage/)，跨客户端收发消息可参考[网络通信](/wasm/networking/)。
