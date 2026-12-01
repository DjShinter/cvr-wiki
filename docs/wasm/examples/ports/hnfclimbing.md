---
title: HnFClimbing port
description: Porting HeroesNFools' HnFClimbing (VRChat Udon) to CVR WASM, translating hand-grip climbing to CVRInput grip axes with viewpoint fallback.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
---

TL;DR: HnFClimbing detects VR controller grip and anchors the player's motion to the hand that started the grab. CVR WASM exposes grip axes (`CVRInput.GripLeft`, `CVRInput.GripRight`) but no hand transforms. The port uses the head viewpoint (`Player.GetViewPoint()`) as a "hand" proxy, moves the player through `LocalPlayer.CharacterController`, and drops the player-grab-other-player feature (it needs remote bone access).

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

`OnPlayerTriggerEnter(Player player)` fires on the wall's behaviour when any player enters its trigger. Filter to the local player (`LocalPlayer.PlayerObject`) and track `insideTrigger`. In `Update`, while `insideTrigger` and a grip axis is above the threshold, measure the head viewpoint relative to `LocalPlayer.CharacterController.GetPosition()` and move the player by the opposite of how far that offset changed. Measuring relative to the player keeps the script's own movement out of the delta. Each grab frame zeroes the velocity (so gravity doesn't pull the player off), calls `LocalPlayer.CharacterController.SetPosition(..., false)` and `SignalDiscontinuity()`. Stamina ticks down while gripping and recovers otherwise.

The HUD (`HnFStaminaBar`) pins itself to the head with `view.GetPointPosition()` + `view.GetPointRotation() * headOffset` every `LateUpdate`. The original's `renderOnLeftHand` option is gone, as there is no hand transform to pin to.

## Wiring

1. Collider on the climbable wall, `IsTrigger = true`. Add `HnFClimbing` to it.
2. Separate HUD root with `HnFStaminaBar`. Assign `currentStaminaOutput` and `maxStaminaOutput` (world-space `Text` components) and `staminaGraphicAnimator` if you have one. Drop it onto `HnFClimbing.staminaBar`.
3. Tune `GripThreshold` (0.75 is a good default), `MaxStamina` (seconds of continuous grab), and `StaminaRecoveryRate`.

## Source

The port is [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) and [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
