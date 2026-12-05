---
title: "事件"
description: "从 Unity MonoBehaviour 事件和 CVR 游戏事件转发到 Lua 的回调。"
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

要处理某个事件，定义一个同名的全局函数，游戏就会在事件发生时调用它。事件分为两类。游戏事件涉及玩家、角色、实例连接、道具和 VR 模式切换。Unity 事件由 `CVRLuaClientBehaviour` 组件转发，只在组件处于活动且启用的状态时触发。

事件函数必须是全局函数，其他脚本无法通过 `CallGlobalFunction` 调用它们。

## 游戏

### 玩家事件 [#player-events]

| 事件 | 说明 |
|---------------------------------------------------------------------------|--------------------------------------------------|
| `OnPlayerJoined(remotePlayer)` <br>（参数：[Player](player-api#player)） | 远端玩家加入实例时调用。 |
| `OnPlayerLeft(remotePlayer)`  <br>（参数：[Player](player-api#player)） | 远端玩家离开实例时调用。 |

### 角色事件 [#avatar-events]

| 事件 | 说明 |
|-------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 本地玩家的角色加载时调用。 |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 本地玩家的角色被清除时调用。 |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 远端玩家的角色加载时调用。 |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 远端玩家的角色被清除时调用。 |

:::note[Coming in public-nightly]
从构建版本 27128313（2026-12-03）起，如果远端角色还在等待佩戴者的首个姿势和角色设置，就会保持非活动状态。`OnRemotePlayerAvatarLoaded` 只在等待结束后触发。如果游戏在等待期间收到了完整的一组同步参数，就会在触发事件前将其与角色的同步布局比对，只在匹配时应用这些参数。因此，收到这个事件并不代表参数已经同步。
:::

### 实例事件 [#instances-events]

| 事件 | 说明 |
|-----------------------------------|-------------------------------------------------------|
| `OnInstanceConnected()` | 你连接到在线实例时调用。 |
| `OnInstanceDisconnected()` | 你与在线实例断开连接时调用。 |
| `OnInstanceConnectionLost()` | 与在线实例的连接中断时调用。 |
| `OnInstanceConnectionRecovered()` | 与实例的连接恢复时调用。 |

### 道具事件 [#spawnable-events]

| 事件 | 说明 |
|--------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|
| `OnSpawnableCreated(spawnable, spawner)` <br>（参数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | 道具生成时调用。 |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>（参数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | 道具被删除时调用。 |

### VR 模式切换事件

| 事件 | 说明 |
|---------------------------------------------|---------------------------------------------------------------------------------------|
| `OnPreVRModeSwitch(switchingToXR : bool)` | 在初始化 XR 加载器的前一帧调用。此时切换仍可能失败。 |
| `OnPostVRModeSwitch(switchingToXR: bool)` | 在初始化 XR 加载器的后一帧调用，表示切换成功。 |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | 在切换失败的后一帧调用。 |

## Unity

Unity 的大多数 MonoBehaviour 事件都会转发给你的 Lua 脚本。定义下列同名函数即可处理对应事件。

### 常规事件

| 事件 | 说明 |
|-----------------|-----------------------------------------------------------------------------------------------------|
| `Awake()` | 加载已启用的脚本实例时调用。 |
| `Start()` | 在脚本启用的那一帧调用，早于任何 `Update` 方法的首次调用。 |
| `Update()` | 启用期间每帧调用一次。 |
| `FixedUpdate()` | 进行物理计算时调用。 |
| `LateUpdate()` | 启用期间每帧调用一次。 |
| `OnEnable()` | 对象进入启用且活动的状态时调用。 |
| `OnDisable()` | 脚本被禁用时调用。 |
| `OnDestroy()` | 脚本被销毁时调用。 |

:::note
ChilloutVR 根据目标刷新率设置 `UnityEngine.Time.fixedDeltaTime`，并将对应频率限制在 30 Hz 到 144 Hz 之间。在 OpenXR 模式下使用头显刷新率，其他情况下使用目标帧率，因此物理更新频率取决于玩家的配置。
:::

### 特殊执行顺序事件

| 事件 | 说明 |
|-----------------------|------------------------------------------------------------------------------------------------------------------|
| `OnPostFixedUpdate()` | 作用与 `FixedUpdate()` 相同，但在执行顺序上排在 Unity 中其他所有 `FixedUpdate()` 事件之后。 |
| `OnPostUpdate()` | 作用与 `Update()` 相同，但在执行顺序上排在 Unity 中其他所有 `Update()` 事件之后。 |
| `OnPostLateUpdate()` | 作用与 `LateUpdate()` 相同，但在执行顺序上排在 Unity 中其他所有 `LateUpdate()` 事件之后。 |

### 碰撞事件

| 事件 | 说明 |
|---------------------------------|------------------------------------------------------------------------------------------------------------|
| `OnCollisionEnter(collision)` | 此碰撞体或刚体开始接触另一个刚体或碰撞体时调用。 |
| `OnCollisionStay(collision)` | 每帧对每个仍与其他碰撞体或刚体接触的碰撞体或刚体调用一次。 |
| `OnCollisionExit(collision)` | 此碰撞体或刚体停止接触另一个刚体或碰撞体时调用。 |
| `OnCollisionEnter2D(collision)` | 另一个碰撞体开始接触此对象的碰撞体时调用（仅限 2D 物理）。 |
| `OnCollisionStay2D(collision)` | 另一个对象的碰撞体与此对象的碰撞体保持接触时，每帧调用一次（仅限 2D 物理）。 |
| `OnCollisionExit2D(collision)` | 另一个对象的碰撞体停止接触此对象的碰撞体时调用（仅限 2D 物理）。 |
| `OnControllerColliderHit(hit)` | 此对象上的 `CharacterController` 在移动时撞到碰撞体时调用。 |

### 触发器事件

| 事件 | 说明 |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| `OnTriggerEnter(other)` | 一个 GameObject 与另一个 GameObject 碰撞时调用。 |
| `OnTriggerStay(other)` | 每次物理更新时，对每个仍接触触发器的其他碰撞体调用一次。 |
| `OnTriggerExit(other)` | 另一个碰撞体停止接触触发器时调用。 |
| `OnTriggerEnter2D(collision)` | 另一个对象进入此对象上的触发器碰撞体时调用（仅限 2D 物理）。 |
| `OnTriggerStay2D(collision)` | 另一个对象仍处于此对象的触发器碰撞体内时，每帧调用一次（仅限 2D 物理）。 |
| `OnTriggerExit2D(collision)` | 另一个对象离开此对象上的触发器碰撞体时调用（仅限 2D 物理）。 |

### 鼠标事件

| 事件 | 说明 |
|-----------------------|--------------------------------------------------------------------------------|
| `OnMouseDown()` | 鼠标指针位于 Collider 上方，玩家按下鼠标键时调用。 |
| `OnMouseDrag()` | 玩家在 Collider 上按下鼠标键并保持按住时调用。 |
| `OnMouseEnter()` | 鼠标指针进入 Collider 时调用。 |
| `OnMouseExit()` | 鼠标指针离开 Collider 时调用。 |
| `OnMouseOver()` | 鼠标指针位于 Collider 上方时，每帧调用一次。 |
| `OnMouseUp()` | 玩家松开鼠标键时调用。 |
| `OnMouseUpAsButton()` | 在同一个 Collider 上按下并松开鼠标键时调用。 |

### 应用程序事件

| 事件 | 说明 |
|-----------------------------|-----------------------------------------------------------------------------|
| `OnApplicationQuit()` | 应用程序退出前调用。 |
| `OnApplicationPause(pause)` | 应用程序因失去或重新获得焦点而暂停或恢复时调用。 |
| `OnApplicationFocus(focus)` | 玩家的应用程序窗口获得或失去焦点时调用。 |

### Animator 事件

| 事件 | 说明 |
|----------------------------|----------------------------------------------------------|
| `OnAnimatorMove()` | `Animator` 执行动画位移时调用。 |
| `OnAnimatorIK(layerIndex)` | 设置动画 IK（逆向运动学）时调用。 |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | 进入带有 CCK `StateMachineCallbackSender` 的 Animator 状态，且发送器指向当前脚本时调用。 |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | 退出该状态时调用。 |

`StateMachineCallbackSender` 使用相对于 Animator 的路径查找接收脚本。对于远端角色和其他玩家生成的道具，只有关闭 `localOnly` 选项时才会转发回调。

### 粒子事件

| 事件 | 说明 |
|----------------------------------|-------------------------------------------------------------------------------------------|
| `OnParticleCollision(other)` | 粒子撞到 Collider 时调用。 |
| `OnParticleSystemStopped()` | 粒子系统中的粒子全部消亡，且不会再生成新粒子时调用。 |
| `OnParticleTrigger()` | Particle System 中有粒子满足触发器模块的条件时调用。 |
| `OnParticleUpdateJobScheduled()` | Particle System 的内置更新作业已调度时调用。 |

### Transform 事件

| 事件 | 说明 |
|------------------------------------|-------------------------------------------------------------------|
| `OnTransformParentChanged()` | Transform 的直接或间接父节点发生变化时调用。 |
| `OnTransformChildrenChanged()` | Transform 的子节点列表发生变化时调用。 |
| `OnBeforeTransformParentChanged()` | Transform 的父节点发生变化前调用。 |

### 渲染事件

| 事件 | 说明 |
|--------------------------------------|------------------------------------------------------------------------------------------|
| `OnBecameVisible()` | 渲染器进入任意摄像机的可见范围时调用。 |
| `OnBecameInvisible()` | 渲染器不再对任何摄像机可见时调用。 |
| `OnWillRenderObject()` | 对象可见且不属于 UI 元素时，对每台能看到该对象的摄像机分别调用。 |
| `OnRenderObject()` | 摄像机渲染完场景后调用。 |
| `OnPreCull()` | 摄像机剔除场景对象前调用。 |
| `OnPreRender()` | 摄像机渲染场景前调用。 |
| `OnPostRender()` | 摄像机完成场景渲染后调用。 |
| `OnRenderImage(source, destination)` | 摄像机完成渲染后调用，可在此修改 Camera 输出的最终图像。 |
| `OnDrawRuntimeGizmos()` | 游戏绘制运行时辅助标记时调用。[DebugAPI](./debug-api) 的绘制方法只能在这个事件中调用。 |

### Canvas 事件

| 事件 | 说明 |
|-------------------------------------|---------------------------------------------------------|
| `OnCanvasGroupChanged()` | CanvasGroup 发生变化时调用。 |
| `OnRectTransformRemoved()` | RectTransform 被移除时调用。 |
| `OnRectTransformDimensionsChange()` | RectTransform 的尺寸发生变化时调用。 |

### 关节事件

| 事件 | 说明 |
|----------------------------|------------------------------------------------------------------|
| `OnJointBreak(breakForce)` | 挂在同一个 GameObject 上的关节断开时调用。 |
| `OnJointBreak2D(joint)` | 挂在同一个 GameObject 上的 `Joint2D` 断开时调用。 |
