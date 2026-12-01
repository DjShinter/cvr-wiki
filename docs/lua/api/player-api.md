---
title: "PlayerAPI"
description: "The PlayerAPI global and the Player object: player lists, core animator values, positions, and local-player movement, teleport and IK control."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
---

TL;DR: `PlayerAPI` lists the players in the instance and returns [Player](#player) objects. Every player exposes identity, core animator values and positions; the local player also exposes movement, teleport, flight, avatar switching and IK weights, most of which are gated by ownership and by the player's movement settings.

See [Player Events](./events#player-events) for join and leave callbacks.

## Static Functions

| Name | Description |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | The player with that username, or `nil`. |
| `FindPlayerByUserId(string userId) : Player` | The player with that user ID, or `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | The player (local or remote) closest to `position`. |
| `IsFriendsWith(string userId) : bool` | Whether the local player is friends with that user. |

## Static Properties

| Name | Description |
| --- | --- |
| `LocalPlayer : Player` | The local player. |
| `AllPlayers : List<Player>` | Every player, including the local player. |
| `RemotePlayers : List<Player>` | Every remote player. |
| `PlayerCount : int` | Number of players, including the local player. |

## Player

A `Player` is either the local player or a remote player. The members in this section work on both. Check `IsValid(player)` before using a player you stored earlier; players who left are no longer valid.

### Properties

| Name | Description |
| --- | --- |
| `IsLocal : bool` | This is the local player. |
| `IsRemote : bool` | This is a remote player. |
| `Username : string` | The player's username. |
| `UserID : string` | The player's user ID. Use this, not the username, to identify players. |
| `Avatar : Avatar` | The player's [Avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Props the player spawned (see [Spawnable](./spawnable-api#spawnable)). |
| `Core` | The player's [core parameters](#core-parameters). |
| `IsNameplateActive : bool` | Whether nameplates are shown for this player (local or remote nameplate setting). |

### Core Parameters

`Player.Core` is a read-only view of the avatar's core animator values. The game drives these to animate the avatar; they may not match the player's raw input. See [Animator Parameters](/avatars/animator-parameters/) for how each one is produced.

| Name | Description |
| --- | --- |
| `Core.MovementX : float` | Horizontal movement value, `-1.0` to `1.0`. |
| `Core.MovementY : float` | Forward movement value, `-1.0` to `1.0`. |
| `Core.GestureLeft : float` | Left hand gesture, `-1.0` to `6.0`. `0.0` to `1.0` is the analog fist weight. See [gesture values](#gesture-values). |
| `Core.GestureLeftIdx : float` | Left gesture rounded to the nearest whole number. |
| `Core.GestureRight : float` | Right hand gesture, same range. |
| `Core.GestureRightIdx : float` | Right gesture rounded to the nearest whole number. |
| `Core.Crouching : bool` | The player is crouching. |
| `Core.Prone : bool` | The player is prone. |
| `Core.Flying : bool` | The player is flying (or in zero-gravity controls). |
| `Core.Sitting : bool` | The player is sitting. |
| `Core.Swimming : bool` | The player is swimming. |
| `Core.Grounded : bool` | The player is on the ground (also true while swimming, sitting or paused). |
| `Core.AFK : bool` | The player is away (VR headset off with AFK detection on, or the AFK toggle). |
| `Core.Toggle : int` | Selected toggle state, `0` to `7`. |
| `Core.Emote : int` | Emote to play, `0` (none) to `8`. On the local player it returns to `0` within 0.1 s of being set. |
| `Core.CancelEmote : bool` | True while an emote should stop, for example when the player moves. |
| `Core.VisemeIdx : int` | Current viseme index, `0` to `14`. See [viseme values](#viseme-values). |
| `Core.VisemeLoudness : float` | Viseme loudness, `0.0` to `1.0`. |
| `Core.DistanceTo : float` | Distance to the local player in metres. Always `0.0` for the local player. |

#### Gesture values

These match the CCK enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`:

| Value | Gesture |
| --- | --- |
| `-1` | Hand open |
| `0` | Neutral |
| `0` to `1` | Fist (analog weight; `1` is a full fist) |
| `2` | Thumbs up |
| `3` | Hand gun |
| `4` | Finger point |
| `5` | Victory (peace) |
| `6` | Rock and roll |

See [Hand Gestures](/avatars/hand-gestures/) for how each input device produces them.

#### Viseme values

| Index | Viseme | Index | Viseme | Index | Viseme |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position and Orientation

| Name                         | Description                                    |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3`    | Current position of the player in world space. |
| `GetRotation() : Quaternion` | Current rotation of the player in world space. |
| `GetForward(): Vector3`      | The forward direction vector of the player.    |

### View and Voice Points

| Name                                   | Description                               |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3`     | Position of the viewpoint in the world.   |
| `GetViewPointRotation() : Quaternion`  | Rotation of the viewpoint in the world.   |
| `GetVoicePointPosition() : Vector3`    | Position of the voice point in the world. |
| `GetVoicePointRotation() : Quaternion` | Rotation of the voice point in the world. |

### Gravity

| Name                              | Description                                    |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3`          | Current gravity vector affecting the player.   |
| `GetGravityDirection() : Vector3` | Direction of the gravity affecting the player. |

### Profile Picture

The picture has to be downloaded first, so `RequestProfileImage` returns nothing and calls your function when the request finishes. See the [Player Profile and Avatar Picture example](../examples/player-profile-picture).

| Name | Description |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Requests the player's profile picture. Pass `true` as the second argument to receive a `Texture` instead of a `Texture2D` (needed for `Material.SetTexture`). |
| `callback(texture, userId)` | Called with the texture (or `nil` if the download failed) and the player's user ID. |

### Nameplate

| Name | Description |
| --- | --- |
| `GetNameplatePosition() : Vector3` | World position above the player where the nameplate sits. |

## Local Player

These members only return values for the local player. On a remote player the getters return `nil` and the methods do nothing.

### Who can call what

Two checks apply on top of the [context rules](./context-and-permissions):

**Owner-only methods** (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) require the script's owner context to be local: any world script, an avatar script for its wearer (`IsWornByMe`), or a prop script for its spawner (`IsSpawnedByMe`). Other scripts get an access error.

**Movement methods** (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) can be called from any script, but the game only applies them when the player's *move without user input* setting allows the script's source. World scripts and world-spawned props are always allowed. For avatar and prop scripts the setting decides (the default allows content worn or spawned by the local player or a friend). In addition, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` and most `TeleportPlayerTo` overloads only work from avatars and props when the world allows flight.

### Properties

| Name | Description |
| --- | --- |
| `IsAuthenticated : bool` | The player is authenticated. |
| `IsUsingVR : bool` | The player is in VR. |
| `ImmersionDepth : float` | How deep the player is in water, from `0` (not immersed) to `1` (fully immersed). |
| `IsImmobilized : bool` | The player is immobilized. |
| `IsFlying : bool` | The player is flying. |
| `IsFlyingWithNoClip : bool` | The player is flying with no-clip. |
| `IsFlightAllowed : bool` | The current world allows flight. |

### Methods

| Name | Description |
| --- | --- |
| `GetHeadingOffset() : float` | Angle between the playspace forward and the player's current forward. |
| `GetPlaySpaceScale() : float` | Ratio of the avatar height to the player's real height. |
| `GetPlaySpaceOffset() : Vector3` | Local offset from the playspace centre to the player's position. |
| `GetControllerVelocity() : Vector3` | The player controller's current velocity. |

### Movement

| Name | Description |
| --- | --- |
| `Respawn() : void` | Respawns the player. Owner-only. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Switches flight and no-clip. Owner-only. |
| `SetImmobilized(bool isImmobilized) : void` | Immobilizes or frees the player. Owner-only. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Applies a force to the player. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Launches the player with a velocity. |
| `ResetAllForces() : void` | Clears all forces on the player. |
| `PauseGroundConstraint() : void` | Releases the ground constraint for 0.1 s so the player can leave the ground. |
| `SetControllerVelocity(Vector3 velocity) : void` | Sets the player controller's velocity. |
| `SetPosition(Vector3 worldPosition) : void` | Moves the player without interpolation, grounding or keeping velocity. For more control use [teleportation](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Rotates the player the same way. |

### Teleportation

| Name | Description |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleports to a position, optionally applying a rotation difference. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleports to a position and Euler rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleports to a position and rotation. This overload skips the world flight check. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleports to a transform's position and orientation. |

### Avatar Management

| Name | Description |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Loads an avatar for the local player. Returns `false` while the shared 3-second avatar-switch cooldown is running. Owner-only. |

### IK Control

#### Properties

| Name | Description |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Local axis of the left hand bone pointing from the wrist towards the palm. |
| `IKLeftPalmToThumbAxis : Vector3` | Local axis of the left hand bone pointing from the palm towards the thumb. |
| `IKRightWristToPalmAxis : Vector3` | Same for the right hand. |
| `IKRightPalmToThumbAxis : Vector3` | Same for the right hand. |

#### Methods

All weights range from `0.0` to `1.0`. These methods are owner-only.

| Name | Description |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Body system head weight. |
| `SetBodyControlPelvisWeight(float value) : void` | Body system pelvis weight. |
| `SetBodyControlLeftArmWeight(float value) : void` | Body system left arm weight. |
| `SetBodyControlRightArmWeight(float value) : void` | Body system right arm weight. |
| `SetBodyControlLeftLegWeight(float value) : void` | Body system left leg weight. |
| `SetBodyControlRightLegWeight(float value) : void` | Body system right leg weight. |
| `SetBodyControlLocomotionWeight(float value) : void` | Body system locomotion weight. |
