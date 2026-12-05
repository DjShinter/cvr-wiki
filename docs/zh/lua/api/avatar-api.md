---
title: "AvatarAPI"
description: "通过全局对象 AvatarAPI 和 Avatar 对象访问角色的标识、身高、骨骼、Animator 参数和图片。"
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` 提供两个角色对象。`AvatarAPI.LocalAvatar` 指向本地玩家的角色，`AvatarAPI.CurrentAvatar` 指向运行此脚本的角色。你可以通过 [Avatar](#avatar) 读取角色的 ID、身高、人形骨骼和 Animator 参数，也可以请求角色图片。加载和清除角色时触发的回调见[角色事件](./events#avatar-events)。

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `LocalAvatar : Avatar` | 本地玩家的角色。 |
| `CurrentAvatar : Avatar` | 运行此脚本的角色。仅角色脚本可以访问，其他脚本访问时会遇到权限错误。 |

## Avatar

要获取 `Avatar`，你可以使用 `AvatarAPI`，也可以读取 [Player](./player-api#player) 对象上的 `Player.Avatar`。

### 属性

| 属性 | 说明 |
| --- | --- |
| `AvatarID : string` | 角色资源的 ID。 |
| `Wearer : Player` | 正在使用此角色的 [Player](./player-api#player)。 |
| `IsLoaded : bool` | 是否已加载角色。 |
| `IsHuman : bool` | 角色的 Animator 是否使用人形骨架。 |

### 身高

| 方法 | 说明 |
| --- | --- |
| `GetHeight() : float` | 角色身高。没有加载角色时，返回视点高度。 |
| `GetInitialHeight() : float` | 角色的初始身高。没有加载角色时，返回 `1.6`。 |

### 骨骼

| 方法 | 说明 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 角色是否有指定的人形骨骼。 |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | 骨骼在世界空间中的位置。没有这根骨骼时返回 `nil`。 |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | 骨骼在世界空间中的旋转。没有这根骨骼时返回 `nil`。 |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 同时返回位置和旋转。没有这根骨骼时返回 `nil`。 |

`HumanBodyBones` 来自 `UnityEngine` 模块，例如 `UnityEngine.HumanBodyBones.Head`。

### Animator 参数 [#animator-parameters]

| 方法 | 说明 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | 角色的 Animator 是否有指定的参数。 |
| `GetParameterAsBool(string parameterName) : bool` | 以布尔值读取参数。参数不存在时返回 `nil`。 |
| `GetParameterAsInt(string parameterName) : int` | 以整数读取参数。参数不存在时返回 `nil`。 |
| `GetParameterAsFloat(string parameterName) : float` | 以浮点数读取参数。参数不存在时返回 `nil`。 |
| `SetParameter(string parameterName, bool/int/float value) : void` | 写入参数。传入的值会转换为参数的实际类型。 |

`SetParameter` 遵循其他[参数写入方式](/avatars/parameter-setters/)的规则。`MovementX`、`GestureLeft` 等[核心参数](/avatars/animator-parameters/)是只读的，写入会被直接忽略，也不会报错。对本地角色写入时，调用会经过 `PlayerSetup.ChangeAnimatorParam`，同步参数会传给其他玩家，AAS 菜单也会刷新。对远端角色写入时，参数值只在你的客户端上改变。

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，对浮点数、整数或布尔参数调用 `SetParameter` 时，如果传入值和游戏上次写入该参数的值相同，这次写入就会被跳过。即使期间直接改过 Animator（例如通过 Lua 中 `Animator` 的写入方法），行为也是如此。Trigger 参数每次调用都会再次触发。如果你需要重复写入同一个值也能生效，就别对同一个参数混用这两种写入方式。详情见[参数写入方式](/avatars/parameter-setters/)。
:::

权限检查允许任何类型、任何所有者的脚本调用这个方法，所以世界或道具上的脚本也可以设置本地角色的参数。

### 角色图片 [#avatar-picture]

图片需要先下载。`RequestImage` 没有返回值，请求结束后会调用你传入的函数。具体用法见[玩家个人资料与角色图片示例](../examples/player-profile-picture)。

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求角色图片。传入 `true` 时，收到的是 `Texture`，否则是 `Texture2D`。 |
| `callback(texture, avatarId)` | 调用时传入纹理和角色 ID。下载失败时，纹理参数为 `nil`。 |
