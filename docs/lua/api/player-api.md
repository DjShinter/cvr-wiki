---
title: "PlayerAPI"
description: "The PlayerAPI global and the Player object: player lists, core animator values, positions, and local-player movement, teleport and IK control."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
---

`PlayerAPI` lists the players in the instance and hands you [Player](#player) objects. Every player gives you its identity, core animator values and positions. The local player also has movement, teleport, flight, avatar switching and IK weights; some of those only work for the content's owner, and movement also depends on the player's own settings. Each client only ever moves its own local player, so a script can't push other players around. For join and leave callbacks, see [Player Events](./events#player-events).

## Static functions

| Name | Description |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | The player with exactly that username (case sensitive), or `nil`. |
| `FindPlayerByUserId(string userId) : Player` | The player with that user ID, or `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | The player (local or remote) closest to `position`, or `nil` when nobody is within about 3 km. |
| `IsFriendsWith(string userId) : bool` | Whether the local player is friends with that user. Also `true` for the local player's own user ID. |

## Static properties

| Name | Description |
| --- | --- |
| `LocalPlayer : Player` | The local player. |
| `AllPlayers : List<Player>` | Every player, including the local player. |
| `RemotePlayers : List<Player>` | Every remote player. |
| `PlayerCount : int` | Number of players, including the local player. |

## Player

A `Player` is either the local player or a remote player, and the members in this section work on both. If you stored a player earlier, check `IsValid(player)` before using it, because players who left are no longer valid.

### Properties

| Name | Description |
| --- | --- |
| `IsLocal : bool` | Whether this is the local player. |
| `IsRemote : bool` | Whether this is a remote player. |
| `Username : string` | The player's username. |
| `UserID : string` | The player's user ID. Identify players by this, not by the username. |
| `Avatar : Avatar` | The player's [Avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Props the player spawned (see [Spawnable](./spawnable-api#spawnable)). |
| `Core` | The player's [core parameters](#core-parameters). |
| `IsNameplateActive : bool` | Whether nameplates are shown for this player (local or remote nameplate setting). |

### Core parameters

`Player.Core` is a read-only view of the avatar's core animator values. The game drives these to animate the avatar, so they may not match the player's raw input. [Animator Parameters](/avatars/animator-parameters/) explains how each one is produced.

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

`Core.GestureLeftIdx` and `Core.GestureRightIdx` follow the rounded gesture even when the avatar's controller has no parameter of that name. For remote players `Core.CancelEmote` is normally `true` only while an emote is playing and the player is moving, and `false` otherwise; the game can still force it `true` until the next regular update when the avatar is shown again or around a combat death animation. Before 2026.4.0, the two `Idx` values only updated when the controller declared them.

#### Gesture values

These match the CCK enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`.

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

How each input device produces these values is covered in [Hand Gestures](/avatars/hand-gestures/).

#### Viseme values

| Index | Viseme | Index | Viseme | Index | Viseme |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position and orientation

| Name                         | Description                                    |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3`    | Current position of the player in world space. |
| `GetRotation() : Quaternion` | Current rotation of the player in world space. |
| `GetForward(): Vector3`      | The forward direction vector of the player.    |

### View and voice points

| Name                                   | Description                               |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3`     | Position of the viewpoint in the world.   |
| `GetViewPointRotation() : Quaternion`  | Rotation of the viewpoint in the world.   |
| `GetVoicePointPosition() : Vector3`    | Position of the voice point in the world. |
| `GetVoicePointRotation() : Quaternion` | Rotation of the voice point in the world. |

While a remote player is shown on your client as their Lookalike or the fallback figure, these four read the view and voice points of that stand in, so they follow its head.

### Gravity

| Name                              | Description                                    |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3`          | Current gravity vector affecting the player.   |
| `GetGravityDirection() : Vector3` | Direction of the gravity affecting the player. |

### Profile picture

The picture has to be downloaded first, so `RequestProfileImage` returns nothing and calls your function once the request finishes. The [Player Profile and Avatar Picture example](../examples/player-profile-picture) shows the whole flow.

| Name | Description |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Requests the player's profile picture. Pass `true` as the second argument to receive a `Texture` instead of a `Texture2D` (needed for `Material.SetTexture`). |
| `callback(texture, userId)` | Called with the texture (or `nil` if the download failed) and the player's user ID. |

### Nameplate

| Name | Description |
| --- | --- |
| `GetNameplatePosition() : Vector3` | World position above the player where the nameplate sits. |

## Local player

The members below only return values for the local player. On a remote player the getters return `nil` and the methods do nothing.

### Who can call what

Two checks apply on top of the [context rules](./context-and-permissions).

The owner-only methods (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) only work when the local player owns the script's content. That means any world script, an avatar script on its wearer's client (`IsWornByMe`), or a prop script on its spawner's client (`IsSpawnedByMe`). Anywhere else the call raises `Access to method Respawn denied in a OTHER owner context.` and stops the script.

The movement methods (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) can be called from any script, but the game only applies them when the player's *move without user input* setting allows the script's source. World scripts and world-spawned props are always allowed. For avatar and prop scripts the setting decides, and by default it allows content worn or spawned by the local player or a friend. On top of that, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` and most `TeleportPlayerTo` overloads only work from avatars and props when the world allows flight. If a movement call from your avatar seems to do nothing, these two settings are the first thing to check.

### Properties

| Name | Description |
| --- | --- |
| `IsAuthenticated : bool` | Whether the player is authenticated. |
| `IsUsingVR : bool` | Whether the player is in VR. |
| `ImmersionDepth : float` | How deep the player is in water, from `0` (not immersed) to `1` (fully immersed). |
| `IsImmobilized : bool` | Whether the player is immobilized. |
| `IsFlying : bool` | Whether the player is flying. |
| `IsFlyingWithNoClip : bool` | Whether the player is flying with no-clip. |
| `IsFlightAllowed : bool` | Whether the current world allows flight. |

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

### Avatar management

| Name | Description |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Loads an avatar for the local player. Returns `false` while the shared 3-second avatar-switch cooldown is running. Owner-only. |

### IK control

#### Properties

| Name | Description |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Local axis of the left hand bone pointing from the wrist towards the palm. |
| `IKLeftPalmToThumbAxis : Vector3` | Local axis of the left hand bone pointing from the palm towards the thumb. |
| `IKRightWristToPalmAxis : Vector3` | Same for the right hand. |
| `IKRightPalmToThumbAxis : Vector3` | Same for the right hand. |

#### Methods

All weights range from `0.0` to `1.0`, and all of these methods are owner-only.

| Name | Description |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Body system head weight. |
| `SetBodyControlPelvisWeight(float value) : void` | Body system pelvis weight. |
| `SetBodyControlLeftArmWeight(float value) : void` | Body system left arm weight. |
| `SetBodyControlRightArmWeight(float value) : void` | Body system right arm weight. |
| `SetBodyControlLeftLegWeight(float value) : void` | Body system left leg weight. |
| `SetBodyControlRightLegWeight(float value) : void` | Body system right leg weight. |
| `SetBodyControlLocomotionWeight(float value) : void` | Body system locomotion weight. |
