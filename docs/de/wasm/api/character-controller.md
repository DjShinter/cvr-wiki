---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController liest und ändert lokale Spielerbewegung: Tempo, Reibung, Sprünge, Schwerkraft, Kräfte, Teleports, Bewegungssperre."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

Mit `CVR.LocalPlayer.CharacterController` lässt sich die Bewegung des Spielers am jeweiligen Computer ändern, etwa für Zonen mit geringer Schwerkraft, Sprungplattformen, Geschwindigkeitssteigerungen, Teleports oder angepasstes Schwimm- und Flugverhalten. Die statische Klasse umfasst 138 API-Elemente und wirkt stets auf den lokalen Spieler des Clients, der den Aufruf ausführt.

## Verfügbarkeit und betroffene Spieler [#where-it-works-and-whom-it-moves]

Sämtliche Getter (`Get*`, `Is*`, `Was*`, `Has*` sowie `ConstrainVectorToPlane` und `ConstrainDirectionToPlane`) funktionieren in Welt-, Prop- und Avatarskripten. Alle Aufrufe, die Änderungen vornehmen (Setter, Kräfte, Teleports, `PauseGroundConstraint`, `Reset`), funktionieren in Welt- und Prop-Skripten und lösen im aktuellen Spiel-Build in Avatarskripten eine Ausnahme aus.

Die Aufrufe wirken nur auf den lokalen Spieler. Da Weltskripte aber auf jedem Client und Prop-Skripte auf allen Clients ausgeführt werden, die ihre Ausführung zulassen, ändert ein bedingungsloser Aufruf von `SetMaxWalkSpeed(6f)` in einem Prop jeden Spieler, dessen Client das Prop-Skript ausführt, jeweils auf dessen eigenem Client. Das Spiel beschränkt diese Aufrufe weder auf die Welt noch auf den Spieler, der das Prop gespawnt hat. Das Skript muss die Aufrufe selbst einschränken. In einem Trigger-Ereignis erfolgt dies durch den Vergleich `player == LocalPlayer.PlayerObject`, bei einem Prop, das nur den Spieler betreffen soll, der es gespawnt hat, durch die Prüfung `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (in einer Welt gibt der Aufruf `Any` statt `Self` zurück).

Beim Verlassen der Welt ruft das Spiel `Reset()` auf, sodass Änderungen nicht in die nächste Welt übernommen werden. Innerhalb der Welt bleiben sie wirksam, bis das Skript sie rückgängig macht, `Reset()` aufruft oder ein Setter von `CVRWorld` ausgeführt wird (siehe unten). Wie in Unity üblich werden Entfernungen in Metern, Geschwindigkeiten in Metern pro Sekunde und Zeiten in Sekunden angegeben.

## Bewegungseinstellungen der Welt [#the-worlds-movement-settings]

Die Komponente `CVRWorld` der Welt setzt einige derselben Werte (siehe [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Bei aktivierter Einstellung Advanced Settings legt Base Movement Speed die Geh-, Schwimm- und Fluggeschwindigkeit fest. Jump Height legt den Sprungimpuls als Quadratwurzel aus dem 36-Fachen der Höhe fest. Die Standardhöhe von 1 ergibt 6, eine Höhe von 2 ergibt etwa 8,5. Ohne Advanced Settings setzt die Komponente die Werte 2 und 6. Sie setzt sie beim Laden der Welt und erneut bei jedem Aufruf von `ApplyMovementSettings` oder einem Setter von `CVRWorld` wie `SetBaseMovementSpeed`, `SetJumpHeight` oder `SetGravity` durch ein UnityEvent. Dadurch werden die vier vom Skript gesetzten Werte überschrieben.

`Reset()` stellt die Werte aus `CVRWorld` nicht wieder her, sondern setzt die in den folgenden Tabellen angegebenen Standardwerte des Spiels. In einer Welt mit eigenen Bewegungseinstellungen muss das Skript die Werte vor einer Änderung mit den Gettern auslesen und später selbst wiederherstellen.

Bei den Geschwindigkeiten handelt es sich um Basisgeschwindigkeiten. Beim Sprinten werden die Geh- und Schwimmgeschwindigkeit mit dem Sprint Multiplier der Welt multipliziert (standardmäßig 2). Beim Hocken und Liegen gelten stattdessen die Multiplikatoren Crouch und Prone (0,5 und 0,3), außer bei Full-Body-Tracking. Bei seitlicher Bewegung oder Bewegung in der Luft gelten die Multiplikatoren Strafe und In-Air Movement. Die Fluggeschwindigkeit wird mit dem Fly Multiplier multipliziert (standardmäßig 5, in VR nur bei gedrückter Sprungtaste, sofern VR Fast Flight nicht aktiviert ist) und beim Sprinten zusätzlich mit 2,5. Bei den Standardmultiplikatoren kann ein Spieler im Desktop-Modus mit `SetMaxFlySpeed(10f)` also 50 m/s schnell fliegen, beim Sprinten 125 m/s. Ist die Option Scale Movement Speed with Avatar Scale in den Spieleinstellungen aktiviert, werden außerdem sämtliche Geschwindigkeiten mit `LocalPlayer.GetPlaySpaceScale()` multipliziert, wobei der Faktor auf den Bereich von 0,05 bis 1 beschränkt bleibt. Spieler mit kleinen Avataren bewegen sich dadurch langsamer.

## Collider und Bodenkontakt [#collider-and-ground]

| Einstellung | Lesen | Schreiben | `Reset()` setzt |
| --- | --- | --- | --- |
| Collider-Mittelpunkt | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Collider-Größe | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Bewegungsmittelpunkt | `Vector3 GetWorldCenter()` | | |
| Bewegungskapsel | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | bleibt erhalten |
| Steigungsgrenze in Grad | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Überschreiben der Steigungsgrenze | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Stufenhöhe | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Überstand an Kanten | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Zusätzliche Höhe an Kanten | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Layer, mit denen der Spieler kollidiert | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | bleibt erhalten |
| Spieler am Boden halten | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Bodenkontakt (nur lesbar) | Bedeutung |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Berührt aktuell oder im vorherigen Bewegungsschritt den Boden |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Berührt den Boden innerhalb der Steigungsgrenze |
| `bool IsGrounded()`, `bool WasGrounded()` | Steht auf begehbarem Boden |
| `Vector3 GetLandedVelocity()` | Geschwindigkeitsvektor bei der letzten Landung |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Zustand der Bodenbindung |

`void PauseGroundConstraint(float seconds = 0.1f)` ermöglicht es dem Spieler, für die angegebene Dauer den Boden zu verlassen. Der Aufruf muss unmittelbar vor einem Sprungimpuls oder einer nach oben gerichteten Kraft erfolgen, da der Controller den Spieler sonst am Boden hält.

| Beschränkung auf eine Ebene | Bedeutung |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Beschränkt die Bewegung auf die Ebene mit dieser Normalen, etwa `Vector3.forward` für eine Seitenansicht |
| `void ResetPlaneConstraint()` | Hebt die Beschränkung auf. Auch `Reset()` hebt sie auf |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Aktuelle Beschränkung |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projizieren Vektoren auf diese Ebene |

## Plattformen und Physikobjekte [#platforms-and-physics-objects]

| Einstellung | Lesen | Schreiben | `Reset()` setzt |
| --- | --- | --- | --- |
| Mit der Plattform unter den Füßen mitbewegen | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Mit der Plattform mitdrehen | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Geschwindigkeit der Plattform beim Verlassen beibehalten | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Rigidbodies anschieben | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Stärke der Schubkraft | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

Mit `void IgnoreCollision(Collider collider, bool ignore)` lässt sich die Kollision des Spielers mit einem einzelnen Collider deaktivieren und wieder aktivieren.

## Geschwindigkeiten und Reibung [#speeds-and-friction]

| Einstellung | Lesen | Schreiben | `Reset()` setzt |
| --- | --- | --- | --- |
| Gehgeschwindigkeit | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Geringste analoge Gehgeschwindigkeit | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Beschleunigung | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Bremsverzögerung beim Gehen | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Bodenreibung | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Maximale Fallgeschwindigkeit | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Bremsverzögerung beim Fallen | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Seitenreibung beim Fallen | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Steuerung in der Luft | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Fluggeschwindigkeit | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Bremsverzögerung beim Fliegen | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Reibung beim Fliegen | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Schwimmgeschwindigkeit | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Bremsverzögerung beim Schwimmen | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Reibung beim Schwimmen | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Auftrieb | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Separate Bremsreibung verwenden | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Bremsreibung | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Separate Bremsverzögerung verwenden | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Bremsverzögerung | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Kraft nach unten auf die Standfläche ausüben | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Stärke dieser Kraft | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Die aktuelle Bewegung lässt sich mit `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` und `float GetFallingTime()` abfragen.

## Sprungverhalten [#jumping]

| Einstellung | Lesen | Schreiben | `Reset()` setzt |
| --- | --- | --- | --- |
| Springen erlaubt | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Anzahl der Sprünge vor der Landung | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Sprungstärke | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Maximale Haltedauer der Sprungtaste für zusätzliche Sprunghöhe | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Zeitfenster vor der Landung, in dem die Sprungtaste bereits gedrückt werden kann | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Zeitfenster nach Verlassen des Bodens, in dem ein Sprung noch möglich ist | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` und `int GetJumpCurrentCount()` liefern Angaben zum laufenden Sprung. Mit `SetJumpMaxCount(2)` lässt sich ein Doppelsprung ermöglichen.

## Kräfte und Geschwindigkeitsvektor [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Für `forceMode` wird ein Wert aus `UnityEngine.ForceMode` in `int` umgewandelt. `(int)ForceMode.Force` entspricht 0, `Impulse` 1, `VelocityChange` 2 und `Acceleration` 5. `LaunchCharacter` addiert `launchVelocity` zum Geschwindigkeitsvektor des Spielers. Ist das jeweilige Flag gesetzt, wird der betreffende Anteil des Geschwindigkeitsvektors stattdessen ersetzt (vertikal oder seitlich).

Dieses Weltskript an einem Trigger-Collider dient als Sprungplattform und beschleunigt jeden Spieler, der sie betritt, auf dessen eigenem Client nach oben.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## Position, Rotation und Teleportation [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`GetPosition()` liefert die Position des Spielers. Im Desktop-Modus entspricht sie der Position des Spielerobjekts, in VR dem Punkt auf dem Boden unter dem Headset. `GetRotation()` liefert im Desktop-Modus die Rotation des Spielerobjekts und in VR die Blickrichtung des Headsets.

| Aufruf | Funktion |
| --- | --- |
| `TeleportTo` | Setzt die Spielerposition auf `position`, löscht Kräfte und die Zuordnung zu der Plattform, auf der der Spieler stand, und setzt die Geschwindigkeit auf null, sofern `preserveVelocity` nicht true ist. `updateGround` ermittelt den Boden an der neuen Position. Mit `interpolate: false` sehen andere Spieler einen sofortigen Positionssprung. Bei `true` sehen sie bei der Überladung ohne Rotation eine interpolierte Bewegung, während die Überladung mit Rotation immer einen Positionssprung erzeugt |
| `MoveTo`, `OffsetBy` | Versetzen den Spieler an `position` bzw. um `offset` und behalten die Geschwindigkeit bei |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Setzen den Controller direkt ohne die VR-Korrektur von `TeleportTo` und `MoveTo`. In VR weicht die resultierende Spielerposition daher um den Versatz des VR-Spielbereichs ab |
| `SignalDiscontinuity()` | Teilt den Clients anderer Spieler mit, dass ein anderweitig erzeugter Positionssprung nicht interpoliert werden soll |

`TeleportTo`, `MoveTo` und `OffsetBy` lehnen Zielpositionen ab, die mehr als 50.000 m vom Weltursprung entfernt liegen oder eine Koordinate enthalten, die keine Zahl ist. Der Spieler wird dann nicht versetzt und im Log erscheint `Attempted to teleport further than the maximum allowed bounds.` oder `Attempted to move player further than the maximum allowed bounds.`.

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

`SetOverrideGravity` überschreibt die auf den Spieler wirkende Schwerkraft einschließlich der Schwerkraftzonen bis zum Aufruf von `ResetOverrideGravity()`. `alignmentMode` gibt an, wie die Ausrichtung des Spielers daran angepasst wird. Bei `0` erfolgt dies automatisch, bei `1` nie, bei `2` sofort und bei `3` mit der Geschwindigkeit `customAlignmentSpeed`.

`SetImmobilized(true)` hält den Spieler durch eine Bewegungssperre an Ort und Stelle, die unabhängig von den eigenen Bewegungssperren des Spiels wirkt und diese daher nicht aufhebt. Alle Skripte auf diesem Client, sowohl die der Welt als auch die aller geladenen Props, teilen sich dieselbe Sperre. Ein Aufruf von `SetImmobilized(false)` oder `Reset()` aus einem beliebigen dieser Skripte hebt sie auf, sodass ein Prop einen von der Welt festgehaltenen Spieler freigeben kann. `GetImmobilize()` gibt `1` zurück, solange diese Sperre aktiv ist, `2`, wenn nur eine andere Sperre aktiv ist, und `0`, wenn keine Sperre besteht. Muss die Welt einen Spieler weiterhin festhalten, ist `GetImmobilize()` zu prüfen und die Sperre erneut zu setzen.

`Reset()` setzt die Werte aus den obigen Tabellen, hebt die abweichende Schwerkraft und die Beschränkung auf eine Bewegungsebene auf und löst die gemeinsame Bewegungssperre der Skripte. Die Werte für die Bewegungskapsel und die Kollisions-Layer bleiben erhalten.

## Beispiel [#example]

Dieses Weltskript an einem Trigger-Collider stellt eine Zone mit geringer Schwerkraft dar. Es ändert Sprungverhalten und Schwerkraft für jeden eintretenden Spieler auf dessen eigenem Client und stellt sie beim Verlassen der Zone wieder her.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Die Zone lässt sich mit Build & Test ausprobieren. Da eine mit Build & Test gestartete Welt nur einen Spieler in einer lokalen Testinstanz enthält, muss die Welt hochgeladen und dieselbe Instanz von einem zweiten Client aus betreten werden, um zu prüfen, ob der zweite Spieler erst beim eigenen Betreten der Zone betroffen ist.

## Verwandte Themen [#related]

Die [CVR-API](cvr-bindings.md#localplayer) beschreibt die übrigen Funktionen von `LocalPlayer`, einschließlich `Respawn()`. Mit [CVR-Eingabe](cvr-input.md) wird die Bewegung über Eingaben statt über den Controller gesteuert. Unter [Ereignisse](../events.md) sind die Trigger-Ereignisse aufgeführt.
