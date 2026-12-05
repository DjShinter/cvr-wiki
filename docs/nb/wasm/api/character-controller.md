---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController lar et WASM-skript lese og justere den lokale spillerens bevegelse, hopp, tyngdekraft og posisjon."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Bruk `CVR.LocalPlayer.CharacterController` til å endre hvordan den lokale spilleren beveger seg, for eksempel i soner med lav tyngdekraft, på hoppflater eller ved teleportering og fartsøkning. Det er en statisk klasse med 138 vertsfunksjoner for blant annet formen på kollidereren, bakkekontakt, justering av gange, fall, flyging og svømming, hopp, krefter, teleportering og overstyring av tyngdekraften.

Klassen har bindinger for både verdensskript og rekvisittskript. Lesemetodene har ingen tilgangskontroll, og metodene som endrer tilstanden, sjekker bare eiermasken `Any`. Dermed kan ethvert rekvisittskript endre den lokale spillerens bevegelser i dette bygget. Alt tilbakestilles når verdenen lastes ut.

## Hvor klassen er definert

| Lag | Type |
| --- | --- |
| C#-API-et du kompilerer mot | `CVR.LocalPlayer` |
| Vertsbindinger i CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Vertsbindinger i spillet | `LocalPlayerCharacterControllerBindings` |
| Innpakningsklasse som bindingene kaller i spillet | `CVRCharacterController` |

Importene ligger i modulen `CVR` og følger navnemønsteret `CharacterController_fn_<Method>_<n>`. De to overlastingene av `TeleportTo` heter derfor `CharacterController_fn_TeleportTo_1` og `CharacterController_fn_TeleportTo_2`.

## Tilgang

| Type | Eier | Tilgangsområde | Virkning |
| --- | --- | --- | --- |
| Lesemetoder (`Get*`, `Is*`, `Was*`, `Has*`) og `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | ingen | ingen | Fungerer fra alle skript |
| Alle andre (settere, krefter, teleportering, `Reset`) | Any | Any | Fungerer fra verdensskript og rekvisittskript på alle klienter. Avvises i avatarskript i dette bygget |

Begge lenkerne binder hele klassen (`BindingManager.BindManualShared`). I dette spillbygget kan alle kopier av et rekvisittskript endre spillerkontrolleren. Hvis skriptet kaller `SetMaxWalkSpeed`, endrer det spillerkontrolleren på hver klient som har lastet inn rekvisitten. Hvis du vil begrense virkningen til spilleren som satte ut rekvisitten, må du sjekke det i skriptet før du kaller metoden, for eksempel med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` kaller `CVRCharacterController.Reset()` og gjenoppretter annen global tilstand. Justeringene dine blir derfor tilbakestilt før du går inn i neste verden. Skript kan også kalle `Reset()`.

## Kolliderer og bakkekontakt

| Medlemmer | Merknader |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Skrivebeskyttet |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` setter hellingsgrensen tilbake til 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` setter verdien tilbake til 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` setter verdiene tilbake til 0,5 og 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Sett bakkebindingen på pause før du skyter spilleren oppover |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` leser tilstanden fra forrige simuleringssteg |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Låser bevegelsen til et plan |

## Plattformer og fysisk samspill

| Medlemmer |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Fart og friksjon

| Modus | Medlemmer |
| --- | --- |
| Gange | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fall | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flyging | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Svømming | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Overstyring av bremsing | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Nedoverrettet kraft når spilleren står | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Avlesing av fart | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hopp

| Medlemmer |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Krefter og hastighet

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Oppgi `forceMode` som heltallsverdien fra `UnityEngine.ForceMode`.

## Posisjon, rotasjon og teleportering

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

`SignalDiscontinuity()` øker den lokale spillerens versjonsnummer for bevegelseskontinuitet. Da interpolerer ikke andre systemer mellom den gamle og den nye posisjonen når du flytter spilleren momentant. `TeleportTo` bruker spillerkontrollerens egen teleportering.

## Tyngdekraft og bevegelseslås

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

`alignmentMode` er heltallsverdien fra spillets `GravitySystem.PlayerAlignmentMode`. `0` er Auto, `1` er Disabled, `2` er Instantly og `3` er Custom, som bruker `customAlignmentSpeed`.

`SetImmobilized` setter en navngitt lås på spillerkontrolleren. Dermed kan den brukes samtidig med andre systemer som låser spillerens bevegelse.

`Reset()` gjenoppretter standardverdiene for helling, trinn, kantstøtte, fart, friksjon og hopp, fjerner overstyringen av tyngdekraften og opphever bevegelseslåsen.

## Eksempel

Denne sonen med lav tyngdekraft endrer hoppet og tyngdekraften for den som går inn. Endringen skjer bare på spillerens egen klient og tilbakestilles når spilleren går ut.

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

## Se også

[Vertsfunksjoner i CVR](cvr-bindings.md) beskriver resten av modulen `CVR`. Med [CVR-inndata](cvr-input.md) kan du styre bevegelsen gjennom spillerens inndata. Se også [Tillatelser](../permissions.md).
