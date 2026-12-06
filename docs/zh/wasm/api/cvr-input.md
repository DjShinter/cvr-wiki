---
title: CVR 输入
description: "各类脚本都可通过 CVR.CVRInput 读取本地玩家的移动输入、视角输入和按键状态，世界脚本还可覆盖这些输入。"
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

世界、道具和 avatar 脚本均可通过 `CVR.CVRInput` 读取本地玩家的移动、视角、交互和握持输入，以及按键状态、上一输入帧的值和增量。世界脚本还可调用 `Set*` 方法覆盖输入，但只有脚本在世界 VM 中运行且世界定义了 `OnInputReady`，覆盖值才会传回游戏。

宿主每个输入帧都会将 `CVRInputStruct` 复制到模块内存，脚本可直接从内存读取，因此没有调用宿主函数的开销。

## 工作原理 [#how-it-works]

游戏每帧都会在 `CVRInputModuleWasm` 的 `Update_Interaction` 中用输入管理器的数据构造 `CVRInputStruct`，随后触发 `OnInputReady`。各个 `WasmVM` 在 `CallOnInputReady` 中按以下流程处理该事件。

1. 调用模块导出项 `CVR_Input_GetInputPointer()`，定位模块存放输入状态的位置。这一步只在 VM 初始化时执行一次。
2. 更新输入时，只要 VM 未崩溃且有活动的脚本行为，宿主就会在每个输入帧先将上一输入帧的结构体移到紧跟当前结构体的「上一帧」槽位，再写入新结构体。
3. 分发 `OnInputReady` 时，只要 VM 中有脚本行为定义了该事件，宿主就会对所有活动的脚本行为调用 `CVR_WasmBehaviour_OnInputReady`。
4. 回读结构体的操作只在世界 VM（`ScriptContext.RunningInWorld`）的事件调用结束后执行。宿主将读回的结构体赋给 `CVRInputModuleWasm.Instance.Input`，再由输入模块将这些值写入输入管理器，使游戏按覆盖后的输入控制玩家。

道具和 avatar 的 VM 只执行第 1 至 3 步，因此写入的值只留在各自的模块内存中，游戏不会采用这些值。两类脚本仍可正常读取输入。道具脚本通过此 API 检测点击，因为道具没有 `UnityEngine.Input` 绑定，调用相关成员总会返回 `0` 或 `false`。

## 按键对应关系 [#which-button-is-which]

| 字段与按键位 | 桌面端（默认绑定） | VR |
| --- | --- | --- |
| `InteractRight`、`CVRButton.InteractRight` | 鼠标左键（Interact 动作） | 右手柄扳机 |
| `GripRight`、`CVRButton.GripRight` | 鼠标右键（Grab 动作） | 右手柄握持键 |
| `InteractLeft`、`GripLeft` | 无对应的鼠标输入 | 左手柄扳机和握持键 |

桌面端由 `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` 读取 `DesktopControls` 的 `Interact` 和 `Grab` 动作值，并分别写入输入管理器的交互和握持字段。这两个动作分别绑定到 `<Mouse>/leftButton` 和 `<Mouse>/rightButton`，相关游戏类型均位于 `Assembly-CSharp.dll`。桌面端的输入值只有 `0` 和 `1` 两种，VR 则使用模拟量。

`CVRInput` 不提供菜单是否打开或玩家是否正在输入文字的状态，菜单获得焦点时游戏是否会将交互和握持输入清零也尚未确认。道具若需忽略针对菜单的点击，可参阅[道具脚本指南](../prop-scripting.md#read-clicks-on-desktop-and-in-vr)。

## 输入读取 [#reading]

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| 当前输入帧 | 上一输入帧 | 增量 |
| --- | --- | --- |
| `Movement`（`Vector3`） | `LastMovement` | `MovementDelta` |
| `Look`（`Vector2`） | `LastLook` | `LookDelta` |
| `InteractRight` ／ `InteractLeft`（`float`） | `LastInteractRight` ／ `LastInteractLeft` | `InteractRightDelta` ／ `InteractLeftDelta` |
| `GripRight` ／ `GripLeft`（`float`） | `LastGripRight` ／ `LastGripLeft` | `GripRightDelta` ／ `GripLeftDelta` |

这些属性反映最近一次输入更新的结果，在 `Update` 和之后的事件中读取时，得到的都是最新的输入值。

## 模块 0.0.86 的注意事项 [#caveats-in-module-0086]

CCK WASM 模块 0.0.86 中，部分辅助成员的实际返回值与名称暗示的行为不同，具体见下表。

| 成员 | 实际返回值 |
| --- | --- |
| `GetButtonDown(b)` | 按下当帧以及之后仍按住按键的每个输入帧都返回 `true` |
| `WasButtonDown(b)` | 上一输入帧处于按住状态时返回 `true` |
| `WasPressedThisFrame(b)` | 按键在当前输入帧按下或松开时均返回 `true` |
| `WasReleasedThisFrame(b)` | 返回与 `WasPressedThisFrame(b)` 相同的值 |
| `MovementDelta`、`LookDelta`、`InteractRightDelta` 及其他增量 | 用上一输入帧的值减去当前输入帧的值，所得符号与通常的增量相反 |

判断按键是否刚刚按下或松开时，直接比较前后两个输入帧的按住状态。

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## 按键 [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

这些枚举值与游戏中的 `CVRButton` 一致。

## 覆盖输入（世界脚本） [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

写入方法会修改模块内存中的结构体。由于宿主只在分发事件后回读结构体，脚本必须在世界 VM 中运行，且世界中至少有一个脚本行为定义了 `OnInputReady`，写入的值才会生效。

在 `OnInputReady` 内写入覆盖值。宿主每次分发事件前都会用最新输入重写结构体，因此在 `Update` 中写入的值会在下一输入帧被覆盖。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

输入模块根据按键状态的变化判定交互和握持按键何时按下、何时松开，因此将按键强制设为一帧按下、下一帧松开，就会产生一次按下和一次松开。

## OnInputReady [#oninputready]

在所有 VM 中，只要脚本行为定义了 `void OnInputReady()`，每个输入帧都会调用该方法一次，因此它并非只在初始化时触发。该方法在输入更新期间运行，和其他事件一样受单次调用的计算预算限制，处理逻辑宜简短。详见[限制](../limits.md)。

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

宿主按上述布局将结构体复制到模块内存，上一输入帧的副本紧跟当前输入帧的副本。脚本通常直接读取 `CVRInput` 的属性即可。

## 相关页面 [#related]

[事件](../events.md)介绍 `OnInputReady` 及其分发流程。调整移动的物理行为时，使用 [LocalPlayer.CharacterController](character-controller.md)。[绑定列表](bindings-surface.mdx)标明 `UnityEngine.Input` 仅为世界脚本提供绑定。
