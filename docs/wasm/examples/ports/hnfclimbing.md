---
title: HnFClimbing port
description: A port of HeroesNFools' HnFClimbing (VRChat Udon) to CVR WASM that drives hand-grip climbing from CVRInput grip axes and the head viewpoint.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
---

HnFClimbing lets VR players climb walls by gripping: it detects controller grip and anchors the player's motion to the hand that started the grab. CVR WASM exposes grip axes (`CVRInput.GripLeft`, `CVRInput.GripRight`) but no hand transforms, so the port uses the head viewpoint (`Player.GetViewPoint()`) as a stand-in for the hand and moves the player through `LocalPlayer.CharacterController`. The feature that lets one player grab another is dropped, because it needs remote bone access.

## What ports and what doesn't

| Feature | Ports? |
| --- | --- |
| Grip detection | Yes: `CVRInput.GripLeft` / `GripRight` |
| Wall trigger detection | Yes: `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Player motion while gripping | Partial: head viewpoint as hand proxy, moved with `LocalPlayer.CharacterController.SetPosition` |
| Stamina bar, recovery | Yes, pure numeric |
| HUD attached to hand | Partial: attaches to head instead; hand transforms not exposed |
| Player scale sync | Partial: CVR has no avatar-scale event |
| Grabbing other players by bones | No: no remote bone access |
| Jump height adjust | Possible: `LocalPlayer.CharacterController.SetJumpImpulse`; not included in the port |

## Port strategy

`OnPlayerTriggerEnter(Player player)` fires on the wall's behaviour when any player enters its trigger. The script filters that to the local player (`LocalPlayer.PlayerObject`) and tracks `insideTrigger`. In `Update`, while `insideTrigger` is set and a grip axis is above the threshold, it measures the head viewpoint relative to `LocalPlayer.CharacterController.GetPosition()` and moves the player by the opposite of how far that offset changed. Measuring relative to the player keeps the script's own movement out of the delta.

On each grab frame the script zeroes the velocity so gravity doesn't pull the player off, then calls `LocalPlayer.CharacterController.SetPosition(..., false)` and `SignalDiscontinuity()`. Stamina ticks down while gripping and recovers otherwise.

The HUD (`HnFStaminaBar`) pins itself to the head every `LateUpdate` with `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. The original's `renderOnLeftHand` option is gone, as there is no hand transform to pin to.

## Wiring

1. Put a collider with `IsTrigger = true` on the climbable wall and add `HnFClimbing` to it.
2. Make a separate HUD root with `HnFStaminaBar`. Assign `currentStaminaOutput` and `maxStaminaOutput` (world-space `Text` components) and `staminaGraphicAnimator` if you have one, then drop it onto `HnFClimbing.staminaBar`.
3. Tune `GripThreshold` (0.75 is a good default), `MaxStamina` (seconds of continuous grab) and `StaminaRecoveryRate`.

## Test it

The climbing script is for a world. Use Build & Test in the CCK's builder and test in VR: walk into the wall's trigger, hold a grip past the threshold and move your head down, and you move up the wall. The stamina bar drains while you hold on and refills when you let go. When stamina runs out you drop.

## Source

The port is [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) and [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
