---
title: LocalPlayer.CharacterController
description: "Med CVR.LocalPlayer.CharacterController kan WASM-skript hente og endre verdiene som styrer den lokale spillerens bevegelse, hopp, tyngdekraft og posisjon."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Med `CVR.LocalPlayer.CharacterController` kan et skript endre hvordan den lokale spilleren beveger seg, for eksempel for å lage soner med lav tyngdekraft, hoppflater, teleportering eller midlertidig økt fart. Den statiske klassen har 138 vertsfunksjoner som blant annet dekker colliderens form og spillerens bakkekontakt, innstillinger for gange, fall, flyging og svømming, samt hopp, krefter, teleportering og overstyring av tyngdekraften.

Klassen har bindinger for både verdensskript og propskript. Lesemetodene kjører uten tilgangskontroll, mens metodene som endrer tilstanden, bare kontrollerer eiermasken `Any`. I denne spillbuilden kan derfor alle propskript endre hvordan den lokale spilleren beveger seg. Spillet tilbakestiller alle endringene når det laster ut verdenen.

## Klassens plass i API-et [#where-it-lives]

| Del av API-et | Type |
| --- | --- |
| C#-API for kompilering av skript | `CVR.LocalPlayer` |
| CCKs vertsbindinger | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Spillets vertsbindinger | `LocalPlayerCharacterControllerBindings` |
| Innpakningsklassen som bindingskoden kaller i spillet | `CVRCharacterController` |

I modulen `CVR` følger importene navnemønsteret `CharacterController_fn_<Method>_<n>`, slik at de to variantene av `TeleportTo` heter `CharacterController_fn_TeleportTo_1` og `CharacterController_fn_TeleportTo_2`.

## Tilgang [#access]

| Type | Eier | Tilgangsområde | Virkning |
| --- | --- | --- | --- |
| Lesemetoder (`Get*`, `Is*`, `Was*`, `Has*`) og `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | ingen | ingen | Tilgjengelige for alle skript |
| Øvrige metoder (settere, krefter, teleportering, `Reset`) | Any | Any | Tilgjengelige for verdensskript og propskript på alle klienter. Spillet avviser kall fra avatarskript i denne spillbuilden |

Begge lenkerne binder hele klassen (`BindingManager.BindManualShared`). I denne spillbuilden kan propskript endre tilstanden også på klientene til andre spillere enn den som satte ut proppen. Et propskript som kaller `SetMaxWalkSpeed`, kjører derfor på alle klienter som har lastet inn proppen, og endrer spillerkontrolleren til den lokale spilleren på hver av dem. Hvis endringen bare skal gjelde spilleren som satte ut proppen, må skriptet kontrollere det før kallet, for eksempel med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Når verdenen lastes ut, kaller `WorldManager.OnWorldUnloaded` metoden `CVRCharacterController.Reset()` og gjenoppretter også annen global tilstand. Dermed blir ingen justeringer med videre til neste verden. Skript kan også kalle `Reset()` direkte.

## Collider og bakkekontakt [#collider-and-grounding]

| Medlemmer | Merknader |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Kun lesetilgang |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` gjenoppretter standardgrensen på 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` gjenoppretter standardverdien 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` gjenoppretter standardverdiene 0,5 og 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Sett bakkebindingen på pause før skriptet gir spilleren fart oppover |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` viser til forrige simuleringssteg |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Begrenser spillerens bevegelse til ett plan |

## Plattformer og samhandling med fysikkobjekter [#platforms-and-physics-interaction]

| Medlemmer |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Fart og friksjon [#speeds-and-friction]

| Modus | Medlemmer |
| --- | --- |
| Gange | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fall | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flyging | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Svømming | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Egne verdier for bremsing | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Kraft nedover mens spilleren står | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Fartsmåling | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hopp [#jumping]

| Medlemmer |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Krefter og hastighet [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Som `forceMode` oppgir du heltallsverdien for ønsket modus i `UnityEngine.ForceMode`.

## Posisjon, rotasjon og teleportering [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` øker versjonsnummeret som andre systemer bruker til å oppdage brudd i den lokale spillerens bevegelse. Når skriptet flytter spilleren momentant, sørger dette kallet for at de andre systemene hopper rett til den nye posisjonen uten å interpolere. `TeleportTo` bruker spillerkontrollerens innebygde teleportering.

## Tyngdekraft og bevegelseslås [#gravity-and-immobilize]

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

Verdien for `alignmentMode` er et heltall fra spillets `GravitySystem.PlayerAlignmentMode`. Bruk `0` for Auto, `1` for Disabled, `2` for Instantly og `3` for Custom, som bruker `customAlignmentSpeed`.

`SetImmobilized` setter en navngitt bevegelseslås på spillerkontrolleren, slik at den kan virke uavhengig av andre systemer som også låser spillerens bevegelse.

`Reset()` gjenoppretter standardinnstillingene for helling, trinn, kantstøtte, fart, friksjon og hopp. Metoden fjerner også overstyringen av tyngdekraften og frigjør bevegelseslåsen.

## Eksempel [#example]

Når en spiller går inn i sonen med lav tyngdekraft, endrer eksempelskriptet både hoppet og tyngdekraften, men bare på spillerens egen klient. Skriptet tilbakestiller verdiene når spilleren går ut av sonen.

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

## Relaterte sider [#related]

[Vertsfunksjoner i CVR](cvr-bindings.md) dekker resten av modulen `CVR`. Med [CVR-inndata](cvr-input.md) kan du styre bevegelsen via spillerens inndata uten å gå gjennom spillerkontrolleren. Tilgangskontrollen er beskrevet under [Tillatelser](../permissions.md).
