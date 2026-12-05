---
title: CVR Input
description: "CVR.CVRInput позволяет любому скрипту читать ввод локального игрока для движения и поворота взгляда, а также состояние кнопок. Скрипты мира могут переопределять ввод."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Через `CVR.CVRInput` скрипт читает ввод локального игрока: движение, поворот взгляда, взаимодействие, хват и состояние кнопок. Также доступны значения предыдущего кадра ввода и разница между кадрами. Читать ввод можно в мирах, предметах и аватарах. Скрипт мира может переопределить ввод методами `Set*`. Игра применит эти значения только из виртуальной машины мира и только если в мире определён обработчик `OnInputReady`.

Для этого API не нужны функции хоста. В каждом кадре ввода хост копирует `CVRInputStruct` в память модуля, и скрипт читает данные прямо оттуда без дополнительных вызовов.

## Как это работает

В каждом кадре игровой модуль `CVRInputModuleWasm` берёт данные из диспетчера ввода, заполняет `CVRInputStruct` в `Update_Interaction` и вызывает событие `OnInputReady`. Каждая виртуальная машина `WasmVM` обрабатывает его в `CallOnInputReady`:

1. При инициализации виртуальная машина один раз вызывает экспортированную функцию модуля `CVR_Input_GetInputPointer()`, чтобы узнать, где он хранит состояние ввода.
2. В каждом кадре ввода, если виртуальная машина работает и в ней есть активные скрипты, хост переносит прежнюю структуру в слот предыдущего кадра сразу за текущей структурой. Затем он записывает новую структуру.
3. Если в скриптах виртуальной машины определён `OnInputReady`, хост вызывает `CVR_WasmBehaviour_OnInputReady` для всех активных скриптов.
4. После вызова хост считывает структуру обратно только из виртуальной машины мира (`ScriptContext.RunningInWorld`) и записывает её в `CVRInputModuleWasm.Instance.Input`. Модуль передаёт значения диспетчеру ввода, и переопределённый ввод начинает управлять локальным игроком.

В виртуальных машинах предметов и аватаров выполняются только шаги с 1 по 3. Всё, что скрипт записывает, остаётся в памяти его модуля. Чтение при этом работает. Так скрипт предмета может читать нажатия, поскольку привязки `UnityEngine.Input` для предметов отсутствуют и вызовы всегда возвращают `0` или `false`.

## Соответствие кнопок

| Поле и флаг кнопки | Без VR (привязки по умолчанию) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Левая кнопка мыши (действие Interact) | Курок правого контроллера |
| `GripRight`, `CVRButton.GripRight` | Правая кнопка мыши (действие Grab) | Кнопка хвата правого контроллера |
| `InteractLeft`, `GripLeft` | Мышь на эти поля не влияет | Курок и кнопка хвата левого контроллера |

В режиме без VR модуль `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` заполняет поля взаимодействия и хвата в диспетчере ввода по действиям `Interact` и `Grab` из `DesktopControls`. К этим действиям привязаны `<Mouse>/leftButton` и `<Mouse>/rightButton` соответственно. Всё это находится в `Assembly-CSharp.dll`. Без VR значения равны `0` или `1`, а в VR они аналоговые.

`CVRInput` не сообщает, открыто ли меню и вводит ли игрок текст. Пока неизвестно, обнуляет ли игра значения взаимодействия и хвата, когда меню в фокусе. Если предмету нужно игнорировать нажатия, предназначенные для меню, см. [Руководство по скриптам предметов](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Чтение ввода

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

| Текущее значение | Предыдущий кадр | Разница между кадрами |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Значения берутся из последнего кадра ввода и уже актуальны в `Update` и последующих событиях.

## Особенности модуля 0.0.86

Названия вспомогательных членов модуля WASM 0.0.86 для CCK могут сбить с толку. Вот какие значения они возвращают.

| Член | Возвращаемое значение |
| --- | --- |
| `GetButtonDown(b)` | `true` в каждом кадре, пока кнопка удерживается, включая кадр нажатия |
| `WasButtonDown(b)` | `true`, если в предыдущем кадре ввода кнопка удерживалась |
| `WasPressedThisFrame(b)` | `true`, если состояние кнопки изменилось в этом кадре. Срабатывает и при нажатии, и при отпускании |
| `WasReleasedThisFrame(b)` | То же значение, что и у `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` и остальные разницы | Значение предыдущего кадра минус значение текущего. Знак обратный привычному |

Чтобы различать нажатие и отпускание, сравните состояние кнопки в двух кадрах.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Кнопки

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

Игровое перечисление `CVRButton` использует те же значения.

## Переопределение ввода в скриптах мира

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Методы записи меняют структуру в памяти модуля. Чтобы игра применила эти значения, скрипт должен выполняться в виртуальной машине мира, а хотя бы один из скриптов мира должен определять `OnInputReady`. Хост считывает структуру только после вызова этого события.

Задавайте значения внутри `OnInputReady`. Перед каждым вызовом хост перезаписывает структуру свежими данными ввода, поэтому значения из `Update` пропадут к следующему кадру ввода.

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

Модуль ввода определяет нажатие и отпускание кнопок взаимодействия и хвата по смене состояния. Если включить кнопку на один кадр и выключить в следующем, игра получит нажатие и отпускание.

## OnInputReady

`void OnInputReady()` выполняется в каждом кадре ввода во всех виртуальных машинах для каждого скрипта, где он определён. Делайте этот обработчик коротким. Он выполняется во время обновления ввода с тем же лимитом вычислений на вызов, что и другие события (см. [Ограничения](../limits.md)).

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

Хост копирует в память модуля структуру в этом формате. Сразу за ней лежит копия за предыдущий кадр. Для чтения обычно достаточно свойств `CVRInput`.

## См. также

На странице [События](../events.md) описан порядок вызова `OnInputReady`. Чтобы изменить саму физику движения, используйте [LocalPlayer.CharacterController](character-controller.md). В [каталоге привязок](bindings-surface.mdx) указано, что `UnityEngine.Input` привязан только для скриптов мира.
