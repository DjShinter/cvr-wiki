---
title: CVR Input
description: "CVR.CVRInput позволяет считывать команды движения, управления обзором и состояние кнопок локального игрока в скриптах миров, предметов и аватаров, а в скриптах миров ещё и переопределять ввод."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Через `CVR.CVRInput` скрипт считывает команды с устройств управления локального игрока: движение, управление обзором, взаимодействие, хват, прыжок и бег. Доступны и значения за предыдущий кадр ввода. Чтение данных в скриптах миров, предметов и аватаров не требует дополнительных затрат, поскольку игра передаёт их скрипту один раз за кадр ввода. Скрипт мира также может переопределять ввод.

## Источник ввода [#whose-input-you-read]

`CVRInput` всегда возвращает данные ввода игрока за данным компьютером. Скрипт предмета или аватара выполняется на каждом клиенте, где этот предмет или аватар загружен и разрешено выполнение его скриптов. Поэтому каждая копия скрипта считывает команды своего локального игрока, а не игрока, разместившего предмет или использующего аватар. Перед обработкой ввода определите, какая копия скрипта должна на него реагировать.

| Где находится скрипт | На чей ввод реагировать | Проверка |
| --- | --- | --- |
| Предмет | Игрока, разместившего предмет | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Аватар | Игрока, использующего аватар | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Мир | Каждого игрока на его клиенте | Проверка не нужна |

Этот скрипт предмета считает нажатия курка только у игрока, разместившего предмет.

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

## Назначение кнопок [#which-button-is-which]

| Поле и кнопка | Без VR | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Левая кнопка мыши (Interact) | Курок правого контроллера |
| `GripRight`, `CVRButton.GripRight` | Правая кнопка мыши (Grab) | Кнопка хвата правого контроллера |
| `InteractLeft`, `GripLeft` | Мышь не задействована | Курок и кнопка хвата левого контроллера |
| `CVRButton.Jump` | Пробел | Кнопка прыжка на контроллере |
| `CVRButton.Sprint` | Shift | Кнопка бега на контроллере |
| `Movement` | Клавиши движения | Стик перемещения |
| `Look` | Движение мыши | Стик поворота |

В режиме без VR значения взаимодействия и хвата равны `0` или `1`, а в VR это аналоговые значения от 0 до 1. В столбце «Без VR» указаны фиксированные назначения клавиш и кнопок мыши. В текущей сборке игры их нельзя переназначить. Если в настройке Keyboard Sprint Mode выбрано Always, команда Sprint активна постоянно, поэтому `CVRButton.Sprint` может указывать на удержание кнопки даже без нажатия Shift. По данным `CVRInput` нельзя определить, открыто ли меню или набирает ли игрок текст. В [руководстве по скриптам предметов](../prop-scripting.md) показано, как отключить реакцию предмета на нажатия, предназначенные для меню.

## Чтение ввода [#reading]

Данные поступают за последний кадр ввода, поэтому в `Update` и последующих обработчиках событий значения уже актуальны.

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

| Текущее значение | Предыдущий кадр ввода | Разность |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Особенности модуля 0.0.86 [#caveats-in-module-0086]

В модуле WASM 0.0.86 для CCK методы проверки состояния кнопок и свойства разности значений работают иначе, чем можно предположить по их названиям.

| Член | Фактическое возвращаемое значение |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` всё время, пока кнопка удерживается, а не только в кадре нажатия |
| `bool WasButtonDown(CVRButton button)` | `true`, если кнопка удерживалась в предыдущем кадре ввода |
| `bool WasPressedThisFrame(CVRButton button)` | `true` при изменении состояния кнопки в текущем кадре, как при нажатии, так и при отпускании |
| `bool WasReleasedThisFrame(CVRButton button)` | То же значение, что у `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` и остальные свойства разности | Предыдущее значение минус текущее, поэтому знак противоположен привычному |

Для определения момента нажатия или отпускания сравните состояние кнопки в двух кадрах.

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

## Переопределение ввода в скриптах миров [#overriding-world-scripts]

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

Заданные значения заменяют фактический ввод игрока в текущем кадре ввода: движение, управление обзором, прыжок, бег, взаимодействие и хват. Для этого должны выполняться три условия. Скрипт должен принадлежать миру, хотя бы в одном компоненте скрипта мира должен быть определён обработчик `OnInputReady`, а значения необходимо задавать внутри `OnInputReady`. Игра записывает свежие данные ввода перед каждым вызовом и считывает изменённые значения сразу после него. В предметах и аватарах код с методами записи компилируется, но меняет только локальную копию значений скрипта. Игра их не получает.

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

Игра регистрирует нажатие и отпускание кнопок взаимодействия и хвата по изменениям их состояния. Если принудительно задать нажатое состояние на один кадр, а отпущенное на следующий, получится одиночное нажатие.

## OnInputReady [#oninputready]

Игра вызывает `void OnInputReady()` один раз за кадр ввода у каждого включённого компонента скрипта, в котором определён этот обработчик, во всех скриптах миров, предметов и аватаров на клиенте. Несмотря на название, это событие вызывается многократно. Оно выполняется при обновлении ввода игры с тем же лимитом времени, что и другие события (см. [Ограничения](../limits.md)), поэтому обработчик должен быть коротким.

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

Так устроены данные одного кадра ввода. Обычно их считывают через свойства `CVRInput`.

## См. также [#related]

На странице [События](../events.md) описан `OnInputReady` вместе с другими событиями. Для изменения физики движения используйте [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` работает только в скриптах миров, см. [Доступный API UnityEngine](unity-surface.md#input).
