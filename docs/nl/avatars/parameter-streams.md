---
title: "Parameterstreams"
description: "Overzicht van alle bronnen in CVRParameterStreamEntry.Type. Tijdens het spelen kan de component CVR Parameter Stream waarden uit die bronnen doorgeven aan een Animator-parameter, een variabelenbuffer, een eigen float van een spawnable of een parameter in de Animator van een avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

De component `CVRParameterStream` maakt spelgegevens zoals de tijd, de status van de headset, de ping, de snelheid en de gezondheid beschikbaar in de content. Elke koppeling leest een waarde uit een van de bronnen hieronder en schrijft het resultaat naar een Animator-parameter, een `CVRVariableBuffer`, een eigen float van een spawnable of een parameter van de Animator van een avatar. De tabellen tonen alle waarden van de enum `CVRParameterStreamEntry.Type` met hun numerieke ID's. Omdat Unity die ID's serialiseert, vertoont de nummering sprongen.

## Opbouw en werking van een koppeling [#how-a-stream-entry-works]

Een koppeling bestaat uit de volgende velden.

| Veld | Functie |
|------|---------|
| `type` | Bron die de koppeling uitleest (zie de tabellen hieronder). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` of `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals`, enzovoort. |
| `staticValue` (zo nodig tot en met `staticValue4`) | Operanden voor bewerkingen zoals optellen, vermenigvuldigen, vergelijken, begrenzen en omrekenen naar een ander bereik. |
| `parameterName`, `target` | Doel waarnaar de koppeling het resultaat schrijft. |

De methode `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` draait bij elke Unity-update of, als het doel `VariableBuffer` is, bij elke langzame update. De methode leest de bronwaarde in de lokale variabele `value` (of `intValue` als de bron een seed levert), past de gekozen bewerking toe en schrijft het resultaat naar het doel.

Een parameterstream met `AvatarAnimator` als doel schrijft alleen waarden als de stream bij de avatar van de lokale speler hoort. De wijziging loopt dan via `PlayerSetup.ChangeAnimatorParam`, waardoor het spel kernparameters ongemoeid laat en wijzigingen aan gesynchroniseerde parameters ook bij andere spelers terechtkomen (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/)). Met `Animator` gaat het resultaat rechtstreeks naar een Unity-`Animator`, terwijl `CustomFloat` een waarde in `syncValues` van de spawnable bijwerkt.

## Gegevensbronnen [#source-catalogue]

### Tijd [#time]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `0` | `TimeSeconds` | Lokale tijd, uitgedrukt in seconden sinds middernacht. |
| `10` | `TimeSecondsUtc` | Tijd in UTC, uitgedrukt in seconden sinds middernacht. |
| `11` | `DateTimeSecondsUtc` | Unix-tijd in seconden sinds 1970-01-01 (UTC). |

### Headset, vensterfocus en zoom [#headset-focus-zoom]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `20` | `DeviceMode` | `1` in VR en `0` in desktopmodus. |
| `30` | `HeadsetOnHead` | `1` zolang de nabijheidssensor van de headset iets detecteert. |
| `31` | `GameFocused` | `1` zolang het spelvenster focus heeft. |
| `40` | `ZoomFactor` | Actuele vergrotingsfactor van het vizier of de zoomfunctie. |
| `50` | `ZoomFactorCurve` | Waarde van `ZoomFactor` na toepassing van een curve. |
| `130` | `TimeSinceHeadsetRemoved` | Verstreken tijd in seconden volgens `Time.time - HeadsetLastOnHead`. |
| `131` | `TimeSinceGameUnfocused` | Verstreken tijd in seconden volgens `Time.time - LastFocusChangeTime`. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` zolang de speler AFK is, en anders `0`. |

### Oogbewegingen, knipperen en visemen [#vision-eye--viseme]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` voor het linkeroog. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Overeenkomstige waarden voor het rechteroog. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatargegevens [#avatar-metrics]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `400` | `AvatarHeight` | Hoogte van de avatar na automatische kalibratie. |
| `401` | `AvatarUpright` | Inwendig product van de omhoog gerichte vector van de avatar en die van de wereld. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Status van de lokale speler [#local-player-state]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `150` | `LocalWorldDownloadPercentage` | Voortgang van de werelddownload tijdens het laden, uitgedrukt als fractie (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1`, inclusief de lokale speler. |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Aantal seconden sinds de lokale speler de eerste wereld van de sessie betrad, respectievelijk de huidige wereld. |
| `210` | `LocalPlayerMuted` | Geeft aan of de microfoon van de lokale speler gedempt is en houdt daarbij rekening met het afspelen van tekst-naar-spraak. |
| `220` | `LocalPlayerHudEnabled` | Waarde van de instelling `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Type van de linker- of rechtercontroller, als waarde uit de enum `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Trekkers, greepknoppen en vastgehouden objecten [#trigger-grip-grabbed-object]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (de waarde voor links is alleen beschikbaar in VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (de waarde voor links is alleen beschikbaar in VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` zolang de speler in die hand een opgepakt object vasthoudt. |

### Transform [#transform]

De gegevens komen uit de Transform van het GameObject dat bij `target` is ingesteld.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Positie in het wereldcoördinatenstelsel. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Eulerhoeken in het wereldcoördinatenstelsel. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Positie in het lokale coördinatenstelsel. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Eulerhoeken in het lokale coördinatenstelsel. |

### Vloeistofvolume [#fluid-volume]

Met een verwijzing naar `Avatar` halen deze bronnen de gegevens uit `BetterBetterCharacterController`. Met een verwijzing naar `Spawnable` gebruiken ze de gekoppelde `FluidInfluencer`.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `600` | `FluidVolumeSubmerged` | `1` als de avatar tot aan de schouders is ondergedompeld of als de FluidInfluencer zich in de vloeistof bevindt. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Verstreken tijd in seconden sinds de gebeurtenis bij het betreden van het vloeistofvolume. |
| `603` | `FluidVolumeTimeSinceExit` | Verstreken tijd in seconden sinds de gebeurtenis bij het verlaten van het vloeistofvolume. |

### Invoer [#input]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Invoer voor de bediening van het voertuig. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Onbewerkte invoer uit `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Onbewerkte invoer op de betreffende as voor de kijkrichting. |
| `1120` | `InputJump` | `1` zolang de springknop ingedrukt is. |

### Instantie [#instance]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1400` | `CurrentInstanceType` | Instancetype als waarde uit de enum `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` voor een privé-instantie. |
| `1402` | `IsPublicInstance` | `1` voor een instantie die niet privé is. |
| `1403` | `IsGroupInstance` | `1` voor een groepsinstantie. |

### Rigidbody [#rigidbody]

Deze bronnen halen hun waarden uit de Rigidbody die in `stream.rigidBody` is gekoppeld.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Snelheidscomponenten langs de assen van het wereldcoördinatenstelsel. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Snelheid in het lokale coördinatenstelsel (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Versnellingscomponenten langs de assen van het wereldcoördinatenstelsel. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Versnelling in het lokale coördinatenstelsel. |

### Wielcontrollers [#wheel-controllers]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` als minstens één wiel grondcontact heeft. |
| `1720` | `WheelControllerGrounded` | Grondcontact per wiel. |
| `1721` | `WheelControllerRPM` | Toerental van elk wiel, uitgedrukt in omwentelingen per minuut. |

### Gevechten [#combat]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) of `objectHealth.currentHealth` (spawnable). |
| `1801` | `CurrentArmor` | Huidige pantserwaarde, op dezelfde manier uitgelezen als de gezondheid. |
| `1802` | `CurrentShield` | Huidige schildwaarde, op dezelfde manier uitgelezen als de gezondheid. |

### NavMesh Agent [#navmesh-agent]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` wanneer `hasPath` waar is. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` zolang de agent zich op een Off Mesh Link bevindt. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Type van de actieve link, voor zover die geldig is. |

### Overige bronnen [#misc]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `2000` | `LegIsOnGround` | Grondcontact per voet, bepaald met `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabiele seeds en eigenaarschap [#stable-seeds--ownership]

| ID | Bron | Beschrijving |
|----|------|--------------|
| `90000` | `SeedOwner` | CRC32 van de gebruikers-ID van de eigenaar. Voor de avatar van een andere speler komt de ID uit `PlayerDescriptor.ownerId`, voor de lokale avatar uit de lokale `ownerId` en voor een spawnable uit de `ownerId` van die spawnable. De stream bewaart de uitkomst als `intValue`, zodat `Mod` met gehele getallen kan rekenen. |
| `90001` | `SeedInstance` | CRC32 van de `instanceId`, uitsluitend beschikbaar voor spawnables. |
| `90010` | `IsOwner` | `1` als de speler die de avatar of spawnable bekijkt ook de eigenaar ervan is. |

### Spelerskleuren van de eigenaar [#owner-player-colors]

Deze negen bronnen lezen de spelerskleuren van de eigenaar uit als kanaalwaarden van `0` tot `1`. Bij een avatar komt de eigenaar uit `PlayerDescriptor.ownerId` of, als die ontbreekt, uit de lokale `ownerId`. Bij een spawnable geldt de `ownerId` van de spawnable. Bij een verwijzing naar `World` geven de bronnen altijd `0` terug. Is de eigenaar afwezig in de instantie, dan geven ze de standaardkleuren van ChilloutVR terug.

| ID | Bron | Beschrijving |
|----|------|--------------|
| `90100` tot `90102` | `OwnerPrimaryColorR`, `G`, `B` | Kanalen van de primaire kleur. |
| `90103` tot `90105` | `OwnerSecondaryColorR`, `G`, `B` | Kanalen van de secundaire kleur. |
| `90106` tot `90108` | `OwnerEmissionColorR`, `G`, `B` | Kanalen van de emissiekleur. Het spel gebruikt de primaire kleur als de eigenaar die als emissiekleur heeft ingesteld, en anders de secundaire kleur. |

## Bewerkingen [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (bij seeds met gehele getallen) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begrenst de waarde en rekent het resultaat vervolgens om naar een ander bereik met alle vier de `staticValue*`-operanden. |
