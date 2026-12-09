---
title: "Parameterströmmar"
description: "Alla datakällor i CVRParameterStreamEntry.Type för komponenten CVRParameterStream, som vid körning kan skriva speldata till en Animator-parameter, en variabelbuffert, ett eget flyttalsvärde eller en parameter i avatarens Animator."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

Komponenten `CVRParameterStream` gör speldata som klockslag, headsetets status, ping, hastighet och hälsa tillgängliga för innehållet. Varje post hämtar ett värde från en av källorna nedan och skriver resultatet till en Animator-parameter, en `CVRVariableBuffer`, ett eget flyttalsvärde på en prop eller en parameter i avatarens Animator. Tabellerna visar varje värde i uppräkningstypen `CVRParameterStreamEntry.Type` tillsammans med dess numeriska ID. Unity serialiserar dessa ID:n, vilket förklarar luckorna i nummerserien.

## Parameterströmmens poster [#how-a-stream-entry-works]

Fälten i varje post anger varifrån värdet hämtas, hur det bearbetas och vart resultatet skrivs.

| Fält | Funktion |
|-------|---------|
| `type` | Datakälla för posten (se tabellerna nedan). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` eller `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` med flera. |
| `staticValue` (upp till `staticValue4`) | Operander som används vid addition, multiplikation, jämförelse, begränsning och omräkning mellan intervall. |
| `parameterName`, `target` | Mål för skrivningen. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` körs vid varje uppdatering i Unity, eller vid varje långsam uppdatering om målet är `VariableBuffer`. Metoden läser in källans värde i en lokal variabel, `value` (eller `intValue` för frövärden), och skriver resultatet efter att ha utfört den valda operationen.

Med målet `AvatarAnimator` sker skrivningen bara om strömmen hör till den lokala spelarens egen avatar. Skrivningen går via `PlayerSetup.ChangeAnimatorParam`, som hoppar över kärnparametrarna och ser till att synkroniserade parametrar når andra spelare (se [Skrivning till parametrar](/avatars/parameter-setters/)). Med målet `Animator` skriver strömmen direkt till Unity-komponenten `Animator`, medan `CustomFloat` anger att värdet ska skrivas till propens `syncValues`.

## Datakällor [#source-catalogue]

### Klockslag och tidsstämplar [#time]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `0` | `TimeSeconds` | Lokalt klockslag, i sekunder sedan midnatt. |
| `10` | `TimeSecondsUtc` | Klockslag i UTC, i sekunder sedan midnatt. |
| `11` | `DateTimeSecondsUtc` | Antal sekunder sedan 1970-01-01 i UTC (Unix-tid). |

### Headset, fönsterfokus och zoom [#headset-focus-zoom]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` i VR-läge, `0` i skrivbordsläge. |
| `30` | `HeadsetOnHead` | `1` så länge närhetssensorn ger utslag. |
| `31` | `GameFocused` | `1` så länge spelfönstret har fokus. |
| `40` | `ZoomFactor` | Aktuell zoomfaktor i siktet eller vyn. |
| `50` | `ZoomFactorCurve` | Värdet i `ZoomFactor` bearbetat med en kurva. |
| `130` | `TimeSinceHeadsetRemoved` | Antal sekunder enligt `Time.time - HeadsetLastOnHead`. |
| `131` | `TimeSinceGameUnfocused` | Antal sekunder enligt `Time.time - LastFocusChangeTime`. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` så länge spelaren är AFK, annars `0`. |

### Ögonrörelser, blinkningar och visem [#vision-eye--viseme]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` för vänster öga. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Vinklarna för höger öga i samma ordning som för vänster. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarens höjd och orientering [#avatar-metrics]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `400` | `AvatarHeight` | Avatarens höjd enligt den automatiska kalibreringen. |
| `401` | `AvatarUpright` | Skalärprodukten av de vektorer som pekar uppåt för avataren respektive världen. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Den lokala spelarens tillstånd [#local-player-state]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Andel som har laddats ned (`0..1`) medan världen läses in. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (inklusive den lokala spelaren). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Antal sekunder sedan den lokala spelaren gick in i sessionens första värld respektive den aktuella världen. |
| `210` | `LocalPlayerMuted` | Anger om mikrofonen är avstängd och tar hänsyn till om talsyntes pågår. |
| `220` | `LocalPlayerHudEnabled` | Inställningen `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Värde ur uppräkningstypen `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Avtryckare, grepp och greppade objekt [#trigger-grip-grabbed-object]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (värdet för vänster hand gäller bara i VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (värdet för vänster hand gäller bara i VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` om spelaren håller i ett objekt med respektive hand. |

### Transform [#transform]

Värdena hämtas från komponenten Transform på det GameObject som anges i `target`.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Position i världskoordinater. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Eulervinklar i världskoordinater. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Position i lokala koordinater. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Eulervinklar i lokala koordinater. |

### Vätskevolym [#fluid-volume]

Om referensen är av typen `Avatar` hämtas värdena från `BetterBetterCharacterController`. Med typen `Spawnable` hämtas de från den kopplade komponenten `FluidInfluencer`.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` när avataren är nedsänkt till axlarna eller, för en prop, när dess kopplade FluidInfluencer befinner sig i vätskan. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Sekunder sedan inträdet i vätskevolymen utlöste en händelse. |
| `603` | `FluidVolumeTimeSinceExit` | Sekunder sedan utträdet ur vätskevolymen utlöste en händelse. |

### Insignaler [#input]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Insignaler för fordonsstyrning. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Obearbetade värden från `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Obearbetat värde längs respektive blickaxel. |
| `1120` | `InputJump` | `1` medan hoppknappen hålls nedtryckt. |

### Instanstyp [#instance]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Värde ur uppräkningstypen `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` om instansen är privat. |
| `1402` | `IsPublicInstance` | `1` om instansen inte är privat. |
| `1403` | `IsGroupInstance` | `1` om instansen är en gruppinstans. |

### Rigidbody [#rigidbody]

Värdena hämtas från komponenten Rigidbody som är kopplad till `stream.rigidBody`.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Hastighetskomponenter i världskoordinater. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Hastighet i lokala koordinater (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Accelerationskomponenter i världskoordinater. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Acceleration i lokala koordinater. |

### Hjulstyrning [#wheel-controllers]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` om minst ett hjul har markkontakt. |
| `1720` | `WheelControllerGrounded` | Anger om ett visst hjul har markkontakt. |
| `1721` | `WheelControllerRPM` | Antal varv per minut för respektive hjul. |

### Strid [#combat]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` för en avatar eller `objectHealth.currentHealth` för en prop. |
| `1801` | `CurrentArmor` | Aktuellt rustningsvärde, från samma typ av källa som hälsan. |
| `1802` | `CurrentShield` | Aktuellt sköldvärde, från samma typ av källa som hälsan. |

### NavMesh Agent [#navmesh-agent]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` om `hasPath` är sant. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` medan agenten befinner sig på en Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Den aktiva länkens typ om länken är giltig. |

### Övrigt [#misc]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Anger för respektive fot om den har markkontakt enligt `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabila frövärden och ägare [#stable-seeds--ownership]

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 av ägarens användar-ID. För en annan spelares avatar hämtas ID:t från `PlayerDescriptor.ownerId`, för den lokala spelarens avatar används lokalt `ownerId` och för en prop används propens `ownerId`. Värdet lagras som `intValue` så att operationen `Mod` räknar med heltal. |
| `90001` | `SeedInstance` | CRC32 beräknat på propens `instanceId`. Källan gäller bara props. |
| `90010` | `IsOwner` | `1` om avataren eller propen ägs av spelaren som ser den. |

### Ägarens spelarfärger [#owner-player-colors]

De nio källorna läser ägarens spelarfärger som kanalvärden från `0` till `1`. Ägaren identifieras med avatarens `PlayerDescriptor.ownerId` (lokalt `ownerId` om det saknas) eller med propens `ownerId`. För en referens av typen `World` förblir värdena `0`. Om ägaren saknas i instansen används ChilloutVR:s standardfärger.

| ID | Källa | Beskrivning |
|----|--------|-------------|
| `90100` till `90102` | `OwnerPrimaryColorR`, `G`, `B` | Primärfärgens kanaler. |
| `90103` till `90105` | `OwnerSecondaryColorR`, `G`, `B` | Sekundärfärgens kanaler. |
| `90106` till `90108` | `OwnerEmissionColorR`, `G`, `B` | Emissionsfärgens kanaler. Primärfärgen används om ägaren har valt den för emission, annars används sekundärfärgen. |

## Operationer [#application-modes]

| ID | Operation | Effekt |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (frövärden beräknas med heltal) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begränsar först värdet och räknar sedan om det till målintervallet. Operationen använder alla fyra `staticValue*`-operanderna. |
