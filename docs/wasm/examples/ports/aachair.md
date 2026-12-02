---
title: AAChair port
description: A port of Kamishiro's AAChair (VRChat Udon) to CVR WASM that swaps stations and bone-based seat fitting for CCK seats and avatar-height scaling.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
---

AAChair is a VRChat chair whose seat height fits itself to the avatar by sampling leg-bone positions (foot, lower leg, upper leg). CVR WASM has no station API and no remote-bone access, so the port replaces the station with a CCK `CVRSeat` wired through its UnityEvents, and replaces the bone math with a linear offset based on the local player's `Player.GetCurrentHeight()`.

## What the original does

1. The player clicks the chair, and `Interact()` triggers `UseAttachedStation()`.
2. `OnStationEntered` takes ownership, broadcasts "disable collider" and turns on an `Animator` bool.
3. On every `LateUpdate` while seated, it computes the minimum `y` over four lower-leg bones and the minimum `z` over four foot bones, turns that into a seat-position offset and sets the station's enter point.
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
2. Add a CCK `CVRSeat` to the same GameObject, then wire its **On Enter Seat** UnityEvent to `AutoAdjustSeat.OnSitClicked` and **On Exit Seat** to `OnStandClicked`. `CVRSeat` invokes these only on the client of the player who sits down or stands up, so that client is the one that computes the offset and broadcasts it.
3. Assign the `Animator` and the `enterPoint` transform (the child the seat uses as its anchor).
4. Set `referenceHeight` to your "ideal" seated avatar height. `verticalGain` controls how far the seat drops for short avatars.

## Source

The script is [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). In it, the authority re-broadcasts the current seat state in `OnPlayerJoined` so late joiners match. `Networking.GetInstanceOwner()` returns no real player in the current game build, so every client picks the authority itself: the player with the lowest network id from `Player.GetAllPlayers()`, which is the same player everywhere.
