---
title: LocalPlayer.CharacterController
description: "Med CVR.LocalPlayer.CharacterController kan WASM-skript läsa av och ändra den lokala spelarens rörelse, hopp, gravitation och position."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Med `CVR.LocalPlayer.CharacterController` kan skript ändra hur den lokala spelaren rör sig, exempelvis för att skapa zoner med låg gravitation och hoppplattor eller för att teleportera spelaren och öka farten. Den statiska klassen har 138 värdfunktioner för bland annat colliderns form, spelarens markkontakt och inställningar för gång, fall, flygning och simning. Det finns också funktioner för att styra hopp och krafter, teleportera spelaren och åsidosätta gravitationen.

Klassen har bindningar för både världs- och propskript. Läsmetoderna gör ingen åtkomstkontroll, och metoder som ändrar spelarens rörelse kontrollerar bara ägarmasken `Any`. Därför kan alla propskript ändra den lokala spelarens rörelse i den här spelbuilden. Spelet återställer ändringarna när världen tas ur minnet.

## API och bindningar [#where-it-lives]

| Lager | Typ |
| --- | --- |
| C#-API för kompilering av skript | `CVR.LocalPlayer` |
| Värdbindningar i CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Värdbindningar i spelet | `LocalPlayerCharacterControllerBindings` |
| Omslagsklass som spelets bindningar anropar | `CVRCharacterController` |

I modulen `CVR` följer importnamnen mönstret `CharacterController_fn_<Method>_<n>`, så de två överlagringarna av `TeleportTo` heter `CharacterController_fn_TeleportTo_1` och `CharacterController_fn_TeleportTo_2`.

## Åtkomst [#access]

| Typ | Ägare | Åtkomstomfång | Effekt |
| --- | --- | --- | --- |
| Läsmetoder (`Get*`, `Is*`, `Was*`, `Has*`) samt `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Kan anropas från alla skript |
| Övriga metoder (ändring av värden, krafter, teleportering och `Reset`) | Any | Any | Kan anropas från världsskript och från propskript på varje klient. I den här spelbuilden nekas anrop från avatarskript |

Både världslänkaren och proplänkaren binder hela klassen (`BindingManager.BindManualShared`). I den här spelbuilden kan både världsskript och propskript anropa metoder som ändrar spelarens rörelse, även på klienter där en annan spelare spawnade propen. Ett propskript som anropar `SetMaxWalkSpeed` påverkar därför styrningen av spelarfiguren på varje klient där propen är inläst. Om ändringen bara ska gälla spelaren som spawnade propen behöver skriptet begränsa anropet med ett eget villkor, exempelvis `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

När världen tas ur minnet anropar `WorldManager.OnWorldUnloaded` metoden `CVRCharacterController.Reset()` och återställer även övriga globala tillstånd. På så sätt följer ändringarna inte med till nästa värld. Även skript kan anropa `Reset()`.

## Kollisionsform och markkontakt [#collider-and-grounding]

| Medlemmar | Kommentarer |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Endast avläsning |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | Vid `Reset` återgår lutningsgränsen till 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | Vid `Reset` återgår värdet till 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | Vid `Reset` återgår värdena till 0,5 respektive 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Begränsningen som håller spelaren mot marken behöver pausas innan spelaren skjuts uppåt |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Metoderna `Was*` läser av tillståndet i föregående simuleringssteg |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | För rörelse som begränsas till ett plan |

## Plattformar och fysikinteraktion [#platforms-and-physics-interaction]

| Medlemmar |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Fart och friktion [#speeds-and-friction]

| Läge | Medlemmar |
| --- | --- |
| Gång | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fall | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flygning | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Simning | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Separat bromsfriktion och retardation | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Kraft nedåt när spelaren står på ett underlag | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Fartvärden | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hopp [#jumping]

| Medlemmar |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Krafter och hastighet [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Argumentet `forceMode` anges som heltalsvärdet för läget i `UnityEngine.ForceMode`.

## Position, rotation och teleportering [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` markerar ett avbrott i den lokala spelarens rörelse genom att höja versionsnumret, så att andra system hoppar över interpoleringen när ett skript flyttar spelaren direkt mellan två positioner. `TeleportTo` använder teleportfunktionen i spelets styrning av spelarfiguren.

## Gravitation och rörelselås [#gravity-and-immobilize]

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

För `alignmentMode` används heltalsvärdet för läget i spelets `GravitySystem.PlayerAlignmentMode`, med `0` för Auto, `1` för Disabled, `2` för Instantly och `3` för Custom. Läget Custom använder `customAlignmentSpeed`.

`SetImmobilized` använder ett namngivet rörelselås i styrningen av spelarfiguren, så att andra system kan behålla sina egna rörelselås.

`Reset()` återställer standardvärdena för lutning, steg, stöd vid kanter, fart, friktion och hopp. Metoden återställer också gravitationen om den har åsidosatts och häver rörelselåset.

## Exempel [#example]

När en spelare går in i zonen med låg gravitation ändras spelarens hopp och gravitation enbart på den egna klienten. Ändringarna återställs när spelaren lämnar zonen.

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

## Vidare läsning [#related]

[CVR:s värdfunktioner](cvr-bindings.md) beskriver resten av modulen `CVR`. Med [CVR:s insignaler](cvr-input.md) kan skript styra spelarens rörelse via insignaler utan att anropa den här klassen. Se även [Behörigheter](../permissions.md).
