---
title: "事件"
description: "CVR 游戏事件与 Unity MonoBehaviour 事件在 Lua 中对应的回调。"
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

在脚本中定义与事件同名的全局函数，事件发生时游戏便会调用该函数。Lua 可接收两类事件。游戏事件涵盖玩家、avatar、实例连接、道具和 VR 模式切换。Unity 事件则由 `CVRLuaClientBehaviour` 组件转发，只有组件处于活动状态且已启用时才会触发。

事件函数必须定义为全局函数，但其他脚本不能用 `CallGlobalFunction` 调用这些函数。

## 游戏事件 [#game]

### 玩家事件 [#player-events]

| 事件 | 说明 |
|---------------------------------------------------------------------------|--------------------------------------------------|
| `OnPlayerJoined(remotePlayer)` <br>（参数：[Player](player-api#player)） | 有远端玩家加入实例时调用。 |
| `OnPlayerLeft(remotePlayer)`  <br>（参数：[Player](player-api#player)） | 有远端玩家离开实例时调用。 |

### avatar 事件 [#avatar-events]

| 事件 | 说明 |
|-------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 本地玩家的 avatar 加载完成时调用。 |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 游戏清除本地玩家的 avatar 时调用。 |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 远端玩家的 avatar 加载完成时调用。 |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 游戏清除远端玩家的 avatar 时调用。 |

:::note[public-nightly 即将推出的变更]
从构建版本 27128313（2026-12-03）起，如果远端 avatar 需要等待佩戴者发来的首份位姿和 avatar 设置，游戏会让它在等待期间保持非活动状态，直到等待结束才触发 `OnRemotePlayerAvatarLoaded`。如果游戏在此期间收到了一整组同步参数，会在触发事件前将参数与 avatar 的同步布局比对，只有匹配时才会应用。因此，单凭该事件无法判断参数是否已同步。
:::

### 实例事件 [#instances-events]

| 事件 | 说明 |
|-----------------------------------|-------------------------------------------------------|
| `OnInstanceConnected()` | 客户端连接到在线实例时调用。 |
| `OnInstanceDisconnected()` | 客户端与在线实例断开连接时调用。 |
| `OnInstanceConnectionLost()` | 客户端与在线实例的连接中断时调用。 |
| `OnInstanceConnectionRecovered()` | 客户端恢复与实例的连接时调用。 |

### 道具事件 [#spawnable-events]

| 事件 | 说明 |
|--------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|
| `OnSpawnableCreated(spawnable, spawner)` <br>（参数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | 游戏生成道具时调用。 |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>（参数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | 游戏删除道具时调用。 |

### VR 模式切换事件 [#vr-mode-switch-events]

| 事件 | 说明 |
|---------------------------------------------|---------------------------------------------------------------------------------------|
| `OnPreVRModeSwitch(switchingToXR : bool)` | 在 XR 加载器开始初始化的前一帧调用，此时模式切换仍可能失败。 |
| `OnPostVRModeSwitch(switchingToXR: bool)` | 在 XR 加载器初始化的后一帧调用，表示模式切换成功。 |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | 在模式切换失败的下一帧调用。 |

## Unity 事件 [#unity]

Unity 的大多数 MonoBehaviour 事件都会转发给 Lua 脚本。在脚本中定义与下列事件同名的函数，即可处理相应事件。

### 常规事件 [#general-events]

| 事件 | 说明 |
|-----------------|-----------------------------------------------------------------------------------------------------|
| `Awake()` | 游戏加载已启用的脚本实例时调用。 |
| `Start()` | 在脚本启用的那一帧调用，先于所有 `Update` 方法的首次调用。 |
| `Update()` | 脚本启用期间每帧调用一次。 |
| `FixedUpdate()` | 用于物理计算。 |
| `LateUpdate()` | 脚本启用期间每帧调用一次。 |
| `OnEnable()` | 对象变为活动且已启用时调用。 |
| `OnDisable()` | 禁用脚本时调用。 |
| `OnDestroy()` | 销毁脚本时调用。 |

:::note
ChilloutVR 根据目标刷新率设置 `UnityEngine.Time.fixedDeltaTime`。在 OpenXR 模式下采用头显的刷新率，其他情况下采用目标帧率，并将用于设置时间步长的频率限制在 30 Hz 至 144 Hz 之间。因此，物理更新频率取决于玩家的配置。
:::

### 特殊执行顺序事件 [#special-execution-order-events]

| 事件 | 说明 |
|-----------------------|------------------------------------------------------------------------------------------------------------------|
| `OnPostFixedUpdate()` | 与 `FixedUpdate()` 相同，但执行顺序排在 Unity 的其他所有 `FixedUpdate()` 事件之后。 |
| `OnPostUpdate()` | 与 `Update()` 相同，但执行顺序排在 Unity 的其他所有 `Update()` 事件之后。 |
| `OnPostLateUpdate()` | 与 `LateUpdate()` 相同，但执行顺序排在 Unity 的其他所有 `LateUpdate()` 事件之后。 |

### 碰撞事件 [#collision-events]

| 事件 | 说明 |
|---------------------------------|------------------------------------------------------------------------------------------------------------|
| `OnCollisionEnter(collision)` | 当前碰撞体或刚体开始与另一个刚体或碰撞体接触时调用。 |
| `OnCollisionStay(collision)` | 对每个仍与当前碰撞体或刚体保持接触的碰撞体或刚体，每帧调用一次。 |
| `OnCollisionExit(collision)` | 当前碰撞体或刚体与另一个刚体或碰撞体结束接触时调用。 |
| `OnCollisionEnter2D(collision)` | 其他碰撞体与当前对象的碰撞体开始接触时调用（仅限 2D 物理）。 |
| `OnCollisionStay2D(collision)` | 其他对象的碰撞体与当前对象的碰撞体保持接触期间，每帧调用一次（仅限 2D 物理）。 |
| `OnCollisionExit2D(collision)` | 其他对象的碰撞体与当前对象的碰撞体结束接触时调用（仅限 2D 物理）。 |
| `OnControllerColliderHit(hit)` | 当前对象上的 `CharacterController` 在移动过程中撞到碰撞体时调用。 |

### 触发器事件 [#trigger-events]

| 事件 | 说明 |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| `OnTriggerEnter(other)` | 两个 GameObject 发生碰撞时调用。 |
| `OnTriggerStay(other)` | 每次物理更新时，对仍与触发器接触的每个其他碰撞体各调用一次。 |
| `OnTriggerExit(other)` | 其他碰撞体与触发器结束接触时调用。 |
| `OnTriggerEnter2D(collision)` | 其他对象进入当前对象上的触发器碰撞体时调用（仅限 2D 物理）。 |
| `OnTriggerStay2D(collision)` | 其他对象停留在当前对象的触发器碰撞体内时，每帧调用一次（仅限 2D 物理）。 |
| `OnTriggerExit2D(collision)` | 其他对象离开当前对象上的触发器碰撞体时调用（仅限 2D 物理）。 |

### 鼠标事件 [#mouse-events]

| 事件 | 说明 |
|-----------------------|--------------------------------------------------------------------------------|
| `OnMouseDown()` | 鼠标指针位于 Collider 上时，按下鼠标键即可触发。 |
| `OnMouseDrag()` | 玩家在 Collider 上按下鼠标键且尚未松开时调用。 |
| `OnMouseEnter()` | 鼠标指针移入 Collider 范围时调用。 |
| `OnMouseExit()` | 鼠标指针移出 Collider 范围时调用。 |
| `OnMouseOver()` | 鼠标指针停留在 Collider 上时，每帧调用一次。 |
| `OnMouseUp()` | 玩家释放鼠标按键时调用。 |
| `OnMouseUpAsButton()` | 松开鼠标键时，若指针仍位于按下时所在的 Collider 上，则调用。 |

### 应用程序事件 [#application-events]

| 事件 | 说明 |
|-----------------------------|-----------------------------------------------------------------------------|
| `OnApplicationQuit()` | 应用程序即将退出时调用。 |
| `OnApplicationPause(pause)` | 应用程序因失去焦点而暂停，或因重新获得焦点而恢复时调用。 |
| `OnApplicationFocus(focus)` | 玩家端的应用程序获得或失去焦点时调用。 |

### Animator 事件 [#animator-events]

| 事件 | 说明 |
|----------------------------|----------------------------------------------------------|
| `OnAnimatorMove()` | `Animator` 产生动画位移时调用。 |
| `OnAnimatorIK(layerIndex)` | 设置动画的 IK（逆向运动学）时调用。 |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | 进入带有 CCK `StateMachineCallbackSender` 的 Animator 状态时，若发送器指向当前脚本，则调用。 |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | 离开上述 Animator 状态时调用。 |

`StateMachineCallbackSender` 根据相对于 Animator 的路径查找接收回调的脚本。对于远端 avatar 和其他玩家生成的道具，只有关闭 `localOnly` 选项才会转发回调。

### 粒子事件 [#particle-events]

| 事件 | 说明 |
|----------------------------------|-------------------------------------------------------------------------------------------|
| `OnParticleCollision(other)` | 粒子与 Collider 发生碰撞时调用。 |
| `OnParticleSystemStopped()` | 系统中所有粒子的生命周期均已结束，且不会再生成新粒子时调用。 |
| `OnParticleTrigger()` | Particle System 中只要有粒子满足触发器模块的条件，就会调用。 |
| `OnParticleUpdateJobScheduled()` | 调度完 Particle System 的内置更新作业后调用。 |

### Transform 事件 [#transform-events]

| 事件 | 说明 |
|------------------------------------|-------------------------------------------------------------------|
| `OnTransformParentChanged()` | Transform 的直接父节点或间接父节点变更时调用。 |
| `OnTransformChildrenChanged()` | Transform 的子节点列表有变动时调用。 |
| `OnBeforeTransformParentChanged()` | 在 Transform 的父节点变更之前调用。 |

### 渲染事件 [#rendering-events]

| 事件 | 说明 |
|--------------------------------------|------------------------------------------------------------------------------------------|
| `OnBecameVisible()` | 开始有摄像机能看到该渲染器时调用。 |
| `OnBecameInvisible()` | 没有摄像机能再看到该渲染器时调用。 |
| `OnWillRenderObject()` | 对于可见的非 UI 对象，按摄像机分别调用。 |
| `OnRenderObject()` | 摄像机完成场景渲染后调用。 |
| `OnPreCull()` | 在摄像机对场景执行剔除之前调用。 |
| `OnPreRender()` | 在摄像机开始渲染场景之前调用。 |
| `OnPostRender()` | 在摄像机完成场景渲染后调用。 |
| `OnRenderImage(source, destination)` | 摄像机完成渲染后调用，可在此修改 Camera 的最终输出图像。 |
| `OnDrawRuntimeGizmos()` | 游戏绘制运行时辅助标记时调用。[DebugAPI](./debug-api) 的绘制方法只在此回调中有效。 |

### Canvas 事件 [#canvas-events]

| 事件 | 说明 |
|-------------------------------------|---------------------------------------------------------|
| `OnCanvasGroupChanged()` | CanvasGroup 有变动时调用。 |
| `OnRectTransformRemoved()` | 移除 RectTransform 时调用。 |
| `OnRectTransformDimensionsChange()` | RectTransform 尺寸改变时调用。 |

### 关节事件 [#joint-events]

| 事件 | 说明 |
|----------------------------|------------------------------------------------------------------|
| `OnJointBreak(breakForce)` | 同一 GameObject 上的关节断开时调用。 |
| `OnJointBreak2D(joint)` | 同一 GameObject 上的 `Joint2D` 断开时调用。 |
