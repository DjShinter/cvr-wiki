---
title: "Parameter-Streams"
description: "Alle Datenquellen aus CVRParameterStreamEntry.Type für Animator-Parameter, Variablenpuffer, benutzerdefinierte Float-Werte und Parameter des Avatar-Animators zur Laufzeit."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

Mit der Komponente `CVRParameterStream` lassen sich Spieldaten wie Uhrzeit, Headset-Status, Ping, Geschwindigkeit und Lebenspunkte in Inhalten verwenden. Jeder Eintrag liest eine der unten aufgeführten Quellen und schreibt den verarbeiteten Wert in einen Animator-Parameter, einen `CVRVariableBuffer`, einen benutzerdefinierten Float-Wert des Spawnables oder einen Parameter des Avatar-Animators. Die Tabellen führen sämtliche Werte des Enums `CVRParameterStreamEntry.Type` mit ihren numerischen IDs auf. Da Unity die IDs serialisiert, ist ihre Nummerierung nicht fortlaufend.

## Aufbau eines Stream-Eintrags [#how-a-stream-entry-works]

Die Felder eines Eintrags bestimmen, woher der Wert stammt, wie er verarbeitet wird und wohin der Stream das Ergebnis schreibt.

| Feld | Zweck |
|------|-------|
| `type` | Auswahl der Datenquelle aus den unten aufgeführten Tabellen. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` oder `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` usw. |
| `staticValue` (bis zu `staticValue4`) | Operanden für Modi, die addieren, multiplizieren, vergleichen, begrenzen oder Wertebereiche umrechnen. |
| `parameterName`, `target` | Ziel, in das der verarbeitete Wert geschrieben wird. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` wird bei jedem Unity-Update aufgerufen, bei einem Ziel vom Typ `VariableBuffer` nur in größeren Update-Intervallen. Die Methode liest den Quellwert in die lokale Variable `value` ein, bei Zufallsstartwerten in `intValue`. Anschließend verarbeitet sie den Wert im gewählten Modus und schreibt das Ergebnis in das Ziel.

Beim Zieltyp `AvatarAnimator` setzt der Stream den Parameter nur dann, wenn er zum Avatar des lokalen Spielers gehört. Der Zugriff erfolgt über `PlayerSetup.ChangeAnimatorParam`, sodass Kernparameter unverändert bleiben und Änderungen an synchronisierten Parametern an andere Spieler übertragen werden (siehe [Schreibzugriffe auf Avatar-Parameter](/avatars/parameter-setters/)). Beim Zieltyp `Animator` setzt der Stream den Parameter direkt am Unity-`Animator`. Beim Zieltyp `CustomFloat` schreibt er den Wert in die `syncValues` des Spawnables.

## Datenquellen [#source-catalogue]

### Uhrzeit und Zeitstempel [#time]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `0` | `TimeSeconds` | Seit Mitternacht verstrichene Sekunden nach Ortszeit. |
| `10` | `TimeSecondsUtc` | Seit Mitternacht verstrichene Sekunden nach UTC. |
| `11` | `DateTimeSecondsUtc` | Seit dem 1. Januar 1970 verstrichene Sekunden nach UTC, entsprechend einem Unix-Zeitstempel. |

### Headset, Fensterfokus und Zoom [#headset-focus-zoom]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `20` | `DeviceMode` | `1` im VR-Modus, `0` im Desktop-Modus. |
| `30` | `HeadsetOnHead` | `1`, solange der Näherungssensor ausgelöst ist. |
| `31` | `GameFocused` | `1`, solange das Spielfenster im Fokus ist. |
| `40` | `ZoomFactor` | Aktueller Zoomfaktor, etwa beim Blick durch das Visier. |
| `50` | `ZoomFactorCurve` | Wert von `ZoomFactor` nach Anwendung einer Kurve. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, gemessen in Sekunden. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, gemessen in Sekunden. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted`, solange der Spieler als abwesend (AFK) gilt, sonst `0`. |

### Augenbewegung, Lidschluss und Viseme [#vision-eye--viseme]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | Winkelwerte `EyeAngleInOut` / `EyeAngleDownUp` für das linke Auge. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Dieselben Winkelwerte für das rechte Auge. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | Fortschritt des Lidschlusses links und rechts, aus `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | Pegel für die Viseme aus `LipSyncManager._visemeLoudness`. |

### Avatar-Daten [#avatar-metrics]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `400` | `AvatarHeight` | Größe des Avatars aus der automatischen Kalibrierung. |
| `401` | `AvatarUpright` | Skalarprodukt der Aufwärtsvektoren des Avatars und des Weltkoordinatensystems. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Zustand des lokalen Spielers [#local-player-state]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `150` | `LocalWorldDownloadPercentage` | Downloadfortschritt beim Laden als Anteil im Bereich `0..1`. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1`, einschließlich des lokalen Spielers. |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Vergangene Sekunden seit dem ersten Beitritt zu einer Welt in der Sitzung beziehungsweise seit dem Beitritt zur aktuellen Welt. |
| `210` | `LocalPlayerMuted` | Status der Mikrofonstummschaltung unter Berücksichtigung laufender Sprachausgabe. |
| `220` | `LocalPlayerHudEnabled` | Wert der Einstellung `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Wert des Enums `eXRControllerType` für den jeweiligen Controller. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Zeigefingertaste, Grip und gehaltene Objekte [#trigger-grip-grabbed-object]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue`, wobei der linke Wert nur in VR verfügbar ist. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue`, wobei der linke Wert nur in VR verfügbar ist. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, solange die jeweilige Hand ein Objekt festhält. |

### Transform [#transform]

Als Quelle dient der Transform des unter `target` zugewiesenen GameObjects.

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Position im Weltkoordinatensystem. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Eulerwinkel im Weltkoordinatensystem. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Position im lokalen Koordinatensystem. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Eulerwinkel im lokalen Koordinatensystem. |

### Fluid Volume [#fluid-volume]

Bei einer Referenz vom Typ `Avatar` stammen die Werte aus `BetterBetterCharacterController`, bei einer Referenz vom Typ `Spawnable` aus dem zugewiesenen `FluidInfluencer`.

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `600` | `FluidVolumeSubmerged` | `1`, wenn der Avatar bis zu den Schultern eingetaucht ist oder sich beim Spawnable der zugewiesene Influencer in der Flüssigkeit befindet. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Seit dem Ereignis beim Eintritt in die Flüssigkeit vergangene Sekunden. |
| `603` | `FluidVolumeTimeSinceExit` | Seit dem Ereignis beim Verlassen der Flüssigkeit vergangene Sekunden. |

### Eingaben [#input]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Eingabewerte der Fahrzeugsteuerung. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Unverarbeitete Werte von `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Unverarbeiteter Eingabewert der jeweiligen Blickachse. |
| `1120` | `InputJump` | `1`, solange die Sprungtaste gedrückt ist. |

### Instanztyp [#instance]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1400` | `CurrentInstanceType` | Wert des Enums `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1`, wenn die Instanz privat ist. |
| `1402` | `IsPublicInstance` | `1`, wenn die Instanz nicht privat ist. |
| `1403` | `IsGroupInstance` | `1`, wenn es sich um eine Gruppeninstanz handelt. |

### Rigidbody [#rigidbody]

Die Werte stammen von dem Rigidbody, der in `stream.rigidBody` zugewiesen ist.

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Komponenten des Geschwindigkeitsvektors im Weltkoordinatensystem. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Geschwindigkeitskomponenten im lokalen Koordinatensystem, berechnet mit `InverseTransformDirection`. |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Komponenten des Beschleunigungsvektors im Weltkoordinatensystem. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Beschleunigungskomponenten im lokalen Koordinatensystem. |

### Radsteuerung [#wheel-controllers]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` bei Bodenkontakt eines oder mehrerer Räder. |
| `1720` | `WheelControllerGrounded` | Angabe zum Bodenkontakt pro Rad. |
| `1721` | `WheelControllerRPM` | Drehzahl pro Rad in Umdrehungen pro Minute. |

### Kampfwerte [#combat]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` für Avatare beziehungsweise `objectHealth.currentHealth` für Spawnables. |
| `1801` | `CurrentArmor` | Aktueller Rüstungswert aus denselben Komponenten. |
| `1802` | `CurrentShield` | Aktueller Schildwert aus denselben Komponenten. |

### NavMesh Agent [#navmesh-agent]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` bei gesetztem `hasPath`. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` bei einem NavMesh Agent auf einem Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typ des aktuell verwendeten Links, sofern dieser gültig ist. |

### Weitere Datenquellen [#misc]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `2000` | `LegIsOnGround` | Angabe zum Bodenkontakt pro Fuß aus `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabile Zufallsstartwerte und Besitz [#stable-seeds--ownership]

| ID | Quelle | Beschreibung |
|----|--------|--------------|
| `90000` | `SeedOwner` | CRC32 der Benutzer-ID des Besitzers. Bei einem Avatar eines anderen Spielers stammt die ID aus `PlayerDescriptor.ownerId`, beim lokalen Avatar aus der lokalen `ownerId` und bei einem Spawnable aus dessen `ownerId`. Das Spiel speichert den Zufallsstartwert als `intValue`, damit der Modus `Mod` mit Ganzzahlen rechnet. |
| `90001` | `SeedInstance` | CRC32 der `instanceId`, ausschließlich bei Spawnables verfügbar. |
| `90010` | `IsOwner` | `1`, wenn der betrachtende Spieler Besitzer des Avatars oder Spawnables ist. |

### Spielerfarben des Besitzers [#owner-player-colors]

Diese neun Quellen lesen die Spielerfarben des Besitzers als Kanalwerte von `0` bis `1`. Bei Avataren bestimmt `PlayerDescriptor.ownerId` den Besitzer. Fehlt diese Angabe, gilt die lokale `ownerId`. Bei Spawnables gilt die `ownerId` des Spawnables. Bei einer `World`-Referenz bleiben die Werte auf `0`. Ist der Besitzer nicht in der Instanz, werden die Standardfarben von ChilloutVR verwendet.

| ID | Quelle | Beschreibung |
|----|--------|-------------|
| `90100` bis `90102` | `OwnerPrimaryColorR`, `G`, `B` | Kanäle der Primärfarbe. |
| `90103` bis `90105` | `OwnerSecondaryColorR`, `G`, `B` | Kanäle der Sekundärfarbe. |
| `90106` bis `90108` | `OwnerEmissionColorR`, `G`, `B` | Kanäle der Emissionsfarbe. Hat der Besitzer die Primärfarbe als Emissionsfarbe gewählt, wird diese verwendet, andernfalls die Sekundärfarbe. |

## Verarbeitungsmodi [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (Ganzzahlberechnung bei Zufallsstartwerten) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begrenzt den Wert zunächst und rechnet ihn anschließend unter Verwendung aller vier `staticValue*`-Operanden in den Zielbereich um. |
