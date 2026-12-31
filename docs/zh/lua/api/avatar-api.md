---
title: "AvatarAPI"
description: "全局对象 AvatarAPI 与 Avatar 对象，包括身份标识、身高、骨骼、Animator 参数和 avatar 图片。"
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` 提供两个 avatar 对象，`AvatarAPI.LocalAvatar` 对应本地玩家的 avatar，`AvatarAPI.CurrentAvatar` 对应脚本所在的 avatar。通过 [Avatar](#avatar) 对象可以读取 ID、身高、人形骨骼和 Animator 参数，还能请求 avatar 图片。加载和清除 avatar 时的回调见 [avatar 事件](./events#avatar-events)。

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `LocalAvatar : Avatar` | 本地玩家的 avatar。 |
| `CurrentAvatar : Avatar` | 脚本所在的 avatar。仅供 avatar 脚本访问。在道具或世界脚本中读取此属性会引发 `Access to property CurrentAvatar (get) denied in a PROP object context.`（或 `WORLD`）错误，并停止脚本。 |

## Avatar [#avatar]

`Avatar` 对象可以通过 `AvatarAPI` 获取，也可以从 [Player](./player-api#player) 对象的 `Player.Avatar` 属性获取。

### 属性 [#properties]

| 属性 | 说明 |
| --- | --- |
| `AvatarID : string` | avatar 的资源 ID，未加载 avatar 时为空字符串。 |
| `Wearer : Player` | 使用该 avatar 的玩家，类型为 [Player](./player-api#player)。 |
| `IsLoaded : bool` | 该玩家的 avatar 是否已在当前客户端加载。加载过程中、因屏蔽或加载失败而显示 Lookalike 或备用形象时，以及隐藏的 avatar 卸载后，均为 `false`（见 [avatar 事件](./events#avatar-events)）。 |
| `IsHuman : bool` | avatar 的 Animator 是否使用人形骨架。 |

### 身高 [#height]

| 方法 | 说明 |
| --- | --- |
| `GetHeight() : float` | avatar 的身高。未加载 avatar 时返回视点高度。 |
| `GetInitialHeight() : float` | avatar 的初始身高。未加载 avatar 时返回 `1.6`。 |

### 骨骼 [#bones]

| 方法 | 说明 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | avatar 是否具有指定的人形骨骼。 |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | 骨骼的世界空间位置，骨骼不存在时返回 `nil`。 |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | 骨骼的世界空间旋转，骨骼不存在时返回 `nil`。 |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 同时返回位置和旋转，骨骼不存在时返回 `nil`。 |

`HumanBodyBones` 来自 `UnityEngine` 模块，例如 `UnityEngine.HumanBodyBones.Head`。

### Animator 参数 [#animator-parameters]

| 方法 | 说明 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | avatar 的 Animator 是否包含指定参数。 |
| `GetParameterAsBool(string parameterName) : bool` | 以布尔类型返回参数值，参数不存在时返回 `nil`。 |
| `GetParameterAsInt(string parameterName) : int` | 以整数类型返回参数值，参数不存在时返回 `nil`。 |
| `GetParameterAsFloat(string parameterName) : float` | 以浮点类型返回参数值，参数不存在时返回 `nil`。 |
| `SetParameter(string parameterName, bool/int/float value) : void` | 设置参数，将传入值转换为参数的实际类型。 |

`SetParameter` 遵循其他[参数写入方式](/avatars/parameter-setters/)的相同规则，因此 `MovementX`、`GestureLeft` 等[核心参数](/avatars/animator-parameters/)为只读参数，对其写入会被忽略且不报错。修改本地玩家的 avatar 参数与通过菜单修改的效果相同，同步参数会传给其他玩家，快捷菜单和主菜单中的 Advanced Avatar Settings 也会显示新值。修改远端玩家的 avatar 时，参数值只在当前客户端改变。

对浮点、整数或布尔参数调用 `SetParameter` 时，如果传入值与游戏上次写入该参数的值相等，调用便不会产生效果，即使期间曾直接修改 Animator（例如通过 Lua 中 `Animator` 的写入方法）也是如此。Trigger 参数不受此限制，每次调用都会再次触发。如果需要重复写入相同的值并使其生效，应避免对同一参数混用这两种写入方式。详见[参数写入方式](/avatars/parameter-setters/)。

任何脚本都可以调用 `SetParameter`，不受所在内容类型或所有者限制，因此世界和道具脚本也能修改本地 avatar 的参数。启用脚本运行开关后，avatar 脚本只在佩戴者的客户端运行，因此 `AvatarAPI.CurrentAvatar.SetParameter(...)` 修改的是佩戴者自身的 avatar，其同步参数会传给其他玩家。

### avatar 图片 [#avatar-picture]

图片需要先下载，因此 `RequestImage` 不返回值，待请求结束后才调用传入的函数。具体用法见[玩家个人资料与 avatar 图片示例](../examples/player-profile-picture)。

| 方法 | 说明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 请求 avatar 图片。传入 `true` 时接收 `Texture`，否则接收 `Texture2D`。 |
| `callback(texture, avatarId)` | 调用回调时传入纹理（下载失败时为 `nil`）和 avatar 的 ID。 |
