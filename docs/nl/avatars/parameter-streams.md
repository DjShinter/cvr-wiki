---
title: "Parameterstreams"
description: "Overzicht van alle waarden van CVRParameterStreamEntry.Type. Dit zijn de gegevensbronnen die CVRParameterStream tijdens het uitvoeren kan doorgeven aan een Animator-parameter, een variabelenbuffer, een eigen float of de Animator van een avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Een `CVRParameterStream`-component geeft spelgegevens zoals de tijd, headsetstatus, ping, snelheid of gezondheid door aan je content. Elk item leest een van de onderstaande bronnen en schrijft het resultaat naar een Animator-parameter, een `CVRVariableBuffer`, een eigen float van een spawnable of een parameter van de Animator van een avatar. De tabellen bevatten alle waarden van de enum `CVRParameterStreamEntry.Type` met hun numerieke ID. Unity serialiseert die ID's. Daarom staan ze niet allemaal direct achter elkaar.

## Hoe een item in een parameterstream werkt

Elk item heeft de volgende velden.

| Veld | Functie |
|------|---------|
| `type` | Gegevensbron die je wilt lezen (zie de tabellen hieronder). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` of `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals`, enzovoort. |
| `staticValue` (tot en met `staticValue4`) | Operanden voor optellen, vermenigvuldigen, vergelijken, begrenzen en omrekenen naar een ander bereik. |
| `parameterName`, `target` | Bestemming van het resultaat. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` draait bij elke Unity-update, of bij elke langzame update als het doel `VariableBuffer` is. De methode leest de bronwaarde in een lokale `value` (of `intValue` bij een bron die een seed levert), voert de gekozen bewerking uit en schrijft het resultaat.

Hoe het resultaat wordt geschreven, hangt af van het doel. `AvatarAnimator` schrijft alleen als de parameterstream bij de eigen avatar van de lokale speler hoort. Dat loopt via `PlayerSetup.ChangeAnimatorParam`, waardoor het spel kernparameters overslaat en gesynchroniseerde parameters ook andere spelers bereiken (zie [Parameters schrijven](/avatars/parameter-setters/)). `Animator` schrijft rechtstreeks naar een Unity-`Animator` en `CustomFloat` schrijft naar een waarde in `syncValues` van de spawnable.

## Gegevensbronnen

### Tijd

| ID | Bron | Beschrijving |
|----|------|--------------|
| `0` | `TimeSeconds` | Lokale tijd in seconden sinds middernacht. |
| `10` | `TimeSecondsUtc` | UTC-tijd in seconden sinds middernacht. |
| `11` | `DateTimeSecondsUtc` | Seconden sinds 1970-01-01 UTC, zoals bij Unix-tijd. |

### Headset, vensterfocus en zoom

| ID | Bron | Beschrijving |
|----|------|--------------|
| `20` | `DeviceMode` | `1` in VR, `0` in desktopmodus. |
| `30` | `HeadsetOnHead` | `1` zolang de nabijheidssensor van de headset iets detecteert. |
| `31` | `GameFocused` | `1` zolang het spelvenster de focus heeft. |
| `40` | `ZoomFactor` | Huidige zoomfactor, bijvoorbeeld van het vizier. |
| `50` | `ZoomFactorCurve` | Variant van `ZoomFactor` die via een curve wordt omgerekend. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` in seconden. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` in seconden. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` zolang je AFK bent, anders `0`. |

### Ogen en visemen

| ID | Bron | Beschrijving |
|----|------|--------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` voor het linkeroog. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Hetzelfde voor het rechteroog. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Hoogte en stand van de avatar

| ID | Bron | Beschrijving |
|----|------|--------------|
| `400` | `AvatarHeight` | Automatisch gekalibreerde hoogte van de avatar. |
| `401` | `AvatarUpright` | Inwendig product van de opwaartse vector van de avatar en die van de wereld. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Status van de lokale speler

| ID | Bron | Beschrijving |
|----|------|--------------|
| `150` | `LocalWorldDownloadPercentage` | Voortgang van de download (`0..1`) tijdens het laden. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (je telt zelf mee). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Seconden sinds je de eerste wereld van de sessie bent binnengegaan, respectievelijk sinds je de huidige wereld bent binnengegaan. |
| `210` | `LocalPlayerMuted` | Geeft aan of je microfoon gedempt is. Houdt rekening met tekst-naar-spraak die wordt afgespeeld. |
| `220` | `LocalPlayerHudEnabled` | Instelling `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Waarde uit de enum `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Trekker, greepknop en vastgehouden object

| ID | Bron | Beschrijving |
|----|------|--------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (linkerwaarde alleen in VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (linkerwaarde alleen in VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` als je met die hand een opgepakt object vasthoudt. |

### Transform

Deze bronnen lezen de Transform van het GameObject dat je bij `target` instelt.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Positie in wereldcoördinaten. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Eulerhoeken in wereldcoördinaten. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Lokale positie. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Lokale Eulerhoeken. |

### Vloeistofvolume

Bij een verwijzing naar `Avatar` lezen deze bronnen uit `BetterBetterCharacterController`. Bij een verwijzing naar `Spawnable` lezen ze uit de gekoppelde `FluidInfluencer`.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `600` | `FluidVolumeSubmerged` | `1` als de avatar tot de schouders ondergedompeld is of als de FluidInfluencer zich in de vloeistof bevindt. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Seconden sinds de gebeurtenis bij het binnengaan. |
| `603` | `FluidVolumeTimeSinceExit` | Seconden sinds de gebeurtenis bij het verlaten. |

### Invoer

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Invoer voor voertuigbesturing. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Onbewerkte waarden van `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Onbewerkte invoer voor de betreffende kijkas. |
| `1120` | `InputJump` | `1` zolang je de springknop ingedrukt houdt. |

### Instantie

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1400` | `CurrentInstanceType` | Waarde uit de enum `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` als de instantie privé is. |
| `1402` | `IsPublicInstance` | `1` als de instantie niet privé is. |
| `1403` | `IsGroupInstance` | `1` als het een groepsinstantie is. |

### Rigidbody

Deze bronnen lezen de Rigidbody die aan `stream.rigidBody` is gekoppeld.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Snelheidscomponenten langs de wereldassen. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Snelheid langs de lokale assen (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Versnellingscomponenten langs de wereldassen. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Versnelling langs de lokale assen. |

### Wielcontrollers

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` als minstens één wiel de grond raakt. |
| `1720` | `WheelControllerGrounded` | Geeft per wiel aan of het de grond raakt. |
| `1721` | `WheelControllerRPM` | Toerental per wiel in omwentelingen per minuut. |

### Gevechten

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) of `objectHealth.currentHealth` (spawnable). |
| `1801` | `CurrentArmor` | Werkt zoals de bron voor gezondheid, maar leest de huidige pantserwaarde. |
| `1802` | `CurrentShield` | Werkt zoals de bron voor gezondheid, maar leest de huidige schildwaarde. |

### NavMesh Agent

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` als `hasPath` waar is. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` als de agent op een Off Mesh Link zit. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Type van de actieve link, als die geldig is. |

### Overige bronnen

| ID | Bron | Beschrijving |
|----|------|--------------|
| `2000` | `LegIsOnGround` | Geeft via `CVRLeg.IsFootOnGround()` per voet aan of die de grond raakt. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabiele seeds en eigendom

| ID | Bron | Beschrijving |
|----|------|--------------|
| `90000` | `SeedOwner` | CRC32 van de gebruikers-ID van de eigenaar. Bij de avatar van een andere speler is dat `PlayerDescriptor.ownerId`, bij je eigen avatar de lokale `ownerId` en bij een spawnable de `ownerId` van de spawnable. De waarde wordt opgeslagen als `intValue`, zodat `Mod` met gehele getallen rekent. |
| `90001` | `SeedInstance` | CRC32 van de `instanceId` van de spawnable. Alleen voor spawnables. |
| `90010` | `IsOwner` | `1` als de speler die kijkt de eigenaar van de avatar of spawnable is. |

:::note[Coming in public-nightly]
Sinds build 27128313 (2026-12-03) lezen negen extra bronnen de spelerskleuren van de eigenaar als kanaalwaarden van `0` tot `1`. Dat zijn `OwnerPrimaryColorR`, `G` en `B` (`90100` tot `90102`), `OwnerSecondaryColorR`, `G` en `B` (`90103` tot `90105`) en `OwnerEmissionColorR`, `G` en `B` (`90106` tot `90108`). De eigenaar volgt uit `PlayerDescriptor.ownerId` van de avatar (of de lokale `ownerId` als die ontbreekt) of uit `ownerId` van de spawnable. De emissiekleur is de primaire kleur als de eigenaar die als emissiekleur heeft ingesteld, anders de secundaire kleur. Bij een verwijzing naar `World` blijven deze bronnen op `0` staan. Als de eigenaar niet in de instantie is, geven ze de standaardkleuren van ChilloutVR terug.
:::

## Bewerkingen

| ID | Bewerking | Effect |
|----|-----------|--------|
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (rekent met gehele getallen voor seeds) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begrenst de waarde en rekent die vervolgens om naar een ander bereik met alle vier de `staticValue*`-operanden. |
