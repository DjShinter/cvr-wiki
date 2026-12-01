---
title: PlayerPicker port
description: Porting Reimajo's PickingAvatarsUp (VRChat Udon) to CVR WASM, rewiring bone-grab player pickup as a message-based self-follow.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
---

TL;DR: The original picks up another player by checking hand distance to their bones and teleporting that player's origin each frame. CVR WASM never lets one client move another client's player; each client can only move its own local player. The port inverts the mechanic: the picker broadcasts a "you're being held" message, and the target's own script moves them toward the picker on its own client. This respects the security boundary and still visually presents a pickup.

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

Two network messages:

| Tag | Payload | Direction | Effect on receiver |
| --- | --- | --- | --- |
| `MSG_HOLD` | target network id | picker → target | target sets `beingHeld = true`, enters self-move |
| `MSG_RELEASE` | target network id | picker → target | target sets `beingHeld = false`, stops self-move |

`LateUpdate` on the target's client moves its own player to the picker's transform each frame (zeroing velocity, then `SetPosition` and `SignalDiscontinuity`). Only that client does this, so there's no cross-client authority.

## Why the inversion matters

The original moves the held player from the picker's side. In CVR, `LocalPlayer.CharacterController` only moves the player on the client that runs the call. Any pattern that relies on remote-move-another-player needs this inversion. The [Networking](../../networking.md) page covers the message model in depth.

## Wiring

1. Add `PlayerPicker` to a grab trigger volume or a handheld prop root.
2. Hook a CCK button (or trigger volume) to `OnGrabClicked()` and `OnReleaseClicked()`.
3. The world script runs on every client, so the target's copy of `PlayerPicker` receives the message and moves its own player. Nothing extra needs to be added for the receiving side.
4. `whitelist`: leave empty to allow everyone, or fill with comma-separated user ids. The whitelist path calls `GetUserId()`, which returns an all-zero GUID unless the user granted the `AccessUserIdentity` world permission. Request it once at startup (see [World Permissions](../../world-permissions.md)) or leave the whitelist empty.

## Source

The full script is [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
