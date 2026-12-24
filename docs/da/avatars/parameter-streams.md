---
title: "Parameterstrømme"
description: "Oversigt over alle datakilder i CVRParameterStreamEntry.Type, som CVR Parameter Stream under kørsel kan føre videre til en Animator-parameter, en variabelbuffer, en brugerdefineret float-værdi eller en parameter i en avatars Animator."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

Med `CVRParameterStream` kan dit indhold reagere på data fra spillet, f.eks. klokkeslæt, headsettets tilstand, ping, hastighed eller livspoint. Hver post læser én af kilderne nedenfor og skriver resultatet til en Animator-parameter, en `CVRVariableBuffer`, en brugerdefineret float-værdi på en prop eller en parameter i en avatars Animator. Tabellerne dækker alle værdier i enumtypen `CVRParameterStreamEntry.Type` og viser deres numeriske id'er. Det er disse id'er, Unity serialiserer, og derfor er de ikke fortløbende.

## Felter og opdatering af poster [#how-a-stream-entry-works]

Tabellen beskriver felterne i hver post.

| Felt | Formål |
|-------|---------|
| `type` | Datakilden, som posten læser fra. Se oversigten nedenfor. |
| `targetType` | Målet kan være af typen `Animator`, `VariableBuffer`, `AvatarAnimator` eller `CustomFloat`. |
| `applicationType` | Operationen, f.eks. `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap` eller `CompareEquals`. |
| `staticValue` (og op til `staticValue4`) | De værdier, der indgår i addition, multiplikation, sammenligning, afgrænsning eller omskalering. |
| `parameterName`, `target` | Navnet på parameteren og målet, som posten skriver resultatet til. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` kører ved hver opdatering i Unity, bortset fra mål af typen `VariableBuffer`, som kun behandles ved hver langsom opdatering. Metoden gemmer først værdien fra kilden i den lokale variabel `value` (eller `intValue`, hvis kilden leverer en seedværdi) og udfører derefter den valgte operation, før den skriver resultatet.

Med målet `AvatarAnimator` skriver spillet kun værdien, når parameterstrømmen hører til den lokale spillers egen avatar. Skrivningen går via `PlayerSetup.ChangeAnimatorParam`, så spillet springer kerneparametrene over og sender synkroniserede parametre til de andre spillere (se [Ændring af avatarparametre](/avatars/parameter-setters/)). Med `Animator` skriver spillet direkte til en `Animator` i Unity, mens `CustomFloat` skriver til en værdi i proppens `syncValues`.

## Datakilder [#source-catalogue]

### Klokkeslæt og tid [#time]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `0` | `TimeSeconds` | Antal sekunder siden midnat efter lokal tid. |
| `10` | `TimeSecondsUtc` | Antal sekunder siden midnat efter UTC. |
| `11` | `DateTimeSecondsUtc` | Tid siden 1. januar 1970 kl. 00.00 UTC, målt i sekunder som i Unix-tid. |

### Headset, vinduesfokus og zoom [#headset-focus-zoom]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` i VR-tilstand og `0` i skrivebordstilstand. |
| `30` | `HeadsetOnHead` | `1`, så længe headsettets nærhedssensor registrerer, at spilleren har det på. |
| `31` | `GameFocused` | `1`, så længe spilvinduet har fokus. |
| `40` | `ZoomFactor` | Den aktuelle zoomfaktor, f.eks. for et sigte. |
| `50` | `ZoomFactorCurve` | Værdien fra `ZoomFactor` efter omregning med en kurve. |
| `130` | `TimeSinceHeadsetRemoved` | Tid i sekunder beregnet som `Time.time - HeadsetLastOnHead`. |
| `131` | `TimeSinceGameUnfocused` | Tid i sekunder beregnet som `Time.time - LastFocusChangeTime`. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted`, så længe spilleren er AFK, og ellers `0`. |

### Øjenbevægelser og visemer [#vision-eye--viseme]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | Det venstre øjes værdier for `EyeAngleInOut` / `EyeAngleDownUp`. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Det højre øjes værdier for de samme vinkler. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarens højde og orientering [#avatar-metrics]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `400` | `AvatarHeight` | Avatarens højde som beregnet ved den automatiske kalibrering. |
| `401` | `AvatarUpright` | Prikproduktet af de to vektorer, der peger opad i henholdsvis avatarens og verdenens koordinatsystem. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Den lokale spillers tilstand [#local-player-state]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Den andel af verdenen, som klienten har hentet under indlæsningen (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (inklusive den lokale spiller). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Tid i sekunder, siden den lokale spiller kom ind i henholdsvis sessionens første verden og den aktuelle verden. |
| `210` | `LocalPlayerMuted` | Angiver, om mikrofonen er slået fra, og tager højde for, om der afspilles tekst til tale. |
| `220` | `LocalPlayerHudEnabled` | Værdien af indstillingen `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Controllerens type som en værdi fra enumtypen `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Aftrækkere, greb og objekter i hånden [#trigger-grip-grabbed-object]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue`. Værdien for venstre hånd er kun tilgængelig i VR. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue`. Værdien for venstre hånd er kun tilgængelig i VR. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, når spilleren har fat i et objekt med den pågældende hånd. |

### Transform [#transform]

Kilderne læser transformen for det GameObject, der er angivet i `target`.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Objektets position i verdenskoordinater. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Objektets rotation som Euler-vinkler i verdenskoordinater. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Objektets position i lokale koordinater. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Objektets rotation som Euler-vinkler i lokale koordinater. |

### Væskevolumen [#fluid-volume]

Med en `Avatar`-reference læser kilderne fra `BetterBetterCharacterController`, mens de med en `Spawnable`-reference læser fra den tilknyttede `FluidInfluencer`.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1`, når avataren er nedsænket til skuldrene, eller når objektet med FluidInfluencer befinder sig i væsken. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Tid i sekunder, siden avataren eller objektet udløste hændelsen ved at komme ind i væsken. |
| `603` | `FluidVolumeTimeSinceExit` | Tid i sekunder, siden avataren eller objektet udløste hændelsen ved at forlade væsken. |

### Input [#input]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Input til styring af et køretøj. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | De ubehandlede akseværdier fra `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Den ubehandlede værdi på den pågældende akse for blikretningen. |
| `1120` | `InputJump` | `1`, så længe hoppeknappen holdes nede. |

### Instansens adgangstype [#instance]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Instansens adgangstype som en værdi fra enumtypen `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` for en privat instans. |
| `1402` | `IsPublicInstance` | `1` for enhver instans, der ikke er privat. |
| `1403` | `IsGroupInstance` | `1` for en gruppeinstans. |

### Rigidbody [#rigidbody]

Kilderne læser fra den Rigidbody-komponent, der er angivet i `stream.rigidBody`.

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Hastighedsvektorens komponenter i verdenskoordinater. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Hastighedsvektorens komponenter i lokale koordinater (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Accelerationsvektorens komponenter i verdenskoordinater. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Accelerationsvektorens komponenter i lokale koordinater. |

### Hjulcontrollere [#wheel-controllers]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, når et eller flere hjul har kontakt med underlaget. |
| `1720` | `WheelControllerGrounded` | Angiver for hvert hjul, om det har kontakt med underlaget. |
| `1721` | `WheelControllerRPM` | Omdrejninger pr. minut målt for hvert hjul. |

### Kamp [#combat]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1800` | `CurrentHealth` | Livspoint fra `CombatSystem.currentHealth` for en avatar eller fra `objectHealth.currentHealth` for en prop. |
| `1801` | `CurrentArmor` | Rustningens aktuelle værdi, som læses efter samme princip som livspoint. |
| `1802` | `CurrentShield` | Skjoldets aktuelle værdi, som læses efter samme princip som livspoint. |

### NavMesh-agent [#navmesh-agent]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, når `hasPath` er sand. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, når agenten er på en forbindelse uden for NavMesh. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Den aktive forbindelses type, hvis forbindelsen er gyldig. |

### Øvrige kilder [#misc]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Aflæser med `CVRLeg.IsFootOnGround()`, om den enkelte fod har kontakt med underlaget. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stabile seedværdier og ejerskab [#stable-seeds--ownership]

| ID | Kilde | Beskrivelse |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 beregnet ud fra ejerens bruger-id. For en anden spillers avatar læses id'et fra `PlayerDescriptor.ownerId`, for den lokale spillers egen avatar bruges det lokale `ownerId`, og for en prop bruges dens `ownerId`. Resultatet gemmes i `intValue`, så `Mod` kan regne med heltal. |
| `90001` | `SeedInstance` | Kun for props. CRC32 beregnet ud fra proppens `instanceId`. |
| `90010` | `IsOwner` | `1`, når den spiller, der ser avataren eller proppen, også ejer den. |

### Ejerens spillerfarver [#owner-player-colors]

Disse ni kilder læser ejerens spillerfarver som kanalværdier fra `0` til `1`. Ejerens id kommer fra avatarens `PlayerDescriptor.ownerId` (eller den lokale `ownerId`, hvis avataren ikke har et ejer-id) eller proppens `ownerId`. For en reference af typen `World` leverer kilderne altid `0`. Hvis ejeren ikke er i instansen, leverer de ChilloutVRs standardfarver.

| Id | Kilde | Beskrivelse |
|----|--------|-------------|
| `90100` til `90102` | `OwnerPrimaryColorR`, `G`, `B` | Primærfarvens kanaler. |
| `90103` til `90105` | `OwnerSecondaryColorR`, `G`, `B` | Sekundærfarvens kanaler. |
| `90106` til `90108` | `OwnerEmissionColorR`, `G`, `B` | Kanalerne for lysudsendelse. Kilden bruger ejerens primærfarve, hvis ejeren har valgt den til lysudsendelse, og ellers sekundærfarven. |

## Operationer på kildeværdien [#application-modes]

| ID | Operation | Virkning |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (med heltalsberegning for seedværdier) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Afgrænser værdien og omskalerer derefter resultatet. Der indgår i alt fire `staticValue*`-operander. |
