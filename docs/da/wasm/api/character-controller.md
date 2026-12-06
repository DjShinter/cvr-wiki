---
title: LocalPlayer.CharacterController
description: "Et WASM-script kan bruge CVR.LocalPlayer.CharacterController til at aflæse og justere den lokale spillers bevægelse, hop, tyngdekraft og position."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Med `CVR.LocalPlayer.CharacterController` kan du ændre den lokale spillers bevægelse, f.eks. for at lave zoner med lav tyngdekraft eller hoppeplatforme, teleportere spilleren eller sætte farten op. Den statiske klasse har 138 værtsfunktioner, som dækker colliderens form, kontakt med underlaget, indstillinger for gang, fald, flyvning og svømning samt hop, kræfter, teleportering og tilsidesættelse af tyngdekraften.

Både verdensscripts og propscripts har adgang til klassen. Læsemetoderne kører uden adgangskontrol, og metoder, der ændrer spillerens tilstand, kontrollerer kun ejermasken `Any`, så ethvert propscript kan ændre den lokale spillers bevægelse i dette build. Spillet nulstiller alle ændringerne, når det fjerner verdenen fra hukommelsen.

## Klassen i C#-API'et og værtsbindingerne [#where-it-lives]

| Lag | Type |
| --- | --- |
| C#-API til kompilering | `CVR.LocalPlayer` |
| CCK's værtsbindinger | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Spillets værtsbindinger | `LocalPlayerCharacterControllerBindings` |
| Spillets wrapper bag bindingerne | `CVRCharacterController` |

Modulet `CVR` bruger navneformen `CharacterController_fn_<Method>_<n>` til importerne. De to overbelastninger af `TeleportTo` importeres derfor under navnene `CharacterController_fn_TeleportTo_1` og `CharacterController_fn_TeleportTo_2`.

## Adgang [#access]

| Type | Ejer | Adgangsområde | Virkning |
| --- | --- | --- | --- |
| Læsemetoder (`Get*`, `Is*`, `Was*`, `Has*`) samt `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Tilgængelige fra alle scripts |
| Øvrige metoder (skrivemetoder, kræfter, teleportering og `Reset`) | Any | Any | Tilgængelige fra verdensscripts og propscripts på alle klienter. Spillet afviser kald fra avatarscripts i dette build |

Begge linkere binder hele klassen (`BindingManager.BindManualShared`), og i dette klientbuild kan både verdensscripts og propscripts ændre den lokale spillers bevægelse. For props betyder det, at et kald til `SetMaxWalkSpeed` kører på alle klienter, hvor proppen er indlæst, og ændrer den lokale spillers controller på hver klient. Hvis ændringen kun skal gælde den spiller, der spawnede proppen, skal scriptet selv kontrollere ejerkonteksten før kaldet, f.eks. med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` kalder `CVRCharacterController.Reset()` og gendanner samtidig anden global tilstand, så ændringerne kun gælder i den aktuelle verden. Et script kan også selv kalde `Reset()`.

## Collider og kontakt med underlaget [#collider-and-grounding]

| Medlemmer | Bemærkninger |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Skrivebeskyttede værdier |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` sætter hældningsgrænsen tilbage til 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` sætter værdien tilbage til 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` sætter værdierne tilbage til 0,5 og 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Sæt fastholdelsen ved underlaget på pause, før scriptet sender spilleren opad |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Metoderne med `Was*` aflæser tilstanden fra det foregående simuleringstrin |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Til begrænsning af bevægelsen til et plan |

## Platforme og interaktion med fysikobjekter [#platforms-and-physics-interaction]

| Medlemmer |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Hastighed og friktion [#speeds-and-friction]

| Bevægelsestilstand eller egenskab | Medlemmer |
| --- | --- |
| Gang | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fald | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flyvning | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Svømning | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Særskilte værdier for bremsning | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Nedadrettet kraft ved kontakt med underlaget | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Aktuel hastighed | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hop [#jumping]

| Medlemmer |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Kræfter og hastighed [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Parameteren `forceMode` skal være heltalsværdien for den valgte tilstand i `UnityEngine.ForceMode`.

## Position, rotation og teleportering [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` øger versionsnummeret for kontinuitet i den lokale spillers bevægelse, så andre systemer ikke interpolerer hen over et spring, som scriptet selv har lavet i spillerens position. `TeleportTo` bruger controllerens egen teleporteringsfunktion.

## Tyngdekraft og fastlåsning [#gravity-and-immobilize]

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

Parameteren `alignmentMode` svarer til heltalsværdien i spillets `GravitySystem.PlayerAlignmentMode`. Vælg mellem `0` (Auto), `1` (Disabled), `2` (Instantly) og `3` (Custom, som bruger `customAlignmentSpeed`).

`SetImmobilized` sætter en navngiven lås på controlleren, så andre systemer stadig kan fastlåse spilleren med deres egne låse.

`Reset()` gendanner standardværdierne for hældning, trin, støtte ved kanter, hastighed, friktion og hop, ophæver tilsidesættelsen af tyngdekraften og frigiver låsen.

## Eksempel [#example]

Når en spiller går ind i zonen med lav tyngdekraft, ændrer scriptet spillerens hop og tyngdekraft på spillerens egen klient. Scriptet gendanner værdierne på samme klient, når spilleren forlader zonen.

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

## Relaterede sider [#related]

Resten af modulet `CVR` er beskrevet under [CVR-værtsfunktioner](cvr-bindings.md). Med [CVR-input](cvr-input.md) kan et script styre bevægelsen gennem input uden at ændre controlleren direkte. Se også [Tilladelser](../permissions.md).
