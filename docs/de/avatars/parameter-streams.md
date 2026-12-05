---
title: "Parameter-Streams"
description: "Alle Datenquellen aus CVRParameterStreamEntry.Type, aus denen CVRParameterStream zur Laufzeit Werte an Animator-Parameter, einen Variablenpuffer, einen benutzerdefinierten Float-Wert oder einen Avatar-Animator weitergeben kann."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Mit einer `CVRParameterStream`-Komponente kannst du Spieldaten wie Uhrzeit, Headset-Status, Ping, Geschwindigkeit oder Lebenspunkte in deinen Inhalten nutzen. Jeder Eintrag liest eine der folgenden Quellen und schreibt das Ergebnis in einen Animator-Parameter, einen `CVRVariableBuffer`, einen benutzerdefinierten Float-Wert eines Spawnables oder einen Parameter des Avatar-Animators. Die Tabellen zeigen alle Werte des Enums `CVRParameterStreamEntry.Type` mit ihren numerischen IDs. Die IDs haben Lücken, weil Unity sie serialisiert.

## So funktioniert ein Stream-Eintrag

Jeder Eintrag hat folgende Felder.

| Feld | Zweck |
|------|-------|
| `type` | Datenquelle für den Eintrag. Die Quellen stehen in den folgenden Tabellen. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` oder `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` usw. |
| `staticValue` (bis zu `staticValue4`) | Operanden für Rechenoperationen, Vergleiche, Begrenzungen und Umrechnungen. |
| `parameterName`, `target` | Ziel für den Ergebniswert. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` läuft bei jedem Unity-Update. Für Ziele vom Typ `VariableBuffer` läuft die Methode nur bei den selteneren Updates. Sie liest den Quellwert in die lokale Variable `value` (bei Seed-Quellen in `intValue`), wendet den gewählten Modus an und schreibt das Ergebnis.

`AvatarAnimator` schreibt nur, wenn der Stream zum eigenen Avatar des lokalen Spielers gehört. Der Schreibzugriff läuft über `PlayerSetup.ChangeAnimatorParam`. Dadurch werden Kernparameter übergangen, und synchronisierte Parameter erreichen auch andere Spieler (siehe [Parameter-Schreibzugriffe](/avatars/parameter-setters/)). `Animator` schreibt direkt in einen Unity-`Animator`, und `CustomFloat` schreibt einen Wert in die `syncValues` des Spawnables.

## Datenquellen

### Uhrzeit

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `0` | `TimeSeconds` | Lokale Uhrzeit in Sekunden seit Mitternacht. |
| `10` | `TimeSecondsUtc` | UTC-Uhrzeit in Sekunden seit Mitternacht. |
| `11` | `DateTimeSecondsUtc` | Sekunden seit dem 01.01.1970 in UTC (wie bei Unix-Zeitstempeln). |

### Headset, Fensterfokus und Zoom

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `20` | `DeviceMode` | `1` in VR, `0` im Desktop-Modus. |
| `30` | `HeadsetOnHead` | `1`, solange der Näherungssensor anspricht. |
| `31` | `GameFocused` | `1`, solange das Spielfenster den Fokus hat. |
| `40` | `ZoomFactor` | Aktueller Zoomfaktor, etwa beim Blick durchs Visier. |
| `50` | `ZoomFactorCurve` | Über eine Kurve angepasster Wert von `ZoomFactor`. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` in Sekunden. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` in Sekunden. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted`, solange du AFK bist, sonst `0`. |

### Augen und Viseme

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` für das linke Auge. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Entsprechende Werte für das rechte Auge. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Höhe und Ausrichtung des Avatars

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `400` | `AvatarHeight` | Automatisch kalibrierte Avatar-Höhe. |
| `401` | `AvatarUpright` | Skalarprodukt aus der Aufwärtsrichtung des Avatars und der Aufwärtsrichtung im Weltkoordinatensystem. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Zustand des lokalen Spielers

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `150` | `LocalWorldDownloadPercentage` | Downloadfortschritt beim Laden als Anteil (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (du wirst mitgezählt). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Sekunden seit dem ersten Weltbeitritt in der Sitzung bzw. seit dem Beitritt zur aktuellen Welt. |
| `210` | `LocalPlayerMuted` | Gibt an, ob das Mikrofon stummgeschaltet ist. Berücksichtigt laufende Sprachausgabe. |
| `220` | `LocalPlayerHudEnabled` | Einstellung `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Wert aus dem Enum `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Zeigefingertaste, Grip und gegriffenes Objekt

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (linker Wert nur in VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (linker Wert nur in VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, wenn die jeweilige Hand ein gegriffenes Objekt hält. |

### Transform

Diese Quellen lesen den Transform des GameObjects, das in `target` gesetzt ist.

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Position im Weltkoordinatensystem. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Eulerwinkel im Weltkoordinatensystem. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Lokale Position. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Lokale Eulerwinkel. |

### Flüssigkeitsvolumen

Mit einer `Avatar`-Referenz lesen diese Quellen aus `BetterBetterCharacterController`, mit einer `Spawnable`-Referenz aus dem zugewiesenen `FluidInfluencer`.

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `600` | `FluidVolumeSubmerged` | `1`, wenn der Avatar bis zu den Schultern eingetaucht ist oder sich der Influencer in der Flüssigkeit befindet. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Sekunden seit dem Ereignis beim Eintritt in die Flüssigkeit. |
| `603` | `FluidVolumeTimeSinceExit` | Sekunden seit dem Ereignis beim Verlassen der Flüssigkeit. |

### Eingabe

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Eingaben für die Fahrzeugsteuerung. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Rohwerte von `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Rohwert der jeweiligen Blickachse. |
| `1120` | `InputJump` | `1`, solange du die Sprungtaste gedrückt hältst. |

### Instanz

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1400` | `CurrentInstanceType` | Wert aus dem Enum `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` bei einer privaten Instanz. |
| `1402` | `IsPublicInstance` | `1` bei jeder Instanz, die nicht privat ist. |
| `1403` | `IsGroupInstance` | `1` bei einer Gruppeninstanz. |

### Rigidbody

Diese Quellen lesen den in `stream.rigidBody` zugewiesenen Rigidbody.

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Geschwindigkeitskomponenten im Weltkoordinatensystem. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Geschwindigkeit im lokalen Koordinatensystem (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Beschleunigungskomponenten im Weltkoordinatensystem. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Beschleunigung im lokalen Koordinatensystem. |

### Radsteuerung

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, wenn mindestens ein Rad Bodenkontakt hat. |
| `1720` | `WheelControllerGrounded` | Bodenkontakt des jeweiligen Rads. |
| `1721` | `WheelControllerRPM` | Umdrehungen pro Minute für das jeweilige Rad. |

### Kampf

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (Avatar) oder `objectHealth.currentHealth` (Spawnable). |
| `1801` | `CurrentArmor` | Dieselben Quellen, aber für die Rüstung. |
| `1802` | `CurrentShield` | Dieselben Quellen, aber für den Schild. |

### NavMesh Agent

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, wenn `hasPath` gesetzt ist. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, wenn sich der NavMesh Agent auf einem Off Mesh Link befindet. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typ des aktiven Links, sofern er gültig ist. |

### Sonstiges

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `2000` | `LegIsOnGround` | Bodenkontakt des jeweiligen Fußes, ermittelt über `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabile Seeds und Besitz

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `90000` | `SeedOwner` | CRC32 der Benutzer-ID des Besitzers. Bei der Avatar-Kopie auf einem anderen Client ist das `PlayerDescriptor.ownerId`, beim eigenen Avatar die lokale `ownerId` und beim Spawnable dessen `ownerId`. Der Seed wird als `intValue` gespeichert, damit der Modus `Mod` mit Ganzzahlen rechnet. |
| `90001` | `SeedInstance` | CRC32 der `instanceId` des Spawnables. Nur für Spawnables. |
| `90010` | `IsOwner` | `1`, wenn der Betrachter den Avatar oder das Spawnable besitzt. |

:::note[Coming in public-nightly]
Seit Build 27128313 (2026-12-03) liefern neun weitere Quellen die Spielerfarben des Besitzers als Kanalwerte von `0` bis `1`. Für die Primärfarbe sind das `OwnerPrimaryColorR`, `G` und `B` (`90100` bis `90102`), für die Sekundärfarbe `OwnerSecondaryColorR`, `G` und `B` (`90103` bis `90105`) und für die Emissionsfarbe `OwnerEmissionColorR`, `G` und `B` (`90106` bis `90108`). Beim Avatar ergibt sich der Besitzer aus `PlayerDescriptor.ownerId` (oder aus der lokalen `ownerId`, falls keine hinterlegt ist), beim Spawnable aus dessen `ownerId`. Hat der Besitzer die Primärfarbe als Emissionsfarbe gewählt, wird diese verwendet. Andernfalls gilt die Sekundärfarbe. Bei einer `World`-Referenz bleiben die Werte auf `0`. Ist der Besitzer nicht in der Instanz, geben die Quellen die Standardfarben von ChilloutVR zurück.
:::

## Verarbeitungsmodi

| ID | Modus | Wirkung |
|----|-------|---------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (rechnet bei Seeds mit Ganzzahlen) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begrenzt den Wert und rechnet ihn dann um. Verwendet dabei alle vier `staticValue*`-Operanden. |

