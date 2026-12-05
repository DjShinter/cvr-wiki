---
title: 角色上下文示例
description: "了解当前游戏版本中角色上的 WASM 脚本可以做什么、有哪些限制，以及遇到限制时可以怎么做。"
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

只要客户端加载了角色，就会运行角色脚本，佩戴者和观看者的客户端都一样。角色模块与道具模块共用一套绑定，因此 `FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World` 在其中都是空存根。当前游戏版本中，角色根对象也没有脚本上下文，因此每个执行访问检查的调用都会抛出异常。给角色写脚本之前，先看下一节。

## 4.0.3-Preview.2-WASM 中的现状

在当前游戏版本中，`CVRScriptContext` 只为 `CVRSpawnable`（道具）和 `CVRWorld`（世界）的根对象分配上下文。角色根对象（`CVRAvatar`）的对象上下文和所有者上下文都是 `None`。`None` 无法满足任何所有者要求，包括 `Any`，所以每个执行访问检查的绑定都会抛出 `WasmAccessDeniedException`。

除 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode` 外，所有 Unity 成员都受此限制，因此 `transform.position`、`Time.time` 和 `GetComponent` 都会抛出异常。执行访问检查的 CVR 调用也一样，例如 `Player.GetUsername`、`LocalPlayer.Respawn` 和 `Avatar.SetCollisionExcludeLayers`。角色内部的对象也不在 `Self` 作用域内，因此即使对角色自己的子对象调用 `GameObject.SetActive`，写入也会被拒绝。`WasmUtils.GetOwnerContext()` 只会返回 `None`，不会返回 `Self` 或 `Other`。

跳过访问检查的调用仍然可用，包括 `Debug.Log`、`Networking.*`、`Avatar.GetCurrentAvatar()`、`Avatar.GetWearer()`，以及 `Player`、`Avatar`、`AvatarPoint`、`Prop` 和 `Portal` 的其他读取方法。`LocalPlayer.PlayerObject`、`LocalPlayer.CharacterController` 的读取方法以及读取 `CVRInput` 也可用。比较 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject` 就能认出佩戴者，因为这两个调用都跳过访问检查。

`Networking` 可以调用，但无法在佩戴者和观看者之间传递消息。网络 ID 取自根对象的名称。佩戴者客户端上的玩家对象叫 `_PLAYERLOCAL`，其他客户端上的玩家对象则按佩戴者的用户 ID 命名，所以佩戴者的角色副本与其他副本的 ID 不同。佩戴者发出的消息到不了其他副本，其他副本发往佩戴者的消息也到不了。[网络通信](/wasm/networking/#batching-and-flushing) 解释了网络 ID 的用途。

[类型参考](/wasm/api/types/) 中的每个类型页面都标出了哪些成员能在角色中运行。使用角色脚本前，先在当前客户端上实测。本页后续内容和示例中设想的角色脚本用法，需要等角色上下文接入后才能完整实现。

## 角色脚本的设计用途

以下用法依赖角色上下文。当前版本中，下面提到的层级操作会抛出异常，`WasmUtils.GetOwnerContext()` 在每个客户端上都返回 `None`。

按设计，角色脚本可以读写自身层级，包括 `transform`、子 `GameObject` 及其组件。它可以响应 Unity 生命周期事件（`Awake`、`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`）以及自身碰撞体的触发和碰撞事件。它也可以监听 CVR 游戏事件，例如 `OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnInstanceOwnerChange`（在实例所有者变化时触发，但当前游戏版本中的 `Networking.GetInstanceOwner()` 不会返回有效玩家）和 `OnInputReady`。

按设计，`WasmUtils.GetOwnerContext()` 会在佩戴者的客户端上返回 `Self`，在远端观看者的客户端上返回 `Other`，脚本可借此区分两者。脚本通过 `WasmScripting.Networking` 收发网络消息，不过当前游戏版本中，佩戴者的副本无法用它与其他副本通信。脚本通过 `CVR.CVRInput` 读取输入，读到的始终是当前客户端用户的输入。通过 `CVRInput.Set*` 写入则只在世界虚拟机中生效。

## 角色脚本有哪些限制

角色没有绑定 `FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World`，调用它们时不会报错，也不会执行操作。仅限世界使用的 Unity 类型也不可用，包括 `Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder` 和 `Input`。

角色脚本无法修改角色根对象以外的对象，因为作用域检查无法通过。角色脚本也收不到 `OnWorldPermissionsChanged`，这个事件只在世界虚拟机中触发。

## 如何在这些限制下编写脚本

当前游戏版本中，角色里的 `WasmUtils.GetOwnerContext()` 返回 `None`，所以 `== Self` 的判断始终不成立。要识别佩戴者，可以在 `Start` 中比较一次 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject`，并缓存结果。

需要控制显隐或通过网络同步的功能，适合放在道具上。用 `CVR Attachment` 将道具附着到角色后，道具可以在自己的子对象上调用 `SetActive`，也可以在客户端之间同步状态。只需要简单的开关时，用角色的 Advanced Settings 就够了，无需脚本。

外观代码会在每个客户端上运行。只应执行一次的逻辑应由佩戴者处理，所以开销较大或需要决定同步状态的代码，应先按上面的方式确认当前玩家是佩戴者。输入也一样。远端观看者客户端上的 `CVRInput` 反映的是观看者自己的输入，因此只有佩戴者的客户端应响应输入。

用持久化 UnityEvent 把 UI 绑定到标记了 `[ExternallyVisible]` 的 `public` 方法。对于需要在 Inspector 中设置的状态，例如开关状态或配饰索引，在对应的私有字段上加 `[WasmSerialized]`。

## 常见错误

角色脚本无法更改世界状态，因为目标通不过作用域检查。即使持有其他内容的 Transform 引用，也会因为同样的原因无法写入。能否读取则取决于具体绑定的作用域掩码。

角色没有存储 API，状态只能在角色保持加载期间保留。`OnApplicationQuit`、`OnGUI` 和 `OnApplicationFocus` 也不会分发给角色脚本。角色可监听的事件见 [事件](/wasm/events/)。

## 本节示例

[切换配饰](/wasm/examples/avatar/accessory-toggle/) 演示了在当前游戏版本中切换配饰的两种方法。你可以用无需脚本的 Advanced Settings 开关，也可以用附着在角色上的带脚本道具，让所有观看者看到同样的状态。

## 相关文档

访问规则见 [权限](/wasm/permissions/)，客户端之间的通信方式见 [网络通信](/wasm/networking/)，输入的读写规则见 [CVR 输入](/wasm/api/cvr-input/)。
