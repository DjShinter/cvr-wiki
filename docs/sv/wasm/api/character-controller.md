---
title: LocalPlayer.CharacterController
description: "Med CVR.LocalPlayer.CharacterController kan ett WASM-skript läsa av och ändra den lokala spelarens rörelser, hopp, gravitation och position."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Med `CVR.LocalPlayer.CharacterController` kan du ändra hur den lokala spelaren rör sig, till exempel för att skapa zoner med låg gravitation, hoppplattor, teleportering och fartökningar. Den statiska klassen har 138 värdfunktioner för kollisionsform och markkontakt. Du kan också finjustera gång, fall, flygning och simning, styra hopp och krafter, teleportera spelaren och åsidosätta gravitationen.

Klassen är bunden för både världs- och propskript. Läsmetoderna gör ingen åtkomstkontroll och metoder som ändrar något kontrollerar bara ägarmasken `Any`. I det här bygget kan därför alla propskript ändra hur den lokala spelaren rör sig. Allt återställs när världen laddas ur.

## Var klassen finns

| Lager | Typ |
| --- | --- |
| C#-API som du kompilerar mot | `CVR.LocalPlayer` |
| Värdbindningar i CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Värdbindningar i spelet | `LocalPlayerCharacterControllerBindings` |
| Omslag i spelet som bindningarna anropar | `CVRCharacterController` |

Importerna ligger i modulen `CVR` och har namn enligt mönstret `CharacterController_fn_<Method>_<n>`. De två överlagringarna av `TeleportTo` heter därför `CharacterController_fn_TeleportTo_1` och `CharacterController_fn_TeleportTo_2`.

## Åtkomst

| Typ | Ägare | Åtkomstomfång | Effekt |
| --- | --- | --- | --- |
| Läsmetoder (`Get*`, `Is*`, `Was*`, `Has*`) samt `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Fungerar från alla skript |
| Övriga metoder (för att sätta värden, applicera krafter, teleportera och anropa `Reset`) | Any | Any | Fungerar från världsskript och från propskript på varje klient. Nekas för avatarskript i det här bygget |

Båda länkarna binder hela klassen (`BindingManager.BindManualShared`). I det här spelbygget får metoder som ändrar något anropas även utanför världsskript och på andra klienter än den som spawnade propen. Det märks framför allt för props. Ett propskript som anropar `SetMaxWalkSpeed` körs på alla klienter där propen är inläst och ändrar varje spelares egen rörelsekontroller. Om du bara vill påverka spelaren som spawnade propen kan du lägga in ett eget villkor för anropet, till exempel `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

När världen laddas ur anropar `WorldManager.OnWorldUnloaded` metoden `CVRCharacterController.Reset()` och återställer även andra globala tillstånd. Dina ändringar följer därför inte med till nästa värld. Du kan också anropa `Reset()` från ett skript.

## Collider och markkontakt

| Medlemmar | Kommentarer |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Skrivskyddade |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` återställer lutningsgränsen till 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` återställer värdet till 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` återställer värdena till 0,5 respektive 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Pausa markbegränsningen innan du skjuter spelaren uppåt |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` gäller föregående simuleringssteg |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Begränsa rörelsen till ett plan |

## Plattformar och samspel med fysiken

| Medlemmar |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Fart och friktion

| Läge | Medlemmar |
| --- | --- |
| Gång | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fall | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Flygning | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Simning | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Separata bromsvärden | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Nedåtkraft när spelaren står på ett underlag | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Avläsning av fart | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hopp

| Medlemmar |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Krafter och hastighet

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Skicka `forceMode` som heltalsvärdet för `UnityEngine.ForceMode`.

## Position, rotation och teleportering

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

`SignalDiscontinuity()` höjer versionsnumret för den lokala spelarens rörelsekontinuitet. Då hoppar andra system över interpoleringen när du själv gör ett positionshopp. `TeleportTo` använder rörelsekontrollerns egen teleportering.

## Gravitation och rörelselås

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

`alignmentMode` är heltalsvärdet för spelets `GravitySystem.PlayerAlignmentMode`. Lägena är `0` Auto, `1` Disabled, `2` Instantly och `3` Custom (som använder `customAlignmentSpeed`).

`SetImmobilized` tar ett namngivet lås på rörelsekontrollern. På så sätt kan flera system låsa spelarens rörelse oberoende av varandra.

`Reset()` återställer standardvärdena för lutning, steghöjd, stöd vid kanter, fart, friktion och hopp. Metoden tar också bort åsidosättningen av gravitationen och släpper rörelselåset.

## Exempel

Den här zonen med låg gravitation ändrar hopp och gravitation för den spelare som går in i zonen. Ändringen sker bara på spelarens egen klient och återställs när spelaren går ut.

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

## Relaterat

[CVR:s värdfunktioner](cvr-bindings.md) går igenom resten av modulen `CVR`. Med [CVR-indata](cvr-input.md) styr du rörelsen via insignaler. Se även [Behörigheter](../permissions.md).
