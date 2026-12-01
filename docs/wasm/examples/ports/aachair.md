---
title: AAChair port
description: Porting Kamishiro's AAChair (VRChat Udon) to CVR WASM, replacing stations and bone-based chair fitting with CCK seats and avatar-height scaling.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
---

TL;DR: The VRChat original builds a station whose seat height auto-fits the avatar by sampling leg-bone positions (foot, lower leg, upper leg). CVR WASM has no station API and no remote-bone access, so the port swaps the station for a CCK `CVRSeat` (wired via its UnityEvents) and swaps the bone math for a linear offset derived from the local player's `Player.GetCurrentHeight()`.

## What the original does

1. Player clicks the chair: `Interact()` triggers `UseAttachedStation()`.
2. `OnStationEntered` takes ownership, broadcasts "disable collider", turns on an `Animator` bool.
3. On every `LateUpdate` while seated, computes the minimum `y` over four lower-leg bones and the minimum `z` over four foot bones, translates that into a seat-position offset, and sets the station's enter point.
4. `[UdonSynced]` pushes the offset to remote viewers so they see the same seat position.

## Port strategy

| Original | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (scalar only) |
| Per-bone fit | Linear: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → re-sync | Same event name in WASM (plain method) |

## Wiring

1. Put `AutoAdjustSeat` on the chair root.
2. Add a CCK `CVRSeat` to the same GameObject; wire its **On Enter Seat** UnityEvent to `AutoAdjustSeat.OnSitClicked` and **On Exit Seat** to `OnStandClicked`. `CVRSeat` invokes these only on the client of the player who sits down or stands up, so that client computes the offset and broadcasts it.
3. Assign the `Animator` and the `enterPoint` transform (the child the seat uses as its anchor).
4. Set `referenceHeight` to your "ideal" seated avatar height. `verticalGain` controls how aggressively the seat drops for short avatars.

## Source

See [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). The instance owner re-broadcasts the current seat state in `OnPlayerJoined` so late joiners match.
