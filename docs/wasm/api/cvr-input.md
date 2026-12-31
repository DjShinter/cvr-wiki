---
title: CVR Input
description: "CVR.CVRInput reads the local player's movement, look and button state in world, prop and avatar scripts, and lets a world script override it."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
---

`CVR.CVRInput` is how a script reads what the player at this computer is doing with their controls: movement, look, interact, grip, jump and sprint, plus the values from the previous input frame. Reading works in world, prop and avatar scripts and costs nothing, because the game hands the values to your script once per input frame. A world script can also override the input.

## Whose input you read

`CVRInput` always reports the player sitting at this computer. A prop or avatar script runs on every client that has the prop or avatar loaded and lets its scripts run, so each copy reads its own player's controls, not the spawner's or the wearer's. Decide which copy should react before you act on input:

| Script on | React only for | Check |
| --- | --- | --- |
| A prop | The spawner | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| An avatar | The wearer | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| A world | Each player, on their own client | No check needed |

This prop script counts trigger clicks, only for the player who spawned it:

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

## Which button is which

| Field and button | Desktop | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Left mouse button (Interact) | Right controller trigger |
| `GripRight`, `CVRButton.GripRight` | Right mouse button (Grab) | Right controller grip |
| `InteractLeft`, `GripLeft` | Not used by the mouse | Left controller trigger and grip |
| `CVRButton.Jump` | Space | The controller's jump binding |
| `CVRButton.Sprint` | Shift | The controller's sprint binding |
| `Movement` | Movement keys | Movement stick |
| `Look` | Mouse movement | Turn stick |

On desktop the interact and grip values are `0` or `1`; in VR they are analog from 0 to 1. The desktop column shows the game's fixed keyboard and mouse bindings; the current game build has no way to rebind them. A player who sets Keyboard Sprint Mode to Always has Sprint held all the time, so `CVRButton.Sprint` can read as held without Shift being pressed. `CVRInput` carries no "menu open" or "typing" state; [Prop Scripting Guide](../prop-scripting.md) shows how to keep a prop from reacting to clicks meant for a menu.

## Reading

The values come from the most recent input frame, so they are current in `Update` and later events.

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

| Current | Previous input frame | Delta |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Caveats in module 0.0.86

The button helpers and the deltas in CCK WASM module 0.0.86 don't do what their names suggest.

| Member | What it actually returns |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` while the button is held, not only on the frame it went down |
| `bool WasButtonDown(CVRButton button)` | `true` if the button was held in the previous input frame |
| `bool WasPressedThisFrame(CVRButton button)` | `true` when the button changed this frame, on a press and also on a release |
| `bool WasReleasedThisFrame(CVRButton button)` | The same value as `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` and the other deltas | The previous value minus the current one, so the sign is the opposite of a usual delta |

To detect presses and releases, compare the two held states:

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Buttons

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

## Overriding (world scripts)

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

What you set replaces the player's real input for that input frame: movement, look, jump, sprint and the interact and grip values. Three conditions apply. The script must be a world script, at least one behaviour of the world must define `OnInputReady`, and you must set the values inside `OnInputReady`, because the game writes fresh input before every call and only takes your values back right after it. In props and avatars the setters compile but only change that script's own copy of the values; the game never sees them.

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

The game turns changes of the interact and grip buttons into presses and releases, so forcing a button on for one frame and off the next makes a click.

## OnInputReady

`void OnInputReady()` runs once per input frame on every enabled behaviour that defines it, in every world, prop and avatar script on the client, so despite its name it is not a one-time setup event. It runs inside the game's input update under the same time budget as other events (see [Limits](../limits.md)), so keep it short.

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

This is the shape of one input frame. You normally read the `CVRInput` properties instead.

## Related

[Events](../events.md) covers `OnInputReady` with the other events. To change movement physics instead of input, use [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` works in world scripts only, see [UnityEngine Surface](unity-surface.md#input).
