---
title: PlayerPicker port
description: A port of Reimajo's PickingAvatarsUp (VRChat Udon) to CVR WASM, where the held player follows the picker based on network messages instead of being moved by them.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
---

The original picks up another player by checking hand distance to their bones and teleporting that player's origin each frame. CVR WASM never lets one client move another client's player, since each client can only move its own local player, so the port turns the mechanic around. The picker broadcasts a "you're being held" message, and the target's own script moves them toward the picker on the target's client. That stays inside the security boundary and still looks like a pickup.

## What ports and what doesn't

| Feature | Ports? |
| --- | --- |
| Find nearest player within radius | Yes, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Move the picked-up player | Yes, via message; the target moves itself with `LocalPlayer.CharacterController.SetPosition()` |
| Whitelist | Yes, comma-separated user-id list |
| Hand-to-bone distance check | No, remote bones not exposed; approximates with view point |
| Legacy fake ground support | No, not necessary in CVR |
| Logging / event spam | No, not ported |

## Port strategy

The port uses two network messages.

| Tag | Payload | Direction | Effect on receiver |
| --- | --- | --- | --- |
| `MSG_HOLD` | target network id | picker → target | target sets `beingHeld = true`, enters self-move |
| `MSG_RELEASE` | target network id | picker → target | target sets `beingHeld = false`, stops self-move |

On the target's client, `LateUpdate` moves its own player to the `PlayerPicker` object's position each frame (zeroing velocity, then `SetPosition` and `SignalDiscontinuity`). Only that client does this, so no cross-client authority is involved.

## Why the inversion matters

The original moves the held player from the picker's side, but in CVR `LocalPlayer.CharacterController` only moves the player on the client that runs the call. Any pattern where one player moves another has to be turned around the same way. The [Networking](../../networking.md) page covers the message model in depth.

## Wiring

1. Add `PlayerPicker` to a world object the picker carries, such as a `CVR Pickup Object` with a `CVR Object Sync`. The held player is moved to this object's position on their own client every frame, so the object has to move on every client, which Object Sync does while someone holds it.
2. Add a `CVR Interactable` to the same object (or use a UI `Button`) and wire one action's Method Call to `PlayerPicker.OnGrabClicked` and another to `OnReleaseClicked`, for example on the On Pickup Use Down and On Pickup Use Up triggers. Leave the Broadcast Type at Local Not Networked so only the picker's client runs them.
3. Nothing extra is needed for the receiving side. The world script runs on every client, so the target's copy of `PlayerPicker` receives the message and moves its own player.
4. Leave `whitelist` empty to allow everyone, or fill it with comma-separated user ids. The whitelist path calls `GetUserId()`, which returns an all-zero GUID unless the user granted the `AccessUserIdentity` world permission, so either request that once at startup (see [World Permissions](../../world-permissions.md)) or leave the whitelist empty.

## Test it

The picker is a world script, and it needs two players: upload the world and join it with two clients. Hold the `PlayerPicker` object within `Grab Radius` (1 m by default) of the other player's head and press the grab button; the distance is measured from that object, not from you. On the other client that player is moved to the object every frame, so they follow it as you carry it. Press release and they stop. If you filled `whitelist`, check that a player who is not on it cannot pick anyone up.

## Source

The full script is [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
