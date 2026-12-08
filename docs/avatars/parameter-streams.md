---
title: "Parameter Streams"
description: "Catalogue of every CVRParameterStreamEntry.Type: the data sources a CVRParameterStream component can pipe into an animator parameter, variable buffer, custom float, or avatar animator at runtime."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
---

A `CVRParameterStream` component feeds game data such as the time, headset state, ping, velocity or health into your content. Each entry reads one of the sources below and writes the result into an animator parameter, a `CVRVariableBuffer`, a custom spawnable float or an avatar animator parameter. The tables list the full `CVRParameterStreamEntry.Type` enum with its numeric IDs. Unity serializes those IDs, which is why they have gaps.

## How a stream entry works

Each entry has these fields:

| Field | Purpose |
|-------|---------|
| `type` | Which data source to read (the table below). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator`, or `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals`, etc. |
| `staticValue` (and up to `staticValue4`) | Operands for additive/multiplicative/comparison/clamp/remap modes. |
| `parameterName`, `target` | The destination. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` runs every Unity update (or every slow update for `VariableBuffer` targets). It reads the source into a local `value` (or `intValue` for seed sources), applies the chosen application mode and writes the result.

The targets behave differently. `AvatarAnimator` only writes when the stream belongs to the local player's own avatar, and it goes through `PlayerSetup.ChangeAnimatorParam`, which means core parameters are ignored and synced parameters reach other players (see [Parameter Setters](/avatars/parameter-setters/)). `Animator` writes a Unity `Animator` directly, and `CustomFloat` writes a value in the spawnable's `syncValues`.

When the content loads, the game clears every entry `target` that lies outside the content: outside the avatar or prop root, or for a world, outside the world's own scene. An `Animator` or `VariableBuffer` entry whose target was cleared stops writing, so keep those targets inside your own hierarchy. `AvatarAnimator` and `CustomFloat` entries don't use `target`: they write through the stream's avatar or spawnable.

## Source catalogue

### Time

| ID | Source | Description |
|----|--------|-------------|
| `0` | `TimeSeconds` | Local time of day, seconds. |
| `10` | `TimeSecondsUtc` | UTC time of day, seconds. |
| `11` | `DateTimeSecondsUtc` | UTC seconds since 1970-01-01 (unix-style). |

### Headset, focus, zoom

| ID | Source | Description |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` if VR, `0` if desktop. |
| `30` | `HeadsetOnHead` | `1` while the proximity sensor is engaged. |
| `31` | `GameFocused` | `1` while the game window is focused. |
| `40` | `ZoomFactor` | Current scope/zoom factor. |
| `50` | `ZoomFactorCurve` | Curve-shaped variant of `ZoomFactor`. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, seconds. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, seconds. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` while AFK, else `0`. |

### Vision (eye + viseme)

| ID | Source | Description |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` for the left eye. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Same for the right eye. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatar metrics

| ID | Source | Description |
|----|--------|-------------|
| `400` | `AvatarHeight` | Auto-calibrated avatar height. |
| `401` | `AvatarUpright` | Dot product of avatar up vector with world up. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Local player state

| ID | Source | Description |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Download progress fraction (`0..1`) when loading. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (includes self). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Session/world join elapsed seconds. |
| `210` | `LocalPlayerMuted` | Mic muted state (accounts for TTS playing). |
| `220` | `LocalPlayerHudEnabled` | Setting `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | `eXRControllerType` enum value. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |
| `265` | `LocalPlayerEyeTracking` | `1` while the face tracking manager has eye data. |
| `266` | `LocalPlayerMouthTracking` | `1` while the face tracking manager has mouth data. |

### Trigger, grip, grabbed object

| ID | Source | Description |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (left value VR-only). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (left value VR-only). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` if a grabbed object is held. |

### Transform

These read the transform of the GameObject the `CVRParameterStream` is on.

| ID | Source | Description |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | World position. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | World Euler angles. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Local position. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Local Euler angles. |
| `513` / `514` / `515` | `TransformGlobalScaleX/Y/Z` | World scale (`lossyScale`). |
| `533` / `534` / `535` | `TransformLocalScaleX/Y/Z` | Local scale. |

### Fluid volume

With an `Avatar` reference these read `BetterBetterCharacterController`, and with a `Spawnable` reference they read the bound `FluidInfluencer`.

| ID | Source | Description |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` if shoulder-submerged (avatar) or in-fluid (influencer). |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Seconds since enter event. |
| `603` | `FluidVolumeTimeSinceExit` | Seconds since exit event. |

### Input

| ID | Source | Description |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Vehicle inputs. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Raw `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Raw look axis. |
| `1120` | `InputJump` | `1` while held. |
| `1150` / `1151` | `InputGestureLeft` / `InputGestureRight` | `gestureLeft` / `gestureRight` from the input manager, not rounded. |

### Instance

| ID | Source | Description |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | `InstancePrivacyType` enum value. |
| `1401` | `IsPrivateInstance` | `1` if private. |
| `1402` | `IsPublicInstance` | `1` if not private. |
| `1403` | `IsGroupInstance` | `1` if a group instance. |

### Rigidbody

These read the rigidbody bound in `stream.rigidBody`.

| ID | Source | Description |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | World velocity components. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Local-space velocity (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | World acceleration components. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Local-space acceleration. |

### Wheel controllers

| ID | Source | Description |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` if any wheel is grounded. |
| `1720` | `WheelControllerGrounded` | Per-wheel grounded. |
| `1721` | `WheelControllerRPM` | Per-wheel RPM. |

### Combat

| ID | Source | Description |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) or `objectHealth.currentHealth` (spawnable). |
| `1801` | `CurrentArmor` | Same shape, armor. |
| `1802` | `CurrentShield` | Same shape, shield. |

### NavMesh agent

| ID | Source | Description |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` if `hasPath`. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` if on an off-mesh link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Active link type (when valid). |

### Misc

| ID | Source | Description |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Per-foot ground state via `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Stable seeds & ownership

| ID | Source | Description |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 of the owner's user ID (avatar's `PlayerDescriptor.ownerId` when remote, else local `ownerId`; spawnable's `ownerId`). Stored as `intValue` so the `Mod` application is integer-aware. |
| `90001` | `SeedInstance` | CRC32 of the spawnable's `instanceId`. Spawnable-only. |
| `90010` | `IsOwner` | `1` if the viewer is the owner of the avatar/spawnable. |
| `90100` / `90101` / `90102` | `OwnerPrimaryColorR/G/B` | The owner's primary player color, `0` to `1` per channel. |
| `90103` / `90104` / `90105` | `OwnerSecondaryColorR/G/B` | The owner's secondary player color. |
| `90106` / `90107` / `90108` | `OwnerEmissionColorR/G/B` | The owner's emission color. |

For the color sources, the owner is the avatar's `PlayerDescriptor.ownerId` (the local `ownerId` when there is none) or the spawnable's `ownerId`, and the emission color is the primary color when the owner has chosen to use their primary color as emission, otherwise the secondary color. On a `World` reference these sources stay `0`, and an owner who isn't in the instance reads as the default ChilloutVR colors.

## Application modes

| ID | Mode | Effect |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (integer-aware for seeds) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | clamp then remap with all four `staticValue*` operands |
