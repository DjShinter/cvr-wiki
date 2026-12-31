---
title: 道具脚本示例
description: "介绍道具上的 WASM 脚本的可用功能、限制及常用实现方式。"
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

道具脚本会在加载了该道具且允许其运行脚本的每个客户端上运行（默认为生成者及其好友）。脚本只能修改自身道具内的对象，可以判断当前是否在生成者的客户端运行，删除道具时其全部状态都会丢失。

## 道具脚本的可用功能 [#what-prop-scripts-can-do]

道具脚本可以读写自身道具根对象下的对象。脚本会接收 Unity 生命周期和物理事件，以及 `OnPlayerJoined`、`OnPropSpawned` 和 `OnPropDespawned` 等游戏事件。玩家与道具自身的碰撞体交互时，还会收到 `OnPlayerTriggerEnter(Player)` 及其他玩家触发和碰撞事件。

调用 `Prop.GetCurrentProp().GetSpawner()` 可获取生成者。检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 可判断当前道具副本是否在生成者的客户端运行，该上下文在生成者的客户端上为 `Self`，在其他客户端上为 `Other`。生成者的副本可以调用 `Prop.Destroy()` 删除所在道具。

道具也可以使用 `LocalPlayer` 和 `LocalPlayer.CharacterController`，例如通过跳板道具将本地玩家弹起。道具可以使用 `Networking` 收发网络消息，同一次生成的道具在各客户端上的副本都能收到彼此发送的消息。还可读取 `CVR.CVRInput`，其值始终表示当前客户端上玩家的输入。[道具脚本指南](../../prop-scripting.md)详细介绍各项功能，并演示瞄准、读取点击输入和射线检测。

## 道具脚本的限制 [#what-prop-scripts-cannot-do]

`FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World` 仅限世界脚本使用。道具中的相关调用可以编译，但运行时无效果，只返回默认值，也不会报错。创建对象也仅限世界，`Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` 以及大多数 `Texture2D` 构造函数在道具中均无效果。本应返回对象的调用会返回一个非 `null` 的值，但该值并非所请求的对象。在 Unity 中预先构建道具需要的所有对象，再使用 `SetActive` 切换各部分的激活状态。`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input` 及 `Graphics` 的调用也仅限世界，因此道具应通过 `CVRInput` 读取玩家输入，而不是使用 `Input`。道具中可运行的例外包括 `new PhysicMaterial(...)`、带八个参数的 `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)`，以及带十二个参数的 `Graphics.DrawMeshInstanced` 重载（最后一个参数为 `LightProbeProxyVolume`）。[类型参考](/wasm/api/types/)各页均标明哪些成员可在道具中运行。

`Prop.Destroy()` 仅在生成者的客户端可用。在其他客户端上调用会抛出异常，异常消息会提示需要 `Self` 所有者上下文。道具脚本也无法修改自身道具之外的对象（世界、avatar 或其他道具）。`CVRInput.Set*` 在道具中无效果，因为只有世界脚本可以修改玩家输入。

## 常用实现方式 [#patterns-that-work]

将 `WasmUtils.GetOwnerContext()` 的读取放在 `Start` 中，仅执行一次，即可判断当前客户端是否属于生成者。需要在 Inspector 中配置的私有字段应标注 `[SerializeField]`。如果仅标注 `[WasmSerialized]`，字段会保留代码中的值，因为 Unity 不会显示或保存该字段。将 `prop.GetRootTransform()` 和 `prop.GetRootObject()` 的返回值在 `Start` 中缓存，无需每帧重复获取。

需要让所有玩家看到一致的状态时，由生成者担任权威端，各副本在核实消息发送者后再应用收到的状态。观看者可能在生成者加载道具很久之后才加载其副本，因此可在该副本的 `Start` 中向生成者请求当前状态。

## 常见错误 [#common-mistakes]

删除道具后，其状态会丢失。重新生成的道具从初始状态开始运行，且道具没有存储 API。

`OnPropSpawned` 会在脚本运行期间有任意道具生成时触发，并非只针对脚本自身所在的道具。应使用 `Start` 处理自身道具的启动。

道具调用仅限世界的接口时不会抛出异常，而是直接返回默认值，这可能掩盖程序错误。移植世界脚本前，先核对[世界脚本示例](../world/index.md)中的接口列表。此外，当前 CCK 中的 `[DefaultExecutionOrder]` 可以构建但不会生效。需要保证执行顺序时，由一个脚本调用另一个脚本。

## 测试方法 [#test-it]

当前游戏版本的 Build & Test 不会生成道具。ChilloutVR 会显示 "Loading local test prop"，但道具不会出现。上传并生成道具，在本地客户端即可测试仅生成者可见的逻辑。同步功能需要第二个客户端进行测试。使用另一个客户端加入同一实例，在其中一端生成道具，观察另一端显示的状态，也要检查另一端重新加入后的状态。第二个客户端需使用生成者的好友账号，或将该端道具的 Scripts 过滤选项设为 Show，否则该客户端根本不会运行道具脚本。

## 本节示例 [#examples-in-this-section]

在[掷骰子](/wasm/examples/prop/dice-roller/)示例中，由生成者掷骰，所有玩家看到相同结果，较晚加载道具的观看者会主动请求当前点数。

## 相关文档 [#related]

[权限](/wasm/permissions/)介绍访问模型，[事件](/wasm/events/#prop-events)列出道具事件签名，[网络通信](/wasm/networking/)介绍由生成者担任权威端的同步方式，[CVR API](/wasm/api/cvr-bindings/#prop)列出 `Prop` 的成员。
