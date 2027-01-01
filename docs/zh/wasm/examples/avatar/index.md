---
title: avatar 上下文示例
description: "当前游戏版本中 avatar WASM 脚本的可用功能、运行限制及替代实现方式。"
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

avatar 脚本会在每个加载该 avatar 且允许其脚本运行的客户端上执行，佩戴者和观看者都可能运行脚本。默认情况下，观看者的 Scripts 内容过滤设置只允许自己或好友的 avatar 脚本运行，除非对该 avatar 设置了 Force Show（见[脚本的执行端](/wasm/runtime-lifecycle#who-runs-your-code)）。当前游戏版本中的 avatar 脚本功能十分有限，几乎所有涉及 Unity 对象的调用都会失败，即使目标是 avatar 自身的子对象。为 avatar 制作脚本功能前，先确认下节所述的限制。通常将脚本放在附着到 avatar 的道具上更为合适。

## 当前 avatar 脚本可用的接口 [#what-runs-on-an-avatar-today]

在当前游戏版本（public-scripting 27823568）中，游戏认为 avatar 脚本没有所有者，将所有对象（包括 avatar 自身的子对象）都视为其他内容的对象。因此，读写 Unity 对象的调用都会抛出异常。这包括 `transform.position`、`Time.time`、`GetComponent`、`GameObject.SetActive` 及几乎所有其他 Unity 成员，也包括 `Player.GetUsername`、`Player.GetUserId`、`LocalPlayer.Respawn` 和 `LocalPlayer.CharacterController` 的写入方法等 CVR 调用。异常消息会注明成员名称和原因，例如读取时可能出现 `requires Any owner context, this script runs as None.`，写入时可能出现 `requires Self scope, the target object is ExternalContent.`，游戏日志中也会记录同样的消息。

以下调用仍然可用：

| avatar 上可用的调用 | 说明 |
| --- | --- |
| `Debug.Log`、`Debug.LogWarning`、`Debug.LogError` | 写入游戏日志。 |
| `Avatar.GetCurrentAvatar()`、`Avatar.GetWearer()` 以及 `Player`、`Avatar`、`AvatarPoint`、`Prop` 和 `Portal` 的其他读取方法 | 包括 `Player.GetAllPlayers`、`GetRemotePlayers` 和 `GetNetworkId`，但不包括 `GetUsername` 和 `GetUserId`。 |
| `LocalPlayer.PlayerObject` 和 `LocalPlayer.CharacterController` 的读取方法 | 写入方法会抛出异常。 |
| 读取 `CVRInput` | 始终反映当前客户端玩家的输入。 |
| `Networking.SendMessage` 和 `Networking.OnReceiveMessage` | 可以执行，但有下文所述的限制。 |
| `WasmUtils.GetObjectContext()` | 返回 `Avatar`，该值在 CCK 构建脚本时确定。 |
| `WasmUtils.GetOwnerContext()` | 在各客户端上均返回 `None`，无法区分佩戴者和观看者。 |

要判断本地玩家是否为佩戴者，可比较 `Avatar.GetCurrentAvatar().GetWearer()` 与 `LocalPlayer.PlayerObject`。这两项调用均可在 avatar 上使用。

网络通信的用途也很有限。游戏无法将佩戴者客户端上的 avatar 副本与其他客户端上的副本识别为同一个对象，因此佩戴者的副本发出的消息无法送达其他副本，发往佩戴者副本的消息也无法送达。两个观看者客户端上的副本之间可以通信。副本的匹配方式见[网络通信](/wasm/networking/#batching-and-flushing)。

[类型参考](/wasm/api/types/) 的各个页面均标明了哪些成员可在 avatar 上运行。测试 avatar 脚本时，需要在游戏中实际验证，不能只依赖编辑器内的测试。

## avatar 脚本的设计用途 [#what-avatar-scripts-are-meant-to-do]

按 CCK 模块的设计说明，avatar 脚本可以区分佩戴者（`Self`）和观看者（`Other`），也可以修改自身 avatar 内的对象。当前游戏版本尚未向 avatar 脚本提供相应的上下文，因此涉及可见效果或网络同步的功能应放在道具上，avatar 脚本则仅使用上表中的调用。

## avatar 脚本的功能限制 [#what-avatar-scripts-cannot-do]

`FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World` 仅限世界使用，在 avatar 中虽然可以编译通过，但调用不会产生效果，只返回默认值。其他玩家客户端上的 avatar 副本不会触发 `OnWorldPermissionsChanged`；在当前游戏版本中，佩戴者客户端上的副本确实能收到玩家对世界权限的选择结果，但仍无法发起任何权限请求，也不能使用 `FileStorage`（见[世界权限](/wasm/world-permissions/#props-and-avatars)）。创建对象的调用（如 `Instantiate`、`AddComponent` 和 `new GameObject()`），以及 `Graphics`、`ComputeShader` 和 `Input` 等仅限世界的 Unity 类型也有同样的表现。其余涉及 Unity 对象的调用都会抛出前文所述的异常，因此 avatar 脚本应仅使用表中列出的调用。

avatar 没有可用的存储 API，因此状态只能保留到 avatar 卸载。`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause` 和 `OnGUI` 不会在任何脚本上触发（可监听的事件见[事件](/wasm/events/)）。

## 现有条件下的实现方式 [#working-with-these-limits]

简单的开关无需任何脚本，avatar 的 Advanced Settings 可以控制对象的显隐，游戏会向所有观看者同步状态。

涉及可见效果或网络同步的功能，适合放在通过 `CVR Attachment` 佩戴到 avatar 上的道具中。所有运行该道具脚本的客户端都能对道具自身的子对象调用 `SetActive`，`WasmUtils.GetOwnerContext()` 可以识别生成者，消息也能送达该脚本的各个副本。[avatar 配饰切换](/wasm/examples/avatar/accessory-toggle/) 示例就采用了这种方式。

如果仍需将脚本放在 avatar 上，需要考虑到每个允许脚本运行的客户端都会执行它。凡是只应执行一次的操作，都应先按上文的方法确认本地玩家是佩戴者，并且只有佩戴者客户端才应根据 `CVRInput` 执行操作，因为它在观看者客户端上反映的是观看者本人的输入。

## 测试 [#test-it]

上传 avatar（也可使用 CCK 的 Build & Test，此方式仅在本地客户端上加载 avatar），换上该 avatar，然后按[游戏日志](/logs/) 中的说明打开日志。每次调用失败都会留下一条异常记录。要检查观看者客户端的表现，需要用第二个客户端加入实例，因为脚本会在各客户端上分别运行。好友的客户端可以用来观察观看者的脚本副本，非好友的客户端则可用来检查大多数观看者的情况，在默认 Scripts 过滤设置下，它们根本没有脚本副本。

## 本节示例 [#example-in-this-section]

[avatar 配饰切换](/wasm/examples/avatar/accessory-toggle/) 演示了当前游戏版本中如何切换配饰：可设置无需脚本的 Advanced Settings 开关，也可在 avatar 上附着一个带脚本的道具，使允许该脚本运行的观看者看到同步的配饰状态。

## 相关文档 [#related]

脚本的访问规则见[权限与访问控制](/wasm/permissions/)，与其他客户端通信的方法见[网络通信](/wasm/networking/)，输入读写规则见 [CVR 输入](/wasm/api/cvr-input/)。
