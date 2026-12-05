---
title: 事件
description: 介绍 WasmBehaviour 可处理的 Unity、物理、渲染和 CVR 游戏事件，哪些事件不会触发，以及脚本的执行顺序。
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

如果 WasmBehaviour 有一个实例方法与 `UnityEvents` 或 `GameEvents` 枚举中的某个值同名，就能接收对应的事件。构建时，CCK 通过反射查找这些方法。脚本没有定义的方法不会收到对应的事件。有六个 Unity 事件只有空存根，运行时不会触发。CVR 还提供阶段后事件（`PostUpdate`、`PostLateUpdate`、`PostFixedUpdate`），等所有 Unity 和 CVR 脚本跑完相应阶段后再执行。

## 事件检测方式

CCK 构建时，`WasmBuildProcessor.ScanForUnityEvents` 和 `ScanForGameEvents` 会分别遍历 `UnityEvents` 和 `GameEvents` 枚举，逐个查找同名方法。

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

这段代码来自 `WasmBuildProcessor`（`ScanForUnityEvents`、`ScanForGameEvents`）。检测只匹配方法名，源码把这一限制标记为 TODO。无论公有方法还是私有方法，都能被检测到。扫描器不会检查参数类型，所以如果方法名对了但参数写错了，运行时传入的实参可能与签名不匹配。请严格使用下文列出的签名。

每个 `WasmBehaviourInfo.definedEvents` 都保存该行为检测到的事件的位掩码。内容根对象下所有行为的 `definedGameEvents` 取并集，存入 `WasmVMAnchor.definedGameEvents`。虚拟机初始化时，`WasmVM.InitializeEvents` 只订阅并集中的 `WasmGameEvents` 委托。对于 Unity 事件，`WasmRuntimeBehaviour` 只为该行为实现的事件添加 `BaseEventForwarder` 组件，例如 `OnAnimatorIKForwarder` 和 `OnRenderImageForwarder`。未使用的事件不会产生运行时开销。

## Unity 生命周期事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `Awake` | `void Awake()` | 在 `Start` 之前调用。 |
| `Start` | `void Start()` | 在序列化状态恢复之后调用。 |
| `Update` | `void Update()` | 每帧调用。 |
| `LateUpdate` | `void LateUpdate()` | 在动画更新之后调用。 |
| `FixedUpdate` | `void FixedUpdate()` | 每个物理步调用。在 CVR 中，`Time.fixedDeltaTime` 会随显示器刷新率（30 至 144 Hz）调整。物理更新频率随之变化，但时间步长保持稳定。 |
| `OnEnable` | `void OnEnable()` | 行为启用时调用。 |
| `OnDisable` | `void OnDisable()` | 行为禁用时调用。 |
| `OnDestroy` | `void OnDestroy()` | 在销毁前调用。 |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | 在记录状态快照之前调用。 |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 在状态恢复之后调用。 |

### 阶段后事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | 在 Unity 和场景中的所有 `Update` 调用结束后执行。 |
| `PostLateUpdate` | `void PostLateUpdate()` | 在所有 `LateUpdate` 调用结束后执行，包括本地角色 IK 和网络 IK。适合在这里读取玩家的最终姿势。 |
| `PostFixedUpdate` | `void PostFixedUpdate()` | 在所有 `FixedUpdate` 调用结束后执行。 |

这些事件由 CVR 提供，让 WASM 脚本能等当前阶段的其他工作全部完成后再执行。叠加加载场景时有一处细节，见[执行顺序](#execution-order)。

## 物理事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D 触发器事件。`other` 是进入触发器的碰撞体。 |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 碰撞体留在触发器内时每帧调用。 |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 对应的 2D 事件。 |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | 3D 实体碰撞。 |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 对应的 2D 事件。 |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller 碰撞事件。 |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## 渲染事件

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

## 鼠标事件

| 事件 | 签名 |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK 能识别这些方法名，但当前游戏构建版本不会分发这些事件。这适用于所有内容类型，也适用于桌面和 VR 模式。Unity 只会向实现了 `OnMouse*` 方法的组件发送相应消息，而游戏的 `WasmScripting.WasmRuntimeBehaviour`（位于 `Assembly-CSharp.dll`）既没有实现这些方法，也没有对应的事件转发器。要处理点击，可以读取 `CVRInput.InteractRight` 和 `CVRInput.GripRight`，再从视点发射射线进行检测，见[道具脚本指南](prop-scripting.md#raycasting-from-a-prop)。也可以用 `CVRInteractable` 或 UI `Button` 调用标记了 `[ExternallyVisible]` 的方法，见[Unity 事件重新绑定](unity-events-rewiring.md)。

## 动画、音频和 Transform 事件

| 事件 | 签名 |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## 玩家事件

任意玩家经过脚本所属内容根对象内的触发器，或与其中的物体碰撞时，都会触发对应事件。这些事件只传入一个参数，因此你无法直接知道是哪个触发器或碰撞体触发了事件。需要区分时，请在对应触发器的 GameObject 上使用 Unity 的 `OnTriggerEnter(Collider)`，在那里筛选玩家碰撞体。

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

## 道具事件

同一个道具可能进入你的内容中的多个触发器。道具事件会同时传入 `Prop` 句柄和 Unity 的 `Collider` 或 `Collision`，方便你区分是哪一次接触。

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

## 传送门事件

| 事件 | 签名 |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## 网络事件

| 事件 | 签名 | 说明 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | 游戏服务器的信息更新报告实例所有者变更时触发（`GSInfoHandler.OnGSInfoUpdate`），由 `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` 分发。事件只在所有者变化时触发，而当前游戏构建版本中的 `Networking.GetInstanceOwner()` 不会返回实际的玩家，因此首次变更之前，脚本无法得知实例所有者是谁。要选出或交接权威端，请使用[网络通信](networking.md#authority-patterns)中按最小网络 ID 选定权威端的做法。 |
| `OnInputReady` | `void OnInputReady()` | 每个输入帧都会触发，由 `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` 分发。分发前，宿主会把当前的 `CVRInputStruct` 复制到模块内存。游戏只会从世界的虚拟机读回在此事件中通过 `CVRInput.Set*` 写入的覆盖值。见 [CVRInput](api/cvr-input.md)。 |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | 只在世界的虚拟机上触发（`gameObject.scene.buildIndex == -1`）。由 `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` 分发，调用只传入一个参数，其他事件则传入行为列表。模块内的事件分发器会把它转发给所有定义了此方法的行为。 |

你需要自行订阅 `OnReceiveMessage`，因为它不会按方法名检测。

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

宿主将收到的消息载荷传给模块导出项 `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`（由 `WasmVM.CallOnReceiveMessage` 调用），再由适配层调用上面的委托。其他细节见[网络通信](networking.md)。

## 明确禁用的事件

`OnServerInitialized()`、`OnConnectedToServer()`、`OnGUI()`、`OnApplicationQuit()`、`OnApplicationFocus(bool)` 和 `OnApplicationPause(bool)` 都是 `WasmScripting.WasmBehaviour` 中的空存根，位于 `#if !CVR_SCRIPTING_ENVIRONMENT` 条件块内。它们能在 Unity 中编译，但运行时不会分发这些事件，定义了也不会被调用。要在生命周期中的相应时机执行逻辑，请使用 `OnEnable`、`OnDisable` 和 `OnDestroy`。

## 执行顺序

### `[DefaultExecutionOrder]`

这个特性不会改变脚本相对于 Unity 或其他 CVR 系统的执行时机。宿主在每个更新阶段或分发虚拟机范围内的游戏事件时，只发起一次调用。调用中包含从无序集合取出的所有活动行为的句柄。同一个虚拟机内各行为的执行顺序由模块运行时决定，参考源码未包含这部分实现。如果一个行为必须先于另一个行为执行，就在前一个行为中直接调用后一个。

### 阶段后事件与叠加加载的场景

Unity 按场景处理执行顺序。多个场景叠加加载时，下一个场景要等前一个场景跑完整个阶段才开始执行。

| 顺序 | 场景 | 执行内容 |
| --- | --- | --- |
| 1 | 世界场景（活动场景） | 依次运行 `FixedUpdate`、`Update`、`LateUpdate` |
| 2 | 远端角色、道具和传送门的场景（叠加加载） | 依次运行 `FixedUpdate`、`Update`、`LateUpdate` |
| 3 | 本地角色和 `CVRFrameDriver` | `FixedUpdate` 按订阅顺序向每个订阅者触发 `PostFixedUpdate`，`Update` 触发 `PostUpdate`，`LateUpdate` 触发 `PostLateUpdate` |

如果你要读取玩家的最终姿势，只有到 `PostLateUpdate` 时，本地角色 IK 和网络 IK 的结果才都已应用。如果你要写入共享状态，供其他场景在下一帧读取，也适合在阶段后事件中写入。

大多数脚本用不着考虑这个顺序。如果你的脚本依赖它，可以结合本节阅读 [Unity 的执行顺序文档](https://docs.unity3d.com/Manual/ExecutionOrder.html)。

## 通过 UnityEvent 界面绑定触发脚本自定义事件

你可以把 `WasmBehaviour` 的任意公有方法设为 Unity `UnityEvent` 持久化调用的目标，例如绑定到 `Button.onClick` 或 `Slider.onValueChanged`。构建时，持久化调用会被改写为 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`，再由它调用对应的 `scripting_call_trigger_script_event*` 导出项。详见[Unity 事件重新绑定](unity-events-rewiring.md)。下表列出了支持的实参类型。

| 类型 | 写入方法 | 触发方法 |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

不带实参的持久化调用会改写为 `TriggerScriptEvent("Method")`。

## 源码

| 源码 | 内容 |
| --- | --- |
| `UnityEvents` | 带有 47 个标志的 `[Flags]` long 枚举，每个位对应一个 Unity 事件。 |
| `GameEvents` | 带有 22 个标志的 `[Flags]` long 枚举，每个位对应一个 CVR 游戏事件。 |
| `ScriptEvent` | 非标志型 `int` 枚举，枚举值传给 `scripting_call_event`。Unity 事件使用 ID 0 至 49，游戏事件使用 ID 200 至 221。 |
| `WasmRuntimeBehaviour` | 将 Unity `MonoBehaviour` 回调转发给虚拟机。 |
| `WasmVM` | 包括 `InitializeEvents`、各事件的 `Call*` 方法，以及 `CallGlobalOnPlayerEvent`、`CallOnReceiveMessage`、`CallOnWorldPermissionsChanged`。 |

`*Forwarder` 类位于 `WasmScripting.Proxies`，负责在引擎端转发九种 Unity 事件（`OnAnimatorIK`、`OnAnimatorMove`、`OnAudioFilterRead`、`OnCollisionStay`、`OnParticleCollision`、`OnRenderImage`、`OnRenderObject`、`OnTriggerStay`、`OnWillRenderObject`）。`WasmRuntimeBehaviour` 会按需添加这些组件。

## 相关页面

[运行时生命周期](runtime-lifecycle.md)说明虚拟机到哪里查找各事件的导出项。[权限](permissions.md)解释为什么在任何事件处理方法中调用绑定时，都可能抛出 `WasmAccessDeniedException`。要把 UI 控件接到脚本方法上，见[Unity 事件重新绑定](unity-events-rewiring.md)。关于事件处理方法中调用的开销，见[性能](performance.md)。
