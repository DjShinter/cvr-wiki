---
title: LocalPlayer.CharacterController
description: "Gamit ang CVR.LocalPlayer.CharacterController, puwedeng basahin at baguhin ng WASM script ang galaw, pagtalon, gravity at posisyon ng lokal na manlalaro."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Gamitin ang `CVR.LocalPlayer.CharacterController` para baguhin ang galaw ng lokal na manlalaro, gaya ng sa mga zone na mahina ang gravity, jump pad, teleport at speed boost. Isa itong static na class na may 138 host function para sa hugis ng collider, pagsayad sa lupa, pagkontrol sa paglakad, pagbagsak, paglipad at paglangoy, pati sa pagtalon, puwersa, teleport at pag-override sa gravity.

May binding ito para sa mga world at prop script. Walang pagsusuri ng access ang mga getter. Owner mask na `Any` lang ang sinusuri ng bawat mutator, kaya kayang baguhin ng kahit anong prop script ang galaw ng lokal na manlalaro sa build na ito. Nare-reset ang lahat kapag na-unload ang world.

## Saan makikita ang controller

| Layer | Type |
| --- | --- |
| C# API na ginagamit sa pag-compile | `CVR.LocalPlayer` |
| Mga host binding sa CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Mga host binding sa laro | `LocalPlayerCharacterControllerBindings` |
| Wrapper sa laro na tinatawag ng mga binding | `CVRCharacterController` |

Nasa module na `CVR` ang mga import at sumusunod ang mga pangalan sa format na `CharacterController_fn_<Method>_<n>`. Ang dalawang overload ng `TeleportTo` ay `CharacterController_fn_TeleportTo_1` at `CharacterController_fn_TeleportTo_2`.

## Access

| Uri | May-ari | Saklaw | Epekto |
| --- | --- | --- | --- |
| Mga getter (`Get*`, `Is*`, `Was*`, `Has*`) at `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Gumagana sa lahat ng script |
| Lahat ng iba pa (mga setter, puwersa, teleport, `Reset`) | Any | Any | Gumagana sa mga world script at sa mga prop script sa bawat client. Tinatanggihan ang mga tawag mula sa avatar script sa build na ito |

May binding ang buong class sa parehong linker (`BindingManager.BindManualShared`). Puwedeng tawagin ang mga mutator kahit mula sa prop script na tumatakbo sa client ng ibang manlalaro. Kapag tumawag ng `SetMaxWalkSpeed` ang prop script, tatakbo ito sa bawat client na naka-load ang prop at babaguhin ang sariling controller ng bawat user doon. Kung gusto mong sa nag-spawn lang ito gumana, maglagay ka ng sariling kondisyon bago ang tawag, gaya ng `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Tinatawag ng `WorldManager.OnWorldUnloaded` ang `CVRCharacterController.Reset()` at ibinabalik din nito ang iba pang global na state. Kaya hanggang sa kasalukuyang world lang ang mga binago mo. Puwede ring tumawag ng `Reset()` ang mga script.

## Collider at pagsayad sa lupa

| Mga miyembro | Mga detalye |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Read-only |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | Ibinabalik ng `Reset` ang slope limit sa 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | Ibinabalik ng `Reset` sa 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | Ibinabalik ng `Reset` sa 0.5 at 0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | I-pause ang constraint bago ilunsad pataas ang manlalaro |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Ang resulta ng `Was*` ay mula sa naunang step ng simulation |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Limitahan ang galaw sa isang plane |

## Mga platform at interaksiyon sa physics

| Mga miyembro |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Bilis at friction

| Mode | Mga miyembro |
| --- | --- |
| Paglakad | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Pagbagsak | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Paglipad | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Paglangoy | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Mga override sa pagpreno | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Puwersa habang nakatayo | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Pagbasa ng bilis | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Pagtalon

| Mga miyembro |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Puwersa at velocity

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Ipasa ang integer na value ng `UnityEngine.ForceMode` bilang `forceMode`.

## Posisyon, rotation at teleport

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

Itinataas ng `SignalDiscontinuity()` ang continuity version ng lokal na manlalaro para malaktawan ng ibang sistema ang interpolation kapag bigla mong pinalitan ang posisyon. Sariling teleport ng controller ang ginagamit ng `TeleportTo`.

## Gravity at pagpigil sa paggalaw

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

Ang `alignmentMode` ay ang integer na value ng `GravitySystem.PlayerAlignmentMode` sa laro. Ang `0` ay Auto, `1` ay Disabled, `2` ay Instantly, at `3` ay Custom (na gumagamit ng `customAlignmentSpeed`).

Kumukuha ang `SetImmobilized` ng lock na may pangalan sa controller. Puwede itong gamitin kasabay ng ibang sistema na pumipigil din sa paggalaw ng manlalaro dahil may sarili itong lock.

Ibinabalik ng `Reset()` ang mga default na value para sa slope, step, perch, bilis, friction at pagtalon. Tinatanggal din nito ang gravity override at nire-release ang lock na pumipigil sa paggalaw.

## Halimbawa

Binabago ng zone na ito ang talon at gravity ng sinumang pumasok, sa sarili lang niyang client. Bumabalik sa default ang mga value paglabas niya.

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

## Kaugnay na mga page

Nasa [Mga Host Function ng CVR](cvr-bindings.md) ang iba pang bahagi ng module na `CVR`. Sa [CVR Input](cvr-input.md), makokontrol mo ang galaw sa pamamagitan ng input. Tingnan din ang [Mga Pahintulot](../permissions.md).
