---
title: LocalPlayer.CharacterController
description: "Mit CVR.LocalPlayer.CharacterController kannst du in WASM-Skripten Bewegung, Sprünge, Schwerkraft und Position des lokalen Spielers abfragen und ändern."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Mit `CVR.LocalPlayer.CharacterController` steuerst du die Bewegung des lokalen Spielers, etwa für Zonen mit geringer Schwerkraft, Sprungflächen, Teleports oder einen Temposchub. Die statische Klasse bietet 138 Hostfunktionen für die Form des Colliders und den Bodenkontakt. Damit passt du auch Gehen, Fallen, Fliegen und Schwimmen an, steuerst Sprünge, wendest Kräfte an, teleportierst den Spieler oder überschreibst die Schwerkraft.

Die Klasse ist für Welt- und Prop-Skripte gebunden. Getter kommen ohne Zugriffsprüfung aus. Funktionen, die einen Wert ändern, prüfen beim Besitzer nur auf `Any`. In diesem Spielbuild kann deshalb jedes Prop-Skript die Bewegung des lokalen Spielers verändern. Beim Entladen der Welt setzt das Spiel alle Änderungen zurück.

## C#-API und Bindungen

| Ebene | Typ |
| --- | --- |
| C#-API, gegen die du kompilierst | `CVR.LocalPlayer` |
| Hostbindungen im CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Hostbindungen im Spiel | `LocalPlayerCharacterControllerBindings` |
| Wrapper im Spiel, den die Bindungen aufrufen | `CVRCharacterController` |

Die Importe liegen im Modul `CVR` und folgen dem Schema `CharacterController_fn_<Method>_<n>`. Die beiden Überladungen von `TeleportTo` heißen `CharacterController_fn_TeleportTo_1` und `CharacterController_fn_TeleportTo_2`.

## Zugriff

| Art | Besitzer | Geltungsbereich | Wirkung |
| --- | --- | --- | --- |
| Getter (`Get*`, `Is*`, `Was*`, `Has*`) und `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | keine Prüfung | keine Prüfung | Funktionieren in jedem Skript |
| Alle übrigen Funktionen (Setter, Kräfte, Teleports, `Reset`) | Any | Any | Funktionieren in Weltskripten und in Prop-Skripten auf jedem Client. Dieser Spielbuild verweigert den Zugriff für Avatarskripte |

Beide Linker binden die gesamte Klasse (`BindingManager.BindManualShared`). Ändernde Aufrufe sind in diesem Spielbuild auch außerhalb von Weltskripten und auf anderen Clients als dem des Spielers zulässig, der das Prop gespawnt hat. Ruft ein Prop-Skript `SetMaxWalkSpeed` auf, läuft es auf jedem Client, auf dem das Prop geladen ist, und ändert den Spielercontroller des jeweiligen Clients. Soll die Änderung nur für den Spieler gelten, der das Prop gespawnt hat, prüfe das vor dem Aufruf, etwa mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Beim Entladen der Welt ruft `WorldManager.OnWorldUnloaded` die Methode `CVRCharacterController.Reset()` auf und stellt auch anderen globalen Zustand wieder her. Deine Einstellungen gelten so nur bis zum Weltwechsel. Du kannst `Reset()` auch im Skript aufrufen.

## Collider und Bodenkontakt

| Member | Hinweise |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Schreibgeschützt |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` setzt die Steigungsgrenze wieder auf 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` stellt den Wert 0,3681 wieder her |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` stellt die Werte 0,5 und 0,4 wieder her |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Setze die Bodenbindung aus, bevor du den Spieler nach oben schleuderst |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` bezieht sich auf den vorherigen Simulationsschritt |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Beschränkt die Bewegung auf eine Ebene |

## Plattformen und Physikinteraktion

| Member |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Geschwindigkeiten und Reibung

| Modus | Member |
| --- | --- |
| Gehen | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Fallen | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Fliegen | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Schwimmen | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Abweichende Bremswerte | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Abwärtskraft beim Stehen | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Geschwindigkeit abfragen | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Springen

| Member |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Kräfte und Geschwindigkeitsvektor

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Übergib für `forceMode` den Ganzzahlwert von `UnityEngine.ForceMode`.

## Position, Rotation und Teleportation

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

`SignalDiscontinuity()` erhöht den Versionszähler für die Bewegungskontinuität des lokalen Spielers. So überspringen andere Systeme die Interpolation, wenn du die Position direkt versetzt. `TeleportTo` nutzt die Teleportfunktion des Controllers.

## Schwerkraft und Bewegungssperre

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

`alignmentMode` ist der Ganzzahlwert des spielinternen Enums `GravitySystem.PlayerAlignmentMode`. Die Werte sind `0` für Auto, `1` für Disabled, `2` für Instantly und `3` für Custom (mit `customAlignmentSpeed`).

`SetImmobilized` setzt eine benannte Sperre im Controller. Sperren anderer Systeme, die den Spieler ebenfalls festsetzen, bleiben dabei wirksam.

`Reset()` stellt die Standardwerte für Steigung, Stufen, Stand auf Kanten, Geschwindigkeit, Reibung und Sprünge wieder her. Außerdem setzt es die Schwerkraft auf den Standardwert zurück und hebt die Bewegungssperre auf.

## Beispiel

Diese Zone ändert Sprungverhalten und Schwerkraft für jeden Spieler, der sie betritt. Die Änderung greift jeweils nur auf dem eigenen Client und wird beim Verlassen zurückgesetzt.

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

## Siehe auch

Die übrigen Funktionen des Moduls `CVR` findest du unter [CVR-Hostfunktionen](cvr-bindings.md). Mit [CVR-Eingabe](cvr-input.md) steuerst du die Bewegung über Eingaben statt über den Controller. Siehe auch [Berechtigungen](../permissions.md).
