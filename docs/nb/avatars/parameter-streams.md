---
title: "Parameterstrømmer"
description: "Oversikt over alle datakildene i CVRParameterStreamEntry.Type. Under kjøring kan CVRParameterStream skrive verdier fra disse kildene til en Animator-parameter, en variabelbuffer, et egendefinert flyttall på en prop eller en parameter i avatarens Animator."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

En `CVRParameterStream` leser spilldata som klokkeslett, status for VR-hodesettet, ping, hastighet og helse. Hver oppføring henter en verdi fra én av kildene nedenfor og skriver resultatet til en Animator-parameter, en `CVRVariableBuffer`, et egendefinert flyttall på en prop eller en parameter i avatarens Animator. Tabellene viser hele enumen `CVRParameterStreamEntry.Type` med tilhørende tall-ID-er. Det er hull i nummereringen fordi Unity serialiserer ID-ene.

## Oppsett og virkemåte for en oppføring [#how-a-stream-entry-works]

Feltene i en oppføring angir hvilken kilde som leses, hvordan verdien behandles, og hvor resultatet skrives.

| Felt | Formål |
| --- | --- |
| `type` | Datakilden oppføringen leser fra, som angitt i tabellene nedenfor. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` eller `CustomFloat`. |
| `applicationType` | Operasjonen som brukes på verdien, for eksempel `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap` og `CompareEquals`. |
| `staticValue` (opptil `staticValue4`) | Operander for å legge til, multiplisere, sammenligne, begrense eller regne om verdien. |
| `parameterName`, `target` | Feltene som angir hvor resultatet skal skrives. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` kjører ved hver Unity-oppdatering. Med `VariableBuffer` som mål kjører metoden bare ved hver av de sjeldnere oppdateringene. Den leser verdien fra kilden inn i den lokale variabelen `value` (eller `intValue` for frøverdier), utfører den valgte operasjonen og skriver resultatet.

Måltypen avgjør hvor og hvordan strømmen skriver resultatet. Med `AvatarAnimator` skriver strømmen bare hvis den hører til den lokale spillerens avatar, og da via `PlayerSetup.ChangeAnimatorParam`. Spillet hopper dermed over kjerneparameterne og sender synkroniserte parametere videre til andre spillere (se [Parametersettere](/avatars/parameter-setters/)). Med `Animator` skriver strømmen direkte til en `Animator`-komponent i Unity, mens den med `CustomFloat` skriver verdien i proppens `syncValues`.

## Datakilder [#source-catalogue]

### Tid [#time]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `0` | `TimeSeconds` | Lokalt klokkeslett, målt i sekunder siden midnatt. |
| `10` | `TimeSecondsUtc` | Klokkeslett i UTC, målt i sekunder siden midnatt. |
| `11` | `DateTimeSecondsUtc` | Unix-tid, i sekunder siden 1970-01-01 UTC. |

### VR-hodesett, vindusfokus og zoom [#headset-focus-zoom]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `20` | `DeviceMode` | `1` i VR-modus og `0` i skrivebordsmodus. |
| `30` | `HeadsetOnHead` | `1` så lenge nærhetssensoren er aktivert. |
| `31` | `GameFocused` | `1` når spillvinduet har fokus. |
| `40` | `ZoomFactor` | Gjeldende zoomfaktor, også ved bruk av sikte. |
| `50` | `ZoomFactorCurve` | `ZoomFactor` justert etter en kurve. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` i sekunder. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` i sekunder. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` når spilleren har AFK-status, ellers `0`. |

### Øyebevegelser, blunking og visemer [#vision-eye--viseme]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` for venstre øye. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | De tilsvarende vinklene for høyre øye. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarens høyde, orientering og innlasting [#avatar-metrics]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `400` | `AvatarHeight` | Avatarens høyde etter automatisk kalibrering. |
| `401` | `AvatarUpright` | Skalarproduktet av avatarens oppvektor og verdenens oppvektor. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Den lokale spillerens tilstand [#local-player-state]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `150` | `LocalWorldDownloadPercentage` | Andelen av verdenen som er lastet ned så langt under innlastingen (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1`, inkludert den lokale spilleren. |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Antall sekunder siden den lokale spilleren gikk inn i henholdsvis øktens første verden og den gjeldende verdenen. |
| `210` | `LocalPlayerMuted` | Om mikrofonen er dempet, med hensyn til om tekst til tale spilles av. |
| `220` | `LocalPlayerHudEnabled` | Innstillingen `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Kontrollertypen for hver hånd som en verdi fra enumen `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Avtrekker, grep og objekter som holdes [#trigger-grip-grabbed-object]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue`. Verdien for venstre hånd gjelder bare i VR. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue`. Verdien for venstre hånd gjelder bare i VR. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` når spilleren holder fast et objekt med den aktuelle hånden. |

### Transform [#transform]

Kildene henter posisjon og rotasjon fra Transform-komponenten på GameObject-et som `target` viser til.

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posisjon i verdenskoordinater. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Euler-vinkler i verdenskoordinater. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Posisjon i lokale koordinater. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Euler-vinkler i lokale koordinater. |

### Væskevolum [#fluid-volume]

Med en `Avatar`-referanse leser kildene fra `BetterBetterCharacterController`, mens de med en `Spawnable`-referanse leser fra den tilknyttede `FluidInfluencer`-komponenten.

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `600` | `FluidVolumeSubmerged` | `1` når avataren er nedsenket til skuldrene eller FluidInfluencer befinner seg i væsken. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Antall sekunder siden hendelsen ved innpassering i væskevolumet. |
| `603` | `FluidVolumeTimeSinceExit` | Antall sekunder siden hendelsen ved utpassering fra væskevolumet. |

### Inndata [#input]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Inndata fra kjøretøykontrollene. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Råverdiene fra `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Råverdi langs aksen for blikkretning. |
| `1120` | `InputJump` | `1` så lenge spilleren holder inne hoppeknappen. |

### Instanstype [#instance]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1400` | `CurrentInstanceType` | Instanstypen som en verdi fra enumen `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` for en privat instans. |
| `1402` | `IsPublicInstance` | `1` så lenge instansen ikke er privat. |
| `1403` | `IsGroupInstance` | `1` for en gruppeinstans. |

### Rigidbody [#rigidbody]

Kildene henter data fra Rigidbody-komponenten som `stream.rigidBody` viser til.

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Hastighet langs hver akse i verdenskoordinater. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Hastighet i lokale koordinater (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Akselerasjon langs hver akse i verdenskoordinater. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Akselerasjon i lokale koordinater. |

### Hjulkontrollere [#wheel-controllers]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` når ett eller flere hjul har bakkekontakt. |
| `1720` | `WheelControllerGrounded` | Bakkekontakt for hvert hjul. |
| `1721` | `WheelControllerRPM` | Omdreininger per minutt for hvert hjul. |

### Kamp [#combat]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1800` | `CurrentHealth` | Henter `CombatSystem.currentHealth` for en avatar eller `objectHealth.currentHealth` for en prop. |
| `1801` | `CurrentArmor` | Gjeldende rustning for avataren eller proppen, hentet fra samme komponent som helse. |
| `1802` | `CurrentShield` | Gjeldende skjold for avataren eller proppen, hentet fra samme komponent som helse. |

### NavMesh Agent [#navmesh-agent]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` når `hasPath` angir at agenten har en rute. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` mens agenten bruker en forbindelse utenom NavMesh. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Typen til den aktive forbindelsen når den er gyldig. |

### Andre datakilder [#misc]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `2000` | `LegIsOnGround` | `CVRLeg.IsFootOnGround()` angir bakkekontakt for hver fot. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabile frøverdier og eierskap [#stable-seeds--ownership]

| ID | Kilde | Beskrivelse |
| --- | --- | --- |
| `90000` | `SeedOwner` | CRC32 av eierens bruker-ID. For en annen spillers avatar leser kilden `PlayerDescriptor.ownerId`, mens den for den lokale avataren leser lokal `ownerId`. For en prop leser kilden proppens `ownerId`. Verdien lagres som `intValue`, slik at `Mod` regner med heltall. |
| `90001` | `SeedInstance` | CRC32 av proppens `instanceId`. Kilden gjelder bare propper. |
| `90010` | `IsOwner` | `1` hvis den lokale spilleren eier avataren eller proppen som vises på klienten. |

### Eierens spillerfarger [#owner-player-colors]

Disse ni kildene leser eierens spillerfarger som kanalverdier fra `0` til `1`. For avatarer finner kildene eieren via `PlayerDescriptor.ownerId` og bruker den lokale verdien `ownerId` hvis eier-ID-en mangler. For propper bruker de proppens `ownerId`. Med en `World`-referanse gir kildene alltid `0`. Hvis eieren er utenfor instansen, gir de standardfargene i ChilloutVR.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `90100` til `90102` | `OwnerPrimaryColorR`, `G`, `B` | Kanalene i primærfargen. |
| `90103` til `90105` | `OwnerSecondaryColorR`, `G`, `B` | Kanalene i sekundærfargen. |
| `90106` til `90108` | `OwnerEmissionColorR`, `G`, `B` | Kanalene i glødefargen. Kilden bruker primærfargen hvis eieren har valgt den som glødefarge, ellers sekundærfargen. |

## Operasjoner [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (heltallsberegning for frøverdier) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Begrenser verdien før den regnes om. Operasjonen bruker alle de fire `staticValue*`-operandene. |
