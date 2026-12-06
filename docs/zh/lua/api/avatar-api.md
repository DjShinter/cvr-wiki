---
title: "AvatarAPI"
description: "全局对象 AvatarAPI 与 Avatar 对象的用法，包括读取 avatar 的标识、身高、骨骼和 Animator 参数，以及请求 avatar 图片。"
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

通过全局对象 `AvatarAPI` 可访问两个 avatar 对象，其中 `AvatarAPI.LocalAvatar` 对应本地玩家的 avatar，`AvatarAPI.CurrentAvatar` 则对应当前脚本所在的 avatar。[Avatar](#avatar) 对象提供 ID、身高、人形骨骼和 Animator 参数，也可用来请求 avatar 图片。avatar 加载或清除时触发的回调见 [avatar 事件](./events#avatar-events)。

## 静态属性 [#static-properties]

| 属性 | 说明 |
| --- | --- |
| `LocalAvatar : Avatar` | 本地玩家当前使用的 avatar。 |
| `CurrentAvatar : Avatar` | 当前脚本所在的 avatar。此属性仅供 avatar 脚本访问，其他脚本访问时会报权限错误。 |

## Avatar [#avatar]

需要 `Avatar` 对象时，可通过 `AvatarAPI` 获取，也可读取 [Player](./player-api#player) 对象的 `Player.Avatar` 属性。

### 属性 [#properties]

| 属性 | 说明 |
| --- | --- |
| `AvatarID : string` | avatar 的资源 ID。 |
| `Wearer : Player` | 使用该 avatar 的玩家，类型为 [Player](./player-api#player)。 |
| `IsLoaded : bool` | avatar 是否已加载。 |
| `IsHuman : bool` | avatar 的 Animator 是否使用人形骨架。 |

### 身高 [#height]

| 方法 | 说明 |
| --- | --- |
| `GetHeight() : float` | 返回 avatar 的身高，未加载 avatar 时返回视点高度。 |
| `GetInitialHeight() : float` | 返回 avatar 的初始身高，未加载 avatar 时返回 `1.6`。 |

### 骨骼 [#bones]

| 方法 | 说明 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 判断 avatar 是否具有指定的人形骨骼。 |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | 返回骨骼在世界空间中的位置，骨骼不存在时返回 `nil`。 |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | 返回骨骼在世界空间中的旋转，骨骼不存在时返回 `nil`。 |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 同时返回上述位置和旋转，骨骼不存在时返回 `nil`。 |

`HumanBodyBones` 是 `UnityEngine` 模块中的枚举，例如用 `UnityEngine.HumanBodyBones.Head` 表示头部骨骼。

### Animator 参数 [#animator-parameters]

| 方法 | 说明 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | 判断 avatar 的 Animator 是否包含指定参数。 |
| `GetParameterAsBool(string parameterName) : bool` | 返回布尔类型的参数值，参数不存在时返回 `nil`。 |
| `GetParameterAsInt(string parameterName) : int` | 返回整数类型的参数值，参数不存在时返回 `nil`。 |
| `GetParameterAsFloat(string parameterName) : float` | 返回浮点类型的参数值，参数不存在时返回 `nil`。 |
| `SetParameter(string parameterName, bool/int/float value) : void` | 将传入的值转换为参数的实际类型后写入。 |

`SetParameter` 与其他[参数写入方式](/avatars/parameter-setters/)遵循相同的规则，因此写入 `MovementX`、`GestureLeft` 等只读[核心参数](/avatars/animator-parameters/)时，游戏会忽略写入且不报错。写入本地 avatar 时，调用经由 `PlayerSetup.ChangeAnimatorParam`，游戏会将同步参数发给其他玩家，并更新 AAS 菜单。写入远端 avatar 时，变化只在执行脚本的客户端生效。

:::note[public-nightly 即将推出的变更]
自构建版本 27075534（2026-12-02）起，用 `SetParameter` 写入浮点、整数或布尔类型的参数时，只要传入值与游戏上次写入该参数的值相同，就会跳过写入，即使其间曾直接修改 Animator（例如通过 Lua 中 `Animator` 的参数写入方法）也一样。Trigger 参数不受此规则限制，每次调用都会重新触发。如果需要让重复写入的同一个值也能生效，应避免对同一个参数混用这两种写入方式。具体规则见[参数写入方式](/avatars/parameter-setters/)。
:::

此方法的权限检查不限制脚本类型或所有者，因此世界脚本和道具脚本也能设置本地 avatar 的参数。

### avatar 图片 [#avatar-picture]

由于需要先下载图片，`RequestImage` 不返回值，而是在请求结束后调用传入的回调函数。用法见[玩家个人资料与 avatar 图片示例](../examples/player-profile-picture)。

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求 avatar 图片。传入 `true` 时，回调收到的纹理类型为 `Texture`，否则为 `Texture2D`。 |
| `callback(texture, avatarId)` | 回调接收纹理和 avatar 的 ID。若下载失败，传入的纹理为 `nil`。 |
