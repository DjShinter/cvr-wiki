---
title: LocalPlayer.CharacterController
description: "Med CVR.LocalPlayer.CharacterController kan du i et WASM-script aflæse og justere den lokale spillers bevægelse, hop, tyngdekraft og position."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Med `CVR.LocalPlayer.CharacterController` kan du ændre, hvordan den lokale spiller bevæger sig, f.eks. i zoner med lav tyngdekraft, på hoppeplatforme, ved teleporteringer eller til midlertidig højere fart. Klassen er statisk og har 138 værtsfunktioner til colliderens form, kontakt med underlaget, gang, fald, flyvning, svømning, hop, kræfter, teleportering og tilsidesættelse af tyngdekraften.

Klassen er bundet for både verdensscripts og prop-scripts. Læsemetoderne har ingen adgangskontrol, og metoder, der ændrer noget, kontrollerer kun ejermasken `Any`. Derfor kan ethvert prop-script i dette build ændre den lokale spillers bevægelse. Alt nulstilles, når verdenen fjernes fra hukommelsen.

## Hvor klassen findes

| Lag | Type |
| --- | --- |
| C#-API, som du kompilerer mod | `CVR.LocalPlayer` |
| CCK's værtsbindinger | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Spillets værtsbindinger | `LocalPlayerCharacterControllerBindings` |
| Spillets wrapper, som bindingerne kalder | `CVRCharacterController` |

Importerne ligger i modulet `CVR` og hedder `CharacterController_fn_<Method>_<n>`. De to overbelastninger af `TeleportTo` hedder derfor `CharacterController_fn_TeleportTo_1` og `CharacterController_fn_TeleportTo_2`.

## Adgang

| Type | Ejer | Adgangsområde | Virkning |
| --- | --- | --- | --- |
| Læsemetoder (`Get*`, `Is*`, `Was*`, `Has*`) samt `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Virker fra alle scripts |
| Alle øvrige metoder (skrivning, kræfter, teleportering, `Reset`) | Any | Any | Virker fra verdensscripts og prop-scripts på alle klienter. Avatarscripts får afvist kaldet i dette build |

Begge linkere binder hele klassen (`BindingManager.BindManualShared`). I dette spilbuild kan ændringer foretages både fra en verden og fra alle klienter, der har proppen indlæst. Det har især betydning for props. Hvis et prop-script kalder `SetMaxWalkSpeed`, kører kaldet på hver klient, hvor proppen er indlæst, og ændrer spillerens egen controller på den klient. Hvis kun spilleren, der spawnede proppen, skal påvirkes, så kontrollér det før kaldet, f.eks. med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` kalder `CVRCharacterController.Reset()` og gendanner også anden global tilstand. Dine ændringer følger derfor ikke med til den næste verden. Du kan også kalde `Reset()` fra dit script.

## Collider og kontakt med underlaget

| Medlemmer | Bemærkninger |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Skrivebeskyttet |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` gendanner hældningsgrænsen på 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` gendanner værdien 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` gendanner værdierne 0,5 og 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Sæt bindingen til underlaget på pause, før du skyder spilleren opad |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` gælder det foregående simuleringstrin |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Begræns bevægelse til et plan |

## Platforme og interaktion med fysikobjekter

| Medlemmer |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Hastighed og friktion

| Område | Medlemmer |
| --- | --- |
| Gang | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fald | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flyvning | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Svømning | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Særskilte bremseværdier | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Nedadrettet kraft mod underlaget | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Aflæsning af hastighed | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hop

| Medlemmer |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Kræfter og hastighed

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Giv `forceMode` som heltalsværdien fra `UnityEngine.ForceMode`.

## Position, rotation og teleportering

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

`SignalDiscontinuity()` tæller den lokale spillers kontinuitetsversion op, så andre systemer springer interpoleringen over, når du pludselig ændrer positionen direkte. `TeleportTo` bruger controllerens egen teleportering.

## Tyngdekraft og fastlåsning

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

Angiv `alignmentMode` som heltalsværdien fra spillets `GravitySystem.PlayerAlignmentMode`. Tilstandene er `0` Auto, `1` Disabled, `2` Instantly og `3` Custom (som bruger `customAlignmentSpeed`).

`SetImmobilized` sætter en navngiven lås på controlleren. Dermed kan kaldet bruges sammen med andre systemer, der fastlåser spilleren, uden at ophæve deres låse.

`Reset()` gendanner standardværdierne for hældning, trin, støtte ved kanter, hastighed, friktion og hop. Den gendanner også den normale tyngdekraft og frigiver låsen.

## Eksempel

Denne zone med lav tyngdekraft ændrer hop og tyngdekraft for spilleren, der går ind i den. Det sker kun på spillerens egen klient, og værdierne nulstilles, når spilleren forlader zonen.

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

## Relaterede sider

[CVR-værtsfunktioner](cvr-bindings.md) dækker resten af modulet `CVR`. Med [CVR-input](cvr-input.md) styrer du bevægelsen via input som alternativ til at ændre controlleren direkte. Se også [Tilladelser](../permissions.md).
