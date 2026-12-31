---
title: CVR 输入
description: "CVR.CVRInput 可在世界、道具和 avatar 脚本中读取本地玩家的移动、视角及按键状态，世界脚本还可覆盖这些输入。"
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

脚本通过 `CVR.CVRInput` 获取本地玩家的操作输入，包括移动、视角、交互、握持、跳跃和冲刺，以及上一输入帧的值。世界、道具和 avatar 脚本均可读取这些数据。游戏在每个输入帧都会将数据交给脚本，因此读取没有额外开销。世界脚本还可以覆盖输入。

## 输入所属的玩家 [#whose-input-you-read]

`CVRInput` 始终反映本地玩家的输入。凡是加载了道具或 avatar 且允许运行其脚本的客户端，都会运行对应的脚本。因此，每个脚本副本读取的都是各自客户端上玩家的操作，未必是道具生成者或 avatar 佩戴者的操作。处理输入前，先确认应由哪个副本响应。

| 脚本所在的内容 | 仅响应 | 检查条件 |
| --- | --- | --- |
| 道具 | 生成者 | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| avatar | 佩戴者 | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| 世界 | 各客户端上的本地玩家 | 无需检查 |

以下道具脚本只统计生成者按下扳机的次数。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## 按键对应关系 [#which-button-is-which]

| 字段与按键 | 桌面端 | VR |
| --- | --- | --- |
| `InteractRight`、`CVRButton.InteractRight` | 鼠标左键（Interact） | 右手柄扳机 |
| `GripRight`、`CVRButton.GripRight` | 鼠标右键（Grab） | 右手柄握持键 |
| `InteractLeft`、`GripLeft` | 无对应的鼠标输入 | 左手柄扳机和握持键 |
| `CVRButton.Jump` | 空格键 | 手柄绑定的跳跃按键 |
| `CVRButton.Sprint` | Shift | 手柄绑定的冲刺按键 |
| `Movement` | 移动键 | 移动摇杆 |
| `Look` | 鼠标移动 | 转向摇杆 |

桌面端的交互和握持输入值为 `0` 或 `1`，VR 中则为 0 到 1 的模拟量。表中桌面端的键鼠绑定由游戏固定，当前游戏版本无法重新绑定。如果玩家将 Keyboard Sprint Mode 设为 Always，冲刺将一直处于按住状态，因此即使没有按下 Shift，`CVRButton.Sprint` 对应的状态也可能为按住。`CVRInput` 不提供菜单是否打开或玩家是否正在输入文字的状态。[道具脚本指南](../prop-scripting.md)介绍了如何避免道具响应针对菜单的点击。

## 输入读取 [#reading]

数据来自最近一次输入更新，因此在 `Update` 及之后的事件中读取时，得到的都是最新的输入值。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| 当前输入帧 | 上一输入帧 | 增量 |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`、`float InteractLeft` | `LastInteractRight`、`LastInteractLeft` | `InteractRightDelta`、`InteractLeftDelta` |
| `float GripRight`、`float GripLeft` | `LastGripRight`、`LastGripLeft` | `GripRightDelta`、`GripLeftDelta` |

## 模块 0.0.86 的注意事项 [#caveats-in-module-0086]

CCK WASM 模块 0.0.86 中，按键辅助方法和增量的实际行为与名称暗示的含义不同。

| 成员 | 实际返回值 |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | 只要按键处于按住状态就返回 `true`，包括按下后的输入帧 |
| `bool WasButtonDown(CVRButton button)` | 若上一输入帧按键处于按住状态，则返回 `true` |
| `bool WasPressedThisFrame(CVRButton button)` | 按键在当前输入帧按下或松开时均返回 `true` |
| `bool WasReleasedThisFrame(CVRButton button)` | 与 `WasPressedThisFrame` 的返回值相同 |
| `MovementDelta`、`LookDelta`、`InteractRightDelta` 及其他增量 | 上一输入帧的值减去当前值，符号与通常的增量相反 |

检测按键何时按下或松开时，比较前后两个输入帧的按住状态。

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

## 覆盖输入（世界脚本） [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

写入的值会替代玩家在当前输入帧的实际输入，包括移动、视角、跳跃、冲刺、交互和握持。覆盖输入需要满足三个条件。脚本必须位于世界中，世界中至少有一个脚本行为定义了 `OnInputReady`，并且必须在 `OnInputReady` 中写入这些值，因为游戏会在每次调用前写入最新的输入，并且只在调用结束后立即取回覆盖值。在道具和 avatar 中，写入方法可以通过编译，但只会修改脚本自身的输入数据副本，游戏不会采用这些值。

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

游戏根据交互和握持按键的状态变化产生按下和松开操作，因此将按键强制设为一帧按下、下一帧松开，就会产生一次点击。

## OnInputReady [#oninputready]

客户端上所有世界、道具和 avatar 脚本中，每个已启用且定义了 `void OnInputReady()` 的脚本行为都会在每个输入帧执行该方法一次，因此它会持续触发。该事件在游戏更新输入期间执行，与其他事件一样受执行时间预算限制（见[限制](../limits.md)），应尽量缩短处理时间。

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

这是单个输入帧的数据结构。通常直接读取 `CVRInput` 的属性即可。

## 相关页面 [#related]

[事件](../events.md)介绍了 `OnInputReady` 和其他事件。需要直接修改移动的物理行为时，使用 [LocalPlayer.CharacterController](character-controller.md)。`UnityEngine.Input` 仅供世界脚本使用，参阅 [UnityEngine 绑定范围](unity-surface.md#input)。
