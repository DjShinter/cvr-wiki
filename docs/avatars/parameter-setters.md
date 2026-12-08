---
title: "Parameter Setters"
description: "Every runtime path that writes avatar animator parameters (OSC, the AAS menu, profiles, parameter streams, animator drivers, contacts, sensors, Lua and WASM) and which of them sync."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
---

Avatar parameters can be written from many places, and whether a write syncs depends on the path it takes. Most paths end in `AvatarAnimatorManager.SetParameter`, which ignores core and curve-controlled parameters and, on the wearer's client, feeds the AAS sync payload. For the local avatar, `PlayerSetup.ChangeAnimatorParam` wraps it and also updates the menus. Paths that call Unity's `Animator` directly (contacts, sensors, WASM) change only the local animator.

## Mechanisms

| Mechanism | Game code | Path | Syncs? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Int, float and bool values; a message with no argument writes `1.0`. Floats also feed face tracking, see [OSC Face Tracking](/avatars/osc-face-tracking/). | yes |
| AAS menu | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` or `ChangeAnimatorParam(..., MainMenu)`. | yes |
| Profiles | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` calls `SetParameter` per saved value. | yes |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | The `AvatarAnimator` target calls `ChangeAnimatorParam`, only on the local player's own avatar. Other targets write a Unity `Animator`, a `CVRVariableBuffer` or a spawnable value. See [Parameter Streams](/avatars/parameter-streams/). | `AvatarAnimator` target only |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | On the local avatar's animator it calls `AvatarAnimatorManager.SetParameter`; on any other animator it calls `Animator.SetFloat`/`SetInteger`/`SetBool` directly. | on the local avatar |
| [Animator Driver state behaviour](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | On your own avatar's main animator its enter and exit tasks call `PlayerSetup.ChangeAnimatorParam`, the same path as the menu; on remote copies, props and world animators it writes the animator directly. | Yes on your own avatar's main animator, otherwise local to each client |
| Contacts (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Writes the contact value with `Animator.SetFloat`, `SetInteger` or `SetBool`. | no |
| Sensors (`Sensor`) | `Koneko.Sensors.Sensor` | Writes `Distance`, `BoxDistance`, signed distance and rotation components and per-target values with `Animator.Set*`. | no |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter`: `ChangeAnimatorParam` on the local avatar, `AvatarAnimatorManager.SetParameter` on remote copies (local only). See [AvatarAPI](/lua/api/avatar-api#animator-parameters). | on the local avatar |
| WASM | namespace `WasmScripting.Bindings.UnityEngine` | Scripts call Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` on animators they can access. | no |

A "no" means the write does not go through the AAS payload. That is usually fine for contacts and sensors, because they normally run on every client anyway and each client computes its own value.

## The central dispatcher

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource` is `Default`, `QuickMenu`, `MainMenu` or `OSC`. The only thing it decides is which menus hear about the change, so that a menu doesn't echo its own edit back. The write itself always goes through `AvatarAnimatorManager.SetParameter`.

## Read-only protection

On the animator manager, `SetParameter(name, value)` writes only when the parameter exists, is valid and is not read-only:

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

A parameter is read-only when an animation curve controls it or when it is one of the 25 [core parameters](/avatars/animator-parameters/), which now includes `Swimming`, `AFK` and `IsAnimatorEnabled` (earlier game builds left those writable). The game writes core parameters through typed properties on `AvatarAnimatorManager` (for example `MovementX = 1f`), and those skip this check.

## Sync side effects

`AvatarAnimatorManager` overrides the float, int and bool writers. After writing the animator, it raises `OnParameterChangedFloat`/`Int`/`Bool` (which OSC uses to send outgoing values) and, on the wearer's client, updates the parameter's slot in the AAS payload and marks it changed. Parameters without a sync slot skip the payload step: local `#` names, triggers, parameters over budget, and every parameter on an avatar without Advanced Avatar Settings. Triggers never touch the payload. The layout itself is covered in [AAS Bookkeeping](/avatars/aas-bookkeeping/).

## Repeated values are skipped

The game remembers the last float, int and bool value it wrote to each parameter and skips writing the same value again, without looking at what the Animator currently holds, until the game itself resets the Animator (for example after a clip override). A skipped write also raises no change event and doesn't touch the AAS payload. If contacts, sensors or a Lua `Animator` setter change the Animator in between, writing the earlier value again through `SetParameter`, `ChangeAnimatorParam` or an animator driver does nothing. Triggers are exempt and fire on every write. Before 2026.4.0, every write reached the Animator.

## OSC dispatch

`OSCAvatarModule` registers one queue per value type. Each queue looks up the parameter by name hash and calls `ChangeAnimatorParam` with `ParameterChangeSource.OSC`:

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Bools are sent as `1` or `0`. A mod that wants to watch incoming OSC writes can use the static `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` and `OnIncomingAvatarNullOSCParameter` callbacks.
