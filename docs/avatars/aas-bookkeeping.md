---
title: "AAS Bookkeeping"
description: "Which avatar animator parameters sync through Advanced Avatar Settings, how they use the 3200-bit budget, how the sync layout works, what the AAS menu does to parameter names, and what is saved to profiles."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
---

Advanced Avatar Settings (AAS) is how your custom animator parameters reach other players, and this page covers the bookkeeping behind it. Custom parameters only sync when the avatar has Advanced Avatar Settings enabled, and they share a budget of 3200 bits: each synced float or int costs 32, and each group of up to eight bools costs 8. Anything that doesn't fit stays local. Colour and joystick menu entries need suffixed parameter names (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), and only parameters that belong to a menu entry are saved to profiles.

## Which parameters sync

When the avatar loads, `AvatarAnimatorManager.CreateParameterDefinition` runs once for each animator parameter. A parameter joins the sync layout only if all of these hold: the avatar's `CVRAvatar` has Advanced Avatar Settings enabled (`avatarUsesAdvancedSettings`), the name is valid and does not start with `#`, the parameter is not a `Trigger`, it is neither a [core parameter](/avatars/animator-parameters/) nor controlled by an animation curve, and it still fits in the budget.

The AAS menu has nothing to do with whether a parameter syncs. Any qualifying parameter on the controller counts, which means leftover parameters you no longer use still eat budget. On an avatar with Advanced Avatar Settings turned off, no custom parameters sync at all.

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

Parameters are checked one at a time in controller order. One that would push the total past 3200 is skipped and stays local, while later, cheaper parameters can still fit (a bool that lands in an already started byte, for example). Nothing warns you when a parameter is skipped, so leave yourself some margin.

## Sync layout

Once setup finishes, the game sorts the synced parameters into floats, then ints, then bools, gives each one a sync index and packs their default values into a payload. It also hashes the layout (names and kinds) so that receivers can check they built the same layout from the same avatar.

On the wearer's client, every write to a synced parameter updates the payload and marks that entry as changed. What goes out is either the full payload with its layout hash, or a delta listing only the changed entries by index. A receiver accepts a full payload only when the layout hash and size match its own, and applies deltas entry by entry. Remote copies never send changes back.

:::note[Coming in public-nightly]
Since build 27128313 (2026-12-03), when a remote avatar has to wait for its wearer's first pose and settings, the receiver keeps it inactive and not set up during that wait, instead of activating it and hiding it again. A full payload that arrives in the meantime is held and checked during setup, before the game announces that the remote avatar has loaded, and it is applied only if its layout hash and size match. The avatar is activated before setup, so `Awake` and `OnEnable` on its components and scripts still run before those values are applied, and the loaded notification also goes out when the payload was rejected.
:::

## AAS menu entries and parameter names

During setup the game reads every `CVRAdvancedSettingsEntry` and records which animator parameter names it drives, based on its `machineName`:

| Entry type | Animator parameters |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Everything else (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

So a colour picker called `HairColor` needs `HairColor-r`, `HairColor-g` and `HairColor-b` float parameters on the controller. A single parameter called `HairColor` won't receive anything from the picker.

Being named by a menu entry marks a parameter as `IsAAS`, and that is what makes it eligible for profiles.

## Profiles

`GetAdditionalSettingsCurrent()` collects every parameter whose `CanSaveToProfile` is true:

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Only valid, non-core, non-curve parameters that belong to an AAS menu entry are saved. A parameter you drive only from scripts, drivers or OSC still syncs if it fits the budget, but it is never persisted.

To load a profile, `ApplyAdvancedSettingsFileProfile(values)` calls `SetParameter` for each saved value and tells the menu with `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` applies the avatar's default values the same way.

:::note[Coming in public-nightly]
Since build 27217276 (2026-12-08), avatar setup runs `ApplyDefaultAASProfile()` only for the local player's avatar, so remote copies no longer get the menu defaults. A menu parameter that doesn't sync (a `#` parameter, or one that didn't fit the budget) keeps the controller's default value on other players' copies, while synced parameters still get the wearer's values from the network. A Material Color entry's default can also come from the wearer's player colours, see [CVR Avatar](/cck/components/cvr-avatar).
:::

## Inspecting an avatar

If you are writing a tool or mod, `AvatarAnimatorManager` exposes two read-only values:

| Property | Meaning |
| --- | --- |
| `SyncedParameterCount` | Number of parameters in the sync layout. |
| `AasLayoutHash` | Hash of the sync layout. Two clients with the same avatar should report the same value. |

Earlier game builds exposed per-type counters (`AASBitUsage`, `AASSyncedFloatCount` and similar) and a single dirty flag. Those are gone now.
