---
title: "Animator 参数"
description: "ChilloutVR 读写 avatar 的全部 Animator 参数：25 个核心参数、向其他玩家传输的方式、# 本地前缀和脚本编写。"
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

游戏会驱动 avatar 的 Animator 上的 25 个参数。只需在控制器中声明名称匹配的参数，游戏就会自动写入相应的值，脚本、OSC 和 Advanced Settings 菜单均无法写入这些参数。其他玩家的客户端从佩戴者的移动数据中取得这些值，或在接收端自行计算。其余参数通过 [Advanced Avatar Settings](/avatars/aas-bookkeeping/) 同步。

## 核心参数 [#core-parameters]

这 25 个核心参数对其他所有参数写入方式均为只读（参见[参数写入方式](/avatars/parameter-setters/)）。下表的类型列表示游戏写入的值的类型。也可以将核心参数声明为其他类型，游戏会按常规参数写入规则转换值：Int 四舍五入取整，Bool 在值大于或等于 `0.5` 时为 `true`，Trigger 在值大于或等于 `0.5` 时触发，低于该值时重置。CCK 默认的 `AvatarAnimator` 控制器将 `Emote` 和 `Toggle` 声明为 Float，将 `CancelEmote` 声明为 Trigger。

| 名称 | 类型 | 远端取值方式 | 说明 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 移动数据 | 横向移动输入。本地玩家的值为输入值乘以奔跑倍率，再除以世界的奔跑倍率，因此步行时低于 `1.0`，奔跑时达到 `1.0`。 |
| `MovementY` | `float` | 移动数据 | 前后移动输入，缩放方式相同。 |
| `Grounded` | `bool` | 移动标志位 | 着地、游泳、就座或暂停时为真。 |
| `Crouching` | `bool` | 移动标志位 | 下蹲状态。 |
| `Prone` | `bool` | 移动标志位 | 俯卧状态。 |
| `Flying` | `bool` | 移动标志位 | 飞行或使用零重力操控时为真。 |
| `Sitting` | `bool` | 移动标志位 | 就座时为真。 |
| `Swimming` | `bool` | 移动标志位 | 移动控制器使用游泳动画时为真。 |
| `GestureLeft` | `float` | 移动数据 | 左手手势，参见[手势](/avatars/hand-gestures/)。 |
| `GestureRight` | `float` | 移动数据 | 右手手势。 |
| `GestureLeftIdx` | `int` | 本地计算 | 将 `GestureLeft` 四舍五入取整，每次写入 `GestureLeft` 时一同写入。 |
| `GestureRightIdx` | `int` | 本地计算 | 右手手势按相同方式处理。 |
| `Toggle` | `int` | 移动数据（字节） | 所选切换状态，取值为 `0` 到 `7`。 |
| `Emote` | `int` | 移动数据（字节） | `0` 表示无表情动作，`1` 到 `8` 分别播放 `Emote1` 到 `Emote8`。本地玩家的值在 0.1 秒后恢复为 `0`。 |
| `CancelEmote` | `bool` | 本地计算 | 需要停止表情动作时设为真。远端副本每帧计算该值，详见下文。 |
| `AFK` | `bool` | 移动标志位 | 启用了 VR AFK 检测且摘下头显时，或使用 AFK 开关时为真。 |
| `IsLocal` | `bool` | 本地计算 | 本地 avatar 为 `true`，所有远端副本均为 `false`。 |
| `IsFriend` | `bool` | 本地计算 | 观看者和佩戴者是否为好友。本地 avatar 始终为 `false`。 |
| `DistanceTo` | `float` | 本地计算 | 本地玩家到该 avatar 的距离，单位为米。本地 avatar 为 `0`。 |
| `VisemeIdx` | `int` | 本地计算 | 当前音素口型，取值为 `0` 到 `14`，由接收端自身的口型同步得出。 |
| `VisemeLoudness` | `float` | 本地计算 | 音素口型响度。在音素口型同步模式下，音素口型为 `0`（静音）时，响度为 `1 - peak`，如需得到表示说话的曲线，可将该值反转。在单 Blend Shape 模式和下颌骨模式中，该值为原始权重。 |
| `VelocityX` | `float` | 本地计算 | 世界空间 X 轴速度。本地 avatar 使用移动控制器的速度，远端 avatar 使用通过网络同步的根节点速度。 |
| `VelocityY` | `float` | 本地计算 | 世界空间 Y 轴（竖直方向）速度。 |
| `VelocityZ` | `float` | 本地计算 | 世界空间 Z 轴速度。 |
| `IsAnimatorEnabled` | `bool` | 本地计算 | 自初始化起为 `true`。游戏因视野、距离或排名限制剔除远端 avatar 期间，该值为 `false`。 |

不要依赖控制器中核心参数的默认值。游戏会在 avatar 初始化、将坐姿或死亡动画换入[覆盖槽位](/avatars/override-slots-and-layers/)、观看者的 Dehumanize Remote Avatars 设置移除或恢复该 avatar 的人形骨架，以及隐藏的远端 avatar 重新显示时，写入自己的值。初始化时，所有 avatar（包括本地 avatar）的 `IsAnimatorEnabled` 都为 `true`，而 `DistanceTo` 在首次更新前为 `-1`。即使控制器未声明 `GestureLeftIdx` 和 `GestureRightIdx`，Lua 的 `Player.Core` 也会提供这两个值。

### 版本变化 [#what-changed]

`Swimming`、`AFK` 和 `IsAnimatorEnabled` 现已纳入核心参数。早期游戏版本中的 `Swimming` 和 `AFK` 可写且只在本地生效，现已改为只读，并通过移动标志位传到其他玩家的客户端。`IsAnimatorEnabled` 为新增参数。

CCK 4.0.4 在计算 Advanced Avatar Settings 占用的同步位数时会排除 `IsAnimatorEnabled`。

## 核心参数的远端取值 [#how-core-values-reach-other-players]

佩戴者的移动数据以浮点数传送 `MovementX`、`MovementY`、`GestureLeft` 和 `GestureRight`，以字节传送 `Emote` 和 `Toggle`，以标志位传送 `Grounded`、`Sitting`、`Crouching`、`Flying`、`Prone`、`Swimming` 和 `AFK`。各接收端每帧都会将这些值写入佩戴者 avatar 在本地的副本。接收端不应用佩戴者的 `CancelEmote` 值，而是自行计算，详见下文。

战斗死亡动画播放期间，远端副本会暂停应用佩戴者移动数据中的 `Grounded` 和 `Emote`，直到动画结束。

各接收端根据自身状态计算其余参数，包括 `GestureLeftIdx`、`GestureRightIdx`、`CancelEmote`、`IsLocal`、`IsFriend`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`VelocityX/Y/Z` 和 `IsAnimatorEnabled`。

本地 avatar 正在播放表情动作，且本地玩家有移动输入时，`CancelEmote` 为 `true`。远端 avatar 每帧更新时，只有正在播放表情动作、佩戴者有移动输入且未播放战斗死亡动画，才将 `CancelEmote` 设为 `true`，其余情况设为 `false`。隐藏的远端 avatar 重新显示时，以及死亡动画开始和结束时，游戏还会强制将该值设为 `true`，直到下一次常规更新。2026.4.0 之前，接收端会直接应用佩戴者移动数据中的 `CancelEmote` 值。

## 本地参数的 `#` 前缀 [#local-only--prefix]

参数名以 `#` 开头时，该参数只在本地生效。本地参数和 `Trigger` 参数永远不会同步，也不占用 AAS 预算。菜单状态、调试开关或其他只需保留在本地客户端的参数，均可在名称前加上 `#`。

## 自定义参数的 AAS 同步 [#everything-else-aas-sync]

只要勾选 [CVR Avatar](/cck/components/cvr-avatar) 的 Advanced Settings 复选框，且参数符合 3200 位预算限制，除本地参数、触发器、核心参数及受动画曲线控制的参数外，其余参数均通过 Advanced Avatar Settings 同步。详见 [AAS 参数同步与保存](/avatars/aas-bookkeeping/)。

## 脚本读取接口 [#scripting-view]

Lua 脚本可通过 `Player.Core` 读取部分核心参数（参见 [PlayerAPI](/lua/api/player-api#core-parameters)）：`MovementX`、`MovementY`、`Grounded`、`Crouching`、`Prone`、`Flying`、`Sitting`、`Swimming`、`GestureLeft`、`GestureLeftIdx`、`GestureRight`、`GestureRightIdx`、`Toggle`、`Emote`、`CancelEmote`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness` 和 `AFK`。

`IsLocal`、`IsFriend`、`IsAnimatorEnabled` 和 `VelocityX/Y/Z` 未在 `Player.Core` 中提供。如果 avatar 声明了这些参数，可通过 `Avatar.GetParameterAsBool` 或 `GetParameterAsFloat` 从该 avatar 读取。

WASM 世界和道具脚本可以读取任意玩家 avatar 根对象的 `Animator` 上的核心参数，但无法修改。先在 `CVR.Player` 上调用 `GetWornAvatar()` 获取 avatar，再调用 `GetRootObject()` 获取其根对象，然后调用 `GetComponent<Animator>()` 及 `GetFloat`、`GetBool` 或 `GetInteger`。每一步都要检查是否为 `null`，因为当前客户端可能尚未加载该玩家的 avatar：可能仍在加载、已被屏蔽或过滤、被强制替换为 Lookalike，或持续隐藏一段时间后被卸载。仅因距离或观看者的 Max Shown Avatar Limit 设置而隐藏的玩家会显示为 [Lookalike](/avatars/lookalikes)，但在游戏卸载 avatar 前，`GetWornAvatar()` 仍会返回该 avatar（Unload Hidden Avatars After 默认为 60 秒）。如果玩家因 Cull Avatars by View 设置而隐藏，该方法会持续返回 avatar，因为视野剔除不会导致卸载。这两种情况下，根对象均为非活动状态，核心参数会停止更新，直到 avatar 再次显示（参见[缩放与剔除](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)）。每次需要 Animator 时都应重新获取，因为玩家更换 avatar 或隐藏的 avatar 重新加载时，它会被替换。读取控制器未声明的参数时会得到 `0`。写入方法会抛出异常，因为该 avatar 不属于脚本自身的内容（`... requires Self scope, the target object is ExternalContent.`）。在 avatar 脚本中，`GetComponent` 和读取方法也会抛出异常，与所有需要访问检查的调用一样（参见[参数写入方式](/avatars/parameter-setters/#wasm-scripts)）。

以下世界或道具脚本会在本地玩家用左手做出指向手势且 `Grounded` 为真时，每帧输出一条日志。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

测试时，可使用 OSC 监视器监听游戏的发送端口来观察参数值。每当已声明的参数值发生变化时，游戏都会通过 OSC 报告该值，包括核心参数（参见 [OSC](/avatars/osc/)）。
