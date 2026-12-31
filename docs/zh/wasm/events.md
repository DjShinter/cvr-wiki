---
title: 事件
description: ChilloutVR WASM 脚本可接收的所有事件及其签名、触发时机、适用客户端和内容类型，以及不会触发的 Unity 事件和脚本执行顺序。
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "e9b3b6bbe564"
---

脚本中只要定义了与事件名称和签名一致的方法，就能接收相应的事件，和 Unity 调用 `MonoBehaviour` 的 `Update` 方法一样。本页列出游戏发送的所有事件、各自的触发时机和适用范围，以及能够通过编译但在 ChilloutVR 中不会运行的 Unity 事件。

## 脚本接收事件的方式 [#how-your-script-receives-events]

参照下表，编写名称和参数完全一致的实例方法。方法可以是 `private`，但加上 `override` 会导致编译失败。如果方法名正确但参数类型不同，虽然能通过编译，运行时调用却会失败并在日志中报错，因此务必使用表中的原始签名。

多个脚本也可以共用基类中的事件方法。此时应将方法声明为 `protected`，因为构建时无法调用基类中的 `private` 方法，会报错 `CS0122`。

事件不会通过网络同步。各客户端分别为本地加载的内容副本触发事件，具体在哪些客户端触发见下表。除另有说明外，世界、道具和 avatar 脚本都能接收这些事件，但 avatar 脚本在事件方法中仍无法调用大部分 API（见 [avatar 脚本](permissions.md#avatar-scripts)）。如果内容中的所有脚本都未定义某个事件，游戏通常会跳过该事件。唯一的例外是，只要内容中至少有一个脚本处于启用状态，游戏就会为 `Update`、`LateUpdate`、`FixedUpdate` 和三个 `Post` 事件调用模块，无论脚本是否定义了这些方法。

## 生命周期事件 [#lifecycle-events]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `Awake` | `void Awake()` | 对象首次进入活动状态时触发一次。此时内容中所有脚本均已取得 Inspector 中设置的值。 |
| `OnEnable` | `void OnEnable()` | 活动对象上的组件每次启用时。 |
| `Start` | `void Start()` | 在已启用脚本首次执行 `Update` 前触发一次。 |
| `OnDisable` | `void OnDisable()` | 每次禁用组件或停用其对象时，以及 `OnDestroy` 之前。 |
| `OnDestroy` | `void OnDestroy()` | 对象被销毁或内容被移除时。 |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | 在游戏中加载内容时触发一次，紧接在应用 Inspector 中的值之后，先于 `Awake`。 |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | 在 Unity 编辑器中构建时，紧接在保存 Inspector 中的值之前触发。游戏中不会触发。 |

[脚本生命周期](runtime-lifecycle.md)介绍完整的执行顺序以及内容移除时的行为。[序列化](serialization.md#running-code-around-serialization)中有这两个序列化事件的示例。

## 帧事件 [#frame-events]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `Update` | `void Update()` | 每帧一次。 |
| `LateUpdate` | `void LateUpdate()` | 每帧一次，在动画更新之后。 |
| `FixedUpdate` | `void FixedUpdate()` | 每个物理步触发一次，每帧可能触发零次或多次。步长取决于玩家的帧率设置或头显刷新率，因此应读取 `Time.fixedDeltaTime`。 |
| `PostUpdate` | `void PostUpdate()` | 游戏和其他所有脚本均执行完 `Update` 后。 |
| `PostLateUpdate` | `void PostLateUpdate()` | 在 `LateUpdate` 之后，游戏已更新本帧中所有玩家的位姿。适合在此读取骨骼和视点的最终位置。 |
| `PostFixedUpdate` | `void PostFixedUpdate()` | 每个物理步结束时，所有 `FixedUpdate` 均已执行完毕。 |
| `OnInputReady` | `void OnInputReady()` | 每帧一次，在游戏采集完输入时。在此读取 `CVRInput`。只有世界脚本在此设置的输入覆盖值才会生效（见 [CVR 输入](api/cvr-input.md)）。 |

每个客户端上，活动对象中的所有已启用脚本均会接收到帧事件。

## 物理事件 [#physics-events]

Unity 将这些事件发送给碰撞体所在 GameObject 上的脚本，或该碰撞体所属 `Rigidbody` 所在 GameObject 上的脚本。和 Unity 中一样，已禁用的脚本也会接收这些事件。

| 事件 | 签名 | 当前游戏版本中的触发情况 |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 会触发，限于既不属于玩家也不属于道具的碰撞体。 |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | 会触发，适用的碰撞体同上，在其停留于触发器内时每个物理步触发一次。 |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | 会触发，适用的碰撞体同上。 |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | 会触发，限于既不属于玩家也不属于道具的碰撞体。 |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | 会触发，适用的碰撞体同上。 |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | 会触发，适用的碰撞体同上。 |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)`，其余两项的参数相同 | 不会触发。 |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)`，其余两项的参数相同 | 不会触发。 |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | 不会触发。 |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | 不会触发。 |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | 不会触发。 |
| `OnParticleTrigger` | `void OnParticleTrigger()` | 不会触发。 |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | 不会触发。 |

当玩家的碰撞体或道具内的任意碰撞体接触脚本所在对象的碰撞体时，游戏会改为发送下文所述的[玩家事件](#player-events)或[道具事件](#prop-events)，这类接触不会触发 `OnTriggerEnter` 或 `OnCollisionEnter`。

## 渲染事件 [#rendering-events]

| 事件 | 签名 | 当前游戏版本中的触发情况 |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | 会触发，任意摄像机开始看到对象时，发送给渲染器所在的对象。 |
| `OnBecameInvisible` | `void OnBecameInvisible()` | 会触发，所有摄像机均已看不到对象时。 |
| `OnWillRenderObject` | `void OnWillRenderObject()` | 会触发，每个即将渲染该对象的摄像机各触发一次。 |
| `OnRenderObject` | `void OnRenderObject()` | 会触发，在摄像机完成场景渲染后。 |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()`，其余两项同样无参数 | 不会触发。 |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | 不会触发。 |

渲染事件按摄像机执行，而一帧内可能有多个摄像机进行渲染，例如镜面和便携摄像机，因此应尽可能减少在这些事件中执行的操作。

## 动画、音频和 Transform 事件 [#animation-audio-and-transform-events]

| 事件 | 签名 | 当前游戏版本中的触发情况 |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | 会触发，发送给 `Animator` 所在的对象。和 Unity 中一样，此时 Animator 不再自动应用根运动。 |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | 不会触发。 |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | 不会触发。 |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | 不会触发。 |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | 不会触发。 |

## 鼠标事件 [#mouse-events]

`OnMouseEnter`、`OnMouseOver`、`OnMouseExit`、`OnMouseDown`、`OnMouseUp`、`OnMouseUpAsButton` 和 `OnMouseDrag` 均可通过编译，但无论在桌面模式还是 VR 模式下，任何内容类型均不会收到这些事件。要响应点击，可使用 UI 的 `Button` 或 CVR Interactable 调用脚本方法（见[从 Unity 事件调用脚本](unity-events-rewiring.md)），也可读取 `CVRInput` 并自行进行射线检测（见[道具脚本指南](prop-scripting.md#raycasting-from-a-prop)）。

## 玩家事件 [#player-events]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | 玩家加入实例时，在每个客户端上触发。由于客户端先加载世界，再连接到实例，世界脚本还会收到本地玩家和所有已在实例中的玩家对应的事件。道具或 avatar 脚本只会收到内容加载后加入的玩家对应的事件。在 `Start` 中通过 `Player.GetAllPlayers()` 获取其他玩家，并跳过已经记录的玩家。 |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | 玩家离开时，在每个客户端上触发。本地客户端断开与实例的连接时，也会收到本地玩家对应的事件。 |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | 任意玩家重生时，在每个客户端上触发。 |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | 玩家的碰撞体进入与脚本位于同一 GameObject 上的触发器时，在 Unity 检测到此次进入的各客户端上触发。 |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | 玩家停留在触发器内时，每个物理步触发一次。脚本还必须定义 `OnTriggerStay(Collider)`，即使方法体为空也可以，否则此事件不会触发。 |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | 玩家离开触发器时。 |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | 玩家的碰撞体与脚本所在 GameObject 上的碰撞体发生碰撞时。 |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | 接触持续期间。脚本还必须定义 `OnCollisionStay(Collision)`。 |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | 接触结束时。 |

前三种事件会发送给所有定义了对应方法且已启用的脚本。触发器和碰撞事件只会发送给被接触的 GameObject 上的脚本，而且不会指明接触的是该对象上的哪个碰撞体。如果需要区分各区域，可为每个区域单独创建一个 GameObject。收到 `Player` 后，实际使用时对应的玩家可能已经离开，因此事件处理方法应先执行 `if (player == null) return;`。

## 道具事件 [#prop-events]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | 实例中的任意道具生成完毕时，在每个客户端上触发。 |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | 任意道具被移除时，在每个客户端上触发。 |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | 道具内的某个碰撞体进入脚本所在 GameObject 上的触发器时。`other` 是道具上的碰撞体。 |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | 该碰撞体停留在触发器内时。脚本还必须定义 `OnTriggerStay(Collider)`。 |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | 该碰撞体离开触发器时。 |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | 道具内的某个碰撞体与脚本所在 GameObject 上的碰撞体发生碰撞时。 |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | 接触持续期间。脚本还必须定义 `OnCollisionStay(Collision)`。 |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | 接触结束时。 |

下面的触发器脚本可处理玩家、道具和其他对象，适用于世界或道具。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## 传送门事件 [#portal-events]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | 实例中出现传送门时，在每个客户端上触发。 |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | 传送门关闭时，在每个客户端上触发。 |

## 实例所有者与网络消息 [#instance-owner-and-network-messages]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | 游戏服务器报告实例所有者变更时，在每个客户端上触发。 |

不要依靠 `OnInstanceOwnerChange` 或 `Networking.GetInstanceOwner()` 选取权威端。当前游戏版本中的 `GetInstanceOwner()` 无法返回实际的玩家，而此事件只报告游戏服务器通知的变更，因此脚本可能始终无法获知实例所有者。[网络通信](networking.md#authority-patterns)介绍可行的选取方式。

网络消息没有对应的事件方法。脚本须自行订阅 `Networking.OnReceiveMessage`，并在销毁时取消订阅。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

内容每次收到消息时都会调用此委托，无论订阅该事件的脚本是否启用。[网络通信](networking.md)介绍消息发送方式、限制以及如何处理后加入的玩家。

## 世界权限事件 [#world-permissions-event]

| 事件 | 签名 | 触发时机 |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` 或 `void OnWorldPermissionsChanged(WorldPermissions permissions)` | 适用于世界脚本。加载世界并应用玩家此前保存的选项时触发一次，之后每当玩家应用新选项时再次触发。当前游戏版本中，佩戴者本地的 avatar 副本也会收到此事件，但道具和其他玩家客户端上的该 avatar 副本均不会收到（见[世界权限](world-permissions.md#props-and-avatars)）。 |

`OnWorldPermissionsChanged` 会发送给世界中的所有脚本，无论是否启用。模块不会捕获此事件中抛出的异常，一旦发生异常，调用就会终止，日志中会出现 `TrapException`，因此应在事件方法内部捕获异常。[世界权限](world-permissions.md)介绍权限请求界面及其字段。

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## 不会运行的事件 [#events-that-never-run]

`OnServerInitialized()`、`OnConnectedToServer()`、`OnGUI()`、`OnApplicationQuit()`、`OnApplicationFocus(bool)` 和 `OnApplicationPause(bool)` 在 `WasmBehaviour` 中都是空实现，定义这些方法没有效果。在 Unity 编辑器中，脚本是普通组件，因此 `OnValidate`、`Reset` 和 `OnDrawGizmos` 等编辑器回调会在组件上运行，但游戏中不会运行。

## 执行顺序 [#execution-order]

`[DefaultExecutionOrder]` 可以通过编译，但在当前 CCK 中没有效果。构建时所有脚本都被赋予相同的执行顺序，因此无法依靠各脚本处理同一事件的先后顺序。这既适用于帧事件、`Post` 事件、`OnInputReady`、`OnInstanceOwnerChange` 以及发送给所有脚本的玩家、道具和传送门事件，也适用于 Unity 按对象调用的 `Awake`、`OnEnable`、`Start`、`OnDisable`、`OnDestroy` 以及触发器和碰撞事件。脚本相对于游戏自身系统和其他内容的执行先后也没有保证。如果两个脚本必须按顺序执行，可以让先执行的脚本调用后一个脚本，也可以将后半部分逻辑放在相应的 `Post` 事件中，等所有脚本完成对应阶段后再执行。以下世界或道具脚本由管理脚本直接调用其他脚本。

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

如果某个脚本在上述共用事件中抛出异常且没有捕获，当帧还未轮到执行的脚本就会错过该次事件（见[脚本的运行方式](architecture.md#when-your-script-throws)）。

## 从 Unity 事件调用脚本方法 [#calling-your-methods-from-unity-events]

在世界或道具中，可以在 Inspector 中配置 UI 的 `Button`、`Toggle`、`Slider` 或 CVR Interactable，使其调用脚本方法。方法必须是 `public`，带有 `[ExternallyVisible]` 特性，并且无参数或仅接受一个 `int`、`float`、`string`、`bool` 或 `UnityEngine.Object` 类型的参数。动画事件无法直接调用此类方法。[从 Unity 事件调用脚本](unity-events-rewiring.md)介绍配置方法以及调用无效果时的排查方式。

## 相关页面 [#related]

[脚本生命周期](runtime-lifecycle.md)按从加载到移除的顺序介绍这些事件。[脚本的访问范围](permissions.md)解释在事件中调用 API 时可能抛出异常的原因，[性能](performance.md)介绍如何降低帧事件的执行开销。
