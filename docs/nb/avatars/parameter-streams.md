---
title: "Parameterstrømmer"
description: "Alle datakildene i CVRParameterStreamEntry.Type som CVRParameterStream kan bruke til å skrive til en Animator-parameter, en variabelbuffer, et egendefinert flyttall eller avatarens Animator i kjøremiljøet."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

En `CVRParameterStream` gir innholdet ditt tilgang til spilldata som klokkeslett, status for VR-hodesettet, ping, hastighet og helse. Hver oppføring leser fra én av kildene nedenfor og skriver resultatet til en Animator-parameter, en `CVRVariableBuffer`, et egendefinert flyttall på et objekt som kan settes ut, eller en parameter på avatarens Animator. Tabellene viser alle verdiene i enumen `CVRParameterStreamEntry.Type` med tilhørende tall-ID-er. Unity serialiserer disse ID-ene, og derfor er det hull i nummereringen.

## Slik fungerer en oppføring

Hver oppføring har disse feltene.

| Felt | Formål |
| --- | --- |
| `type` | Datakilden som skal leses. Se tabellene nedenfor. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` eller `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` og så videre. |
| `staticValue` (opptil `staticValue4`) | Operander for addisjon, multiplikasjon, sammenligning, begrensning og omregning. |
| `parameterName`, `target` | Målet verdien skrives til. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` kjører ved hver Unity-oppdatering, eller med lengre intervaller for `VariableBuffer`-mål. Metoden leser kilden inn i den lokale variabelen `value` (eller `intValue` for frøverdier), bruker den valgte operasjonen og skriver resultatet.

Målet avgjør hvordan verdien skrives. `AvatarAnimator` skriver bare når strømmen hører til den lokale spillerens egen avatar. Den bruker `PlayerSetup.ChangeAnimatorParam`, som hopper over kjerneparametere og sender synkroniserte parametere videre til andre spillere (se [Parametersettere](/avatars/parameter-setters/)). `Animator` skriver direkte til en `Animator` i Unity, og `CustomFloat` skriver en verdi i `syncValues` på objektet som kan settes ut.

## Datakilder

### Tid

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `0` | `TimeSeconds` | Lokalt klokkeslett i sekunder siden midnatt. |
| `10` | `TimeSecondsUtc` | UTC-klokkeslett i sekunder siden midnatt. |
| `11` | `DateTimeSecondsUtc` | Sekunder siden 1970-01-01 i UTC (Unix-tid). |

### VR-hodesett, vindusfokus og zoom

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `20` | `DeviceMode` | `1` i VR, `0` i skrivebordsmodus. |
| `30` | `HeadsetOnHead` | `1` mens nærhetssensoren er aktiv. |
| `31` | `GameFocused` | `1` mens spillvinduet har fokus. |
| `40` | `ZoomFactor` | Gjeldende zoomfaktor, inkludert zoom ved sikting. |
| `50` | `ZoomFactorCurve` | Varianten av `ZoomFactor` som er justert med en kurve. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` i sekunder. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` i sekunder. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` mens du er AFK, ellers `0`. |

### Øyne og visemer

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` for venstre øye. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Tilsvarende for høyre øye. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarmålinger

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `400` | `AvatarHeight` | Avatarens automatisk kalibrerte høyde. |
| `401` | `AvatarUpright` | Skalarproduktet av avatarens oppvektor og oppvektoren i verdenskoordinater. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Den lokale spillerens tilstand

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `150` | `LocalWorldDownloadPercentage` | Andelen som er lastet ned under innlasting (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (deg selv medregnet). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Sekunder siden du gikk inn i den første verdenen i økten, eller siden du gikk inn i den gjeldende verdenen. |
| `210` | `LocalPlayerMuted` | Om mikrofonen er dempet. Tar hensyn til om tekst til tale spilles av. |
| `220` | `LocalPlayerHudEnabled` | Innstillingen `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Verdi fra enumen `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Avtrekker, grep og objektet du holder

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (venstre verdi bare i VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (venstre verdi bare i VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` hvis du holder et objekt i den aktuelle hånden. |

### Transform

Disse kildene leser Transform på GameObject som er angitt i `target`.

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posisjon i verdenskoordinater. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Euler-vinkler i verdenskoordinater. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Posisjon i lokale koordinater. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Euler-vinkler i lokale koordinater. |

### Væskevolum

Med en `Avatar`-referanse leser disse kildene fra `BetterBetterCharacterController`. Med en `Spawnable`-referanse leser de fra den tilknyttede `FluidInfluencer`.

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `600` | `FluidVolumeSubmerged` | `1` hvis avataren er nede i væsken til skuldrene, eller hvis FluidInfluencer er i væsken. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Sekunder siden hendelsen som utløses ved inngang i væsken. |
| `603` | `FluidVolumeTimeSinceExit` | Sekunder siden hendelsen som utløses ved utgang av væsken. |

### Inndata

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Inndata for kjøretøy. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Råverdiene `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Råverdi for aksen som styrer blikkretningen. |
| `1120` | `InputJump` | `1` mens du holder inne hoppeknappen. |

### Instans

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1400` | `CurrentInstanceType` | Verdi fra enumen `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` hvis instansen er privat. |
| `1402` | `IsPublicInstance` | `1` hvis instansen ikke er privat. |
| `1403` | `IsGroupInstance` | `1` hvis det er en gruppeinstans. |

### Rigidbody

Disse kildene leser fra Rigidbody-komponenten som er angitt i `stream.rigidBody`.

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Hastighetskomponenter i verdenskoordinater. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Hastighet i lokale koordinater (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Akselerasjonskomponenter i verdenskoordinater. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Akselerasjon i lokale koordinater. |

### Hjulstyring

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` hvis minst ett hjul har bakkekontakt. |
| `1720` | `WheelControllerGrounded` | Om det enkelte hjulet har bakkekontakt. |
| `1721` | `WheelControllerRPM` | Omdreininger per minutt for det enkelte hjulet. |

### Kamp

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) eller `objectHealth.currentHealth` (objekt som kan settes ut). |
| `1801` | `CurrentArmor` | Samme oppsett, men for rustning. |
| `1802` | `CurrentShield` | Samme oppsett, men for skjold. |

### NavMesh Agent

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` hvis `hasPath` er sann. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` mens agenten er på en Off-Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typen til den aktive forbindelsen, hvis den er gyldig. |

### Diverse

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `2000` | `LegIsOnGround` | Bakkekontakt for hver fot, hentet med `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabile frøverdier og eierskap

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `90000` | `SeedOwner` | CRC32 av eierens bruker-ID. For en avatar på en annen klient brukes `PlayerDescriptor.ownerId`, ellers den lokale `ownerId`. For et objekt som kan settes ut, brukes objektets `ownerId`. Verdien lagres som `intValue`, slik at `Mod` regner med heltall. |
| `90001` | `SeedInstance` | CRC32 av `instanceId` for objektet som kan settes ut. Gjelder bare slike objekter. |
| `90010` | `IsOwner` | `1` hvis spilleren på denne klienten eier avataren eller objektet som kan settes ut. |

:::note[Coming in public-nightly]
Fra og med bygg 27128313 (2026-12-03) leser ni nye kilder eierens spillerfarger som kanalverdier fra `0` til `1`. Kildene er `OwnerPrimaryColorR`, `G` og `B` (`90100` til `90102`), `OwnerSecondaryColorR`, `G` og `B` (`90103` til `90105`) og `OwnerEmissionColorR`, `G` og `B` (`90106` til `90108`). For avatarer finner spillet eieren via `PlayerDescriptor.ownerId`, eller via den lokale `ownerId` hvis avataren ikke har noen eier-ID. For objekter som kan settes ut, brukes objektets `ownerId`. Glødefargen er primærfargen hvis eieren har valgt det, ellers brukes sekundærfargen. Med en `World`-referanse forblir verdiene `0`. Hvis eieren ikke er i instansen, brukes standardfargene i ChilloutVR.
:::

## Operasjoner

| ID | Operasjon | Virkning |
| --- | --- | --- |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (bruker heltall for frøverdier) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begrenser først verdien og regner den deretter om med alle fire `staticValue*`-operandene. |
