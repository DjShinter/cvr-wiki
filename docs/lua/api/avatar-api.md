---
title: "AvatarAPI"
description: "The AvatarAPI global and the Avatar object: identity, height, bones, animator parameters and avatar pictures."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
---

`AvatarAPI` gives you two avatars: `AvatarAPI.LocalAvatar` is the local player's avatar, and `AvatarAPI.CurrentAvatar` is the avatar the script runs on. From an [Avatar](#avatar) you can read its ID, height, humanoid bones and animator parameters, and request its picture. The load and clear callbacks are documented under [Avatar Events](./events#avatar-events).

## Static properties

| Name | Description |
| --- | --- |
| `LocalAvatar : Avatar` | The local player's avatar. |
| `CurrentAvatar : Avatar` | The avatar this script runs on. Only available in avatar scripts. Other scripts get an access error. |

## Avatar

You get an `Avatar` either from `AvatarAPI` or from `Player.Avatar` on a [Player](./player-api#player).

### Properties

| Property | Description |
| --- | --- |
| `AvatarID : string` | The avatar's asset ID. |
| `Wearer : Player` | The [Player](./player-api#player) wearing the avatar. |
| `IsLoaded : bool` | Whether an avatar is loaded. |
| `IsHuman : bool` | Whether the avatar's animator is humanoid. |

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), a player who is shown as a Lookalike or a fallback body because their avatar is loading, blocked or failed has no loaded avatar: `IsLoaded` is `false` and `AvatarID` is empty until the real avatar loads. An avatar that is loaded but hidden by culling still counts as loaded.
:::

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

### Animator parameters

| Method | Description |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Whether the avatar's animator has that parameter. |
| `GetParameterAsBool(string parameterName) : bool` | The parameter as a bool, or `nil` if it does not exist. |
| `GetParameterAsInt(string parameterName) : int` | The parameter as an int, or `nil` if it does not exist. |
| `GetParameterAsFloat(string parameterName) : float` | The parameter as a float, or `nil` if it does not exist. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Sets a parameter. The value is converted to the parameter's actual type. |

`SetParameter` follows the same rules as every other [parameter setter](/avatars/parameter-setters/), so [core parameters](/avatars/animator-parameters/) such as `MovementX` or `GestureLeft` are read-only and silently ignored. On the local player's avatar the call goes through `PlayerSetup.ChangeAnimatorParam`, which means synced parameters reach other players and the AAS menu updates. On a remote player's avatar the value only changes on your client.

`SetParameter` on a float, int or bool parameter does nothing when the value equals the last value the game wrote to it, even if the Animator was changed directly in between (for example with a Lua `Animator` setter). Trigger parameters are exempt and fire again on every call. Don't mix the two kinds of write on the same parameter if you need a repeated value to take effect. [Parameter Setters](/avatars/parameter-setters/) has the details.

The permission check allows any script type and any owner, so a world or prop script can set parameters on the local avatar too.

### Avatar picture

The picture has to be downloaded first, so `RequestImage` returns nothing and calls your function once the request finishes. The [Player Profile and Avatar Picture example](../examples/player-profile-picture) shows it in use.

| Method | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Requests the avatar's picture. Pass `true` to receive a `Texture` instead of a `Texture2D`. |
| `callback(texture, avatarId)` | Called with the texture (or `nil` if the download failed) and the avatar's ID. |
