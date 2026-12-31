---
title: 世界脚本示例
description: "介绍世界 WASM 脚本相比道具脚本增加的功能和仍受限制的操作，并汇总各个游戏示例。"
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

世界脚本的功能最丰富。除了道具脚本的全部功能，还能使用 `FileStorage`（需玩家授权）、`WorldPermissions`、`WorldSettings`，在运行时创建对象，使用仅对世界开放的 Unity 类型，并修改世界自身场景中的任意对象。大多数游戏适合在世界中实现，因为它们需要保存进度，并让所有玩家共享状态。

## 世界脚本的可用功能 [#what-world-scripts-can-do]

世界脚本具备道具脚本的全部功能，包括通过 `LocalPlayer.CharacterController` 移动本地玩家和调整移动设置（`TeleportTo`、`SetPosition`、`SetVelocity`、`AddForce`、`LaunchCharacter`、`SetImmobilized`、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity`、`IgnoreCollision` 等），通过 `LocalPlayer.Respawn()` 使本地玩家重生，以及通过 `Portal.SetPosition` 和 `SetRotation` 调整传送门的位置和旋转。以下是仅供世界脚本使用的功能。

使用 `FileStorage` 可按玩家和世界分别保存数据。玩家必须授予 `FileStorageApiAllowed`，当前游戏版本中还必须授予 `FileStorageReadRawFiles` 才能创建新文件。`WorldPermissions.Request(...)` 向玩家申请访问用户身份信息、文件存储或 HTTPS 的权限，`OnWorldPermissionsChanged` 则通知脚本玩家的选择。`WorldSettings.SetPropVisibility` 和 `WorldSettings.SetPlayerVisibility` 可以正常使用。CCK 中的 `WorldSettings` 仅在注释中包含 `SetPropUsability`、`SetPenVisibility` 和 `SetPenUsability`，因此 Unity 和脚本模块中都不存在这些方法，调用它们的脚本无法编译。`World.GetCurrentWorld()` 虽然存在，但在当前游戏版本中会抛出异常（游戏日志显示 `NotImplementedException`），`Name` 和 `ContentId` 也一样。

世界脚本可以读取和修改世界场景中的任意对象，通过 `Instantiate`、`AddComponent`、`new GameObject()` 和 `new Material(...)` 创建对象，并使用 `Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader` 和 `RenderParams`。

世界脚本还可以修改玩家的输入。在名为 `OnInputReady()` 的方法中，通过 `CVRInput.Set*` 设置的值会替换玩家该帧的输入。在 `OnInputReady` 之外，以及在道具和 avatar 中写入的值均不会生效。

## 世界脚本的限制 [#what-world-scripts-still-cannot-do]

即使道具或 avatar 位于世界中，世界脚本也不能修改它们，因为它们属于其他人的内容。写入时会抛出异常，提示目标不属于脚本所在的内容。移除道具是例外。`prop.Destroy()` 会删除本地玩家生成的道具。对于其他玩家生成的道具，则只在当前客户端隐藏，效果与在菜单中选择 Hide 相同。世界脚本在每个客户端上运行，因此在所有客户端调用该方法就能为所有玩家移除道具（[CVR API](/wasm/api/cvr-bindings/#prop)）。世界脚本也不能移动其他玩家。每个客户端只能移动本地玩家，因此需要发送消息，让目标玩家的客户端执行移动。

世界脚本不能创建传送门或生成道具，也不能通过 `FileStorage` 和 `Networking` 以外的途径访问文件系统或网络。世界权限中虽有 HTTPS Requests，但当前 CCK 模块没有供脚本发起此类请求的 API。`[DefaultExecutionOrder]` 可以通过构建，但在当前 CCK 中无效，既不能排列各个脚本的执行顺序，也不能控制其他代码的执行顺序。需要保证顺序时，由一个脚本调用另一个脚本。

## 常用实现方式 [#patterns-that-work]

在 `Start` 中发起一次权限请求，并在 `OnWorldPermissionsChanged` 中处理授权结果。世界加载时，该事件会带着已保存的选择触发，之后每次玩家应用新的选择时也会触发。

分数、回合和游戏阶段等共享状态应交由一名玩家担任权威端统一管理。当前游戏版本中的 `Networking.GetInstanceOwner()` 无法用于选取权威端，因为它不会返回实际玩家。为此，各客户端都从 `Player.GetAllPlayers()` 的结果中选出网络 ID 最小的玩家，保证各端选中同一人（辅助方法见[网络通信](/wasm/networking#authority-patterns)）。每次收到消息时都要核对发送者是否为预期的权威端。使用 `BufferWriter` 打包消息，并通过 `BufferReader` 读取。一个字节的消息标签加上少量数值，比 JSON 占用的空间更小，数据布局也更易预测。

`FileStorage.WriteFile` 会重写整个文件，因此应在需要记录进度的事件发生时保存，或定时保存，切勿每帧写入。HUD 也是如此，只在状态变化时更新文本。玩法结束时，调用 `LocalPlayer.CharacterController.Reset()` 或 `ResetOverrideGravity()` 恢复对玩家设置的修改。

## 常见错误 [#common-mistakes]

避免在单次事件中执行开销没有上限的操作，例如每帧搜索很长的玩家列表或创建大型临时对象。每次调用脚本都有时间预算，在世界中为 10 到 200 毫秒。执行超时的调用会被终止，并在游戏日志中记录错误。具体数值见[限制](/wasm/limits/)，控制开销的方法见[性能](/wasm/performance/)。

`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause` 和 `OnGUI` 都不会被调用。脚本无法使用 Unity 的 `[RuntimeInitializeOnLoadMethod]` 和 CCK 的 `[WasmRuntimeInitializeOnLoadMethod]`，使用它们无法通过构建，因此初始化代码应放在 `Awake` 或 `Start` 中。

`Time.time` 记录游戏启动以来经过的秒数，因此不适合跨会话计时或比较不同客户端的时间。使用 `DateTimeOffset.UtcNow`，脚本可通过它获取真实的 UTC 时间。

## 世界脚本测试 [#testing-world-scripts]

在 CCK 的构建窗口中使用 Build & Test 会在本地客户端加载世界，可测试单人玩法逻辑、存档和权限提示。测试联网功能时，需上传世界，并从第二个客户端（另一名玩家或另一个账号）加入同一实例。要重置某个世界的存档和权限选择，按[05：文件存储记事本](../05-file-storage-notepad.md)中的说明删除该世界在 `%LOCALAPPDATA%\ChilloutVR\WorldData\` 下的文件夹。Build & Test 使用独立的世界 ID，因此对应的文件夹与已上传世界的文件夹不同。

## 本节示例 [#examples-in-this-section]

| 示例 | 演示内容 |
|---------|---------------|
| [点击游戏](/wasm/examples/world/clicker/) | 通过单个按钮累积计数，并按阈值解锁内容。 |
| [放置游戏](/wasm/examples/world/idle/) | 随时间产出资源，包括离线进度。 |
| [视觉小说](/wasm/examples/world/visual-novel/) | 组织树状分支对话并逐字显示文本。 |
| [回合制游戏](/wasm/examples/world/turn-based/) | 双人棋盘游戏，由一个权威端验证每次落子。 |
| [角色扮演游戏](/wasm/examples/world/rpg/) | 单人游戏中的角色属性、升级、保存与加载。 |
| [联网角色扮演游戏](/wasm/examples/world/networked-rpg/) | 由一个权威端管理队伍的多人版本。 |

## 相关文档 [#related]

脚本的访问模型见[权限](/wasm/permissions/)，玩家的授权选项见[世界权限](/wasm/world-permissions/)。保存数据可参考[文件存储](/wasm/file-storage/)，客户端之间的消息收发可参考[网络通信](/wasm/networking/)。
