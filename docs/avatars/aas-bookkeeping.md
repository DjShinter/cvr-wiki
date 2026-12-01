---
title: "AAS Bookkeeping"
description: "Which avatar animator parameters sync through Advanced Avatar Settings, how they use the 3200-bit budget, how the sync layout works, what the AAS menu does to parameter names, and what is saved to profiles."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
---

TL;DR: Custom parameters only sync when the avatar has Advanced Avatar Settings enabled. Each synced float or int costs 32 bits and each group of up to eight bools costs 8 bits, out of 3200. Parameters that don't fit stay local. Colour and joystick menu entries need suffixed parameter names (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), and only parameters that belong to a menu entry are saved to profiles.

## Which parameters sync

`AvatarAnimatorManager.CreateParameterDefinition` runs once per animator parameter when the avatar loads. A parameter joins the sync layout only when the avatar's `CVRAvatar` has Advanced Avatar Settings enabled (`avatarUsesAdvancedSettings`), the name is valid and does not start with `#`, it is not a `Trigger`, it is not a [core parameter](/avatars/animator-parameters/) and not controlled by an animation curve, and it still fits in the budget.

A parameter does not have to be in the AAS menu to sync. Any qualifying parameter on the controller counts, so unused leftovers in your controller eat budget too. Avatars with Advanced Avatar Settings turned off sync no custom parameters at all.

## Bit budget

`AvatarDefinitions` declares the limits:

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parameter type | Cost |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits for the first bool of each group of eight, `0` for the next seven |
| `Trigger` | 0 (always local) |

The check runs per parameter in controller order. A parameter that would push the total past 3200 is skipped and stays local, but later, cheaper parameters can still fit (for example a bool that lands in an already started byte). Nothing warns you when this happens, so keep a margin.

## Sync layout

When setup finishes, the game sorts the synced parameters into floats, then ints, then bools, gives each a sync index and packs their default values into a payload. A hash of the layout (names and kinds) is computed so receivers can check they built the same layout from the same avatar.

On the wearer's client, every write to a synced parameter updates the payload and marks the entry as changed. The game sends either the full payload with its layout hash, or a delta that lists only the changed entries by index. A receiver only accepts a full payload whose layout hash and size match its own; deltas are applied entry by entry. Remote copies never send changes back.

## AAS menu entries and parameter names

At setup the game reads every `CVRAdvancedSettingsEntry` and records the animator parameter names that entry drives, based on its `machineName`:

| Entry type | Animator parameters |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Everything else (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

A colour picker called `HairColor` therefore needs `HairColor-r`, `HairColor-g` and `HairColor-b` float parameters on the controller. A parameter called only `HairColor` won't receive the picker's values.

These names mark a parameter as `IsAAS`, which is what makes it eligible for profiles.

## Profiles

`GetAdditionalSettingsCurrent()` collects every parameter whose `CanSaveToProfile` is true:

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

So only valid, non-core, non-curve parameters that belong to an AAS menu entry are saved. Parameters you only drive from scripts, drivers or OSC sync (if they fit the budget) but never persist.

`ApplyAdvancedSettingsFileProfile(values)` loads a profile by calling `SetParameter` for each saved value and telling the menu with `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` applies the avatar's default values the same way.

## Inspecting an avatar

`AvatarAnimatorManager` exposes two read-only values for tools and mods:

| Property | Meaning |
| --- | --- |
| `SyncedParameterCount` | Number of parameters in the sync layout. |
| `AasLayoutHash` | Hash of the sync layout. Two clients with the same avatar should report the same value. |

Earlier game builds exposed per-type counters (`AASBitUsage`, `AASSyncedFloatCount` and similar) and a single dirty flag; those are gone.
