---
title: CVR Input
description: "CVR.CVRInput reads the local player's movement, look and button state in any script, and lets a world script override it."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
---

`CVR.CVRInput` is how a script reads what the local player is doing with their controls: movement, look, interact, grip and the button state, plus last-frame values and deltas. Reading works in worlds, props and avatars. A world script can also override the input with the `Set*` methods, but those overrides reach the game only from the world VM, and only if the world defines `OnInputReady`.

There are no host functions behind it. Every input frame the host copies a `CVRInputStruct` into your module's memory, so reads cost nothing.

## How it works

The game's `CVRInputModuleWasm` builds a `CVRInputStruct` from the input manager each frame in `Update_Interaction`, then raises `OnInputReady`. Each `WasmVM` handles that in `CallOnInputReady`:

1. At setup, the VM calls the guest export `CVR_Input_GetInputPointer()` once to find where the guest keeps its input state.
2. Every input frame, if the VM is not crashed and has active behaviours, the host moves the previous struct into the "last" slot right after the current one, then writes the new struct.
3. If the VM's behaviours define `OnInputReady`, the host calls `CVR_WasmBehaviour_OnInputReady` for all active behaviours.
4. After that call, and only for the world VM (`ScriptContext.RunningInWorld`), the host reads the struct back and assigns it to `CVRInputModuleWasm.Instance.Input`. The module then writes those values into the input manager, so your overrides drive the player.

Prop and avatar VMs get steps 1 to 3 only, so anything they write stays in their own memory and never reaches the game. Reading still works, and it is the way a prop script reads clicks, because `UnityEngine.Input` is not bound for props at all and always returns `0` or `false` there.

## Which button is which

| Field and button bit | Desktop (default bindings) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Left mouse button (the Interact action) | Right controller trigger |
| `GripRight`, `CVRButton.GripRight` | Right mouse button (the Grab action) | Right controller grip |
| `InteractLeft`, `GripLeft` | Not driven by the mouse | Left controller trigger and grip |

The desktop mapping comes from `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, which feeds the input manager's interact and grip fields from the `Interact` and `Grab` actions of `DesktopControls` (bound to `<Mouse>/leftButton` and `<Mouse>/rightButton`), all in `Assembly-CSharp.dll`. On desktop the values are `0` or `1`, and in VR they are analog.

`CVRInput` carries no "menu open" or "typing" state, and it is unconfirmed whether the game already zeroes interact and grip while a menu has focus. If a prop must ignore clicks meant for a menu, see [Prop Scripting Guide](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Reading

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

| Current | Last frame | Delta |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

The values are from the most recent input frame, so they are current inside `Update` and later events.

## Caveats in module 0.0.86

The helpers in CCK WASM module 0.0.86 don't do what their names suggest. This is what they actually return:

| Member | What it actually returns |
| --- | --- |
| `GetButtonDown(b)` | `true` while the button is held this frame, not only on the frame it went down |
| `WasButtonDown(b)` | `true` if the button was held in the previous input frame |
| `WasPressedThisFrame(b)` | `true` when the button changed this frame, on a press and also on a release |
| `WasReleasedThisFrame(b)` | the same value as `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` and the other deltas | last frame minus this frame, so the sign is the opposite of a usual delta |

To detect presses and releases, compare the two held states instead:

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

The game's own `CVRButton` has the same values.

## Overriding (world scripts)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

The setters write into the struct in guest memory. For the game to pick that up, the script must run in the world VM and the world must define `OnInputReady` on at least one behaviour, because the host only reads the struct back after that dispatch.

Set the values inside `OnInputReady` as well. The host overwrites the struct with fresh input before every dispatch, so anything you set in `Update` is gone by the next input frame.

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

The input module derives the interact and grip buttons from down and up edges, so forcing a button on for one frame and off the next produces a press and a release.

## OnInputReady

`void OnInputReady()` runs once per input frame on every behaviour that defines it, in every VM, so despite the name it is not a one-time initialization event. Keep it short, since it runs inside the input update under the same per-call compute budget as other events (see [Limits](../limits.md)).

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

This is the layout the host copies into guest memory, with the previous frame's copy directly after it. You normally read the `CVRInput` properties rather than this struct.

## Related

[Events](../events.md) covers `OnInputReady` and its dispatch. To change movement physics instead of input, use [LocalPlayer.CharacterController](character-controller.md). [Bindings Surface](bindings-surface.mdx) notes that `UnityEngine.Input` is bound for world scripts only.
