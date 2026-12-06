---
title: LocalPlayer.CharacterController
description: "Sa CVR.LocalPlayer.CharacterController, mababasa at mababago ng WASM script ang mga value para sa paggalaw, pagtalon, gravity at posisyon ng lokal na manlalaro."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Sa `CVR.LocalPlayer.CharacterController` kinokontrol ang paggalaw ng lokal na manlalaro para sa mga feature gaya ng mga zone na mahina ang gravity, mga jump pad, teleport at speed boost. Saklaw ng 138 host function ng static na class na ito ang hugis ng collider, pagsayad sa lupa at mga setting sa paglakad, pagbagsak, paglipad at paglangoy, pati ang pagtalon, paglalapat ng puwersa, pag-teleport at pag-override sa gravity.

May binding ang class para sa mga world at prop script. Hindi sinusuri ng mga getter ang access, at `Any` lamang ang mask ng may-ari na sinusuri ng bawat mutator, kaya sa build na ito, maaaring baguhin ng anumang prop script ang paggalaw ng lokal na manlalaro. Kapag na-unload ang world, nare-reset ang lahat ng pagbabago.

## Mga layer ng API [#where-it-lives]

| Layer | Type |
| --- | --- |
| C# API para sa pag-compile | `CVR.LocalPlayer` |
| Mga host binding sa CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Mga host binding sa laro | `LocalPlayerCharacterControllerBindings` |
| Wrapper sa laro na tinatawag ng mga binding | `CVRCharacterController` |

Nasa module na `CVR` ang mga import at sumusunod ang mga pangalan sa format na `CharacterController_fn_<Method>_<n>`, kaya ang dalawang overload ng `TeleportTo` ay may mga pangalang `CharacterController_fn_TeleportTo_1` at `CharacterController_fn_TeleportTo_2`.

## Pag-access [#access]

| Uri | May-ari | Saklaw | Epekto |
| --- | --- | --- | --- |
| Mga getter (`Get*`, `Is*`, `Was*`, `Has*`) at `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Maaaring tawagin mula sa anumang script |
| Lahat ng iba pa (mga setter, puwersa, teleport, `Reset`) | Any | Any | Maaaring tawagin mula sa mga world script at sa mga prop script sa bawat client. Sa build na ito, tinatanggihan ang mga tawag mula sa mga avatar script |

Ibinibigay ng parehong linker ang mga binding para sa buong class (`BindingManager.BindManualShared`), at hindi nililimitahan ng build ng laro ang mga tawag sa mga mutator sa world o sa client ng nag-spawn ng prop. Lalo itong mahalaga sa mga prop. Kapag tinawag ng isang prop script ang `SetMaxWalkSpeed`, isinasagawa ang tawag sa bawat client kung saan naka-load ang prop at binabago ang controller ng lokal na manlalaro doon. Upang sa nag-spawn lamang ito umepekto, maglagay sa script ng kundisyong susuriin bago tumawag, gaya ng `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Tinatawag ng `WorldManager.OnWorldUnloaded` ang `CVRCharacterController.Reset()` at ibinabalik din ang iba pang global na state, kaya hindi nadadala sa susunod na world ang mga pagbabago sa controller. Maaari ring tawagin ng script ang `Reset()`.

## Collider at pagsayad sa lupa [#collider-and-grounding]

| Mga member | Mga detalye |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Read-only |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | Sa `Reset`, bumabalik sa 70 ang slope limit |
| `GetStepOffset()` / `SetStepOffset(float)` | Ibinabalik ng `Reset` ang step offset sa 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | Ibinabalik ng `Reset` ang perch offset sa 0.5 at ang perch additional height sa 0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Pansamantalang ihinto ang ground constraint bago ilunsad pataas ang manlalaro |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Tumutukoy ang `Was*` sa nakaraang hakbang ng simulation |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Paglilimita ng paggalaw sa isang plane |

## Mga platform at interaksiyon sa physics [#platforms-and-physics-interaction]

| Mga member |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Bilis at friction [#speeds-and-friction]

| Mode | Mga member |
| --- | --- |
| Paglakad | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Pagbagsak | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Paglipad | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Paglangoy | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Mga override sa pagpreno | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Puwersa habang nakatayo | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Kasalukuyang bilis | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Pagtalon [#jumping]

| Mga member |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Puwersa at velocity [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Para sa `forceMode`, ipasa ang value ng `UnityEngine.ForceMode` bilang integer.

## Posisyon, rotation at teleport [#position-rotation-and-teleport]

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

Dinadagdagan ng `SignalDiscontinuity()` ang continuity version ng lokal na manlalaro upang hindi mag-interpolate ang ibang sistema mula sa dating posisyon patungo sa posisyong manu-manong itinakda. Sa `TeleportTo`, ang controller mismo ang nagsasagawa ng teleport.

## Gravity at pagpigil sa paggalaw [#gravity-and-immobilize]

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

Tumatanggap ang `alignmentMode` ng integer na value ng `GravitySystem.PlayerAlignmentMode` ng laro. Gamitin ang `0` para sa Auto, `1` para sa Disabled, `2` para sa Instantly at `3` para sa Custom, na gumagamit ng `customAlignmentSpeed`.

Kumukuha ang `SetImmobilized` ng lock na may sariling pangalan sa controller, kaya maaari itong gamitin kasabay ng ibang sistemang pumipigil sa paggalaw ng manlalaro nang hindi napapalitan ang mga lock ng mga iyon.

Ibinabalik ng `Reset()` ang mga default na value para sa slope, step, perch, bilis, friction at pagtalon. Inaalis din nito ang gravity override at binibitawan ang lock na pumipigil sa paggalaw.

## Halimbawa [#example]

Sa halimbawang ito, binabago ng zone na mahina ang gravity ang pagtalon at gravity ng manlalarong pumasok. Sa sariling client lamang ng manlalaro inilalapat ang mga pagbabago, at nare-reset ang mga value sa paglabas sa zone.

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

## Mga kaugnay na pahina [#related]

Nasa [Mga Host Function ng CVR](cvr-bindings.md) ang iba pang bahagi ng module na `CVR`. Sa [CVR Input](cvr-input.md), input ang ginagamit upang kontrolin ang paggalaw nang hindi dumaraan sa controller. Tingnan din ang [Mga Pahintulot at Pagkontrol ng Access](../permissions.md).
