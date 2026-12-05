---
title: "道具脚本指南"
description: "了解 CVR WASM 道具脚本可以调用哪些接口，以及如何按玩家视角瞄准、读取点击、执行射线检测、只在所有者端运行逻辑并同步状态。"
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

道具脚本使用道具链接器，可以进行物理查询，也可以使用 `Camera.main`、`Player.GetViewPoint()`、`CVR.CVRInput` 和 `Networking`。输入最容易踩坑。`UnityEngine.Input` 的读取调用只会返回 `0` 或 `false`，不会报错，游戏也从不向脚本发送 `OnMouse*` 事件。瞄准时用 `Camera.main`，拿不到主摄像机时用 `GetViewPoint()`。用 `CVRInput.InteractRight` 读取桌面模式下的鼠标左键，用 `CVRInput.GripRight` 读取右键，并且只在 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` 时处理输入。

本页内容已在当前游戏构建版本 public-scripting 2026-11-28（构建 ID 27001621）和 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）上核对。角色脚本也使用道具链接器，因此表中「仅限世界」一列同样适用于角色。当前游戏构建版本没有给角色脚本提供所有者上下文，调用任何带访问检查的成员都会抛出异常。因此，「道具中可用」一列里的接口几乎都无法在角色中使用。除了 `Debug.Log*`、`Object.ToString` 和 `Object.GetHashCode`，所有 Unity 成员都要经过访问检查。CVR 接口中，角色脚本只能用无需访问检查的读取方法、`Networking` 和 `WasmUtils.GetOwnerContext`，详见[权限与访问控制](/wasm/permissions/)中有关角色所有者的说明。

## 调用「没反应」是什么意思

`WasmScripting.BindingManager.BindProp` 注册道具脚本的绑定范围。模块启动前，`WasmScripting.WasmVM` 为道具链接器未定义的每个导入项填入空存根。它将返回值清零，得到 `0`、`false`、零向量或空字符串。对于返回对象的调用，则返回原始句柄 `0`。模块只把句柄 `-1` 视为 `null`，所以存根返回的对象并不是 `null`，第一次使用时就会失败。存根本身既不抛异常，也不记日志，所以在道具中调用仅限世界的接口，看起来像是什么都没发生。

已绑定的成员如果未通过访问检查，会在你的脚本里抛出 `WasmAccessDeniedException`，宿主也会把错误写入 `Player.log`，详见[编译错误与调试](/wasm/errors-and-debugging/)。

## 道具可用接口对照表

表中的读取包括读取方法和其他只读方法。它们接受场景中作用域为 `Self` 或 `ExternalContent` 的对象，预制件资源除外。写入包括写入方法和修改方法，只接受你自己的道具内的对象，其作用域为 `Self`。各个成员的标记见[类型参考](/wasm/api/types/)中对应的类型页面。

| 类型 | 道具中可用 | 仅限世界（道具中为空存根） | 任何上下文都未绑定 |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | 所有查询均可用，包括 `Raycast`、`RaycastAll`、`RaycastNonAlloc`、`SphereCast*`、`BoxCast*`、`CapsuleCast*`、`Linecast`、`CheckSphere`、`CheckBox`、`CheckCapsule`、`OverlapSphere`、`OverlapBox`、`OverlapCapsule`、`ClosestPoint`、`ComputePenetration`、`GetIgnoreCollision`、`GetIgnoreLayerCollision`、`BakeMesh`。`IgnoreCollision` 要求两个碰撞体都在你的道具内。可以读取 `gravity` 等设置 | 写入 `Physics.gravity` | `OverlapSphereNonAlloc`、`OverlapBoxNonAlloc`、`OverlapCapsuleNonAlloc`、`IgnoreLayerCollision`、`Simulate`、`SyncTransforms`（CCK 模块中没有这些成员，使用它们会导致编译失败） |
| `UnityEngine.RaycastHit` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`articulationBody`、`triangleIndex`、`barycentricCoordinate`、`textureCoord`、`textureCoord2`、`lightmapCoord`。每次读取都是一次宿主调用 | | |
| `UnityEngine.Camera` | `Camera.main`、`Camera.current`、`Camera.allCameras`、所有读取方法，以及 `ScreenPointToRay`、`ViewportPointToRay`、`WorldToScreenPoint` 等转换方法。只能写入你道具内部的摄像机 | `Render`、`RenderWithShader`、`RenderToCubemap`、`CopyFrom`、命令缓冲区 | `CVR.CVRCamera`（见[CVR 摄像机](/wasm/api/cvr-camera/)） |
| `UnityEngine.Transform`、`GameObject` | 可以读取场景中的任何对象（`position`、`rotation`、`forward`、`parent`、`Find`、`activeSelf`、`GetComponent`）。只可修改你道具内部的对象（`position`、`SetActive`、`SetParent`） | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()` | |
| 构造函数 | 值对象和辅助对象，包括 `new MaterialPropertyBlock()`、`new Keyframe(...)`、`new AnimationCurve(...)`、`new Gradient()`、`new NavMeshPath()` | `new Material(...)`、`new Mesh()`、所有 `new Texture2D(...)` 重载、`new PhysicMaterial(...)`（已完全取消绑定）、`new RenderTexture(...)`、`new Texture3D(...)`、`new Cubemap(...)`、`new AnimationClip()`、`new GameObject()`。由存根处理的构造函数返回一个句柄为 `0` 的对象。它虽然非空，却不指向真实对象 | |
| `UnityEngine.Animator` | 可以对场景中的任何 Animator 调用 `GetFloat`、`GetBool`、`GetInteger`。可以对你道具内部的 Animator 调用 `SetFloat`、`SetBool`、`SetTrigger` | | |
| `UnityEngine.Input` | | 所有成员。只会返回 `0`、`false` 或空字符串 | |
| `CVR.CVRInput` | 所有读取调用，包括 `InteractRight`、`GripRight`、`Movement`、`Look`、`GetButtonDown`、`WasButtonDown`。另见[CVR 输入](/wasm/api/cvr-input/)中的注意事项 | `Set*` 方法只会修改你自己的副本 | |
| `CVR.Player`、`CVR.LocalPlayer` | `LocalPlayer.PlayerObject`、`GetViewPoint`、`GetVoicePoint`、`GetNetworkId`、`GetUsername`、`GetCurrentHeight`、`GetSpawnedProps`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` | | `SetOriginPosition` 和 `SetOriginRotation` 已绑定，但会抛出 `NotImplementedException` |
| `CVR.AvatarPoint` | 全部十个读取方法（见[CVR 宿主函数](/wasm/api/cvr-bindings/#avatarpoint)） | | |
| `CVR.Prop` | `GetCurrentProp`、`GetSpawner`、`GetRootTransform`、`SetCollisionExcludeLayers`。`Destroy` 只在生成者的客户端上可用 | | |
| `WasmScripting.Networking` | `SendMessage`、`OnReceiveMessage`、`WillMessageBeDropped`、`NetworkCloggedPercentage`、`Ping` | | |
| Unity 事件 | `Start`、`Update`、`FixedUpdate`、触发器和碰撞事件、`OnInputReady`、玩家和道具事件 | | 游戏从不分发 `OnMouseDown`、`OnMouseUp`、`OnMouseEnter` 等 `OnMouse*` 事件（见[事件](/wasm/events/#mouse-events)） |
| `CVR.World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | | 所有成员 | |

射线检测的各个重载也能用，包括 `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` 和分别传入起点与方向的写法。`Ray` 和 `RaycastHit` 都是通过线性内存复制的普通结构体。Unity 中接受 `QueryTriggerInteraction` 的查询在这里也接受该参数，并将它原样传给宿主。

## 按玩家视角瞄准

`Camera.main` 已为道具绑定。它返回游戏的主摄像机，也就是本地玩家看到的视角。游戏用 `Camera.main` 为桌面模式下的指针确定方向（`ABI_RC.Core.InteractionSystem.ControllerRay`）。在桌面模式下，摄像机的前向向量穿过准星。摄像机在你的道具之外，作用域是 `ExternalContent`。你可以读取 `transform.position` 和 `transform.forward`，但对摄像机执行任何写入都会抛出异常。

拿不到主摄像机时，用 `LocalPlayer.PlayerObject.GetViewPoint()` 作为备用。它返回一个挂在角色头部骨骼下、位于角色视点处的 Transform，所以前向向量会随头部骨骼转动。头部骨骼的俯仰角是否和桌面摄像机完全一致，取决于角色和 IK，目前尚未确认。玩家没有人形角色时，视点会退回到玩家根对象上方 1.6 米处，朝向根对象的正前方，不带俯仰角。需要让瞄准方向对准准星时，用 `Camera.main`。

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

## 读取桌面模式和 VR 下的点击

桌面模式下，游戏默认把鼠标左键映射到 Interact，把右键映射到 Grab（`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` 使用 `DesktopControls` 中的操作）。这两个操作更新 `CVRInput.InteractRight` 和 `CVRInput.GripRight`，以及 `CVRButton.InteractRight` 和 `CVRButton.GripRight` 对应的位。在 VR 中，这些字段取自右手手柄的扳机和握持键。每个输入帧都会把 `CVRInput` 写入所有虚拟机，包括道具的虚拟机。

比较当前帧和上一帧的状态，自行判断按键是否刚被按下。当前 CCK 模块中，只要状态发生变化，`WasPressedThisFrame` 和 `WasReleasedThisFrame` 就都会返回 true，因此无法区分按下和松开，详见[CVR 输入](/wasm/api/cvr-input/#caveats-in-module-0086)。

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` 没有表示菜单是否打开或玩家是否正在打字的标志。要忽略本来用于操作菜单的点击，可以在道具里添加一个 `CVRParameterStream`，把 `IsAnyMenuOpen`、`ChatBoxIsTyping` 和 `GrippedObjectRight` 写入 Animator，再在脚本里用 `Animator.GetFloat` 读取。同一个参数流也可以写入 `TriggerRightValue` 和 `GripRightValue`。游戏读取这两个值时，用的是与 `CVRInput.InteractRight` 和 `CVRInput.GripRight` 相同的输入管理器字段。菜单获得焦点时，游戏是否已经把这些输入清零，目前还未确认。

`UnityEngine.Input.GetMouseButton` 在道具里不起作用。道具链接器没有绑定任何 `Input` 成员，所以它总是返回 `false`。

## 从道具发起射线检测

下面把这些做法合到一起。只有生成者客户端上的道具副本处理输入。瞄准方向取自玩家视角，每次命中后，脚本都会先检查命中的对象，再沿层级结构访问对象。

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

作用域检查可以处理几种特殊情况。在当前游戏构建版本中，场景里所有仍然有效的对象，包括玩家和带有 `ABI_INTERNAL_OBJECT` 标签的游戏内部对象，作用域都是 `ExternalContent`（由 `WasmScripting.WasmAccessManager.GetWrappedObjectScope` 判定），因此可以读取它们的变换。作用域为 `None` 的句柄（如预制件资源）无法通过任何读取调用的检查。如果碰撞体在命中后被销毁，下一次调用它就会抛出 `WasmInvalidHandleException`，而 `GetScopeContext` 会为它返回 `None`。这项检查多花一次宿主调用，可以避免命中意外对象时在输入处理过程中抛出异常。写入仍要求作用域包含 `Self`，所以移动命中的对象或切换它的激活状态之前，先检查这一位。

游戏的作用域枚举还声明了 `GameInternal`（值为 4），但当前游戏构建版本没有任何代码会赋予对象这个作用域，CCK 模块中的枚举也没有这个名称。有些道具作者反馈，访问玩家的变换或射线命中的游戏对象的变换时会遇到访问错误。当前游戏构建版本中的读取操作不会产生这种错误。如果遇到这种情况，检查那次调用是否修改了对象，或者对象是否已经被销毁。

## 仅在所有者端执行的逻辑

所有加载了道具的客户端都会运行道具脚本。`WasmUtils.GetOwnerContext()` 在生成者的客户端返回 `CVRScriptOwnerContext.Self`，在其他客户端返回 `Other`。读输入、移动道具和发送由权威端决定状态的消息，都只在返回 `Self` 时执行。上下文为 `Other` 的客户端调用 `Prop.Destroy()` 会被拒绝。完整的检查规则见[权限与访问控制](/wasm/permissions/)。

## 同步状态和处理后来加入的玩家

游戏自带的道具同步独立于脚本网络通信，不占用脚本的预算。如果只有你的脚本在移动根对象，游戏是否会同步它，从代码中还无法确认。有作者反馈，如果道具在生成者客户端上还运行着一个 `CVRParameterStream`，同步就会生效。依赖这个行为前，先在实例里测试。

脚本决定的其他状态（例如选中项、分数或顺序）只保留在本地，直到你用 `Networking.SendMessage` 发送。每个道具虚拟机有独立的网络预算，持续发送速率为 8 KB/s，突发上限为 32 KB，队列容量为 256 KB。宿主不保留消息历史，之后加载道具的客户端收不到先前发送的消息。参照[掷骰子](/wasm/examples/prop/dice-roller/)示例，让后来加载的副本在 `Start` 中向生成者请求当前状态。细节和静默丢弃消息的规则见[网络通信](/wasm/networking/#props)。

## 为什么调用没反应也不报错

按顺序排查以下可能原因。

1. 调用仅限世界使用，所以道具链接器用存根处理（`Input`、写入 `Physics.gravity`、`Instantiate`、`new Material(...)`、`FileStorage`）。
2. 游戏从不分发该事件（`OnMouse*`）。
3. 写入的目标在你的道具之外。这种情况会抛出异常，到 `Player.log` 里查找错误。
4. 消息超出网络预算，被丢弃了（`Networking.WillMessageBeDropped` 可以提前判断）。
5. 代码在观看者的副本上运行，你写的所有者检查让它提前返回了。

有关构建阶段的问题，见[故障排查](/wasm/troubleshooting/)。

## 每帧开销

道具虚拟机的计算时间池容量为 500 ms，每秒补充 50 ms，每次调用可用 2 至 50 ms，详见[限制](/wasm/limits/)。访问任何 Unity 成员都会调用宿主，包括 `RaycastHit` 的每个读取方法，因此只读一次 `hit.point`，把值存到局部变量中。`Physics.OverlapSphere`、`OverlapBox` 和 `OverlapCapsule` 每次调用都会分配一个新数组。重叠检测没有 NonAlloc 版本，能定时执行时就别每帧调用。如果每帧需要处理大量命中，可以使用已绑定的 `RaycastNonAlloc`、`SphereCastNonAlloc`、`BoxCastNonAlloc` 和 `CapsuleCastNonAlloc`。

缓存 `Camera.main`、`LocalPlayer.PlayerObject` 和视点，但每隔一两秒刷新一次，因为玩家在桌面模式和 VR 之间切换时，主摄像机可能会变。完整的开销说明见[性能](/wasm/performance/)。

## 相关页面

[道具上下文示例](/wasm/examples/prop/)通过实例说明哪些写法可用、哪些容易出问题。[绑定列表](/wasm/api/bindings-surface/)可以搜索所有成员。[AI 辅助编写脚本](/wasm/ai-assisted-authoring/)提供了一份可交给编程助手的说明。
