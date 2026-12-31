---
title: AAChair port
description: A port of Kamishiro's AAChair (VRChat Udon) to CVR WASM that swaps stations and bone-based seat fitting for CCK seats and avatar-height scaling.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
---

AAChair is a VRChat chair whose seat height fits itself to the avatar by sampling leg-bone positions (foot, lower leg, upper leg). CVR WASM has no station API and no remote-bone access, so the port replaces the station with a CVR Interactable Sit At Position action whose seat events call the script, and replaces the bone math with a linear offset based on the local player's `Player.GetCurrentHeight()`.

## What the original does

1. The player clicks the chair, and `Interact()` triggers `UseAttachedStation()`.
2. `OnStationEntered` takes ownership, broadcasts "disable collider" and turns on an `Animator` bool.
3. On every `LateUpdate` while seated, it computes the minimum `y` over four lower-leg bones and the minimum `z` over four foot bones, turns that into a seat-position offset and sets the station's enter point.
4. `[UdonSynced]` pushes the offset to remote viewers so they see the same seat position.

## Port strategy

| Original | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CVR Interactable Sit At Position action, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (scalar only) |
| Per-bone fit | Linear: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → re-sync | Same event name in WASM (plain method) |

## Wiring

1. Put `AutoAdjustSeat` on the chair root.
2. Add a collider and a `CVR Interactable` to the chair. Give it an On Interact Down trigger with a Sit At Position action, set the action's Sitting Location to the `enterPoint` child, and wire its On Enter Seat event to `AutoAdjustSeat.OnSitClicked` and On Exit Seat to `OnStandClicked`. The seat follows its Sitting Location, so when the script moves `enterPoint` the seated player moves with it. Both events run only on the client of the player who sits down or stands up, so that client computes the offset and broadcasts it.
3. Assign the `Animator` and the `enterPoint` transform (the child you set as the Sitting Location).
4. Set `referenceHeight` to your "ideal" seated avatar height. `verticalGain` controls how far the seat drops for short avatars.

## Test it

The chair is a world script. Upload the world and join it with two clients, because the seat position is sent to everyone.

1. Sit on the chair with the first client. The seat moves up or down depending on your avatar's height, and the second client sees the same seat position.
2. Stand up. The seat goes back to its rest position on both clients.
3. Have another client join while someone is seated. It gets the current seat position from the authority.

## Source

The script is [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). In it, the authority re-broadcasts the current seat state in `OnPlayerJoined` so late joiners match. `Networking.GetInstanceOwner()` returns no real player in the current game build, so every client picks the authority itself: the player with the lowest network id from `Player.GetAllPlayers()`, which is the same player everywhere.
