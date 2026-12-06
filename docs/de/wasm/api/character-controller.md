---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController ermöglicht es WASM-Skripten, Bewegung, Sprungverhalten, Schwerkraft und Position des lokalen Spielers abzufragen und anzupassen."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Mit `CVR.LocalPlayer.CharacterController` lässt sich die Bewegung des lokalen Spielers anpassen, etwa für Zonen mit geringer Schwerkraft, Sprungplattformen, Teleports oder eine höhere Bewegungsgeschwindigkeit. Die statische Klasse umfasst 138 Hostfunktionen für Colliderform und Bodenkontakt, die Abstimmung von Geh-, Fall-, Flug- und Schwimmverhalten sowie für Sprünge, Kräfte, Teleportation und das Überschreiben der Schwerkraft.

Die Klasse ist für Welt- und Prop-Skripte gebunden. Die Getter führen keine Zugriffsprüfung durch, und für Änderungen genügt bei der Besitzerprüfung die Maske `Any`. Damit kann in diesem Spiel-Build jedes Prop-Skript die Bewegung des lokalen Spielers beeinflussen. Beim Entladen der Welt setzt das Spiel sämtliche Änderungen zurück.

## C#-API und Bindungen [#where-it-lives]

| Schnittstelle | Typ |
| --- | --- |
| C#-API für die Skriptkompilierung | `CVR.LocalPlayer` |
| Hostbindungen im CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Hostbindungen im Spiel | `LocalPlayerCharacterControllerBindings` |
| Von den Bindungen aufgerufener Wrapper im Spiel | `CVRCharacterController` |

Die Importe im Modul `CVR` folgen dem Namensschema `CharacterController_fn_<Method>_<n>`, sodass die beiden Überladungen von `TeleportTo` unter `CharacterController_fn_TeleportTo_1` und `CharacterController_fn_TeleportTo_2` zu finden sind.

## Zugriff [#access]

| Funktionsgruppe | Besitzer | Geltungsbereich | Verfügbarkeit |
| --- | --- | --- | --- |
| Getter (`Get*`, `Is*`, `Was*`, `Has*`) und `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | keine Prüfung | keine Prüfung | In allen Skripten aufrufbar |
| Übrige Funktionen (Setter, Kräfte, Teleports, `Reset`) | Any | Any | In Weltskripten und in Prop-Skripten auf jedem Client aufrufbar. Für Avatarskripte verweigert dieser Spiel-Build den Zugriff |

Beide Linker binden über `BindingManager.BindManualShared` die gesamte Klasse. In diesem Spiel-Build sind Änderungen auch außerhalb von Weltskripten möglich. Bei Props ist der Zugriff nicht auf den Client des Spielers beschränkt, der das Prop gespawnt hat. Ruft etwa ein Prop-Skript `SetMaxWalkSpeed` auf, läuft es auf jedem Client, auf dem das Prop geladen ist, und ändert dort den lokalen Spielercontroller. Soll die Änderung nur den Spieler betreffen, der das Prop gespawnt hat, muss das Skript den Aufruf anhand des Besitzerkontexts einschränken, etwa mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Damit die Änderungen beim Weltwechsel nicht in die nächste Welt übernommen werden, ruft `WorldManager.OnWorldUnloaded` beim Entladen der Welt `CVRCharacterController.Reset()` auf und stellt auch den übrigen globalen Zustand wieder her. `Reset()` lässt sich auch direkt aus einem Skript aufrufen.

## Collider und Bodenkontakt [#collider-and-grounding]

| Methoden | Hinweise |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Nur lesender Zugriff |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | Steigungsgrenze nach `Reset` wieder bei 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | Wert nach `Reset` wieder bei 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | Werte nach `Reset` wieder bei 0,5 und 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Vor einem Aufwärtsimpuls für den Spieler wird die Bodenbindung vorübergehend ausgesetzt |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` liefert den Zustand aus dem vorigen Simulationsschritt |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Begrenzung der Bewegung auf eine Ebene |

## Plattformen und Interaktion mit Physikobjekten [#platforms-and-physics-interaction]

| Methoden |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Geschwindigkeiten und Reibung [#speeds-and-friction]

| Modus | Methoden |
| --- | --- |
| Gehen | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fallen | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Fliegen | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Schwimmen | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Separate Werte für das Bremsen | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Abwärts wirkende Kraft im Stand | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Geschwindigkeitsabfrage | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Sprungverhalten [#jumping]

| Methoden |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Kräfte und Geschwindigkeitsvektor [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Für `forceMode` wird der entsprechende Ganzzahlwert aus `UnityEngine.ForceMode` übergeben.

## Position, Rotation und Teleportation [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` erhöht den Versionszähler, an dem andere Systeme einen direkten Positionssprung des lokalen Spielers erkennen. Dadurch unterbleibt die Interpolation über den Sprung hinweg. `TeleportTo` verwendet die Teleportfunktion des Controllers.

## Schwerkraft und Bewegungssperre [#gravity-and-immobilize]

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

`alignmentMode` entspricht einem Ganzzahlwert aus dem spielinternen Enum `GravitySystem.PlayerAlignmentMode`. Mögliche Werte sind `0` für Auto, `1` für Disabled, `2` für Instantly und `3` für Custom, wobei Custom die Geschwindigkeit aus `customAlignmentSpeed` verwendet.

`SetImmobilized` legt im Controller eine benannte Bewegungssperre an, sodass Sperren anderer Systeme für denselben Spieler unabhängig davon wirksam bleiben.

`Reset()` stellt die Standardwerte für die Steigungsgrenze, die Stufenhöhe, den Stand auf Kanten, die Geschwindigkeit, die Reibung und das Sprungverhalten wieder her. Dabei werden auch die Vorgabe für eine abweichende Schwerkraft und die Bewegungssperre aufgehoben.

## Beispiel [#example]

Beim Betreten dieser Zone mit verringerter Schwerkraft ändern sich Sprungverhalten und Schwerkraft ausschließlich auf dem Client des jeweiligen Spielers. Beim Verlassen der Zone werden die Änderungen zurückgesetzt.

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

## Verwandte Themen [#related]

Die übrigen Funktionen des Moduls `CVR` sind unter [CVR-Hostfunktionen](cvr-bindings.md) beschrieben. Als Alternative zum Controller eignet sich die Bewegungssteuerung über Eingaben (siehe [CVR-Eingabe](cvr-input.md)). Die allgemeinen Zugriffsregeln stehen unter [Berechtigungen](../permissions.md).
