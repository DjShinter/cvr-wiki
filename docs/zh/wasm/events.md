---
title: 事件
description: WasmBehaviour 支持的 Unity、物理、渲染和 CVR 游戏事件，不会触发的事件，以及脚本的执行顺序。
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour 中的实例方法只要与 `UnityEvents` 或 `GameEvents` 的枚举值同名，就能接收对应的事件。构建时，CCK 通过反射查找这些方法，运行时只向脚本分发已定义相应方法的事件。另有六个 Unity 事件只提供空存根，因此不会触发。CVR 还提供阶段后事件（`PostUpdate`、`PostLateUpdate`、`PostFixedUpdate`），等所有 Unity 和 CVR 脚本执行完对应阶段后才触发。

## 事件识别机制 [#how-detection-works]

构建期间，`WasmBuildProcessor.ScanForUnityEvents` 和 `ScanForGameEvents` 分别遍历 `UnityEvents` 和 `GameEvents` 枚举，查找与各枚举值同名的方法。

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

上面的代码来自 `WasmBuildProcessor` 中的 `ScanForUnityEvents` 和 `ScanForGameEvents`。公有和私有方法均可识别，但扫描时只匹配名称，源码也将这一限制标记为 TODO。由于扫描器不检查参数类型，即便方法名正确，运行时传入的实参也可能与声明的参数类型不匹配。按下表中的签名声明方法。

CCK 将各脚本行为识别到的事件以位掩码存入 `WasmBehaviourInfo.definedEvents`，再将内容根对象上所有脚本行为的 `definedGameEvents` 合并为并集，存入 `WasmVMAnchor.definedGameEvents`。初始化虚拟机时，`WasmVM.InitializeEvents` 只订阅并集所含的 `WasmGameEvents` 委托。对于 Unity 事件，`WasmRuntimeBehaviour` 也只为脚本行为已实现的事件添加 `BaseEventForwarder` 组件，例如 `OnAnimatorIKForwarder` 和 `OnRenderImageForwarder`。因此，脚本未使用的事件不会产生运行时开销。

## Unity 生命周期事件 [#unity-lifecycle-events]

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `Awake` | `void Awake()` | 先于 `Start` 调用。 |
| `Start` | `void Start()` | 恢复序列化状态后调用。 |
| `Update` | `void Update()` | 每帧执行一次。 |
| `LateUpdate` | `void LateUpdate()` | 动画更新完成后调用。 |
| `FixedUpdate` | `void FixedUpdate()` | 每个物理步调用。在 CVR 中，`Time.fixedDeltaTime` 随显示器刷新率（30 至 144 Hz）调整，因此物理更新频率随刷新率变化，而时间步长在同一刷新率下保持稳定。 |
| `OnEnable` | `void OnEnable()` | 启用脚本行为时调用。 |
| `OnDisable` | `void OnDisable()` | 停用脚本行为时调用。 |
| `OnDestroy` | `void OnDestroy()` | 销毁与清理前调用。 |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | 保存状态快照前调用。 |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 恢复状态后调用。 |

### 阶段后事件 [#post-phase-events]

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | 等 Unity 和场景中的所有 `Update` 调用完成后执行。 |
| `PostLateUpdate` | `void PostLateUpdate()` | 等所有 `LateUpdate` 调用结束后执行，包括本地 avatar IK 和网络 IK。这是读取玩家最终位姿的最佳时机。 |
| `PostFixedUpdate` | `void PostFixedUpdate()` | 等所有 `FixedUpdate` 调用完成后执行。 |

这些由 CVR 提供的事件可让 WASM 脚本等到当前阶段的其他操作全部完成后再执行。叠加加载场景时的特殊情况见[执行顺序](#execution-order)。

## 物理事件 [#physics-events]

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 发生 3D 触发时，`other` 表示进入触发器的碰撞体。 |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 碰撞体仍在触发器内时逐帧调用。 |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 对应的 2D 触发器事件。 |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | 3D 碰撞体发生实体接触时调用。 |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 对应的 2D 碰撞事件。 |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller 组件的碰撞事件。 |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## 渲染事件 [#rendering-events]

| 事件 | 签名 |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## 鼠标事件 [#mouse-events]

| 事件 | 签名 |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK 能识别这些方法名，但当前游戏版本无论在桌面模式还是 VR 模式下，都不会为任何内容类型分发这些事件。Unity 只向实现了 `OnMouse*` 方法的组件发送相应消息，而游戏的 `WasmScripting.WasmRuntimeBehaviour`（位于 `Assembly-CSharp.dll`）既未实现这些方法，也没有相应的事件转发器。要处理点击，可读取 `CVRInput.InteractRight` 和 `CVRInput.GripRight`，并从视点发起射线检测，具体方法见[道具脚本指南](prop-scripting.md#raycasting-from-a-prop)。也可以用 `CVRInteractable` 或 UI 的 `Button` 调用带 `[ExternallyVisible]` 标记的方法，见[Unity 事件重新绑定](unity-events-rewiring.md)。

## 动画、音频和 Transform 事件 [#animation-audio-and-transform-events]

| 事件 | 签名 |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## 玩家事件 [#player-events]

任意玩家穿过脚本所在内容根对象下的触发器，或与其中的物体碰撞时，都会触发相应的玩家事件。事件只传入一个参数，无法凭该参数确定涉及哪个触发器或碰撞体。需要区分时，在对应触发器的 GameObject 上使用 Unity 的 `OnTriggerEnter(Collider)`，并在该回调中筛选出玩家的碰撞体。

| 事件 | 签名 |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## 道具事件 [#prop-events]

道具事件同时传入 `Prop` 句柄和 Unity 的 `Collider` 或 `Collision`。同一道具进入脚本所在内容的多个触发器时，即可通过这些参数区分涉及的触发器。

| 事件 | 签名 |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## 传送门事件 [#portal-events]

| 事件 | 签名 |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## 网络通信事件 [#networking-events]

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | 游戏服务器发来的信息更新报告实例所有者变更时（`GSInfoHandler.OnGSInfoUpdate`），此事件由 `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` 分发。只有所有者变更才会触发此事件，而当前游戏版本中的 `Networking.GetInstanceOwner()` 又无法返回实际的玩家，因此脚本在首次变更前无法获知实例所有者。选取或交接权威端时，应采用[网络通信](networking.md#authority-patterns)中按最小网络 ID 选取权威端的方法，切勿依赖此事件。 |
| `OnInputReady` | `void OnInputReady()` | 每个输入帧均触发一次，由 `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` 分发。分发前，宿主将当前的 `CVRInputStruct` 复制到模块内存。若在此事件中通过 `CVRInput.Set*` 覆盖输入值，游戏只会读回世界虚拟机中的覆盖值。详见 [CVR 输入](api/cvr-input.md)。 |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | 仅在世界虚拟机中触发（`gameObject.scene.buildIndex == -1`）。分发时，`CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` 仅接收一个实参，其他事件则采用传入脚本行为列表的方式。模块内的分发器会将事件转发给所有定义了该方法的脚本行为。 |

构建时不会按名称识别 `OnReceiveMessage`，因此脚本须显式订阅。

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

宿主收到消息后，通过 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` 将载荷传给模块（此导出项由 `WasmVM.CallOnReceiveMessage` 调用），再由适配层调用上例中的委托。详见[网络通信](networking.md)。

## 明确禁用的事件 [#explicitly-disallowed-events]

`OnServerInitialized()`、`OnConnectedToServer()`、`OnGUI()`、`OnApplicationQuit()`、`OnApplicationFocus(bool)` 和 `OnApplicationPause(bool)` 均为空存根，定义在 `WasmScripting.WasmBehaviour` 的 `#if !CVR_SCRIPTING_ENVIRONMENT` 条件编译块内。即使在 Unity 中定义这些方法并成功编译，运行时也不会分发对应的事件。需要在生命周期的相应阶段执行逻辑时，使用 `OnEnable`、`OnDisable` 和 `OnDestroy`。

## 执行顺序 [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

此特性不会改变脚本与 Unity 或其他 CVR 系统之间的执行先后。对于每个更新阶段，以及每个面向整个虚拟机的游戏事件，宿主仅发起一次调用，并传入从无序集合取得的所有活动脚本行为的句柄。同一虚拟机内的执行顺序由 WASM 模块的运行时决定，而参考源码未包含这部分实现。若两个脚本行为的逻辑必须依次执行，应由先执行的脚本行为调用后一个，避免依赖它们接收事件的顺序。

### 叠加加载场景中的阶段后事件 [#post-phase-events-and-additive-scenes]

Unity 按场景安排执行顺序。多个场景叠加加载时，前一个场景完成整个阶段后，下一个场景才开始执行。

| 顺序 | 场景 | 执行内容 |
| --- | --- | --- |
| 1 | 世界场景（活动场景） | 执行顺序为 `FixedUpdate`、`Update`、`LateUpdate` |
| 2 | 远端 avatar、道具和传送门所在的场景（叠加加载） | 执行顺序为 `FixedUpdate`、`Update`、`LateUpdate` |
| 3 | 本地 avatar 和 `CVRFrameDriver` | `FixedUpdate` 按订阅顺序为每个订阅者触发 `PostFixedUpdate`，`Update` 触发 `PostUpdate`，`LateUpdate` 触发 `PostLateUpdate` |

读取玩家的最终位姿时，只有在 `PostLateUpdate` 中才能取得本地 avatar IK 和网络 IK 均已应用的结果。需要写入供其他场景在下一帧读取的共享状态时，也适合在阶段后事件中写入。

大多数脚本无需考虑这一顺序。若脚本依赖执行先后，可结合本节查阅 [Unity 执行顺序文档](https://docs.unity3d.com/Manual/ExecutionOrder.html)。

## 通过 UnityEvent 界面绑定触发的脚本自定义事件 [#script-defined-events-reachable-from-unityevent-ui-bindings]

`WasmBehaviour` 的任意公有方法都可以作为 Unity `UnityEvent` 持久化调用的目标，例如绑定到 `Button.onClick` 或 `Slider.onValueChanged`。构建时，构建处理器会将持久化调用改写为 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`，由后者调用对应的 `scripting_call_trigger_script_event*` 导出项，具体过程见[Unity 事件重新绑定](unity-events-rewiring.md)。支持的实参类型见下表。

| 类型 | 写入方法 | 触发方法 |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

对于无实参的持久化调用，构建时会改写为 `TriggerScriptEvent("Method")`。

## 源码参考 [#source]

| 源码 | 内容 |
| --- | --- |
| `UnityEvents` | 定义 47 个标志的 `[Flags]` long 枚举，每一位对应一个 Unity 事件。 |
| `GameEvents` | 定义 22 个标志的 `[Flags]` long 枚举，每一位对应一个 CVR 游戏事件。 |
| `ScriptEvent` | 非标志型 `int` 枚举，其值作为参数传给 `scripting_call_event`。Unity 事件使用 ID 0 至 49，游戏事件使用 ID 200 至 221。 |
| `WasmRuntimeBehaviour` | 通过 Unity 的 `MonoBehaviour` 回调将事件转发给虚拟机。 |
| `WasmVM` | `InitializeEvents`、各事件对应的 `Call*` 方法，以及 `CallGlobalOnPlayerEvent`、`CallOnReceiveMessage` 和 `CallOnWorldPermissionsChanged`。 |

`*Forwarder` 类定义在 `WasmScripting.Proxies` 中，负责在引擎端转发以下九种 Unity 事件：`OnAnimatorIK`、`OnAnimatorMove`、`OnAudioFilterRead`、`OnCollisionStay`、`OnParticleCollision`、`OnRenderImage`、`OnRenderObject`、`OnTriggerStay` 和 `OnWillRenderObject`。`WasmRuntimeBehaviour` 按需添加这些转发组件。

## 相关页面 [#related]

虚拟机查找各事件导出项的位置见[运行时生命周期](runtime-lifecycle.md)。在任意事件处理方法中调用绑定时，抛出 `WasmAccessDeniedException` 的原因见[权限](permissions.md)。UI 控件与脚本方法的绑定方式见[Unity 事件重新绑定](unity-events-rewiring.md)，事件处理方法中的调用开销见[性能](performance.md)。
