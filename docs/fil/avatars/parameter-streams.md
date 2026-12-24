---
title: "Mga Parameter Stream"
description: "Kumpletong talaan ng CVRParameterStreamEntry.Type at ng mga source ng data na binabasa ng CVRParameterStream para sa parameter ng Animator, variable buffer, custom float o Animator ng avatar sa runtime."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

Ipinapasa ng component na `CVRParameterStream` sa content ang data mula sa laro, gaya ng oras, estado ng headset, ping, velocity at health. Bawat entry ay kumukuha ng value mula sa isa sa mga source sa ibaba, saka isinusulat ang resulta sa parameter ng Animator, sa `CVRVariableBuffer`, sa custom float ng spawnable o sa parameter ng Animator ng avatar. Nakalista sa mga talahanayan ang lahat ng value ng enum na `CVRParameterStreamEntry.Type`, kasama ang mga numerong ID na sine-serialize ng Unity. Ito ang dahilan ng mga puwang sa pagkakasunod-sunod ng mga ID.

## Mga field at pagproseso ng stream entry [#how-a-stream-entry-works]

Ganito ang gamit ng mga field sa bawat entry.

| Field | Gamit |
|-------|---------|
| `type` | Source ng data na babasahin. Nasa mga talahanayan sa ibaba ang mga pagpipilian. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` o `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` at iba pa. |
| `staticValue` (hanggang `staticValue4`) | Mga operand na ginagamit sa pagdaragdag, pagpaparami, paghahambing, paglimita sa range at pag-remap. |
| `parameterName`, `target` | Destinasyon ng resulta. |

Sa bawat update ng Unity tumatakbo ang `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)`, o sa bawat slow update kung `VariableBuffer` ang target. Inilalagay ng method ang nabasang data sa lokal na `value` (o `intValue` kung seed ang binasa), saka inilalapat ang napiling mode at isinusulat ang resulta.

Sa target na `AvatarAnimator`, nagsusulat lamang ang stream kung nasa sariling avatar ito ng lokal na manlalaro. Sa `PlayerSetup.ChangeAnimatorParam` dumadaan ang pagsulat, kaya nilalaktawan ang mga core parameter at naipapasa sa ibang manlalaro ang mga value ng mga naka-sync na parameter (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/)). Direktang nagsusulat naman ang target na `Animator` sa `Animator` ng Unity, habang sa target na `CustomFloat` ay sa `syncValues` ng spawnable isinusulat ang value.

## Mga source ng data [#source-catalogue]

### Oras [#time]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `0` | `TimeSeconds` | Bilang ng segundo mula hatinggabi sa lokal na oras. |
| `10` | `TimeSecondsUtc` | Bilang ng segundo mula hatinggabi sa UTC. |
| `11` | `DateTimeSecondsUtc` | Bilang ng segundong lumipas mula 1970-01-01 sa UTC, gaya ng oras sa Unix. |

### Headset, focus at zoom [#headset-focus-zoom]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` kapag nasa VR mode at `0` kapag nasa desktop mode. |
| `30` | `HeadsetOnHead` | `1` habang may nade-detect ang proximity sensor. |
| `31` | `GameFocused` | `1` habang nasa window ng laro ang focus. |
| `40` | `ZoomFactor` | Kasalukuyang factor para sa scope o zoom. |
| `50` | `ZoomFactorCurve` | Value ng `ZoomFactor` na binago ayon sa curve. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, sa segundo. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, sa segundo. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` kung AFK, at `0` sa ibang pagkakataon. |

### Galaw ng mata at viseme [#vision-eye--viseme]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | Mga value ng `EyeAngleInOut` at `EyeAngleDownUp` para sa kaliwang mata, ayon sa pagkakasunod. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Kaparehong mga anggulo, sa kanang mata naman. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Mga sukat ng avatar [#avatar-metrics]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `400` | `AvatarHeight` | Taas ng avatar na nakuha sa awtomatikong calibration. |
| `401` | `AvatarUpright` | Dot product ng vector na nakaturo paitaas sa avatar at ng vector na nakaturo paitaas sa world. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Estado ng lokal na manlalaro [#local-player-state]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Bahagi ng world na na-download na (`0..1`) habang naglo-load ito. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (kasama sa bilang ang lokal na manlalaro). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Bilang ng segundong lumipas mula sa unang pagsali sa isang world sa session, at mula sa pagsali sa kasalukuyang world, ayon sa pagkakasunod. |
| `210` | `LocalPlayerMuted` | Status ng mute ng mikropono, na nakadepende rin sa kung may nagpe-play na TTS. |
| `220` | `LocalPlayerHudEnabled` | Value ng setting na `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Value mula sa enum na `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Trigger, grip at hawak na object [#trigger-grip-grabbed-object]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (sa VR lamang makukuha ang value para sa kaliwa). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (sa VR lamang makukuha ang value para sa kaliwa). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` kung may nahawakang object na hindi pa binibitawan. |

### Transform [#transform]

Sa transform ng GameObject na tinukoy sa `target` kinukuha ang mga value na ito.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posisyon sa world space. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Mga Euler angle sa world space. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Posisyon sa local space. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Mga Euler angle sa local space. |

### Fluid volume [#fluid-volume]

Kung `Avatar` ang reference, sa `BetterBetterCharacterController` binabasa ang data, at kung `Spawnable` ang reference, sa naka-bind na `FluidInfluencer` ito kinukuha.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` kapag nakalubog hanggang balikat ang avatar o nasa loob ng fluid ang influencer. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Bilang ng segundong lumipas mula sa event sa pagpasok. |
| `603` | `FluidVolumeTimeSinceExit` | Bilang ng segundong lumipas mula sa event sa paglabas. |

### Input [#input]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Mga input ng sasakyan. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Mga raw na value ng `movementVector.x` at `.z`, ayon sa pagkakasunod. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Raw na value ng axis para sa direksiyon ng pagtingin. |
| `1120` | `InputJump` | `1` habang nakapindot ang kontrol para sa pagtalon. |

### Instance [#instance]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Value mula sa enum na `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` kapag private ang instance. |
| `1402` | `IsPublicInstance` | `1` kapag hindi private ang instance. |
| `1403` | `IsGroupInstance` | `1` kapag para sa isang group ang instance. |

### Rigidbody [#rigidbody]

Mula sa Rigidbody na naka-bind sa `stream.rigidBody` ang mga value na ito.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Value ng velocity sa bawat axis ng world space. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Velocity ayon sa mga axis ng local space (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Value ng acceleration sa bawat axis ng world space. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Acceleration ayon sa mga axis ng local space. |

### Mga controller ng gulong [#wheel-controllers]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` kung may kahit isang gulong na nakasayad sa surface. |
| `1720` | `WheelControllerGrounded` | Kung nakasayad sa surface ang gulong na sinusuri. |
| `1721` | `WheelControllerRPM` | RPM ng gulong na sinusuri. |

### Combat [#combat]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` para sa avatar, o `objectHealth.currentHealth` para sa spawnable. |
| `1801` | `CurrentArmor` | Kasalukuyang armor, na kinukuha sa parehong paraan ng pagkuha ng health. |
| `1802` | `CurrentShield` | Kasalukuyang shield, na kinukuha sa parehong paraan ng pagkuha ng health. |

### NavMesh Agent [#navmesh-agent]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` kapag true ang `hasPath`. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` kapag nasa off-mesh link ang agent. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Uri ng kasalukuyang aktibong link, kung valid ang link. |

### Iba pang source [#misc]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Kung nakasayad sa lupa ang bawat paa, ayon sa `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Mga di-nagbabagong seed at ownership [#stable-seeds--ownership]

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 ng user ID ng may-ari. Kinukuha ang ID sa `PlayerDescriptor.ownerId` kung remote ang avatar, sa lokal na `ownerId` kung lokal ang avatar, o sa `ownerId` ng spawnable. Iniimbak ang resulta bilang `intValue` upang integer ang gamitin ng mode na `Mod` sa pagkalkula. |
| `90001` | `SeedInstance` | CRC32 ng `instanceId`. Para lamang ito sa spawnable. |
| `90010` | `IsOwner` | `1` kung ang manlalarong nakakakita sa avatar o prop ang may-ari nito. |

### Mga kulay ng may-ari [#owner-player-colors]

Binabasa ng siyam na source na ito ang bawat channel ng kulay ng may-ari bilang value mula `0` hanggang `1`. Ang batayan ng may-ari ay ang `PlayerDescriptor.ownerId` ng avatar (ang lokal na `ownerId` kung wala nito) o ang `ownerId` ng spawnable. Sa reference na `World`, nananatiling `0` ang mga value. Kung wala sa instance ang may-ari, ginagamit ang mga default na kulay ng ChilloutVR.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `90100` hanggang `90102` | `OwnerPrimaryColorR`, `G`, `B` | Mga channel ng pangunahing kulay. |
| `90103` hanggang `90105` | `OwnerSecondaryColorR`, `G`, `B` | Mga channel ng pangalawang kulay. |
| `90106` hanggang `90108` | `OwnerEmissionColorR`, `G`, `B` | Mga channel ng kulay ng emission. Pangunahing kulay ang ginagamit kung iyon ang pinili ng may-ari para sa emission, at pangalawang kulay sa ibang pagkakataon. |

## Mga mode ng paglalapat [#application-modes]

| ID | Mode | Epekto |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (kinakalkula gamit ang mga integer para sa mga seed) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Nililimitahan muna ang value sa range at saka ito nire-remap, gamit ang lahat ng apat na operand na `staticValue*`. |
