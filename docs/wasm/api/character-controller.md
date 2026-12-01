---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController lets a WASM script read and tune the local player's movement, jumping, gravity and position."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
---

`CVR.LocalPlayer.CharacterController` is what you use to change how the local player moves: low gravity zones, jump pads, teleports, speed boosts and the like. It is a static class with 138 host functions covering collider shape, grounding, walk, fall, fly and swim tuning, jumping, forces, teleports and a gravity override.

It is bound for world and prop scripts alike. Getters have no access check and every mutator checks only owner `Any`, so in this build any prop script can change the local player's movement. Everything resets when the world unloads.

## Where it lives

| Layer | Type |
| --- | --- |
| C# API you compile against | `CVR.LocalPlayer` |
| CCK host bindings | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Game host bindings | `LocalPlayerCharacterControllerBindings` |
| Game wrapper the bindings call | `CVRCharacterController` |

The imports are in the `CVR` module and named `CharacterController_fn_<Method>_<n>`, so the two `TeleportTo` overloads are `CharacterController_fn_TeleportTo_1` and `CharacterController_fn_TeleportTo_2`.

## Access

| Kind | Owner | Scope | Effect |
| --- | --- | --- | --- |
| Getters (`Get*`, `Is*`, `Was*`, `Has*`) and `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Work from every script |
| Everything else (setters, forces, teleports, `Reset`) | Any | Any | Work from world scripts and from prop scripts on every client. Denied for avatar scripts in this build |

Both linkers bind the whole class (`BindingManager.BindManualShared`), and the game build does not restrict mutators to the world or to the prop's spawner. This matters most for props: a prop script that calls `SetMaxWalkSpeed` runs on every client that has the prop loaded, and changes each of those users' own controller. If you only want it to affect the spawner, gate the call yourself, for example with `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` calls `CVRCharacterController.Reset()` (and restores other global state), so your tuning does not leak into the next world. Scripts can call `Reset()` too.

## Collider and grounding

| Members | Notes |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Read only |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` restores slope limit 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` restores 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` restores 0.5 and 0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Pause before launching the player upward |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` is the previous simulation step |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Lock movement to a plane |

## Platforms and physics interaction

| Members |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Speeds and friction

| Mode | Members |
| --- | --- |
| Walking | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Falling | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flying | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Swimming | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Braking overrides | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Standing force | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Speed readout | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Jumping

| Members |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Forces and velocity

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Pass `forceMode` as the integer value of `UnityEngine.ForceMode`.

## Position, rotation and teleport

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`SignalDiscontinuity()` bumps the local player's continuity version so that other systems don't interpolate across a position jump you made by hand. `TeleportTo` goes through the controller's own teleport.

## Gravity and immobilize

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

`alignmentMode` is the integer value of the game's `GravitySystem.PlayerAlignmentMode`: `0` Auto, `1` Disabled, `2` Instantly, `3` Custom (which uses `customAlignmentSpeed`).

`SetImmobilized` takes a named lock on the controller, so it works alongside other systems that immobilize the player instead of overriding them.

`Reset()` puts back the default slope, step, perch, speed, friction and jump values, clears the gravity override and releases the immobilize lock.

## Example

This low gravity zone changes the jump and gravity of whoever walks in, but only on that player's own client, and resets on exit.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## Related

[CVR Host Functions](cvr-bindings.md) covers the rest of the `CVR` module. [CVR Input](cvr-input.md) drives movement through input instead of the controller. See also [Permissions](../permissions.md).
