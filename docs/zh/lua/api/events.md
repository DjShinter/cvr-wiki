---
title: "事件"
description: "游戏在 ChilloutVR Lua 脚本中调用的函数，包括 Unity 事件和游戏事件，以及它们的执行时机、时间限制和出错后的行为。"
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

要处理某个事件，只需定义与该事件同名的全局函数，游戏就会调用它。事件分为两类。一类是 Unity 事件，如 `Start`、`Update` 以及碰撞和触发器回调，由 `CVR Lua ClientBehaviour` 组件自身提供。另一类是与玩家、avatar、道具、实例连接和 VR 模式切换有关的游戏事件。

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## 事件函数的识别方式 [#how-the-game-finds-your-functions]

游戏在脚本的顶层代码执行完毕后立即检查一次脚本的全局函数，之后只会调用此时已经存在的事件函数，因此须在文件顶层定义这些函数。顶层代码执行结束时尚未定义的事件函数（例如在 `Start` 内定义的函数）不会被调用。事件函数必须是全局函数，`local function Update()` 不会被调用。

大多数事件只在组件处于活动状态且已启用时执行。`Awake`、`Start`、`OnEnable`、`OnDisable`、`OnDestroy` 和 `OnApplicationQuit` 则遵循 Unity 原有的规则。如果 GameObject 初始处于非活动状态，其上的脚本要等到该对象首次激活才会运行，顶层代码也是如此。

许多 Unity 事件会传入 Unity 对象，例如`Collider`（在 `OnTriggerEnter` 中）或 `Collision`（在 `OnCollisionEnter` 中）。须加载这些类型所属的模块，通常在脚本开头写上 `UnityEngine = require("UnityEngine")`，这样函数才能接收到相应的对象。

组件的 `Start` 执行时开始接收游戏事件。此时已在实例中的玩家不会触发 `OnPlayerJoined`。如果需要获取所有玩家，可读取 `PlayerAPI.RemotePlayers`，将读取操作放在 `Start` 中。

其他脚本不能通过 `CallGlobalFunction` 调用当前脚本的事件函数，否则当前脚本会报错并停止运行，详见 [Lua 脚本组件](./lua-behaviour#methods)。

世界或道具中的 CVR Interactable 也能调用脚本中的函数。添加 Lua Function Call 操作，将挂有 `CVR Lua ClientBehaviour` 的 GameObject 拖入 Lua Behaviour，并在 Global Function Name 中输入函数名。游戏会不带参数地调用该全局函数，时间限制与事件相同，均为 1 秒。如果脚本没有定义此名称对应的函数，则不会执行任何操作。如果名称对应脚本已定义的事件函数，脚本会报错 `... is a Game Event function, and can't be manually called!` 并停止运行。可执行此操作的触发条件见 [CVR Interactable](/cck/components/cvr-interactable)。

## 启动顺序 [#startup-order]

1. 在脚本收到首个事件（通常是对象激活时的 `Awake`）之前，先执行脚本的顶层代码。将 `require` 调用、常量和函数定义放在这里。
2. 依次执行 `Awake`、`OnEnable` 和 `Start`。
3. 组件启用期间，`Update`、`LateUpdate` 和 `FixedUpdate` 每帧或每个物理步执行一次，其他事件则在发生时触发。
4. 对象禁用或内容卸载时执行 `OnDisable` 和 `OnDestroy`。

## 时间限制 [#time-limits]

| 代码 | 时间限制 |
| --- | --- |
| 脚本的顶层代码 | 5 秒 |
| 每次事件调用，例如一次 `Update` | 1 秒 |
| 每次 `CallGlobalFunction` 调用 | 1 秒 |

代码执行超时会被终止，并报错 `Method <name> took too long to execute.`（顶层代码的名称为 `RunScript`），之后按下一节的规则处理。正常脚本有充足的执行时间，只有陷入无限循环或在一帧内处理大量工作才会达到此限制。将耗时较长的工作分摊到多帧执行。

## 错误处理 [#when-something-goes-wrong]

事件函数中发生 Lua 错误会使脚本彻底停止运行。这包括调用被拒绝、尝试调用 `nil` 值、执行 `error(...)`、`assert` 断言失败以及执行超时。游戏会记录以 `Script Runtime Exception (Deferred): ` 开头的日志，之后附上错误消息和行号，并禁用组件，不再调用脚本中的任何函数。由于 `pcall` 和 `xpcall` 均不可用，脚本无法捕获错误。脚本会一直停止运行，直至内容重新加载，即重新生成道具、重新加载 avatar 或重新加入世界。

顶层代码中的错误会记录为 `Script Runtime Exception: ...`，无法解析的代码则记录为 `Syntax Error: ...`。发生语法错误后，整个脚本都不会运行。发生运行时错误后，顶层代码在出错的行停止执行，此前定义的函数仍可作为事件回调执行，而此行之后的内容则不存在。

脚本停止运行时，玩家不会看到提示消息。错误会记录在 `Player.log` 中以 `[Lua]` 开头的行内，同时也会出现在游戏主菜单的 Lua 控制台中。如果脚本似乎没有执行任何操作，可在其中一处查看错误。

## 游戏事件 [#game]

### 玩家事件 [#player-events]

| 事件 | 说明 |
| --- | --- |
| `OnPlayerJoined(remotePlayer)`（参数：[Player](player-api#player)） | 远端玩家加入实例时调用。 |
| `OnPlayerLeft(remotePlayer)`（参数：[Player](player-api#player)） | 远端玩家离开实例时调用。 |

### avatar 事件 [#avatar-events]

| 事件 | 说明 |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)`（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 本地玩家的 avatar 加载完成时调用。 |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)`（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 本地玩家的 avatar 被清除时调用。 |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)`（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 远端玩家的 avatar 加载完成时调用。 |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)`（参数：[Avatar](avatar-api#avatar)、[Player](player-api#player)） | 远端玩家的 avatar 被清除时调用。 |

这四个事件只针对实际的 avatar 触发。玩家的 avatar 正在加载、在本地客户端被屏蔽或加载失败时，用于替代显示的 [Lookalike](/avatars/lookalikes) 或备用形象均不会触发这些事件。因此，如果某个 avatar 始终未能在本地客户端加载，就不会在该客户端触发加载完成事件。2026.6.0 之前的版本中，avatar 被屏蔽或加载失败时显示的占位形象也会触发这些事件。如果远端 avatar 因距离过远或超过显示数量限制而隐藏，只要连续隐藏时间未达到 60 秒（默认值），就仍视为已加载。达到该时间后，游戏会卸载 avatar 并触发 `OnRemotePlayerAvatarClear`，再次显示并加载完成后则重新触发 `OnRemotePlayerAvatarLoaded`。

如果远端 avatar 需要等待佩戴者的首份位姿和 avatar 设置，游戏会在等待期间让该 avatar 保持非活动状态，直到等待结束才触发 `OnRemotePlayerAvatarLoaded`。如果等待期间收到了一整组同步参数，游戏会在触发事件前与 avatar 的同步布局核对，只有匹配时才应用。因此，该事件本身无法说明参数是否已同步。

### 实例事件 [#instances-events]

| 事件 | 说明 |
| --- | --- |
| `OnInstanceConnected()` | 客户端连接到在线实例时调用。 |
| `OnInstanceDisconnected()` | 客户端与在线实例断开连接时调用。 |
| `OnInstanceConnectionLost()` | 与在线实例的连接丢失时调用。 |
| `OnInstanceConnectionRecovered()` | 与实例的连接恢复时调用。 |

### 道具事件 [#spawnable-events]

| 事件 | 说明 |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)`（参数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | 道具生成时调用。 |
| `OnSpawnableDestroyed(spawnable, spawner)`（参数：[Spawnable](spawnable-api#spawnable)、[Player](player-api#player)） | 道具被删除时调用。 |

### VR 模式切换事件 [#vr-mode-switch-events]

| 事件 | 说明 |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | 在桌面模式与 VR 模式之间开始切换的前一帧调用。此时切换仍可能失败。 |
| `OnPostVRModeSwitch(switchingToXR : bool)` | 模式切换成功后的下一帧调用。 |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | 模式切换失败后的下一帧调用。 |

## Unity 事件 [#unity]

这些是 Unity 的 `MonoBehaviour` 消息，游戏会以相同的名称转发给脚本。

### 常规事件 [#general-events]

| 事件 | 说明 |
| --- | --- |
| `Awake()` | 脚本实例加载时调用一次。 |
| `Start()` | 首次 `Update` 之前调用一次。 |
| `Update()` | 每帧调用。 |
| `FixedUpdate()` | 每个物理步调用。 |
| `LateUpdate()` | 每帧在所有 `Update` 调用完成后调用。 |
| `OnEnable()` | 组件变为已启用且处于活动状态时调用。 |
| `OnDisable()` | 组件变为禁用状态时调用。 |
| `OnDestroy()` | 组件销毁时调用，例如所在内容卸载时。 |

:::note
ChilloutVR 在 VR 模式下根据头显刷新率设置物理更新频率，在桌面模式下则根据目标帧率设置，范围为 30 Hz 至 144 Hz，帧率下降时还会降低物理更新频率。因此，不同玩家客户端上的 `FixedUpdate` 执行频率可能不同，计算时应乘以 `UnityEngine.Time.fixedDeltaTime`，避免假定时间步长固定。
:::

### 特殊执行顺序事件 [#special-execution-order-events]

| 事件 | 说明 |
| --- | --- |
| `OnPostFixedUpdate()` | 与 `FixedUpdate()` 相同，但在该帧中其他所有 `FixedUpdate()` 之后执行。 |
| `OnPostUpdate()` | 与 `Update()` 相同，但在该帧中其他所有 `Update()` 之后执行。 |
| `OnPostLateUpdate()` | 与 `LateUpdate()` 相同，但在该帧中其他所有 `LateUpdate()` 之后执行。 |

### 碰撞事件 [#collision-events]

| 事件 | 说明 |
| --- | --- |
| `OnCollisionEnter(collision)` | 当前碰撞体或刚体开始与其他碰撞体或刚体接触。 |
| `OnCollisionStay(collision)` | 双方保持接触期间，每个物理步调用。 |
| `OnCollisionExit(collision)` | 双方结束接触。 |
| `OnCollisionEnter2D(collision)` | `OnCollisionEnter` 的 2D 版本。 |
| `OnCollisionStay2D(collision)` | `OnCollisionStay` 的 2D 版本。 |
| `OnCollisionExit2D(collision)` | `OnCollisionExit` 的 2D 版本。 |
| `OnControllerColliderHit(hit)` | 当前游戏版本中 Lua 无法使用此事件。游戏无法将碰撞信息传给 Lua，因此定义此函数后，该对象上的 `CharacterController` 首次撞到碰撞体时就会使脚本停止运行。 |

### 触发器事件 [#trigger-events]

| 事件 | 说明 |
| --- | --- |
| `OnTriggerEnter(other)` | 碰撞体进入当前触发器。 |
| `OnTriggerStay(other)` | 每个物理步对触发器内的每个碰撞体调用一次。 |
| `OnTriggerExit(other)` | 碰撞体离开当前触发器。 |
| `OnTriggerEnter2D(collision)` | `OnTriggerEnter` 的 2D 版本。 |
| `OnTriggerStay2D(collision)` | `OnTriggerStay` 的 2D 版本。 |
| `OnTriggerExit2D(collision)` | `OnTriggerExit` 的 2D 版本。 |

### 鼠标事件 [#mouse-events]

| 事件 | 说明 |
| --- | --- |
| `OnMouseDown()` | 鼠标指针位于碰撞体上时按下鼠标键。 |
| `OnMouseDrag()` | 在碰撞体上按下鼠标键后持续按住。 |
| `OnMouseEnter()` | 鼠标指针进入碰撞体范围。 |
| `OnMouseExit()` | 鼠标指针离开碰撞体范围。 |
| `OnMouseOver()` | 鼠标指针位于碰撞体上时每帧调用。 |
| `OnMouseUp()` | 松开鼠标键。 |
| `OnMouseUpAsButton()` | 松开鼠标键时，指针仍位于按下鼠标键时所在的碰撞体上。 |

### 应用程序事件 [#application-events]

| 事件 | 说明 |
| --- | --- |
| `OnApplicationQuit()` | 游戏退出前调用。 |
| `OnApplicationPause(pause)` | 游戏暂停或恢复运行。 |
| `OnApplicationFocus(focus)` | 游戏窗口获得或失去焦点。 |

### Animator 事件 [#animator-events]

| 事件 | 说明 |
| --- | --- |
| `OnAnimatorMove()` | `Animator` 产生动画位移时调用。 |
| `OnAnimatorIK(layerIndex)` | `Animator` 设置 IK 时调用。 |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | 进入带有 CCK `StateMachineCallbackSender` 行为的 Animator 状态，且该行为指向当前脚本。 |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | 离开上述状态。 |

`StateMachineCallbackSender` 通过相对于 Animator 的路径查找接收回调的脚本。对于远端 avatar 以及由其他玩家生成的道具，只有关闭 `localOnly` 选项才会转发回调。

### 粒子事件 [#particle-events]

| 事件 | 说明 |
| --- | --- |
| `OnParticleCollision(other)` | 粒子撞到碰撞体。 |
| `OnParticleSystemStopped()` | 粒子系统中的所有粒子均已消失，且不会再生成新粒子。 |
| `OnParticleTrigger()` | 粒子满足触发器模块的条件。 |
| `OnParticleUpdateJobScheduled()` | 粒子系统的更新作业已调度。 |

### Transform 事件 [#transform-events]

| 事件 | 说明 |
| --- | --- |
| `OnTransformParentChanged()` | Transform 的直接或间接父节点发生变化。 |
| `OnTransformChildrenChanged()` | 子节点列表发生变化。 |
| `OnBeforeTransformParentChanged()` | 父节点变更之前调用。 |

### 渲染事件 [#rendering-events]

| 事件 | 说明 |
| --- | --- |
| `OnBecameVisible()` | 渲染器开始对任意摄像机可见。 |
| `OnBecameInvisible()` | 渲染器对所有摄像机均不可见。 |
| `OnWillRenderObject()` | 每个渲染该对象的摄像机均会触发一次。 |
| `OnRenderObject()` | 摄像机渲染场景后调用。 |
| `OnPreCull()` | 摄像机对场景执行剔除前调用。 |
| `OnPreRender()` | 摄像机渲染场景前调用。 |
| `OnPostRender()` | 摄像机完成渲染后调用。 |
| `OnRenderImage(source, destination)` | 摄像机完成渲染后调用，并传入源渲染纹理和目标渲染纹理。 |
| `OnDrawRuntimeGizmos()` | 游戏绘制运行时辅助标记时调用。[DebugAPI](./debug-api) 的绘制方法只在此处有效。 |

### Canvas 事件 [#canvas-events]

| 事件 | 说明 |
| --- | --- |
| `OnCanvasGroupChanged()` | `CanvasGroup` 发生变化。 |
| `OnRectTransformRemoved()` | `RectTransform` 被移除。 |
| `OnRectTransformDimensionsChange()` | `RectTransform` 尺寸变化。 |

### 关节事件 [#joint-events]

| 事件 | 说明 |
| --- | --- |
| `OnJointBreak(breakForce)` | 同一 GameObject 上的关节断开。 |
| `OnJointBreak2D(joint)` | 同一 GameObject 上的 `Joint2D` 断开。 |
