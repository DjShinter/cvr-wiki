---
title: OpenFlight port
description: Porting Mattshark89's OpenFlight (VRChat Udon) to CVR WASM, keeping the flight-mode orchestration and dropping the hand-velocity flap model.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
---

TL;DR: OpenFlight's actual lift comes from hand position deltas: detect flap, apply upward impulse proportional to hand speed. CVR WASM does not expose hand transforms to scripts, so the flap model cannot be reproduced. The port keeps the **orchestration layer** (`FlightMode` state machine, avatar-whitelist detection, `CanFly` / `CannotFly` hooks) and provides a stand-in `SimpleHoverFlight` driven by `CVRInput` axes.

## What ports and what doesn't

| Part | Ports? | Notes |
| --- | --- | --- |
| `FlightMode` enum + state machine | Yes | Identical |
| `AvatarDetection` whitelist | Yes | Uses `Player.GetWornAvatar().GetContentId()` instead of the VRChat avatar id |
| `SwitchFlight(bool)` toggling a sub-GameObject | Yes | Same `SetActive(bool)` pattern |
| `WingFlightPlusGlide` flap lift | No | Needs hand velocity; not exposed |
| VR-only flight | Partial | No direct `IsUserInVR()`, but `LocalPlayer.GetPlaySpaceOffset()` returns `Vector3.zero` unconditionally in desktop (VR returns a non-zero playspace offset); use that as a heuristic. Edge case: a VR user at the exact tracking centre also reads zero until they move. |
| JSON avatar whitelist downloaded at runtime | No | The world permissions include an HTTP flag (`HttpApiAllowed`); left to the author |

## Port strategy

The original ships three runtime scripts you need (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) plus a pile of UI, integration, and logger helpers. The port provides three scripts.

`OpenFlight` is the state machine and wiring, unchanged in shape. `AvatarDetection` keeps the `ReevaluateFlight()` public entry point, and its whitelist is a static `string[]` in the inspector.

`SimpleHoverFlight` replaces `WingFlightPlusGlide`. It reads `CVRInput.Movement` and the `Jump` / `Sprint` buttons and writes `LocalPlayer.CharacterController.SetVelocity()`, rotated by `LocalPlayer.CharacterController.GetRotation()`.

Everything else (`PoolController`, `PlayerInfoStore`, the UI stack, `CyanPlayerObjectPool` integration) is skipped. Those scripts are infrastructure for VRChat-specific player pool syncing and have no direct analogue.

## Wiring

1. Put `OpenFlight` on an empty root object (world scale must be 1).
2. Put `SimpleHoverFlight` on a child GameObject; assign that child to `OpenFlight.wingedFlight`.
3. Put `AvatarDetection` on another GameObject; wire it back at `OpenFlight.avatarDetection`. Fill `flightWhitelist` with avatar content ids.
4. When the player swaps avatars, call `avatarDetection.ReevaluateFlight()`. Scripts get no avatar-change event, so call it from a button, a timer, or `OnPlayerRespawned`.

## Source

The port's scripts are [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) and [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
