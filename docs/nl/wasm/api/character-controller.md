---
title: LocalPlayer.CharacterController
description: "Met CVR.LocalPlayer.CharacterController kan een WASM-script de beweging, sprongen, zwaartekracht en positie van de lokale speler uitlezen en aanpassen."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Gebruik `CVR.LocalPlayer.CharacterController` om te bepalen hoe de lokale speler beweegt, bijvoorbeeld in zones met lage zwaartekracht of bij springplatforms, teleports en snelheidsboosts. Deze statische klasse biedt 138 hostfuncties voor de vorm van de collider, grondcontact, lopen, vallen, vliegen, zwemmen, springen, krachten, teleporteren en het overschrijven van de zwaartekracht.

De klasse heeft bindings voor zowel wereldscripts als propscripts. Getters voeren geen toegangscontrole uit en functies die iets wijzigen controleren alleen eigenaar `Any`. In deze build kan elk propscript dus de beweging van de lokale speler aanpassen. Als het spel de wereld ontlaadt, worden alle instellingen teruggezet.

## Waar de typen staan

| Laag | Type |
| --- | --- |
| C#-API waartegen je compileert | `CVR.LocalPlayer` |
| Hostbindings in de CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Hostbindings in het spel | `LocalPlayerCharacterControllerBindings` |
| Wrapper in het spel die de bindings aanroepen | `CVRCharacterController` |

De imports staan in de module `CVR` en volgen het patroon `CharacterController_fn_<Method>_<n>`. De twee overloads van `TeleportTo` heten dus `CharacterController_fn_TeleportTo_1` en `CharacterController_fn_TeleportTo_2`.

## Toegang

| Soort | Eigenaar | Scope | Effect |
| --- | --- | --- | --- |
| Getters (`Get*`, `Is*`, `Was*`, `Has*`) en `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | geen | geen | Werken vanuit elk script |
| Alle overige functies (setters, krachten, teleports, `Reset`) | Any | Any | Werken vanuit wereldscripts en vanuit propscripts op elke client. Avatarscripts krijgen in deze build geen toegang |

Beide linkers binden de hele klasse (`BindingManager.BindManualShared`). In deze build mag een propscript ook iets wijzigen op de client van een speler die de prop niet zelf heeft gespawnd. Een propscript dat `SetMaxWalkSpeed` aanroept, draait op elke client die de prop heeft geladen en past op elke client de controller van de lokale speler aan. Wil je alleen de speler beïnvloeden die de prop heeft gespawnd, controleer dat dan vóór de aanroep, bijvoorbeeld met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Wanneer het spel een wereld ontlaadt, roept `WorldManager.OnWorldUnloaded` de functie `CVRCharacterController.Reset()` aan en herstelt het ook andere globale instellingen. Zo gaan je aanpassingen niet mee naar de volgende wereld. Je kunt `Reset()` ook zelf aanroepen vanuit een script.

## Collider en grondcontact

| Leden | Opmerkingen |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Alleen-lezen |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` zet de maximale hellingshoek terug op 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` zet de waarde terug op 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` zet de waarden terug op 0,5 en 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Pauzeer de grondbegrenzing voordat je de speler omhoog lanceert |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` geeft de toestand van de vorige simulatiestap |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Beperk de beweging tot één vlak |

## Platforms en interactie met fysica

| Leden |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Snelheid en wrijving

| Bewegingsvorm | Leden |
| --- | --- |
| Lopen | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Vallen | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Vliegen | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Zwemmen | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Afwijkende reminstellingen | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Neerwaartse kracht bij stilstaan | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Snelheid uitlezen | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Springen

| Leden |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Krachten en snelheidsvector

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Geef voor `forceMode` de gehele waarde van `UnityEngine.ForceMode` door.

## Positie, rotatie en teleporteren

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

`SignalDiscontinuity()` verhoogt het versienummer waarmee het spel bijhoudt of de beweging van de lokale speler nog doorloopt. Andere systemen slaan daardoor de interpolatie over als je de positie plotseling wijzigt. `TeleportTo` gebruikt de teleportfunctie van de controller zelf.

## Zwaartekracht en beweging blokkeren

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

`alignmentMode` is de gehele waarde van `GravitySystem.PlayerAlignmentMode` in het spel. Gebruik `0` voor Auto, `1` voor Disabled, `2` voor Instantly en `3` voor Custom. Custom gebruikt `customAlignmentSpeed`.

`SetImmobilized` gebruikt een vergrendeling met een eigen naam op de controller. Daardoor kunnen andere systemen de speler onafhankelijk blijven blokkeren.

`Reset()` herstelt de standaardwaarden voor hellingen, opstappen, steun op randen, snelheid, wrijving en springen. De functie herstelt ook de gewone zwaartekracht en heft de bewegingsblokkade op.

## Voorbeeld

Deze zone met lage zwaartekracht past de sprongkracht en zwaartekracht aan voor de speler die binnenloopt, alleen op diens eigen client. Bij het verlaten van de zone worden de instellingen teruggezet.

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

## Zie ook

[CVR-hostfuncties](cvr-bindings.md) beschrijft de rest van de module `CVR`. Met [CVR-invoer](cvr-input.md) stuur je de beweging aan via invoer. Zie ook [Rechten](../permissions.md).
