---
title: 道具上下文示例
description: "介绍道具上的 WASM 脚本可以做什么、有哪些限制，以及适合道具的写法。"
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

道具脚本会在每个加载该道具的客户端上运行。写入道具自身层级中的对象可以通过作用域检查，写入世界、角色或其他道具中的对象则无法通过。生成者客户端的所有者上下文为 `Self`，只有它能销毁该道具。道具消失时，脚本的所有状态都会重置。

## 道具脚本能做什么

道具脚本可以读写自身层级中的对象。它会收到 Unity 的生命周期事件和物理事件，也会收到 `OnPlayerJoined`、`OnPropSpawned` 和 `OnPropDespawned` 等游戏事件。道具自身碰撞体上的 `OnPlayerTriggerEnter(Player)` 以及其他玩家触发和碰撞事件也会传给脚本。

调用 `Prop.GetCurrentProp().GetSpawner()` 可以获取生成者。要判断本地客户端是否属于生成者，可以检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`。在生成者的客户端上，脚本可以对自己的道具调用 `Prop.Destroy()`。

`LocalPlayer` 和 `LocalPlayer.CharacterController` 在道具和世界共用的绑定集合中，因此你可以用跳板之类的道具弹飞本地玩家。道具也可以通过 `WasmScripting.Networking` 收发网络消息，并读取 `CVR.CVRInput` 来获取本地用户在当前客户端上的输入。[道具脚本指南](../../prop-scripting.md)逐个列出了道具可用的 API 成员，并演示如何瞄准、读取点击和进行射线检测。

## 道具脚本的限制

`FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World` 仅为世界绑定，在道具模块中调用这些接口时，执行的是空存根。道具也无法使用世界专用的 Unity 类型（`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input`），也无法创建对象。`Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` 和所有纹理构造函数在道具中都是存根。

`Prop.Destroy()` 的绑定要求所有者上下文为 `Self`，所以观看者的客户端无法调用它。只有生成者的虚拟机和世界脚本能调用。道具脚本也无法修改道具根对象之外的 Transform 或写入输入，因为 `CVRInput.Set*` 只在世界虚拟机中生效。

## 常用写法

用 `WasmUtils.GetOwnerContext()` 判断自己是否是生成者。生成者的客户端得到 `Self`，其他客户端得到 `Other`。给需要从 Inspector 带入运行时的道具状态标注 `[WasmSerialized]`。`prop.GetRootTransform()` 和 `prop.GetRootObject()` 都需要调用宿主，在 `Start` 中缓存它们的返回值。

同步状态时，让生成者担任权威端，其他客户端先验证消息的发送者，再应用收到的状态。观看者可能比生成者晚很久才加载道具，因此应在 `Start` 中向生成者请求当前状态。

## 常见错误

道具消失后，状态不会保留。重新生成的道具会获得一个新的虚拟机，而且道具没有存储 API。

当前客户端上每生成一个道具，都会触发 `OnPropSpawned`。要在当前道具启动时执行初始化，请使用 `Start`。

在道具中调用世界专用接口时，这些调用会直接返回默认值，不会抛出异常，因此错误可能不易察觉。移植世界代码前，先查阅[世界上下文](../world/index.md)的接口列表。`[DefaultExecutionOrder]` 只决定同一个虚拟机中 WASM 脚本行为的顺序，无法改变它们与 Unity 系统的相对执行顺序。

## 本节示例

在[掷骰子](/wasm/examples/prop/dice-roller/)示例中，生成者负责掷骰，所有人看到相同的结果，较晚加载道具的观看者会请求当前点数。

## 相关文档

[权限](/wasm/permissions/)介绍了访问模型，[事件](/wasm/events/#prop-events)列出了道具事件的签名，[网络通信](/wasm/networking/)介绍了由所有者担任权威端的写法，[CVR 宿主函数](/wasm/api/cvr-bindings/#prop)列出了确切的绑定名称。
