---
title: "Parameterstrømme"
description: "Oversigt over alle værdier af CVRParameterStreamEntry.Type. De angiver, hvilke datakilder CVRParameterStream kan sende til en Animator-parameter, en variabelbuffer, en brugerdefineret float-værdi eller en avatars Animator under kørsel."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Med en `CVRParameterStream`-komponent kan du bruge data fra spillet i dit indhold, f.eks. klokkeslæt, headsettets status, ping, hastighed eller liv. Hver post læser fra én af kilderne nedenfor og skriver resultatet til en Animator-parameter, en `CVRVariableBuffer`, en brugerdefineret float-værdi på en spawnable eller en parameter i en avatars Animator. Tabellerne viser alle værdier i enumtypen `CVRParameterStreamEntry.Type` med deres numeriske id'er. Unity serialiserer disse id'er, så der er huller i nummerrækken.

## Sådan virker en post i en parameterstrøm

Hver post har følgende felter.

| Felt | Formål |
|-------|---------|
| `type` | Den datakilde, der skal læses fra. Se tabellerne nedenfor. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` eller `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` osv. |
| `staticValue` (og op til `staticValue4`) | Operander til addition, multiplikation, sammenligning, afgrænsning eller omskalering. |
| `parameterName`, `target` | Hvor resultatet skrives hen. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` kører ved hver Unity-opdatering (eller ved hver langsom opdatering for mål af typen `VariableBuffer`). Metoden læser kilden ind i en lokal `value` (eller `intValue` for kilder, der leverer seedværdier), udfører den valgte operation og skriver resultatet.

Målene virker forskelligt. `AvatarAnimator` skriver kun, når parameterstrømmen tilhører den lokale spillers egen avatar. Det sker via `PlayerSetup.ChangeAnimatorParam`, som springer kerneparametre over og sørger for, at synkroniserede parametre når frem til andre spillere (se [Sådan sættes parametre](/avatars/parameter-setters/)). `Animator` skriver direkte til en `Animator` i Unity, og `CustomFloat` skriver en værdi i spawnablens `syncValues`.

## Oversigt over datakilder

### Tid

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `0` | `TimeSeconds` | Lokalt klokkeslæt i sekunder siden midnat. |
| `10` | `TimeSecondsUtc` | UTC-klokkeslæt i sekunder siden midnat. |
| `11` | `DateTimeSecondsUtc` | Sekunder siden 1970-01-01 UTC, som ved Unix-tid. |

### Headset, vinduesfokus og zoom

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` i VR, `0` i skrivebordstilstand. |
| `30` | `HeadsetOnHead` | `1`, mens nærhedssensoren registrerer, at du har headsettet på. |
| `31` | `GameFocused` | `1`, mens spilvinduet har fokus. |
| `40` | `ZoomFactor` | Den aktuelle zoomfaktor, f.eks. for et sigte. |
| `50` | `ZoomFactorCurve` | Variant af `ZoomFactor`, hvor værdien følger en kurve. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` i sekunder. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` i sekunder. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted`, mens du er AFK, ellers `0`. |

### Øjne og visemer

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` for venstre øje. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Samme værdier for højre øje. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarens højde og orientering

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `400` | `AvatarHeight` | Avatarens automatisk kalibrerede højde. |
| `401` | `AvatarUpright` | Prikproduktet af avatarens opadgående vektor og verdens opadgående vektor. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Den lokale spillers tilstand

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Hvor stor en del af verdenen der er downloadet under indlæsning (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (du tæller selv med). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Sekunder, siden du kom ind i sessionens første verden eller i den nuværende verden. |
| `210` | `LocalPlayerMuted` | Om mikrofonen er slået fra. Værdien tager højde for afspilning af tekst til tale. |
| `220` | `LocalPlayerHudEnabled` | Indstillingen `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Værdi fra enumtypen `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Trigger, greb og objekter i hånden

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (venstre værdi kun i VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (venstre værdi kun i VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, hvis du holder et objekt i den pågældende hånd. |

### Transform

Disse kilder læser transformen for det GameObject, du har valgt i `target`.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Position i verdenskoordinater. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Euler-vinkler i verdenskoordinater. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Lokal position. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Lokale Euler-vinkler. |

### Væskevolumen

Med en reference til `Avatar` læser kilderne fra `BetterBetterCharacterController`. Med en reference til `Spawnable` læser de fra den tilknyttede `FluidInfluencer`.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1`, hvis avataren er nede i væsken til skuldrene, eller hvis objektet med FluidInfluencer er i væsken. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Antal sekunder siden hændelsen, der udløses ved kontakt med væsken. |
| `603` | `FluidVolumeTimeSinceExit` | Antal sekunder siden hændelsen, der udløses, når objektet forlader væsken. |

### Input

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Input til køretøjer. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Rå værdier fra `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Råt akseinput til at se sig omkring. |
| `1120` | `InputJump` | `1`, mens du holder hoppeknappen nede. |

### Instans

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Værdi fra enumtypen `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1`, hvis instansen er privat. |
| `1402` | `IsPublicInstance` | `1`, hvis instansen ikke er privat. |
| `1403` | `IsGroupInstance` | `1`, hvis det er en gruppeinstans. |

### Rigidbody

Disse kilder læser fra den Rigidbody, der er bundet i `stream.rigidBody`.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Hastighedskomponenter i verdenskoordinater. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Hastighed i lokale koordinater (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Accelerationskomponenter i verdenskoordinater. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Acceleration i lokale koordinater. |

### Hjulcontrollere

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, hvis mindst ét hjul rører underlaget. |
| `1720` | `WheelControllerGrounded` | Om det enkelte hjul rører underlaget. |
| `1721` | `WheelControllerRPM` | Omdrejninger pr. minut for det enkelte hjul. |

### Kamp

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) eller `objectHealth.currentHealth` (spawnable). |
| `1801` | `CurrentArmor` | Den aktuelle rustningsværdi, læst på samme måde som liv. |
| `1802` | `CurrentShield` | Den aktuelle skjoldværdi, læst på samme måde som liv. |

### NavMesh-agent

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, hvis `hasPath` er sand. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, hvis agenten befinder sig på en OffMesh Link-forbindelse. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typen på den aktive forbindelse, hvis den er gyldig. |

### Øvrige kilder

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Om den enkelte fod rører underlaget, via `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabile seedværdier og ejerskab

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 af ejerens bruger-id. For en anden spillers avatar bruges `PlayerDescriptor.ownerId`, for din egen bruges det lokale `ownerId`, og for en spawnable bruges dens `ownerId`. Resultatet gemmes som `intValue`, så `Mod` regner med heltal. |
| `90001` | `SeedInstance` | CRC32 af spawnablens `instanceId`. Gælder kun spawnables. |
| `90010` | `IsOwner` | `1`, hvis den spiller, der ser indholdet, selv ejer avataren eller spawnablen. |

:::note[Coming in public-nightly]
Fra build 27128313 (2026-12-03) læser ni nye kilder ejerens spillerfarver som kanalværdier fra `0` til `1`. Det er `OwnerPrimaryColorR`, `G` og `B` (`90100` til `90102`), `OwnerSecondaryColorR`, `G` og `B` (`90103` til `90105`) samt `OwnerEmissionColorR`, `G` og `B` (`90106` til `90108`). Ejeren findes via avatarens `PlayerDescriptor.ownerId` (det lokale `ownerId`, hvis der ikke er angivet en ejer) eller spawnablens `ownerId`. Emissionsfarven er den primære farve, hvis ejeren har valgt at bruge den til emission, ellers er det den sekundære farve. Med en reference til `World` bliver disse kilder stående på `0`. Hvis ejeren ikke er i instansen, bruger kilderne ChilloutVRs standardfarver.
:::

## Måder at anvende værdien på

| ID | Tilstand | Effekt |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (regner med heltal for seedværdier) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Afgrænser først værdien og omskalerer den derefter med alle fire `staticValue*`-operander. |
