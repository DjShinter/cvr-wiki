---
title: "AvatarAPI"
description: "The AvatarAPI global and the Avatar object: identity, height, bones, animator parameters and avatar pictures."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
---

TL;DR: `AvatarAPI.LocalAvatar` is the local player's avatar and `AvatarAPI.CurrentAvatar` is the avatar the script runs on. An [Avatar](#avatar) exposes its ID, height, humanoid bones and animator parameters, and can request its picture.

See [Avatar Events](./events#avatar-events) for load and clear callbacks.

## Static Properties

| Name | Description |
| --- | --- |
| `LocalAvatar : Avatar` | The local player's avatar. |
| `CurrentAvatar : Avatar` | The avatar this script runs on. Only available in avatar scripts; other scripts get an access error. |

## Avatar

You get an `Avatar` from `AvatarAPI` or from `Player.Avatar` (see [Player](./player-api#player)).

### Properties

| Property | Description |
| --- | --- |
| `AvatarID : string` | The avatar's asset ID. |
| `Wearer : Player` | The [Player](./player-api#player) wearing the avatar. |
| `IsLoaded : bool` | Whether an avatar is loaded. |
| `IsHuman : bool` | Whether the avatar's animator is humanoid. |

### Height

| Method | Description |
| --- | --- |
| `GetHeight() : float` | The avatar's height. Returns the viewpoint height if no avatar is loaded. |
| `GetInitialHeight() : float` | The avatar's initial height. `1.6` if no avatar is loaded. |

### Bones

| Method | Description |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Whether the avatar has that humanoid bone. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | World position of the bone, or `nil` if it is missing. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | World rotation of the bone, or `nil` if it is missing. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Both values, or `nil` if the bone is missing. |

`HumanBodyBones` comes from the `UnityEngine` module, for example `UnityEngine.HumanBodyBones.Head`.

### Animator Parameters

| Method | Description |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Whether the avatar's animator has that parameter. |
| `GetParameterAsBool(string parameterName) : bool` | The parameter as a bool, or `nil` if it does not exist. |
| `GetParameterAsInt(string parameterName) : int` | The parameter as an int, or `nil` if it does not exist. |
| `GetParameterAsFloat(string parameterName) : float` | The parameter as a float, or `nil` if it does not exist. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Sets a parameter. The value is converted to the parameter's actual type. |

`SetParameter` follows the same rules as every other parameter setter (see [Parameter Setters](/avatars/parameter-setters/)). [Core parameters](/avatars/animator-parameters/) such as `MovementX` or `GestureLeft` are read-only and silently ignored. On the local player's avatar the call goes through `PlayerSetup.ChangeAnimatorParam`, so synced parameters reach other players and the AAS menu updates. On a remote player's avatar the value only changes on your client.

The permission check allows any script type and any owner, so a world or prop script can also set parameters on the local avatar.

### Avatar Picture

The picture is downloaded first, so `RequestImage` returns nothing and calls your function when the request finishes. See the [Player Profile and Avatar Picture example](../examples/player-profile-picture).

| Method | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Requests the avatar's picture. Pass `true` to receive a `Texture` instead of a `Texture2D`. |
| `callback(texture, avatarId)` | Called with the texture (or `nil` if the download failed) and the avatar's ID. |
