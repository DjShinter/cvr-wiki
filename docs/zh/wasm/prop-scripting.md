---
title: "道具脚本指南"
description: "CVR WASM 道具脚本的接口与限制，涵盖玩家视角瞄准、读取点击输入、射线检测、所有者端逻辑和状态同步。"
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

道具脚本通过道具链接器进行物理查询，也可使用 `Camera.main`、`Player.GetViewPoint()`、`CVR.CVRInput` 和 `Networking`。处理输入时尤其容易遇到限制，因为 `UnityEngine.Input` 的读取调用只会返回 `0` 或 `false`，不会报错，游戏也不会向脚本分发 `OnMouse*` 事件。瞄准时优先用 `Camera.main` 确定方向，取不到主摄像机时再用 `GetViewPoint()`。用 `CVRInput.InteractRight` 和 `CVRInput.GripRight` 分别读取交互和握持输入，在桌面模式下对应鼠标左键和右键，并且仅在 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 时处理输入。

本页内容均已用当前游戏版本 public-scripting 2026-12-08（构建 ID 27217775，即支持脚本的 2026.4.0 稳定版）和 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）核对。avatar 脚本也使用道具链接器，因此表中「仅限世界」一列同样适用于 avatar。不过，当前游戏版本没有为 avatar 脚本提供所有者上下文，调用任何带访问检查的成员都会抛出异常，因此「道具中可用」一列中的接口几乎都无法在 avatar 上使用。Unity 成员中只有 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode` 无需访问检查。CVR 一侧，avatar 脚本只能使用无需访问检查的读取方法、`Networking` 和 `WasmUtils.GetOwnerContext`。有关 avatar 所有者上下文的限制，见[权限与访问控制](/wasm/permissions/)。

## 无效果的调用 [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` 注册道具脚本可用的绑定。模块启动前，`WasmScripting.WasmVM` 会为道具链接器未定义的导入项逐一补上空存根。存根会将返回值清零，因此会得到 `0`、`false`、零向量或空字符串。如果调用的返回类型是对象，存根会返回原始句柄 `0`。模块只将句柄 `-1` 识别为 `null`，所以通过存根返回的对象不会被视为 `null`，但第一次使用该对象时就会失败。存根本身既不抛出异常，也不写日志，因此在道具中调用仅限世界的接口通常看不出任何效果。

如果调用的成员已绑定，但未通过访问检查，脚本中会抛出 `WasmAccessDeniedException`，宿主也会将错误写入 `Player.log`。详情见[编译错误排查与运行时调试](/wasm/errors-and-debugging/)。

## 道具可用接口对照表 [#capability-matrix-for-props]

表中的读取涵盖读取方法和其他只读方法，可用于场景中作用域为 `Self` 或 `ExternalContent` 的任何对象，预制件资源除外。写入涵盖写入方法和其他修改方法，只能用于脚本所在道具内的对象，即作用域为 `Self` 的对象。各成员的可用性标记见[类型参考](/wasm/api/types/)的对应类型页面。

| 类型 | 道具中可用 | 仅限世界（道具中以空存根处理） | 任何上下文均未绑定 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | 支持所有查询，包括 `Raycast`、`RaycastAll`、`RaycastNonAlloc`、`SphereCast*`、`BoxCast*`、`CapsuleCast*`、`Linecast`、`CheckSphere`、`CheckBox`、`CheckCapsule`、`OverlapSphere`、`OverlapBox`、`OverlapCapsule`、`ClosestPoint`、`ComputePenetration`、`GetIgnoreCollision`、`GetIgnoreLayerCollision`、`BakeMesh`。调用 `IgnoreCollision` 时，两个碰撞体都必须位于脚本所在的道具内。脚本也可读取 `gravity` 等设置 | 修改 `Physics.gravity` | `OverlapSphereNonAlloc`、`OverlapBoxNonAlloc`、`OverlapCapsuleNonAlloc`、`IgnoreLayerCollision`、`Simulate`、`SyncTransforms`（CCK 模块未提供这些成员，调用时会导致构建无法通过编译） |
| `UnityEngine.RaycastHit` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`articulationBody`、`triangleIndex`、`barycentricCoordinate`、`textureCoord`、`textureCoord2`、`lightmapCoord`。每读取一次属性就会发起一次宿主调用 | | |
| `UnityEngine.Camera` | `Camera.main`、`Camera.current`、`Camera.allCameras`、所有读取方法，以及 `ScreenPointToRay`、`ViewportPointToRay`、`WorldToScreenPoint` 等转换方法。写入方法仅适用于脚本所在道具内的摄像机 | `Render`、`RenderWithShader`、`RenderToCubemap`、`CopyFrom`、命令缓冲区 | `CVR.CVRCamera`（参见[CVR 摄像机](/wasm/api/cvr-camera/)） |
| `UnityEngine.Transform`、`GameObject` | 读取可针对场景中的任意对象（`position`、`rotation`、`forward`、`parent`、`Find`、`activeSelf`、`GetComponent`），而修改仅限脚本所在道具内的对象（`position`、`SetActive`、`SetParent`） | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()` | |
| 构造函数 | 值对象和辅助对象的构造函数，包括 `new MaterialPropertyBlock()`、`new Keyframe(...)`、`new AnimationCurve(...)`、`new Gradient()`、`new NavMeshPath()`。游戏还通过 Unity 2022 兼容性导入项提供 `new PhysicMaterial(...)` 和接受 8 个参数的 `new Texture2D(...)` 重载 | `new Material(...)`、`new Mesh()`、其余 `new Texture2D(...)` 重载、`new RenderTexture(...)`、`new Texture3D(...)`、`new Cubemap(...)`、`new AnimationClip()`、`new GameObject()`。由存根处理的构造函数会返回句柄为 `0` 的对象，该对象虽然非空，却不对应任何实际对象 | |
| `UnityEngine.Rigidbody` | 可读取场景中的任意刚体。游戏将 `velocity`、`drag` 和 `angularDrag` 的调用分别转给 Unity 6 的 `linearVelocity`、`linearDamping` 和 `angularDamping`。写入属性和调用 `AddForce` 仅限道具自身的刚体 | | CCK 模块未提供 `linearVelocity`、`linearDamping` 等 Unity 6 成员名，引用这些名称会导致编译失败 |
| `UnityEngine.Animator` | 可在场景中的任意 Animator 上调用 `GetFloat`、`GetBool`、`GetInteger` 读取参数。只有脚本所在道具内的 Animator 支持用 `SetFloat`、`SetBool`、`SetTrigger` 修改参数 | | |
| `UnityEngine.Input` | | 所有成员，仅返回 `0`、`false` 或空字符串 | |
| `CVR.CVRInput` | 所有读取调用均可用，包括 `InteractRight`、`GripRight`、`Movement`、`Look`、`GetButtonDown`、`WasButtonDown`，具体限制见 [CVR 输入](/wasm/api/cvr-input/) | `Set*` 方法仅修改当前虚拟机中的输入副本 | |
| `CVR.Player`、`CVR.LocalPlayer` | `LocalPlayer.PlayerObject`、`GetViewPoint`、`GetVoicePoint`、`GetNetworkId`、`GetUsername`、`GetCurrentHeight`、`GetSpawnedProps`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` | | `SetOriginPosition` 和 `SetOriginRotation` 虽已绑定，但调用时会抛出 `NotImplementedException` |
| `CVR.AvatarPoint` | 十个读取方法均可用，参见 [CVR 宿主函数](/wasm/api/cvr-bindings/#avatarpoint) | | |
| `CVR.Prop` | `GetCurrentProp`、`GetSpawner`、`GetRootTransform`、`SetCollisionExcludeLayers` 均可用，`Destroy` 则仅能在生成者的客户端调用 | | |
| `WasmScripting.Networking` | `SendMessage`、`OnReceiveMessage`、`WillMessageBeDropped`、`NetworkCloggedPercentage`、`Ping` | | |
| Unity 事件 | `Start`、`Update`、`FixedUpdate`、触发器与碰撞事件、`OnInputReady`，以及玩家和道具事件 | | 游戏不会分发 `OnMouseDown`、`OnMouseUp`、`OnMouseEnter` 等 `OnMouse*` 事件，详见[事件](/wasm/events/#mouse-events) |
| `CVR.World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | | 全部成员 | |

射线检测既支持直接传入射线的 `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` 重载，也支持分别传入起点和方向的重载。`Ray` 和 `RaycastHit` 都是普通结构体，通过线性内存复制。凡是在 Unity 中接受 `QueryTriggerInteraction` 的查询，在这里同样接受该参数，并会原样传给宿主。

## 基于玩家视角的瞄准 [#aim-from-the-players-view]

`Camera.main` 已向道具脚本开放，返回的是呈现本地玩家视角的游戏主摄像机。游戏在桌面模式下也用 `Camera.main` 确定指针方向（`ABI_RC.Core.InteractionSystem.ControllerRay`），此时沿摄像机前向向量发出的射线会穿过准星。由于这台摄像机不在道具内部，作用域为 `ExternalContent`，脚本可以读取 `transform.position` 和 `transform.forward`，但任何写入都会抛出异常。

取不到主摄像机时，可改用 `LocalPlayer.PlayerObject.GetViewPoint()`。它返回的 Transform 位于 avatar 的视点，以头部骨骼为父对象，因此前向向量会随头部骨骼转动。头部骨骼的俯仰角是否与桌面模式下的摄像机完全一致，取决于 avatar 和 IK，目前尚未确认。如果 avatar 没有使用人形骨骼，备用视点位于玩家根对象正上方 1.6 米，朝根对象的正前方，俯仰角为零。瞄准方向必须对准准星时，应使用 `Camera.main`。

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

在桌面模式下，游戏默认将鼠标左键绑定到 Interact，右键绑定到 Grab（`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` 使用 `DesktopControls` 中定义的操作）。这两项操作分别更新 `CVRInput.InteractRight`、`CVRInput.GripRight`，以及 `CVRButton.InteractRight`、`CVRButton.GripRight` 对应的标志位。在 VR 中，同一组字段的值来自右手手柄的扳机和握持键。游戏每个输入帧都会将 `CVRInput` 写入所有虚拟机，道具的虚拟机也包括在内。

要判断按键是否刚按下，需要比较当前帧和上一帧的按键状态。当前 CCK 模块中的 `WasPressedThisFrame` 和 `WasReleasedThisFrame` 只要检测到状态变化就都返回 true，无法区分按下和松开，详见 [CVR 输入](/wasm/api/cvr-input/#caveats-in-module-0086)。

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` 没有提供表示菜单是否打开、玩家是否正在输入文字的标志。要忽略用于操作菜单的点击，可在道具内添加 `CVRParameterStream`，将 `IsAnyMenuOpen`、`ChatBoxIsTyping` 和 `GrippedObjectRight` 写入 Animator，再用 `Animator.GetFloat` 从脚本中读取这些参数。也可用同一个参数流写入 `TriggerRightValue` 和 `GripRightValue`，因为游戏从与 `CVRInput.InteractRight` 和 `CVRInput.GripRight` 相同的输入管理器字段读取这两个值。菜单获得焦点时，游戏是否会将这些输入清零，目前尚未确认。

`UnityEngine.Input.GetMouseButton` 对道具脚本无效，因为道具链接器没有绑定任何 `Input` 成员，调用它始终会得到 `false`。

## 道具脚本中的射线检测 [#raycasting-from-a-prop]

下例将输入处理与射线检测结合起来。只有生成者客户端上的道具副本会处理输入，瞄准方向取自玩家视角。每次射线命中后，脚本都先检查命中对象，再沿对象层级访问相关对象。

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

作用域检查用于处理几种特殊情况。当前游戏版本中，场景里所有仍然有效的对象，包括玩家和带有 `ABI_INTERNAL_OBJECT` 标签的游戏内部对象，都会获得 `ExternalContent` 作用域（由 `WasmScripting.WasmAccessManager.GetWrappedObjectScope` 判定），因此可以读取它们的变换。作用域为 `None` 的句柄（例如预制件资源的句柄）无法通过任何读取调用的检查。碰撞体如果在命中后被销毁，下一次对它的调用就会抛出 `WasmInvalidHandleException`，而 `GetScopeContext` 会返回 `None`。检查作用域只需多发起一次宿主调用，就能避免命中意外对象时在处理输入的过程中抛出异常。写入仍要求作用域包含 `Self`，因此移动命中对象或切换其激活状态前，应先检查这一标志位。

游戏的作用域枚举还声明了 `GameInternal`（值为 4），但当前游戏版本没有任何代码路径会为对象分配该作用域，CCK 模块中的枚举也没有这个成员。部分道具创作者曾反馈，访问玩家或射线命中的游戏对象的变换时会遇到访问错误。当前游戏版本读取这些变换时不会产生这类错误。如遇到此错误，应检查调用是否尝试修改对象，或者对象是否已被销毁。

## 所有者端逻辑 [#owner-only-logic]

每个加载了道具的客户端都会运行道具脚本。`WasmUtils.GetOwnerContext()` 在生成者的客户端返回 `CVRScriptOwnerContext.Self`，在其他客户端返回 `Other`，因此只有返回 `Self` 时才应读取输入、移动道具或发送由权威端发布的消息。对于上下文为 `Other` 的客户端，运行时也会拒绝 `Prop.Destroy()` 调用。完整的检查规则见[权限与访问控制](/wasm/permissions/)。

## 状态同步与后来加入的玩家 [#syncing-state-and-late-joiners]

游戏内置的道具同步独立于脚本网络通信，因此不占用脚本的网络预算。如果根对象仅由脚本移动，从代码中尚无法确认游戏是否会同步这种移动。有创作者反馈，如果道具在生成者的客户端上同时运行 `CVRParameterStream`，游戏就会同步根对象的移动。依赖这一行为前，应先在实例中验证。

脚本决定的其他状态，例如选中项、分数或顺序，在通过 `Networking.SendMessage` 发送前只会留在本地。每个道具虚拟机都有独立的网络预算，持续发送速率为 8 KB/s，突发上限为 32 KB，队列容量为 256 KB。宿主不会保留消息历史，因此后来加载道具的客户端收不到此前已发送的消息。可参照[掷骰子](/wasm/examples/prop/dice-roller/)示例，让后来加载的副本在 `Start` 中向生成者请求当前状态。发送限制和消息静默丢弃规则详见[网络通信](/wasm/networking/#props)。

## 为什么调用既没有效果，也没有报错？ [#why-a-call-silently-does-nothing]

依次检查以下可能的原因。

1. 确认调用是否仅限世界使用。如果是，道具链接器会用存根处理该调用，例如 `Input`、写入 `Physics.gravity`、`Instantiate`、`new Material(...)` 和 `FileStorage`。
2. 确认游戏是否分发该事件，例如 `OnMouse*` 事件就不会分发。
3. 检查写入目标是否位于脚本所在道具之外。这类写入会抛出异常，可到 `Player.log` 中查找错误。
4. 检查消息是否因超出网络预算而被丢弃，可用 `Networking.WillMessageBeDropped` 提前判断。
5. 确认代码是否在观看者端的道具副本上运行，这时所有者检查会使代码提前返回。

如果问题出在构建阶段，参见[故障排查](/wasm/troubleshooting/)。

## 每帧开销 [#cost-per-frame]

道具虚拟机每次调用可从计算时间池中获得 2 至 50 ms。时间池容量为 500 ms，每秒补充 50 ms，详见[限制](/wasm/limits/)。访问任何 Unity 成员都会发起一次宿主调用，读取 `RaycastHit` 的属性也不例外，因此应只读取一次 `hit.point`，再将结果存入局部变量。`Physics.OverlapSphere`、`OverlapBox` 和 `OverlapCapsule` 每次调用都会分配新数组。重叠检测没有 NonAlloc 版本，条件允许时应按固定间隔执行，避免逐帧调用。如果每帧需要处理大量命中结果，可使用已绑定的 `RaycastNonAlloc`、`SphereCastNonAlloc`、`BoxCastNonAlloc` 和 `CapsuleCastNonAlloc`。

缓存 `Camera.main`、`LocalPlayer.PlayerObject` 和视点，并每隔一两秒刷新一次，因为玩家在桌面模式和 VR 之间切换时，主摄像机可能会更换。各项开销的完整说明见[性能](/wasm/performance/)。

## 相关页面 [#related]

[道具脚本示例](/wasm/examples/prop/)结合实例说明应采用和应避免的写法，[绑定列表](/wasm/api/bindings-surface/)可用于检索所有成员，[AI 辅助编写脚本](/wasm/ai-assisted-authoring/)则提供了一份可交给编程助手的说明。
