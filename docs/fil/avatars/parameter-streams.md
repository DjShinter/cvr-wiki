---
title: "Mga Parameter Stream"
description: "Kumpletong listahan ng mga CVRParameterStreamEntry.Type na puwedeng pagkunan ng data ng CVRParameterStream para sa parameter ng Animator, variable buffer, custom float o Animator ng avatar sa runtime."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Ipinapasa ng component na `CVRParameterStream` sa content mo ang data ng laro gaya ng oras, estado ng headset, ping, velocity o health. Nagbabasa ang bawat entry mula sa isa sa mga source sa ibaba at isinusulat ang resulta sa parameter ng Animator, sa `CVRVariableBuffer`, sa custom float ng spawnable o sa parameter ng Animator ng avatar. Nakalista sa mga table ang buong enum na `CVRParameterStreamEntry.Type` kasama ang mga numerong ID nito. Sine-serialize ng Unity ang mga ID na iyon, kaya may mga laktaw sa pagbilang.

## Paano gumagana ang isang stream entry

Ito ang mga field ng bawat entry.

| Field | Gamit |
|-------|---------|
| `type` | Source ng data na babasahin (tingnan ang table sa ibaba). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` o `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` at iba pa. |
| `staticValue` (hanggang `staticValue4`) | Mga operand para sa mga mode ng pagdaragdag, pagpaparami, paghahambing, clamp at remap. |
| `parameterName`, `target` | Kung saan isusulat ang resulta. |

Tumatakbo ang `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` sa bawat update ng Unity (o sa bawat slow update kung `VariableBuffer` ang target). Binabasa nito ang source at inilalagay ang resulta sa lokal na `value` (o `intValue` para sa mga seed source). Pagkatapos, inilalapat nito ang napiling mode at isinusulat ang resulta.

Magkakaiba ang kilos ng mga target. Nagsusulat lang ang `AvatarAnimator` kung nasa sariling avatar ng lokal na manlalaro ang stream. Dumadaan ito sa `PlayerSetup.ChangeAnimatorParam`, kaya nilalaktawan ang mga core parameter at umaabot sa ibang manlalaro ang mga naka-sync na parameter (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/)). Direktang nagsusulat sa Unity `Animator` ang `Animator`, habang nagsusulat naman ang `CustomFloat` ng value sa `syncValues` ng spawnable.

## Mga source

### Oras

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `0` | `TimeSeconds` | Lokal na oras mula hatinggabi, sa segundo. |
| `10` | `TimeSecondsUtc` | Oras sa UTC mula hatinggabi, sa segundo. |
| `11` | `DateTimeSecondsUtc` | Mga segundo sa UTC mula 1970-01-01 (gaya ng Unix). |

### Headset, focus at zoom

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` sa VR, `0` sa desktop mode. |
| `30` | `HeadsetOnHead` | `1` habang naka-activate ang proximity sensor. |
| `31` | `GameFocused` | `1` habang naka-focus ang window ng laro. |
| `40` | `ZoomFactor` | Kasalukuyang factor ng scope o zoom. |
| `50` | `ZoomFactorCurve` | Bersyon ng `ZoomFactor` na dumaan sa curve. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, sa segundo. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, sa segundo. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` habang AFK, at `0` kung hindi. |

### Galaw ng mata at viseme

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` para sa kaliwang mata. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Katumbas na mga anggulo para sa kanang mata. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Mga sukat ng avatar

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `400` | `AvatarHeight` | Awtomatikong na-calibrate na taas ng avatar. |
| `401` | `AvatarUpright` | Dot product ng up vector ng avatar at ng up vector ng world. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Estado ng lokal na manlalaro

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Bahaging na-download na (`0..1`) habang naglo-load. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (kasama ka sa bilang). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Mga segundong lumipas mula sa unang pagsali sa world sa session at mula sa pagsali sa kasalukuyang world. |
| `210` | `LocalPlayerMuted` | Kung naka-mute ang mic, isinasaalang-alang din kung may nagpe-play na TTS. |
| `220` | `LocalPlayerHudEnabled` | Setting na `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Value ng enum na `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Trigger, grip at hawak na object

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (sa VR lang ang value sa kaliwa). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (sa VR lang ang value sa kaliwa). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` kung may hawak na object. |

### Transform

Binabasa ng mga ito ang transform ng GameObject na naka-set sa `target`.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posisyon sa world space. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Mga Euler angle sa world space. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Lokal na posisyon. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Mga lokal na Euler angle. |

### Fluid volume

Kung `Avatar` ang reference, binabasa ng mga ito ang `BetterBetterCharacterController`. Kung `Spawnable` ang reference, binabasa nila ang nakatalagang `FluidInfluencer`.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` kung nakalubog hanggang balikat (avatar) o nasa loob ng fluid (influencer). |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Mga segundo mula sa enter event. |
| `603` | `FluidVolumeTimeSinceExit` | Mga segundo mula sa exit event. |

### Input

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Mga input para sa sasakyan. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Mga raw na value ng `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Raw na value ng axis ng pagtingin. |
| `1120` | `InputJump` | `1` habang nakapindot. |

### Instance

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Value ng enum na `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` kung private ang instance. |
| `1402` | `IsPublicInstance` | `1` kung hindi private ang instance. |
| `1403` | `IsGroupInstance` | `1` kung group instance ito. |

### Rigidbody

Binabasa ng mga ito ang Rigidbody na nakatalaga sa `stream.rigidBody`.

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Mga bahagi ng velocity sa bawat axis sa world space. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Velocity sa local space (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Mga bahagi ng acceleration sa bawat axis sa world space. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Acceleration sa local space. |

### Mga controller ng gulong

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` kung may kahit isang gulong na nakalapat sa lupa. |
| `1720` | `WheelControllerGrounded` | Kung nakalapat sa lupa ang bawat gulong. |
| `1721` | `WheelControllerRPM` | RPM ng bawat gulong. |

### Combat

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) o `objectHealth.currentHealth` (spawnable). |
| `1801` | `CurrentArmor` | Parehong paraan ng pagbasa, para sa armor. |
| `1802` | `CurrentShield` | Parehong paraan ng pagbasa, para sa shield. |

### NavMesh Agent

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` kung true ang `hasPath`. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` kung nasa isang Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Uri ng aktibong link, kung valid ito. |

### Iba pa

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Kung nakalapat sa lupa ang bawat paa, gamit ang `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Mga stable na seed at may-ari

| ID | Source | Paglalarawan |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 ng user ID ng may-ari (ang `PlayerDescriptor.ownerId` ng avatar kung remote, ang lokal na `ownerId` kung lokal, o ang `ownerId` ng spawnable). Iniimbak bilang `intValue` para makalkula ng mode na `Mod` bilang integer. |
| `90001` | `SeedInstance` | CRC32 ng `instanceId` ng spawnable. Para lang sa spawnable. |
| `90010` | `IsOwner` | `1` kung ang tumitingin ang may-ari ng avatar o spawnable. |

:::note[Coming in public-nightly]
Mula sa build 27128313 (2026-12-03), may siyam pang source na nagbabasa ng mga kulay ng manlalarong may-ari bilang mga channel value mula `0` hanggang `1`. Ang mga ito ay `OwnerPrimaryColorR`, `G` at `B` (`90100` hanggang `90102`), `OwnerSecondaryColorR`, `G` at `B` (`90103` hanggang `90105`) at `OwnerEmissionColorR`, `G` at `B` (`90106` hanggang `90108`). Nakikilala ang may-ari sa `PlayerDescriptor.ownerId` ng avatar (o sa lokal na `ownerId` kapag walang nakatakda roon) o sa `ownerId` ng spawnable. Primary color ang emission color kung pinili ng may-ari na gamitin iyon para sa emission. Kung hindi, secondary color ang ginagamit. Kapag `World` ang reference, nananatiling `0` ang mga source na ito. Kapag wala sa instance ang may-ari, ang mga default na kulay ng ChilloutVR ang mababasa.
:::

## Mga mode ng paglalapat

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (integer ang gamit para sa mga seed) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Mag-clamp muna bago mag-remap gamit ang lahat ng apat na operand na `staticValue*` |
