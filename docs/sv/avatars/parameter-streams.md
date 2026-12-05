---
title: "Parameterströmmar"
description: "Alla värden i CVRParameterStreamEntry.Type och vilka speldata en CVRParameterStream kan skriva till en Animator-parameter, en variabelbuffert, ett eget flyttal eller avatarens Animator under körtid."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

En `CVRParameterStream` förser ditt innehåll med speldata som klockslag, headsetets tillstånd, ping, hastighet eller hälsa. Varje post läser från en av källorna nedan och skriver resultatet till en Animator-parameter, en `CVRVariableBuffer`, ett eget flyttal på en spawnable eller en parameter i avatarens Animator. Tabellerna visar samtliga värden i enumtypen `CVRParameterStreamEntry.Type` med deras numeriska ID:n. Unity serialiserar ID-numren, som därför inte följer en obruten följd.

## Så fungerar en post i strömmen

Varje post har de här fälten.

| Fält | Funktion |
|-------|---------|
| `type` | Datakällan som ska läsas av (se tabellerna nedan). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` eller `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` med flera. |
| `staticValue` (upp till `staticValue4`) | Operander för bland annat addition, multiplikation, jämförelse, begränsning och omräkning mellan intervall. |
| `parameterName`, `target` | Målet för värdet. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` körs vid varje Unity-uppdatering (vid varje långsam uppdatering om målet är `VariableBuffer`). Metoden läser källan till ett lokalt `value` (eller `intValue` för källor till frövärden), tillämpar den valda operationen och skriver resultatet.

`AvatarAnimator` skriver bara när strömmen finns på den lokala spelarens egen avatar. Skrivningen går via `PlayerSetup.ChangeAnimatorParam`, som hoppar över kärnparametrar och låter synkroniserade parametrar nå andra spelare (se [Skrivning till parametrar](/avatars/parameter-setters/)). `Animator` skriver direkt till Unitys `Animator`, och `CustomFloat` skriver ett värde i spawnablens `syncValues`.

## Datakällor

### Tid

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `0` | `TimeSeconds` | Lokal tid i sekunder sedan midnatt. |
| `10` | `TimeSecondsUtc` | Tid i sekunder sedan midnatt UTC. |
| `11` | `DateTimeSecondsUtc` | Sekunder sedan 1970-01-01 UTC (Unix-tid). |

### Headset, fönsterfokus och zoom

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` i VR-läge, `0` i skrivbordsläge. |
| `30` | `HeadsetOnHead` | `1` medan närhetssensorn är aktiverad. |
| `31` | `GameFocused` | `1` medan spelfönstret har fokus. |
| `40` | `ZoomFactor` | Aktuell zoomfaktor för siktet eller vyn. |
| `50` | `ZoomFactorCurve` | `ZoomFactor` omräknad med en kurva. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, i sekunder. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, i sekunder. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` när spelaren är AFK, annars `0`. |

### Ögon och visem

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` för vänster öga. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Motsvarande värden för höger öga. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarmått

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `400` | `AvatarHeight` | Avatarens automatiskt kalibrerade höjd. |
| `401` | `AvatarUpright` | Skalärprodukten av avatarens uppåtriktade vektor och världens uppåtriktade vektor. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Den lokala spelarens tillstånd

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Hur stor del som har laddats ner (`0..1`) medan världen laddas. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (du själv räknas med). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Antal sekunder sedan du gick med i sessionens första värld respektive den nuvarande världen. |
| `210` | `LocalPlayerMuted` | Om mikrofonen är avstängd, med hänsyn till om talsyntes spelas upp. |
| `220` | `LocalPlayerHudEnabled` | Inställningen `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Värde i enumtypen `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Avtryckare, grepp och hållna objekt

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (vänstervärdet finns bara i VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (vänstervärdet finns bara i VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` om handen håller i ett objekt. |

### Transform

De här källorna läser Transform för det GameObject som anges i `target`.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Position i världskoordinater. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Eulervinklar i världskoordinater. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Position i lokala koordinater. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Eulervinklar i lokala koordinater. |

### Vätskevolym

Med en `Avatar`-referens läser källorna från `BetterBetterCharacterController`. Med en `Spawnable`-referens läser de från den kopplade `FluidInfluencer`.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` om avataren är nedsänkt till axlarna eller om den kopplade FluidInfluencer för en spawnable befinner sig i vätskan. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Sekunder sedan händelsen för inträde i volymen. |
| `603` | `FluidVolumeTimeSinceExit` | Sekunder sedan händelsen för utträde ur volymen. |

### Insignaler

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Insignaler för fordon. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Råvärden för `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Råvärde för blickaxeln. |
| `1120` | `InputJump` | `1` så länge hoppknappen hålls nere. |

### Instans

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Värde i enumtypen `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` om instansen är privat. |
| `1402` | `IsPublicInstance` | `1` om instansen inte är privat. |
| `1403` | `IsGroupInstance` | `1` om instansen är en gruppinstans. |

### Rigidbody

De här källorna läser från den Rigidbody som är kopplad via `stream.rigidBody`.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Hastighetskomponenter i världskoordinater. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Hastighet i lokala koordinater (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Accelerationskomponenter i världskoordinater. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Acceleration i lokala koordinater. |

### Hjulstyrning

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` om något hjul har markkontakt. |
| `1720` | `WheelControllerGrounded` | Om det enskilda hjulet har markkontakt. |
| `1721` | `WheelControllerRPM` | Varv per minut för det enskilda hjulet. |

### Strid

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) eller `objectHealth.currentHealth` (spawnable). |
| `1801` | `CurrentArmor` | Motsvarande värde för rustning. |
| `1802` | `CurrentShield` | Motsvarande värde för sköld. |

### NavMesh Agent

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` om `hasPath` är sant. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` om agenten befinner sig på en Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typen för den aktiva länken, om den är giltig. |

### Övrigt

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Markkontakt per fot via `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabila frövärden och ägarskap

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 av ägarens användar-ID. För en annan spelares avatar används avatarens `PlayerDescriptor.ownerId`, annars lokalt `ownerId`. För en spawnable används dess `ownerId`. Värdet lagras som `intValue` så att `Mod` kan räkna med heltal. |
| `90001` | `SeedInstance` | CRC32 av spawnablens `instanceId`. Gäller bara spawnables. |
| `90010` | `IsOwner` | `1` om spelaren som ser innehållet äger avataren eller spawnablen. |

:::note[Coming in public-nightly]
Sedan bygge 27128313 (2026-12-03) kan ytterligare nio källor läsa ägarens spelarfärger som kanalvärden från `0` till `1`. Källorna är `OwnerPrimaryColorR`, `G` och `B` (`90100` till `90102`), `OwnerSecondaryColorR`, `G` och `B` (`90103` till `90105`) samt `OwnerEmissionColorR`, `G` och `B` (`90106` till `90108`). Ägaren hämtas från avatarens `PlayerDescriptor.ownerId` (lokalt `ownerId` om det saknas) eller från spawnablens `ownerId`. Emissionsfärgen är den primära färgen om ägaren har valt att använda den för emission, annars den sekundära färgen. För en `World`-referens förblir värdena `0`. Om ägaren inte är i instansen används ChilloutVR:s standardfärger.
:::

## Operationer

| ID | Läge | Effekt |
|----|------|--------|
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (heltalsberäkning för frövärden) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begränsar värdet och räknar sedan om det med alla fyra `staticValue*`-operanderna. |
