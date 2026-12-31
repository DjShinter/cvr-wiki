---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController reads and tunes the local player's movement: speeds, friction, jumping, gravity, forces, teleports and immobilizing, with every signature and the values Reset() restores."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
---

`CVR.LocalPlayer.CharacterController` changes how the player at this computer moves: low gravity zones, jump pads, speed boosts, teleports, swimming and flying tuning. It is a static class with 138 members, and it always acts on the local player of the client that runs the line.

## Where it works and whom it moves

Every getter (`Get*`, `Is*`, `Was*`, `Has*`, and `ConstrainVectorToPlane` and `ConstrainDirectionToPlane`) works in world, prop and avatar scripts. Everything that changes something (setters, forces, teleports, `PauseGroundConstraint`, `Reset`) works in world and prop scripts and throws in avatar scripts in the current game build.

The calls change only the local player, but world scripts run on every client and prop scripts on every client that lets them run, so an unconditional `SetMaxWalkSpeed(6f)` in a prop changes every player whose client runs the prop's script, each on their own client. The game does not limit these calls to the world or to the prop's spawner. Gate them yourself: in a trigger event compare `player == LocalPlayer.PlayerObject`, and in a prop that should only affect its spawner check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (in a world that call returns `Any`, not `Self`).

When the player leaves the world the game calls `Reset()`, so your tuning never leaks into the next world. Inside your world it stays until you change it back, call `Reset()`, or a `CVRWorld` setter runs (see below). Distances are in meters, speeds in meters per second and times in seconds, as everywhere in Unity.

## The world's movement settings

The world's `CVRWorld` component writes some of the same values (see [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). With Advanced Settings on, Base Movement Speed sets the walk, swim and fly speed, and Jump Height sets the jump impulse, which is the square root of 36 times the height: the default height of 1 gives 6 and a height of 2 gives about 8.5. Without Advanced Settings the component writes 2 and 6. It writes them when the world loads and again every time a UnityEvent calls `ApplyMovementSettings` or one of the `CVRWorld` setters such as `SetBaseMovementSpeed`, `SetJumpHeight` or `SetGravity`, and that replaces whatever your script set for those four values.

`Reset()` does not go back to the `CVRWorld` values. It writes the game defaults in the tables below. In a world with its own movement settings, read the values with the getters before you change them and set them back yourself.

The speeds are base speeds. While the player sprints, walk and swim speed are multiplied by the world's Sprint Multiplier (2 by default). Crouching and going prone use the Crouch and Prone multipliers (0.5 and 0.3) instead, except in full body tracking, and the Strafe and In-Air Movement multipliers apply while the player moves sideways or is in the air. Fly speed is multiplied by the Fly Multiplier (5 by default; in VR only while the player holds jump, unless they turned on VR Fast Flight) and by another 2.5 while sprinting, so `SetMaxFlySpeed(10f)` lets a desktop player fly at 50 m/s, or 125 m/s while sprinting, with the default multipliers. A player who turns on Scale Movement Speed with Avatar Scale in the game's settings also has every speed multiplied by `LocalPlayer.GetPlaySpaceScale()`, kept between 0.05 and 1, so on a small avatar they move slower.

## Collider and ground

| Setting | Read | Write | `Reset()` sets |
| --- | --- | --- | --- |
| Collider center | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Collider size | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Movement center | `Vector3 GetWorldCenter()` | | |
| Movement capsule | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | not reset |
| Slope limit in degrees | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Slope limit override | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Step height | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Perch offset | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Perch extra height | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Layers the player collides with | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | not reset |
| Keep the player on the ground | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Ground state (read only) | Meaning |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Touching ground now, or in the previous movement step |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Touching ground within the slope limit |
| `bool IsGrounded()`, `bool WasGrounded()` | Standing on walkable ground |
| `Vector3 GetLandedVelocity()` | Velocity at the last landing |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | State of the ground constraint |

`void PauseGroundConstraint(float seconds = 0.1f)` lets the player leave the ground for that long. Call it right before you launch or push the player upward, or the controller keeps them on the ground.

| Plane constraint | Meaning |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Locks movement to the plane with that normal, for example `Vector3.forward` for a side view |
| `void ResetPlaneConstraint()` | Removes the lock. `Reset()` does this too |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | The current lock |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Project your own vectors onto that plane |

## Platforms and physics objects

| Setting | Read | Write | `Reset()` sets |
| --- | --- | --- | --- |
| Move with the platform underfoot | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Turn with the platform | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Keep the platform's velocity when leaving it | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Push rigidbodies | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Push strength | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` makes the player pass through one collider, or collide with it again.

## Speeds and friction

| Setting | Read | Write | `Reset()` sets |
| --- | --- | --- | --- |
| Walk speed | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Slowest analog walk speed | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Acceleration | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Braking while walking | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Ground friction | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Fall speed limit | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Braking while falling | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Sideways friction while falling | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Air control | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Fly speed | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Braking while flying | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Flying friction | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Swim speed | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Braking while swimming | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Swimming friction | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Buoyancy | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Use a separate braking friction | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Braking friction | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Use a separate braking deceleration | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Braking deceleration | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Push down on what the player stands on | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Strength of that push | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

The current movement can be read with `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` and `float GetFallingTime()`.

## Jumping

| Setting | Read | Write | `Reset()` sets |
| --- | --- | --- | --- |
| Jumping allowed | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Jumps before landing | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Jump strength | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Longest hold that adds height | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Jump pressed this early before landing still counts | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Jump pressed this late after leaving the ground still counts | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` and `int GetJumpCurrentCount()` report the jump in progress. To give the player a double jump, call `SetJumpMaxCount(2)`.

## Forces and velocity

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Pass `forceMode` as a `UnityEngine.ForceMode` cast to `int`: `(int)ForceMode.Force` is 0, `Impulse` 1, `VelocityChange` 2 and `Acceleration` 5. `LaunchCharacter` adds `launchVelocity` to the player's velocity, and each flag replaces that part of the velocity (up and down, or sideways) instead.

This jump pad, a world script on a trigger collider, launches whoever steps on it on their own client:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## Position, rotation and teleport

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`GetPosition()` is the player's position: the player object on desktop, and in VR the point on the floor under the headset. `GetRotation()` is the player object's rotation on desktop and the headset's facing in VR.

| Call | What it does |
| --- | --- |
| `TeleportTo` | Puts the player's position on `position`, clears forces and the platform the player stood on, and sets the velocity to zero unless `preserveVelocity` is true. `updateGround` finds the ground at the new spot. With `interpolate: false` other players see the player jump there at once; with `true` the overload without a rotation lets them see the move smoothed, while the overload with a rotation always makes it a jump |
| `MoveTo`, `OffsetBy` | Move the player's position to `position`, or by `offset`, and keep the velocity |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Set the controller directly, without the VR correction `TeleportTo` and `MoveTo` make, so in VR the player ends up off by their play space offset |
| `SignalDiscontinuity()` | Tells other players' clients not to smooth across a jump you made by other means |

`TeleportTo`, `MoveTo` and `OffsetBy` refuse a target more than 50,000 m from the world origin, or one that is not a number, and write `Attempted to teleport further than the maximum allowed bounds.` or `Attempted to move player further than the maximum allowed bounds.` to the log instead of moving the player.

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

`SetOverrideGravity` replaces the gravity the player feels, gravity zones included, until `ResetOverrideGravity()`. `alignmentMode` says how the player turns to match it: `0` automatically, `1` never, `2` instantly, `3` at `customAlignmentSpeed`.

`SetImmobilized(true)` holds the player in place with a lock that sits alongside the game's own reasons to hold the player, so it does not override them. All scripts on this client share that one lock, the world's and every loaded prop's: `SetImmobilized(false)` from any of them, or any script's `Reset()`, releases it, so a prop can free a player your world holds. `GetImmobilize()` returns `1` while that lock is held, `2` when only something else holds the player, and `0` when nothing does. If your world must keep a player held, check `GetImmobilize()` and set the lock again.

`Reset()` writes the values in the tables above, clears the gravity override and the plane constraint, and releases the scripts' shared immobilize lock. It does not touch the movement capsule or the collision layers.

## Example

This low gravity zone, a world script on a trigger collider, changes the jump and gravity of whoever walks in, on that player's own client, and puts them back on the way out:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Try the zone yourself with Build & Test. A Build & Test world puts you alone in a local test instance, so to check that a second player is only affected when they enter the zone themselves, upload the world and join the same instance from a second client.

## Related

[CVR API](cvr-bindings.md#localplayer) covers the rest of `LocalPlayer`, including `Respawn()`. [CVR Input](cvr-input.md) drives movement through input instead of the controller, and [Events](../events.md) lists the trigger events.
