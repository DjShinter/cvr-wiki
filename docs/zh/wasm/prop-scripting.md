---
title: "道具脚本指南"
description: "ChilloutVR WASM 道具脚本的功能、道具所有者、生成者离开后的行为，以及瞄准、点击、射线检测和同步的常用写法。"
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a3f527bf71e1"
---

道具脚本会在所有已加载该道具且允许其脚本运行的客户端上执行（默认是生成者及其好友的客户端），因此不只是生成道具的玩家会运行脚本。道具脚本支持物理查询、`Camera.main`、玩家视点、`CVRInput` 和 `Networking`，也可以修改道具自身的对象。输入处理尤其容易出错：`UnityEngine.Input` 的读取调用只会返回 `0` 或 `false`，不会报错，游戏也不会向脚本分发 `OnMouse*` 事件。瞄准时应优先使用 `Camera.main`，取不到时再使用 `GetViewPoint()`，通过 `CVRInput.InteractRight`（桌面模式下的鼠标左键）和 `CVRInput.GripRight`（鼠标右键）读取按键，并且仅在生成者客户端上的副本中处理输入。

本页内容均已对照当前游戏版本（public-scripting 2026-12-31，构建 ID 27800895）和 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）核对。avatar 脚本可调用的接口与道具相同，但当前游戏版本没有为 avatar 脚本提供所有者，因此几乎所有 Unity 调用都会抛出异常（只有 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode` 可用），CVR 一侧则只有读取方法、`Networking` 和 `WasmUtils.GetOwnerContext` 能够执行（见[脚本的访问范围](/wasm/permissions/)）。

## 道具的所有者 [#who-owns-a-prop]

通过 `WasmUtils.GetOwnerContext()`，每个副本都可以判断自己所在的客户端与所有者的关系。

| 副本 | `GetOwnerContext()` | 可执行的操作 |
| --- | --- | --- |
| 生成者的客户端 | `CVRScriptOwnerContext.Self` | 下文的所有操作，以及仅限所有者执行的调用，例如 `Prop.Destroy()`。 |
| 其他所有客户端 | `CVRScriptOwnerContext.Other` | 可对本地的道具副本执行相同的读写操作。仅限所有者的调用会抛出 `requires Self owner context, this script runs as Other` 异常。 |

每个副本都会执行 `Start`、`Update` 等方法，也都可以移动自身副本中的对象，或切换对象的激活状态。除非游戏内置的道具同步机制同步了这些变化，或者脚本通过 `Networking` 发送了它们，否则变化只会留在当前客户端。因此，应仅在生成者客户端的副本中读取输入、修改共享状态和发送权威端的消息，其他副本则根据收到的消息更新。`Prop.GetCurrentProp().GetSpawner()` 会以 `Player` 的形式返回生成者，其他副本可据此判断消息的发送者是否为生成者。

副本加载时就会确定所有者，之后在其运行期间不会发生变化。这在生成者离开时尤为重要。

## 生成者离开后的行为 [#when-the-spawner-leaves]

服务器通知游戏移除某位玩家的道具时，游戏就会将其移除。如果生成者离开后道具仍然存在，其余副本会继续以 `Other` 身份运行。没有任何副本会成为所有者，所有客户端上仅限所有者执行的代码都将停止执行，而 `GetSpawner()` 返回的玩家对象在比较时等于 `null`。这些副本仍会收到生成者对应的 `OnPlayerLeft` 事件，因此可在此时冻结道具或隐藏已经失效的控件。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## 道具可用接口 [#what-works-in-a-prop]

读取操作包括读取方法和只读方法，可用于场景中的任意对象，预制件资源除外。写入操作包括写入方法及其他修改方法，只能用于脚本所在道具内的对象，对其他对象执行写入会抛出异常。标为仅限世界的调用在道具中可以编译和加载，但不会产生效果：它会返回 `0`、`false`、空值或首次使用时就会失败的非 `null` 对象，且不会抛出异常或写入日志。各成员的可用性徽标见[类型参考](/wasm/api/types/)中对应的类型页面。

| 类型 | 道具中可用 | 仅限世界（在道具中无效果） | 不可用 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | 所有查询：`Raycast`、`RaycastAll`、`RaycastNonAlloc`、`SphereCast*`、`BoxCast*`、`CapsuleCast*`、`Linecast`、`CheckSphere`、`CheckBox`、`CheckCapsule`、`OverlapSphere`、`OverlapBox`、`OverlapCapsule`、`ClosestPoint`、`ComputePenetration`、`GetIgnoreCollision`、`GetIgnoreLayerCollision`、`BakeMesh`。调用 `IgnoreCollision` 时，两个碰撞体都必须位于脚本所在道具内。也可读取 `gravity` 等设置 | 设置 `Physics.gravity` | `OverlapSphereNonAlloc`、`OverlapBoxNonAlloc`、`OverlapCapsuleNonAlloc`、`IgnoreLayerCollision`、`Simulate`、`SyncTransforms`（CCK 模块不提供这些成员，调用时构建会因编译失败而中止） |
| `UnityEngine.RaycastHit` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`articulationBody`、`triangleIndex`、`barycentricCoordinate`、`textureCoord`、`textureCoord2`、`lightmapCoord`。读取每一项都需要单独调用游戏接口 | | |
| `UnityEngine.Camera` | `Camera.main`、`Camera.current`、`Camera.allCameras`、所有读取方法，以及 `ScreenPointToRay`、`ViewportPointToRay`、`WorldToScreenPoint` 等转换方法。写入方法仅适用于脚本所在道具内的摄像机 | `Render`、`RenderWithShader`、`RenderToCubemap`、`CopyFrom`、命令缓冲区 | `CVR.CVRCamera`（见 [CVR 摄像机](/wasm/api/cvr-camera/)） |
| `UnityEngine.Transform`、`GameObject` | 读取场景中的任意对象（`position`、`rotation`、`forward`、`parent`、`Find`、`activeSelf`、`GetComponent`）。修改脚本所在道具内的对象（`position`、`SetActive`、`SetParent`） | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()` | |
| 构造函数 | 值对象和辅助对象：`new MaterialPropertyBlock()`、`new Keyframe(...)`、`new AnimationCurve(...)`、`new Gradient()`、`new NavMeshPath()`，以及 `new PhysicMaterial(...)` 和一个纹理构造函数 `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)`（将 `false` 传给 `createUninitialized`，因为游戏不接受未初始化的纹理） | `new Material(...)`、`new Mesh()`、其余 `new Texture2D(...)` 重载、`new RenderTexture(...)`、`new Texture3D(...)`、`new Cubemap(...)`、`new AnimationClip()`、`new GameObject()`。这些构造函数返回的对象虽然不等于 `null`，却不对应任何实际对象 | |
| `UnityEngine.Rigidbody` | 可读取场景中的任意刚体，包括 `velocity`、`drag` 和 `angularDrag`，游戏分别将这三项映射到 Unity 6 的 `linearVelocity`、`linearDamping` 和 `angularDamping`。可写入脚本所在道具内的刚体属性，并对其调用 `AddForce` | | `linearVelocity`、`linearDamping` 等 Unity 6 成员名称（CCK 模块未提供，引用这些名称会导致编译失败） |
| `UnityEngine.Animator` | 可在场景中的任意 Animator 上调用 `GetFloat`、`GetBool`、`GetInteger`。仅可对脚本所在道具内的 Animator 调用 `SetFloat`、`SetBool`、`SetTrigger` | | |
| `UnityEngine.AudioSource` | 对脚本所在道具内的 AudioSource 调用 `Play`、`Stop`、`PlayOneShot`、`PlayClipAtPoint`、所有读取方法，以及 `volume`、`pitch`、`spatialBlend` 和 `spread` 等写入方法 | 设置 `priority` 和 `spatialize`。两者均可读取 | `SetSpatializerFloat`（在任何内容中均返回 `false`） |
| `UnityEngine.Input` | | 所有成员，返回 `0`、`false` 或空字符串 | |
| `CVR.CVRInput` | 所有读取调用：`InteractRight`、`GripRight`、`Movement`、`Look`、`GetButtonDown`、`WasButtonDown`。注意事项见 [CVR 输入](/wasm/api/cvr-input/) | `Set*` 方法仅修改脚本自身的输入副本 | |
| `CVR.Player`、`CVR.LocalPlayer` | `LocalPlayer.PlayerObject`、`GetViewPoint`、`GetVoicePoint`、`GetNetworkId`、`GetUsername`、`GetCurrentHeight`、`GetSpawnedProps`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` | | `SetOriginPosition` 和 `SetOriginRotation` 会抛出 `NotImplementedException` |
| `CVR.AvatarPoint` | 全部十个读取方法（见 [CVR API](/wasm/api/cvr-bindings/#avatarpoint)） | | |
| `CVR.Prop` | `GetCurrentProp`、`GetSpawner`、`GetRootTransform`、`SetCollisionExcludeLayers`。`Destroy` 仅能在生成者的客户端调用 | | |
| `CVR.Networking` | `SendMessage`、`OnReceiveMessage`、`WillMessageBeDropped`、`NetworkCloggedPercentage`、`Ping` | | |
| Unity 事件 | `Start`、`Update`、`FixedUpdate`、触发器与碰撞事件、`OnInputReady`、玩家和道具事件 | | 游戏不会分发 `OnMouseDown`、`OnMouseUp`、`OnMouseEnter` 等 `OnMouse*` 事件（见[事件](/wasm/events/#mouse-events)） |
| `CVR.World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | | 所有成员（见[世界权限](world-permissions.md#props-and-avatars)） | |

射线检测也支持以射线为参数的重载。既可使用 `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`，也可分别传入起点和方向。Unity 中所有接受 `QueryTriggerInteraction` 参数的查询在此处同样接受该参数，并会原样传给游戏。

`Player.GetUserId()` 未列入表格，因为其返回值取决于当前世界的权限。只有当前世界获得读取用户 ID 的授权后，才会返回真实的用户 ID，否则返回全零 ID。

## 基于玩家视角的瞄准 [#aim-from-the-players-view]

道具脚本可以使用 `Camera.main` 获取游戏的主摄像机，即本地玩家的视角。游戏在桌面模式下也通过它确定自身指针的方向，此时沿摄像机前向向量发出的射线会穿过准星。这台摄像机不在脚本所在的道具内，因此可以读取 `transform.position` 和 `transform.forward`，但对其执行任何写入都会抛出异常。

备用方案是 `LocalPlayer.PlayerObject.GetViewPoint()`。它返回的点位于 avatar 头部骨骼上的视点位置，前向向量随头部骨骼旋转。如果 avatar 不是人形 avatar，备用视点位于玩家根对象正上方 1.6 m，朝向根对象的正前方，没有俯仰角。瞄准方向必须与准星一致时，应使用 `Camera.main`。

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## 桌面模式与 VR 的按键输入 [#read-clicks-on-desktop-and-in-vr]

在桌面模式下，游戏默认将鼠标左键绑定到 Interact，右键绑定到 Grab。这两项操作分别更新 `CVRInput.InteractRight`、`CVRInput.GripRight` 以及 `CVRButton.InteractRight`、`CVRButton.GripRight` 对应的标志位。在 VR 中，同一组字段的值来自右手手柄的扳机和握持键。包括道具脚本在内的所有脚本，每个输入帧都会收到更新后的 `CVRInput` 值。

通过比较当前帧和上一帧的状态自行判断按键是否刚刚按下。在当前 CCK 模块中，`WasPressedThisFrame` 和 `WasReleasedThisFrame` 在状态发生任何变化时都会返回 true，无法区分按下和松开（见 [CVR 输入](/wasm/api/cvr-input/#caveats-in-module-0086)）。

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` 没有表示菜单是否打开或玩家是否正在输入文字的标志。如果需要忽略用于操作菜单的点击，可在道具中添加 `CVRParameterStream`，将 `IsAnyMenuOpen`、`ChatBoxIsTyping` 和 `GrippedObjectRight` 写入 Animator，再由脚本通过 `Animator.GetFloat` 读取。同一个参数流还可以写入 `TriggerRightValue` 和 `GripRightValue`，两者与 `CVRInput.InteractRight` 和 `CVRInput.GripRight` 来自相同的输入。菜单打开时，游戏不会清零这些输入，因此点击菜单也会更新 `CVRInput.InteractRight`。

`UnityEngine.Input.GetMouseButton` 在道具中无效果，始终返回 `false`。

## 道具脚本中的射线检测 [#raycasting-from-a-prop]

下例结合了前面的几种处理方式。只有生成者客户端上的副本会处理输入，瞄准方向取自玩家视角，而且每次命中后，脚本都会先检查命中对象，再沿对象层级访问其他对象。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

如上例所示，应完整写出 `UnityEngine.Object`。CCK 构建时会为每个脚本添加 `using System;` 和其他几个命名空间，因此直接写 `Object` 会产生歧义，导致构建失败。

作用域检查用于处理特殊情况。当前游戏版本中，场景里所有仍然有效的对象，包括玩家和游戏自身的对象，都会报告 `ExternalContent`，因此允许读取其变换。预制件资源报告 `None`，对其执行任何读取操作都会抛出异常。如果碰撞体在射线命中后被销毁，`GetScopeContext` 仍会返回它原来的作用域，下一次对其执行调用时会抛出异常（日志中会出现 `NullReferenceException`）。对象被销毁后，`o == null` 为 true，因此 `Readable` 会先执行这项检查。检查只需一次调用，可以避免射线命中意外对象时在输入处理过程中抛出异常。写入仍需要 `Self`，因此移动命中对象或切换其激活状态前，应先检查该标志位。

有些道具创作者反映，访问玩家的变换或射线命中的游戏对象的变换时会遇到访问错误。当前游戏版本读取变换时不会出现这种错误。如果遇到此问题，应检查是否执行了写入操作。对象在命中后被销毁则会引发 `NullReferenceException`。

## 状态同步与后加入的玩家 [#syncing-state-and-late-joiners]

游戏内置的道具同步独立于脚本网络通信，不占用脚本预算。依赖该机制同步脚本造成的移动前，应使用两个客户端验证。如果其他玩家必须看到道具的位置，也可以通过 `Networking` 自行发送位置。

脚本决定的其他状态（例如选中项、分数或顺序）只会留在一个客户端，直到通过 `Networking.SendMessage` 发送出去。每个生成的道具都有独立的网络预算，持续发送速率为 8 KB/s，突发上限为 32 KB，队列容量为 256 KB。其消息只会传给这一个道具的各个副本。游戏不会重放消息，后来加载道具的客户端收不到此前发送的消息。因此，应让晚加载的副本在 `Start` 中向生成者请求当前状态，并让生成者客户端上的副本接收请求，向请求的发送者回复。[网络通信](networking.md#late-joiners)中有一个完整的道具示例，[掷骰子](/wasm/examples/prop/dice-roller/)则在规模更大的脚本中采用了同样的方式。

## 为什么调用没有效果，也没有报错？ [#why-a-call-silently-does-nothing]

依次排查以下可能的原因。

1. 确认调用是否仅限世界使用，在道具中无效果（`Input`、`Physics.gravity` 的写入方法、`AudioSource.priority` 和 `spatialize` 的写入方法、`Instantiate`、`new Material(...)`、`FileStorage`），或游戏是否完全不提供该接口（`AudioSource.SetSpatializerFloat`）。
2. 确认游戏是否分发该事件（`OnMouse*`）。
3. 检查写入目标是否位于脚本所在道具之外。这类调用会抛出异常，应在 `Player.log` 中查找错误。
4. 检查消息是否因超出网络限制而被丢弃（可通过 `Networking.WillMessageBeDropped` 提前判断）。
5. 确认代码是否在因所有者检查而提前返回的副本上执行，或者生成者是否已离开，导致没有任何副本具有所有者身份。

构建阶段的问题见[故障排查](/wasm/troubleshooting/)。

## 每帧开销 [#cost-per-frame]

道具脚本的时间额度总量为 500 ms，每秒补充 50 ms，每次调用可获得 2 至 50 ms（见[限制](/wasm/limits/)）。访问任意 Unity 成员都需要调用游戏接口，`RaycastHit` 的每个读取方法也不例外，因此应只读取一次 `hit.point`，并将结果存入局部变量。`Physics.OverlapSphere`、`OverlapBox` 和 `OverlapCapsule` 每次调用都会分配新的数组，此处不提供 NonAlloc 版本，条件允许时应按计时器设定的间隔执行，避免逐帧调用。如果每帧需要处理大量命中结果，则可使用 `RaycastNonAlloc`、`SphereCastNonAlloc`、`BoxCastNonAlloc` 和 `CapsuleCastNonAlloc`。

缓存 `Camera.main`、`LocalPlayer.PlayerObject` 和视点，并每隔一两秒刷新，因为玩家在桌面模式和 VR 之间切换时，主摄像机可能会更换。更多说明见[性能](/wasm/performance/)。

## 道具脚本的测试 [#testing-a-prop-script]

CCK 的编辑器测试模式以所有者身份运行每个脚本，`GetOwnerContext()` 始终返回 `Self`，因此其他副本的代码永远不会执行。应将道具上传到游戏中，使用另一个账号的第二个客户端进入同一实例来测试这部分代码。第二个账号必须是好友，或将道具的 Scripts 过滤选项设为 Show，因为使用默认过滤设置时，陌生人的客户端不会加载该道具的脚本副本。

1. 在第一个客户端生成道具，确认第二个客户端上的副本会跟随生成者更新。
2. 在第二个客户端加入前生成道具，确认晚加载的副本会请求并收到当前状态。
3. 如果道具会处理生成者离开的情况，在第二个客户端仍加载着该道具时，让生成者离开实例。

将 `WasmUtils.GetOwnerContext()` 的返回值连同标签一起在 `Start` 中写入日志，以便在各客户端的 `Player.log` 中识别对应的副本。

## 相关文档 [#related]

[道具脚本示例](/wasm/examples/prop/)结合实例说明推荐和应避免的写法，[绑定列表](/wasm/api/bindings-surface/)可检索所有成员，[网络通信](networking.md)介绍副本之间的消息传递，[AI 辅助编写脚本](/wasm/ai-assisted-authoring/)提供了一份可交给编程助手的说明。
