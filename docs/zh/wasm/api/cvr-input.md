---
title: CVR 输入
description: "CVR.CVRInput 让各类脚本读取本地玩家的移动、视角和按键状态，也让世界脚本覆盖这些输入。"
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

用 `CVR.CVRInput` 可以读取本地玩家的移动、视角、交互、握持和按键状态，还能读取上一帧的值和变化量。世界、道具和角色脚本都能读取这些输入。世界脚本还可以用 `Set*` 方法覆盖输入，但改动只有在世界 VM 中执行，并且世界定义了 `OnInputReady` 时才会传回游戏。

读取时无需调用宿主函数。宿主在每个输入帧都会把一个 `CVRInputStruct` 复制到你的模块内存，因此读取不会产生调用宿主的开销。

## 工作原理

游戏的 `CVRInputModuleWasm` 每帧在 `Update_Interaction` 中根据输入管理器的数据构造一个 `CVRInputStruct`，然后触发 `OnInputReady`。各个 `WasmVM` 会在 `CallOnInputReady` 中按以下步骤处理：

1. 初始化时，VM 调用一次模块导出项 `CVR_Input_GetInputPointer()`，找到模块存放输入状态的位置。
2. 每个输入帧，只要 VM 没有崩溃且有处于活动状态的行为，宿主就把上一帧的结构体移到当前结构体紧后的「上一帧」槽位，再写入新的结构体。
3. 如果 VM 中有行为定义了 `OnInputReady`，宿主就为所有处于活动状态的行为调用 `CVR_WasmBehaviour_OnInputReady`。
4. 调用结束后，宿主只会从世界 VM（`ScriptContext.RunningInWorld`）回读结构体，并将它赋给 `CVRInputModuleWasm.Instance.Input`。输入模块再把这些值写入输入管理器，让游戏按你写入的输入控制玩家。

道具和角色的 VM 只执行第 1 至 3 步。写入的值只留在各自的模块内存中。读取仍然有效，道具脚本也靠它来读取点击，因为道具没有绑定 `UnityEngine.Input`，调用它总会返回 `0` 或 `false`。

## 按键对应关系

| 字段和按键位 | 桌面端（默认绑定） | VR |
| --- | --- | --- |
| `InteractRight`、`CVRButton.InteractRight` | 鼠标左键（Interact 操作） | 右手柄扳机键 |
| `GripRight`、`CVRButton.GripRight` | 鼠标右键（Grab 操作） | 右手柄握持键 |
| `InteractLeft`、`GripLeft` | 鼠标不控制这两个值 | 左手柄扳机键和握持键 |

桌面端的映射由 `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` 提供。它根据 `DesktopControls` 的 `Interact` 和 `Grab` 操作更新输入管理器的交互和握持字段。这两个操作分别绑定到 `<Mouse>/leftButton` 和 `<Mouse>/rightButton`。上面提到的游戏类型都位于 `Assembly-CSharp.dll`。桌面端的值只有 `0` 或 `1`，VR 中则是模拟量。

`CVRInput` 不提供「菜单已打开」或「正在输入文字」的状态。目前还不能确定菜单获得焦点时，游戏是否会把交互和握持输入清零。如果道具需要忽略点在菜单上的操作，请参阅[道具脚本指南](../prop-scripting.md#read-clicks-on-desktop-and-in-vr)。

## 读取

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

| 当前帧 | 上一帧 | 变化量 |
| --- | --- | --- |
| `Movement`（`Vector3`） | `LastMovement` | `MovementDelta` |
| `Look`（`Vector2`） | `LastLook` | `LookDelta` |
| `InteractRight` ／ `InteractLeft`（`float`） | `LastInteractRight` ／ `LastInteractLeft` | `InteractRightDelta` ／ `InteractLeftDelta` |
| `GripRight` ／ `GripLeft`（`float`） | `LastGripRight` ／ `LastGripLeft` | `GripRightDelta` ／ `GripLeftDelta` |

这些值来自最近一次输入更新，因此在 `Update` 和随后的事件中读到的都是最新值。

## 模块 0.0.86 的注意事项

CCK WASM 模块 0.0.86 中，这些辅助成员的行为和名称暗示的含义有出入。实际返回值如下。

| 成员 | 实际返回值 |
| --- | --- |
| `GetButtonDown(b)` | 只要这一帧按键处于按住状态，就返回 `true`，按住不放的后续帧也一样 |
| `WasButtonDown(b)` | 如果上一输入帧按键处于按住状态，就返回 `true` |
| `WasPressedThisFrame(b)` | 只要这一帧按键状态发生变化就返回 `true`，按下和松开都会触发 |
| `WasReleasedThisFrame(b)` | 与 `WasPressedThisFrame(b)` 的返回值相同 |
| `MovementDelta`、`LookDelta`、`InteractRightDelta` 及其他变化量 | 上一帧减去当前帧，因此符号和通常的变化量相反 |

要判断按键是刚按下还是刚松开，请比较前后两帧的按住状态。

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## 按键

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

游戏自身的 `CVRButton` 使用相同的枚举值。

## 覆盖输入（世界脚本）

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

写入方法会修改模块内存里的结构体。要让游戏用上这些值，脚本必须在世界 VM 中运行，而且世界里至少有一个行为定义了 `OnInputReady`。宿主只会在分发该事件之后回读结构体。

请在 `OnInputReady` 内写入。每次分发事件前，宿主都会用新的输入覆盖结构体，所以你在 `Update` 里写入的值到了下一输入帧就会被覆盖。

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

输入模块根据按键状态从松开变为按下、从按下变为松开的时机来判断交互和握持。因此，强制某一帧按下、下一帧松开，会产生一次按下和一次松开。

## OnInputReady

在各个 VM 中，只要行为定义了 `void OnInputReady()`，每个输入帧就会调用一次，所以它会在运行过程中反复触发。尽量让处理逻辑简短。它在输入更新过程中执行，和其他事件一样受单次调用的计算预算限制，详见[限制](../limits.md)。

## CVRInputStruct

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

宿主按此布局把结构体复制到模块内存，上一帧的副本紧跟在当前帧后面。通常直接读取 `CVRInput` 的属性即可。

## 相关页面

[事件](../events.md)介绍 `OnInputReady` 及其分发过程。如果要改动移动的物理行为，请用 [LocalPlayer.CharacterController](character-controller.md)。[绑定列表](bindings-surface.mdx)说明了 `UnityEngine.Input` 只为世界脚本绑定。
