---
title: avatar 上下文示例
description: "当前游戏版本中 avatar WASM 脚本的可用功能、运行限制及相应的实现方式。"
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

无论是佩戴者还是观看者，客户端只要加载了 avatar，就会运行其脚本。avatar 模块与道具共用一套绑定，因此 `FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World` 对 avatar 脚本来说都是空存根。当前游戏版本中，avatar 根对象还没有脚本上下文，所以凡是执行访问检查的调用都会抛出异常。编写 avatar 脚本前，先确认以下限制。

## 4.0.3-Preview.2-WASM 的运行限制 [#current-state-on-403-preview2-wasm]

在当前游戏版本（public-scripting 2026-12-08，构建 ID 27217775，即支持脚本的 2026.4.0 稳定版）中，`CVRScriptContext` 只为道具根对象（`CVRSpawnable`）和世界根对象（`CVRWorld`）分配上下文。avatar 根对象（`CVRAvatar`）的对象上下文和所有者上下文均为 `None`。由于 `None` 连 `Any` 这样的所有者条件也无法满足，凡是执行访问检查的绑定都会抛出 `WasmAccessDeniedException`。

在 Unity 成员中，只有 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode` 不受此限制，使用 `transform.position`、`Time.time` 或 `GetComponent` 都会抛出异常。执行访问检查的 CVR 调用也会抛出异常，例如 `Player.GetUsername`、`LocalPlayer.Respawn` 和 `Avatar.SetCollisionExcludeLayers`。游戏也不会将 avatar 内部的对象归入 `Self` 作用域，因此即使对 avatar 自身的子对象调用 `GameObject.SetActive`，写入仍会被拒绝。`WasmUtils.GetOwnerContext()` 固定返回 `None`，无法取得 `Self` 或 `Other`。

无需访问检查的成员仍然可用，包括 `Debug.Log`、`Networking.*`、`Avatar.GetCurrentAvatar()`、`Avatar.GetWearer()`，以及 `Player`、`Avatar`、`AvatarPoint`、`Prop` 和 `Portal` 的其他读取方法。脚本也可以访问 `LocalPlayer.PlayerObject`、调用 `LocalPlayer.CharacterController` 的读取方法，并读取 `CVRInput`。由于 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject` 都无需访问检查，只要比较两者的返回值，就能判断本地玩家是否为佩戴者。

`Networking` 接口仍可调用，但佩戴者与观看者之间无法传递消息。网络 ID 取自根对象的名称，而佩戴者的玩家对象在佩戴者客户端上叫 `_PLAYERLOCAL`，在其他客户端上则以佩戴者的用户 ID 命名。因此，佩戴者客户端上的 avatar 副本与其他副本使用不同的网络 ID，双方发给彼此的消息都无法送达。网络 ID 的用途见 [网络通信](/wasm/networking/#batching-and-flushing)。

[类型参考](/wasm/api/types/) 的各个页面都标明了可在 avatar 上运行的成员。实际使用 avatar 脚本前，先在当前客户端上验证。下文和示例中的 avatar 脚本设计写法，需要等 avatar 上下文接入后才能按设计运行。

## avatar 脚本的设计用途 [#what-avatar-scripts-are-meant-to-do]

以下是依赖 avatar 上下文的设计行为。在当前游戏版本中，相关层级操作会抛出异常，且 `WasmUtils.GetOwnerContext()` 在各客户端都返回 `None`。

按设计，avatar 脚本可读写自身层级中的 `transform`、子 `GameObject` 及其组件，还可响应 Unity 生命周期事件（`Awake`、`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`）和自身碰撞体上的触发器事件及碰撞事件。脚本也可监听 CVR 游戏事件，例如 `OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnInstanceOwnerChange`（实例所有者变更时触发，不过当前游戏版本的 `Networking.GetInstanceOwner()` 不会返回有效玩家）和 `OnInputReady`。

按设计，`WasmUtils.GetOwnerContext()` 应在佩戴者客户端上返回 `Self`，在远端观看者的客户端上返回 `Other`，以便脚本区分两者。脚本通过 `WasmScripting.Networking` 收发消息，但当前游戏版本中，佩戴者客户端上的副本无法与其他副本通信。通过 `CVR.CVRInput` 读取的始终是本地玩家的输入，而通过 `CVRInput.Set*` 写入的输入只在世界虚拟机中生效。

## avatar 脚本的接口与作用域限制 [#what-avatar-scripts-cannot-do]

avatar 脚本未绑定 `FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World`，调用这些接口时既不会执行操作，也不会报错。`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder` 和 `Input` 等仅限世界的 Unity 类型也无法在 avatar 脚本中使用。道具链接器虽然提供 `Graphics.DrawMeshInstanced` 的一个重载和 `RenderParams.lightProbeProxyVolume`，但两者都会执行访问检查，因此在 avatar 脚本中会抛出异常。现已可在道具脚本中使用的 Unity 2022 接口，如 `Rigidbody.velocity` 和 `PhysicMaterial`，在 avatar 脚本中也会抛出异常。

avatar 根对象之外的目标通不过作用域检查，因此 avatar 脚本无法修改这些对象。脚本也收不到 `OnWorldPermissionsChanged`，因为该事件只在世界虚拟机中触发。

## 现有条件下的实现方式 [#working-with-these-limits]

当前游戏版本中，avatar 脚本调用 `WasmUtils.GetOwnerContext()` 时会得到 `None`，所以 `== Self` 始终不成立。要判断本地玩家是否为佩戴者，可在 `Start` 中将 `Avatar.GetCurrentAvatar().GetWearer()` 与 `LocalPlayer.PlayerObject` 比较一次，并缓存结果。

需要控制外观或通过网络同步的功能适合放在道具上。通过 `CVR Attachment` 附着到 avatar 的道具可以对自身的子对象调用 `SetActive`，也能在客户端之间同步状态。如果只需要简单的开关，使用 avatar 的 Advanced Settings 即可，无需脚本。

处理外观的代码会在各客户端上运行，而只应执行一次的逻辑由佩戴者的客户端处理。因此，开销较大或负责决定同步状态的代码应先按上述方式确认本地玩家是佩戴者。输入处理也遵循这一原则：远端观看者客户端上的 `CVRInput` 反映观看者本人的输入，因此只有佩戴者客户端应处理输入。

通过 UnityEvent 的持久化调用，将 UI 绑定到标记了 `[ExternallyVisible]` 的 `public` 方法。如果需要在 Inspector 中配置开关状态或配饰索引等数据，就在保存这些数据的私有字段上加上 `[WasmSerialized]`。

## 常见错误 [#common-mistakes]

通过 avatar 脚本修改世界状态会因作用域检查失败而被拒绝。即使已经取得其他内容的 Transform 引用，写入也会因同一原因失败，能否读取则取决于各绑定的作用域掩码。

avatar 脚本没有可用的存储 API，因此状态只能保留到 avatar 卸载。游戏也不会向 avatar 脚本分发 `OnApplicationQuit`、`OnGUI` 或 `OnApplicationFocus`，可监听的事件见 [事件](/wasm/events/)。

## 本节示例 [#included-in-this-book]

[avatar 配饰切换](/wasm/examples/avatar/accessory-toggle/) 演示了当前游戏版本支持的两种方式，一种是无需脚本的 Advanced Settings 开关，另一种是附着到 avatar 的带脚本道具，可让所有观看者看到相同的配饰状态。

## 相关文档 [#related]

脚本的访问规则见 [权限与访问控制](/wasm/permissions/)，跨客户端收发消息的方法见 [网络通信](/wasm/networking/)，输入读写规则见 [CVR 输入](/wasm/api/cvr-input/)。
