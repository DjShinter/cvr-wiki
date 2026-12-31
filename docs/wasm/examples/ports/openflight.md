---
title: OpenFlight port
description: A port of Mattshark89's OpenFlight (VRChat Udon) to CVR WASM that keeps the flight-mode logic and drops the hand-velocity flap model.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
---

In OpenFlight the lift comes from hand position deltas: the script detects a flap and applies an upward impulse proportional to hand speed. CVR WASM does not expose hand transforms to scripts, so that flap model cannot be reproduced. The port keeps the layer that decides who can fly and when (the `FlightMode` state machine, avatar-whitelist detection and the `CanFly` / `CannotFly` hooks) and adds a stand-in `SimpleHoverFlight` driven by `CVRInput` axes.

## What ports and what doesn't

| Part | Ports? | Notes |
| --- | --- | --- |
| `FlightMode` enum + state machine | Yes | Identical |
| `AvatarDetection` whitelist | Yes | Uses `Player.GetWornAvatar().GetContentId()` instead of the VRChat avatar id |
| `SwitchFlight(bool)` toggling a sub-GameObject | Yes | Same `SetActive(bool)` pattern |
| `WingFlightPlusGlide` flap lift | No | Needs hand velocity; not exposed |
| VR-only flight | Partial | No direct `IsUserInVR()`, but `LocalPlayer.GetPlaySpaceOffset()` returns `Vector3.zero` unconditionally in desktop (VR returns a non-zero playspace offset); use that as a heuristic. Edge case: a VR user at the exact tracking centre also reads zero until they move. |
| JSON avatar whitelist downloaded at runtime | No | The world permissions include an HTTPS Requests permission, but the current CCK module has no API for scripts to make the requests |

## Port strategy

The original ships three runtime scripts you need (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) plus a pile of UI, integration and logger helpers. The port also has three scripts. `OpenFlight` is the state machine and wiring, unchanged in shape. `AvatarDetection` keeps the public `ReevaluateFlight()` entry point, with the whitelist as a static `string[]` in the inspector. `SimpleHoverFlight` replaces `WingFlightPlusGlide`: it reads `CVRInput.Movement` and the `Jump` / `Sprint` buttons and writes `LocalPlayer.CharacterController.SetVelocity()`, rotated by `LocalPlayer.CharacterController.GetRotation()`.

Everything else (`PoolController`, `PlayerInfoStore`, the UI stack, `CyanPlayerObjectPool` integration) is skipped. Those scripts exist to sync VRChat's player pools and have no direct counterpart in CVR.

## Wiring

1. Put `OpenFlight` on an empty root object (world scale must be 1).
2. Put `SimpleHoverFlight` on a child GameObject and assign that child to `OpenFlight.wingedFlight`.
3. Put `AvatarDetection` on another GameObject, wire it to `OpenFlight.avatarDetection`, fill `flightWhitelist` with avatar content ids, and drag the `OpenFlight` object into `AvatarDetection`'s Open Flight field, since `ReevaluateFlight` does nothing while it is empty.
4. Call `avatarDetection.ReevaluateFlight()` when the player swaps avatars. Scripts get no avatar-change event, so call it from a button, a timer or `OnPlayerRespawned`.

## Test it

OpenFlight is a world script, and it only allows flight in VR. When it starts it treats a zero play-space offset as desktop and switches itself to Off, and `ReevaluateFlight` then changes nothing. For a desktop Build & Test, tick Ignore VR Check on `OpenFlight` first. Then wear an avatar whose content id is in `flightWhitelist` and call `ReevaluateFlight` (for example from a button). Flight turns on, and jump and sprint move you up and down while the movement keys steer. Switch to an avatar that is not on the list, call `ReevaluateFlight` again, and flight turns off.

## Source

The port's scripts are [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) and [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
