---
title: CVR Input
description: "CVR.CVRInput даёт любому скрипту доступ к командам движения и управления обзором, а также к состоянию кнопок локального игрока. Скрипты миров могут переопределять эти данные."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Через `CVR.CVRInput` скрипты миров, предметов и аватаров считывают ввод локального игрока: команды движения и управления обзором, значения взаимодействия и хвата, а также состояние кнопок. Помимо текущих значений доступны данные предыдущего кадра ввода и разность между кадрами. Скрипт мира может переопределить ввод методами `Set*`, причём игра применит изменённые значения, только если они поступили из виртуальной машины мира и в мире определён обработчик `OnInputReady`.

В каждом кадре ввода хост копирует `CVRInputStruct` в память модуля, откуда скрипт считывает данные без обращения к функциям хоста.

## Обновление данных ввода [#how-it-works]

В каждом кадре игровой модуль `CVRInputModuleWasm` заполняет `CVRInputStruct` данными диспетчера ввода в методе `Update_Interaction`, после чего вызывает событие `OnInputReady`. Каждая виртуальная машина `WasmVM` обрабатывает его в `CallOnInputReady` в следующем порядке.

1. При инициализации виртуальная машина один раз вызывает экспортированную функцию модуля `CVR_Input_GetInputPointer()`, чтобы получить адрес данных ввода в памяти модуля.
2. В каждом кадре ввода, если виртуальная машина не завершилась с ошибкой и в ней есть активные компоненты WASM, хост переносит прежнюю структуру в соседний слот сразу за текущим и записывает новую на её место.
3. Если в компонентах виртуальной машины определён обработчик `OnInputReady`, хост вызывает `CVR_WasmBehaviour_OnInputReady` для всех активных компонентов.
4. После вызова обработчиков хост считывает структуру из памяти только у виртуальной машины мира (`ScriptContext.RunningInWorld`) и присваивает её `CVRInputModuleWasm.Instance.Input`. Модуль ввода передаёт эти значения диспетчеру ввода, поэтому изменения влияют на управление локальным игроком.

В виртуальных машинах предметов и аватаров выполняются только первые три шага, поэтому значения, записанные скриптом, остаются в памяти модуля. Данные по-прежнему доступны для чтения. Так скрипт предмета считывает нажатия, поскольку у `UnityEngine.Input` нет привязки для предметов и вызовы этого API всегда возвращают `0` или `false`.

## Назначение кнопок [#which-button-is-which]

| Поле и флаг кнопки | Без VR (привязки по умолчанию) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Левая кнопка мыши (действие Interact) | Курок правого контроллера |
| `GripRight`, `CVRButton.GripRight` | Правая кнопка мыши (действие Grab) | Кнопка хвата правого контроллера |
| `InteractLeft`, `GripLeft` | Мышь на эти поля не влияет | Курок и кнопка хвата левого контроллера |

В режиме без VR за это соответствие отвечает модуль `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Он заполняет поля взаимодействия и хвата в диспетчере ввода по действиям `Interact` и `Grab` из `DesktopControls`, которым назначены `<Mouse>/leftButton` и `<Mouse>/rightButton` соответственно. Модуль и назначения входят в `Assembly-CSharp.dll`. В режиме без VR поля принимают значения `0` или `1`, а в режиме VR передают аналоговые значения.

По данным `CVRInput` нельзя определить, открыто ли меню или набирает ли игрок текст. Не установлено, обнуляет ли игра значения взаимодействия и хвата, когда фокус находится в меню. Если скрипту предмета нужно игнорировать нажатия, предназначенные для меню, обратитесь к [руководству по скриптам предметов](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Чтение ввода [#reading]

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

Скрипт получает данные за последний кадр ввода, поэтому в `Update` и обработчиках последующих событий эти значения уже актуальны.

## Особенности модуля 0.0.86 [#caveats-in-module-0086]

У некоторых вспомогательных членов модуля WASM 0.0.86 для CCK название не отражает фактическое поведение.

| Член | Возвращаемое значение |
| --- | --- |
| `GetButtonDown(b)` | `true` в каждом кадре, пока кнопка удерживается, включая кадр нажатия |
| `WasButtonDown(b)` | `true`, если в предыдущем кадре ввода кнопка удерживалась |
| `WasPressedThisFrame(b)` | `true`, если состояние кнопки изменилось в этом кадре. Срабатывает и при нажатии, и при отпускании |
| `WasReleasedThisFrame(b)` | То же значение, что и у `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` и остальные разницы | Значение предыдущего кадра минус значение текущего. Знак обратный привычному |

Чтобы отслеживать моменты нажатия и отпускания, сравните состояние кнопки в текущем и предыдущем кадрах ввода.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Кнопки [#buttons]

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

В перечислении `CVRButton` самой игры заданы те же значения.

## Переопределение ввода в скриптах мира [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Методы записи меняют данные в структуре, расположенной в памяти модуля. Хост считывает структуру только из виртуальной машины мира и только после вызова обработчиков события, поэтому для применения изменений скрипт должен выполняться в этой машине, а хотя бы один компонент WASM в мире должен определять `OnInputReady`.

Задавайте значения в самом обработчике `OnInputReady`. Перед каждой рассылкой события хост записывает в структуру данные нового кадра ввода, поэтому к этому моменту значения из `Update` уже заменены.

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

Модуль ввода определяет нажатие и отпускание кнопок взаимодействия и хвата по переходам между состояниями. Если задать кнопке нажатое состояние на один кадр, а отпущенное на следующий, модуль зарегистрирует нажатие, а затем отпускание.

## OnInputReady [#oninputready]

Во всех виртуальных машинах хост вызывает `void OnInputReady()` один раз за кадр ввода для каждого компонента WASM, в котором определён этот обработчик. Ограничьте объём работы в обработчике, поскольку он выполняется при обновлении ввода и на каждый вызов отводится тот же лимит вычислительного времени, что и для других событий (см. [Ограничения](../limits.md)).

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

Хост копирует в память модуля структуру в этом формате и хранит сразу за ней копию за предыдущий кадр ввода. Обычно данные считывают через свойства `CVRInput` без обращения к самой структуре.

## См. также [#related]

На странице [«События»](../events.md) описаны событие `OnInputReady` и порядок вызова его обработчиков. Для изменения физики движения используйте [LocalPlayer.CharacterController](character-controller.md). В [каталоге привязок](bindings-surface.mdx) указано, что `UnityEngine.Input` доступен только в скриптах миров.
