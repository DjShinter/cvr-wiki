---
title: "上下文与权限"
description: "哪些玩家会运行 ChilloutVR Lua 脚本，脚本在 avatar、道具和世界中可读取和修改哪些对象，以及调用被拒绝时的错误。"
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

每个 Lua 脚本都在上传时与其关联的内容中运行。游戏会在每次调用时检查三个条件：脚本所在的内容类型（avatar、道具或世界）、本地玩家是否为该内容的所有者，以及访问的对象是否属于脚本所在的内容。脚本几乎可以读取任意对象，但通常只能修改自身内容中的对象，少数调用还要求本地玩家是所有者。未经允许的调用会报错并停止脚本，因此编写脚本时需要事先判断这些条件。

## 脚本的运行端 [#which-players-run-your-script]

Lua 不支持网络通信，因此运行脚本的每位玩家都在自己的计算机上执行一份独立的脚本副本。哪些玩家会运行脚本，取决于内容类型和 `CVR Lua ClientBehaviour` 组件上的一个开关。

| 内容 | 启用开关（默认） | 禁用开关 |
| --- | --- | --- |
| Avatar（Run only for Avatar's Wearer） | 只有佩戴者的客户端运行脚本，其他玩家的客户端始终不会启动脚本。 | 加载该 avatar 的每个客户端都会运行各自的副本。只有佩戴者的客户端中，`IsWornByMe` 才为 `true`。 |
| 道具（Run only for Prop's Spawner） | 只有生成者的客户端运行脚本。其他客户端会在加载道具时移除该组件。 | 加载该道具的每个客户端都会运行各自的副本。只有生成者的客户端中，`IsSpawnedByMe` 才为 `true`。 |

世界脚本没有此开关，世界中的每位玩家都会运行各自的脚本副本。

除非每位观看者都确实需要执行代码，例如在本地播放 avatar 的 Animator 无法实现的动画，否则应保持开关启用。禁用 avatar 上的此开关时，CCK 会显示警告。

玩家也可以屏蔽脚本。游戏设置中的内容过滤设置分别为 avatar 和道具提供 Scripts 过滤选项，两者默认都只允许运行好友佩戴的 avatar 或生成的道具中的脚本，本地玩家自己的 avatar 和道具也视为好友内容。如果玩家通过个人屏蔽设置强制显示某个 avatar（Quick Menu 的玩家列表中 Avatar Visibility 下的 Force Show），即使过滤设置原本会屏蔽该 avatar 的脚本，也会运行这些脚本。强制显示道具则没有这一效果。世界脚本不受这些过滤设置影响。[内容过滤](/cck/content-filtering#filter-settings)列出了可选的过滤值。

脚本被屏蔽时，玩家不会看到任何提示，脚本也不会启动。此外，脚本只能在主动加入的 Steam 分支 public-scripting 和 public-nightly 中运行，默认的 public 分支会移除所有内容中的 Lua 组件。因此，制作 avatar 或道具时，应确保脚本未运行时外观和功能仍能正常使用到可接受的程度。

Lua 无法在玩家之间发送消息，但仍可让所有玩家看到相同的结果。保持开关启用，由所有者客户端上的脚本副本决定状态，并通过该副本修改游戏本身已支持同步的内容。对于道具，移动根对象（带有 `CVR Spawnable` 的对象）或已配置子对象同步的子对象，移动结果会传到所有玩家的客户端。调用道具的 `CVR Spawnable` 上的 `SetValue(index, value)` 可修改其中一个同步值（索引 `0` 对应 Inspector 中的第一项，查找组件前需加载 `CVR.CCK` 模块），由该值驱动的 Animator 参数也会在所有客户端上发生变化。对于 avatar，在佩戴者自己的 avatar 上调用 `SetParameter` 修改同步参数，与通过菜单修改一样，所有客户端上的参数都会随之改变（见 [AvatarAPI](./avatar-api#animator-parameters)）。

## 对象读取与修改 [#reading-and-changing-objects]

脚本几乎可以读取能够访问的所有对象和数据，例如其他玩家的 avatar、其他玩家生成的道具、世界中的对象和射线检测命中结果。除表格下方列出的少数方法外，脚本只能修改自身内容中的对象。

| 脚本所在的内容 | 可修改的对象 |
| --- | --- |
| avatar | avatar 根对象下的所有对象。 |
| 道具 | 道具根对象（带有 `CVR Spawnable` 的对象）下的所有对象。 |
| 世界 | 世界场景中的对象。 |

对脚本所在内容之外的对象写入任何属性都会报错，大多数修改状态的方法也如此，例如 `SetActive`、`Transform` 的方法和 `Animator` 的写入方法。部分方法会跳过这项检查，可以对脚本能够访问的任意对象调用。例如 `Rigidbody.AddForce` 和其他施加力的方法、`AudioSource.Play` 和 `Stop`、`SkinnedMeshRenderer.SetBlendShapeWeight`、TextMeshPro 的 `SetText`、任意 avatar 上的 `SetParameter`（见 [AvatarAPI](./avatar-api#animator-parameters)）、`CVRSpawnable.SetValue`、`CVRPickupObject` 的大多数方法、`CVRAttachment.DeAttach`，以及其他脚本的 `CVR Lua ClientBehaviour` 上的 `CallGlobalFunction`、`Crash` 和 `Destroy`（见 [Lua 脚本组件](./lua-behaviour)）。其他内容的脚本同样可以对本内容中的对象调用这些方法，因此制作内容时应避免因这类调用而使功能失效。通过代码 `UnityEngine.GameObject("name")` 创建的对象会随脚本所在的内容一并移除，但它们位于场景根层级，不在内容根对象下，因此 avatar 或道具脚本也会将它们视为外部内容中的对象。

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

同一规则也适用于[Bound Objects](./globals#bound-objects)。如果某个条目指向脚本所在内容之外的对象，脚本会收到 `nil`，脚本日志会说明原因。只有世界脚本可以绑定预制件。

## 仅限所有者的调用 [#calls-that-need-the-owner]

avatar 的所有者是佩戴者，道具的所有者是生成者。世界脚本始终视为由所有者运行。启用运行开关时本来就只有所有者会运行脚本，因此只有禁用此开关后，才需要特别考虑以下调用的所有者限制。

| 调用 | 允许调用的玩家 |
| --- | --- |
| `Player.Respawn()`、`SetFlight(...)`、`SetImmobilized(...)`、`SwitchAvatar(...)` | 所有者。见 [PlayerAPI](./player-api#who-can-call-what)。 |
| `Player.SetBodyControlHeadWeight(...)` 及其他 `SetBodyControl*` 权重设置方法 | 所有者。 |
| `Storage.Private`，以及两个存储区各自的 `Set*` 和 `Clear()` | 所有者。所有人都可读取 `Storage.Public`。见[存储](./storage)。 |

`TeleportPlayerTo`、`AddForce` 和 `SetPosition` 等移动相关调用不要求本地玩家是所有者，但只有玩家自身的移动设置和世界均允许时，游戏才会实际执行这些操作。相关规则见[调用权限](./player-api#who-can-call-what)。

## 仅限特定内容类型的调用 [#calls-that-only-work-on-one-content-type]

绝大多数 API 在 avatar、道具和世界脚本中均可使用，以下成员则有内容类型限制。

| 适用范围 | 成员 |
| --- | --- |
| 世界脚本 | 创建网格（`UnityEngine.Mesh()` 或 `UnityEngine.NewMesh()`），以及 `Mesh` 和 `MeshFilter` 的所有成员、`CharacterController`、`RenderSettings`、`GameObject.Instantiate` 和 `GameObject.CreatePrimitive`、`Physics.IgnoreLayerCollision`、`Physics.RebuildBroadphaseRegions`、`Camera.GetSkyboxMaterial`、CCK 的 `CVRVideoPlayer` 及其播放列表、`CVRVariableBuffer` 和 `RCC` 接口。 |
| avatar 脚本 | `AvatarAPI.CurrentAvatar` 和 `UnityEngine.AudioRenderer`（仅限佩戴者）。 |

从不适用的内容类型中调用这些成员时，游戏会报错并指出当前内容类型，例如 `Access to property CurrentAvatar (get) denied in a PROP object context.`

## 为什么调用被拒绝？ [#when-a-call-is-denied]

调用被拒绝时会产生 Lua 错误，错误消息会指出未通过的检查：

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

错误会立即结束发起调用的事件，并使脚本彻底停止。游戏会在日志中写入 `Script Runtime Exception (Deferred): ...`，随后记录错误消息和行号，并禁用该组件。直到内容再次加载，脚本才会重新运行。由于 `pcall` 和 `xpcall` 均不可用，脚本无法捕获错误，因此应在调用前检查条件。发生错误前，游戏还会在日志中写入一行以 `<CVRLuaContext` 开头的内容，显示脚本运行时的内容类型和所有者信息。

| 错误消息中的内容 | 含义 | 处理方式 |
| --- | --- | --- |
| `AVATAR`、`PROP` 或 `WORLD object context` | 该成员不适用于当前内容类型。 | 查阅上表，或将代码移至适用类型的内容中。如果脚本在多种内容类型间共用，先检查 `RunningInAvatar`、`RunningInProp` 或 `RunningInWorld`。 |
| `OTHER owner context` | 当前客户端不属于佩戴者或生成者。 | 除非 `IsWornByMe` 或 `IsSpawnedByMe` 为真，否则提前返回，或保持运行开关启用。 |
| `EXTERNAL_CONTENT scope context` | 对象属于其他 avatar、道具或世界。 | 只读取该对象，改为修改脚本所在内容中的对象。 |
| `INTERNAL scope context` | 对象属于游戏本身，例如玩家骨架 或菜单。 | 改用游戏 API（`PlayerAPI`、`AvatarAPI`）访问相关功能。 |
| `NONE scope context` | 该对象是预制件资源，并非场景对象。 | Lua 无法读取或修改预制件资源，访问其任何成员都会报此错误。世界脚本可以绑定预制件，将其传入 `GameObject.Instantiate`，再操作生成的副本。 |

## 共用代码的调用条件检查 [#guarding-shared-code]

如果脚本可能在观看者的客户端上运行，或者会在多种内容类型中重复使用，应在调用仅限所有者或特定内容类型的成员前检查条件：

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

加载 `UnityEngine` 后，游戏才能将碰撞体传入 `OnTriggerEnter`（见[事件](./events#how-the-game-finds-your-functions)）。检查层编号则可防止其他玩家的碰撞体或道具导致本地玩家重生。

这些检查在每位玩家自己的计算机上执行，只决定脚本在对应客户端上的行为，无法决定实例中的玩家拥有哪些操作权限。[脚本安全指南](../security)介绍了这对重要逻辑的影响。

## 相关资料 [#related]

[全局名称](./globals)列出了上下文标志，[事件](./events)列出了游戏调用的函数，[绑定目录](./bindings)列出了 Lua 可以访问的类型。WASM 脚本采用类似的权限模型，详见 WASM 的[权限](/wasm/permissions)页面。
