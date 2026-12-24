---
title: 道具脚本示例
description: "介绍道具上的 WASM 脚本可以使用哪些接口、会受到哪些限制，以及常用的实现方式。"
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

每个加载了道具的客户端都会运行该道具的脚本。写入对象时，只有道具自身层级内的对象能通过作用域检查，世界、avatar 和其他道具中的对象均不在此范围内。只有生成者的客户端以所有者上下文 `Self` 运行该脚本，因此也只有这一端能通过道具脚本销毁道具。道具消失时，脚本状态全部重置。

## 道具脚本的可用功能 [#what-prop-scripts-can-do]

道具脚本既能读取也能修改道具自身层级内的对象，并可接收 Unity 生命周期事件、物理事件，以及 `OnPlayerJoined`、`OnPropSpawned` 和 `OnPropDespawned` 等游戏事件。玩家与该道具的碰撞体发生交互时，脚本还能接收 `OnPlayerTriggerEnter(Player)` 及其他玩家触发和碰撞事件。

调用 `Prop.GetCurrentProp().GetSpawner()` 可获取生成者，检查 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 则可判断当前客户端的本地玩家是否就是生成者。若在生成者的客户端运行，脚本可调用 `Prop.Destroy()` 销毁所在的道具。

道具和世界共用的绑定包含 `LocalPlayer` 和 `LocalPlayer.CharacterController`，因此跳板之类的道具可以将本地玩家弹起。道具脚本还可以通过 `WasmScripting.Networking` 收发消息，并读取 `CVR.CVRInput` 获取本地玩家的输入。各项可用功能对应的 API 成员，以及瞄准、检测点击和执行射线检测的示例，见[道具脚本指南](../../prop-scripting.md)。

## 道具脚本的限制 [#what-prop-scripts-cannot-do]

`FileStorage`、`WorldPermissions`、`WorldSettings` 和 `World` 只对世界脚本提供绑定，因此在道具模块中调用这些接口时，只会执行无实际效果的存根。仅限世界的 Unity 类型（`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input`）中，道具脚本只能使用 `Graphics.DrawMeshInstanced` 的一个重载和 `RenderParams.lightProbeProxyVolume`。对象创建也受到限制，`Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` 和纹理构造函数在道具模块中都只提供存根。游戏的 Unity 2022 兼容性导入项为道具脚本绑定了两个例外，即 `new PhysicMaterial(...)` 和接受 8 个参数的 `new Texture2D(...)` 重载。

`Prop.Destroy()` 的绑定要求所有者上下文为 `Self`，所以能调用该方法的是生成者的虚拟机和世界脚本，观看者端的道具脚本无权调用。道具脚本也不能修改道具根对象层级之外的 Transform，且 `CVRInput.Set*` 只在世界虚拟机中生效，因此道具脚本无法写入输入值。

## 常用实现方式 [#patterns-that-work]

用 `WasmUtils.GetOwnerContext()` 区分生成者与观看者，该方法在生成者的客户端上返回 `Self`，在其他客户端上返回 `Other`。如果需要让 Inspector 中设置的道具状态在运行时生效，为相应字段标注 `[WasmSerialized]`。由于 `prop.GetRootTransform()` 和 `prop.GetRootObject()` 都是宿主调用，可在 `Start` 中获取并缓存返回值。

通过网络同步状态时，由生成者担任权威端，其他客户端只有在确认消息来自生成者后才应用收到的状态。观看者的道具副本可能在生成者加载很久后才加载，因此应在 `Start` 中主动向生成者请求当前状态。

## 常见错误 [#common-mistakes]

道具消失时，状态随之丢失。重新生成道具会创建新的虚拟机，而道具脚本没有可用于保留状态的存储 API。

只要有道具在当前客户端生成，就会触发 `OnPropSpawned`，触发范围涵盖脚本所在道具以外的道具。需要在该脚本所在道具启动时执行初始化，应使用 `Start`。

道具脚本调用仅限世界的接口时，调用会直接返回默认值，不会抛出异常，因而可能掩盖错误。移植世界脚本前，先核对[世界脚本示例](../world/index.md)中的接口列表。`[DefaultExecutionOrder]` 的作用范围仅限同一虚拟机内的 WASM 脚本行为，无法调整脚本相对于 Unity 系统的执行顺序。

## 道具示例 [#included-in-this-book]

[掷骰子](/wasm/examples/prop/dice-roller/)由生成者掷出点数并同步给所有玩家，较晚加载道具的观看者则会主动请求当前点数。

## 相关文档 [#related]

脚本的访问模型见[权限](/wasm/permissions/)，道具回调的签名见[道具事件](/wasm/events/#prop-events)。由所有者担任权威端的做法详见[网络通信](/wasm/networking/)，各项绑定的具体名称可查阅[CVR 宿主函数](/wasm/api/cvr-bindings/#prop)。
