---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController geeft WASM-scripts toegang tot de beweging, sprongen, zwaartekracht en positie van de lokale speler om die uit te lezen en aan te passen."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Met `CVR.LocalPlayer.CharacterController` kan een script de beweging van de lokale speler aanpassen, bijvoorbeeld voor zones met lage zwaartekracht, springplatforms, teleports en snelheidsboosts. De 138 hostfuncties van deze statische klasse bestrijken de vorm van de collider, grondcontact en de instellingen voor lopen, vallen, vliegen, zwemmen en springen. Ze dienen ook om krachten toe te passen, de speler te teleporteren en de zwaartekracht te overschrijven.

De bindings zijn beschikbaar voor wereldscripts en propscripts. Getters slaan de toegangscontrole over en functies die de toestand wijzigen, toetsen alleen de eigenaarscontext aan `Any`. Daardoor kan in deze build elk propscript de beweging van de lokale speler aanpassen. Het spel zet alle instellingen terug zodra het de wereld ontlaadt.

## API-typen en bindings [#where-it-lives]

| Onderdeel | Type |
| --- | --- |
| C#-API voor compilatie | `CVR.LocalPlayer` |
| Hostbindings in de CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Hostbindings in het spel | `LocalPlayerCharacterControllerBindings` |
| Wrapper die de hostbindings in het spel aanroepen | `CVRCharacterController` |

De module `CVR` gebruikt importnamen volgens het patroon `CharacterController_fn_<Method>_<n>`. Zo verschijnen de twee overloads van `TeleportTo` als `CharacterController_fn_TeleportTo_1` en `CharacterController_fn_TeleportTo_2`.

## Toegangscontrole [#access]

| Soort functie | Eigenaar | Scope | Beschikbaarheid |
| --- | --- | --- | --- |
| Getters (`Get*`, `Is*`, `Was*`, `Has*`) en `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | geen | geen | Beschikbaar voor alle scripts |
| Overige functies (setters, krachten, teleports, `Reset`) | Any | Any | Beschikbaar voor wereldscripts en voor propscripts op elke client. In deze build is de toegang voor avatarscripts geblokkeerd |

Beide linkers bieden de volledige klasse aan (`BindingManager.BindManualShared`). In deze build mogen wereldscripts en propscripts de toestand wijzigen, ook op clients van spelers die de prop niet zelf hebben gespawnd. Dat is vooral van belang bij props, want een propscript dat `SetMaxWalkSpeed` aanroept, draait op elke client die de prop heeft geladen en wijzigt daar de controller van de lokale speler. Moet de wijziging uitsluitend gelden voor de speler die de prop heeft gespawnd, controleer dan vóór de aanroep de eigenaarscontext, bijvoorbeeld met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Bij het ontladen van een wereld roept `WorldManager.OnWorldUnloaded` de functie `CVRCharacterController.Reset()` aan en herstelt het ook andere onderdelen van de globale toestand. De aanpassingen gelden daardoor alleen voor de huidige wereld. Een script kan ook zelf `Reset()` aanroepen.

## Collider en grondcontact [#collider-and-grounding]

| API-elementen | Toelichting |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Alleen voor uitlezen |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` herstelt de maximale hellingshoek van 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` herstelt de standaardwaarde van 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` herstelt de standaardwaarden van respectievelijk 0,5 en 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Onderbreek de grondbegrenzing voordat de speler omhoog wordt gelanceerd |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Functies met `Was*` geven de toestand tijdens de vorige simulatiestap terug |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Hiermee is de beweging tot een vlak te beperken |

## Platforms en fysische interactie [#platforms-and-physics-interaction]

| API-elementen |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Snelheden en wrijving [#speeds-and-friction]

| Instelling of meting | API-elementen |
| --- | --- |
| Lopen | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Vallen | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Vliegen | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Zwemmen | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Afzonderlijke reminstellingen | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Neerwaartse kracht bij stilstand | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Snelheidsmeting | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Sprongfuncties [#jumping]

| API-elementen |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Krachten en snelheidsvector [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Geef in `forceMode` de numerieke waarde van `UnityEngine.ForceMode` door als geheel getal.

## Positie, rotatie en teleports [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` verhoogt het versienummer dat het spel gebruikt om onderbrekingen in de beweging van de lokale speler te herkennen. Bij een handmatige sprong naar een andere positie slaan andere systemen daardoor de interpolatie tussen de oude en de nieuwe positie over. `TeleportTo` gebruikt de eigen teleportfunctie van de controller.

## Zwaartekracht en bewegingsblokkade [#gravity-and-immobilize]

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

Geef voor `alignmentMode` de waarde van `GravitySystem.PlayerAlignmentMode` uit het spel op als geheel getal. Gebruik `0` voor Auto, `1` voor Disabled, `2` voor Instantly of `3` voor Custom, dat de snelheid uit `customAlignmentSpeed` gebruikt.

`SetImmobilized` gebruikt op de controller een vergrendeling met een eigen naam, zodat bewegingsblokkades van andere systemen onafhankelijk daarvan van kracht blijven.

`Reset()` herstelt de standaardinstellingen voor de hellingshoek, het opstappen, de steun op randen, de snelheid, de wrijving en het springen. De functie wist ook de aangepaste zwaartekracht en geeft de vergrendeling voor de bewegingsblokkade vrij.

## Voorbeeld van een zone met lage zwaartekracht [#example]

Zodra een speler deze zone binnenloopt, past het script de sprongkracht en de zwaartekracht uitsluitend op de client van die speler aan. Het script herstelt de instellingen zodra de speler de zone verlaat.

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

## Verwante onderwerpen [#related]

De overige functies van de module `CVR` staan bij [CVR-hostfuncties](cvr-bindings.md). [CVR-invoer](cvr-input.md) beschrijft hoe een script beweging via invoer aanstuurt, zonder de controller rechtstreeks te gebruiken. De toegangsregels staan bij [Rechten](../permissions.md).
