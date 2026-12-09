---
title: "覆盖槽位与动画层"
description: "Animator 动画片段的覆盖槽位（Emote1..Emote8、ToggleDefault..ToggleState7、LocSitting）、游戏引用的动画层名称常量，以及旧版表情动作对手部动画层权重的影响。"
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

播放表情动作、切换状态、就座或播放死亡动画时，游戏会按指定槽位名在 avatar 的 `AnimatorOverrideController` 中查找覆盖动画片段。游戏还会按名称引用四个动画层。旧版表情动作播放期间，游戏会将 `LeftHand` 和 `RightHand` 层的权重设为 `0`，以免手部动画干扰表情动作。

## 表情动作槽位 [#emote-slots]

| 槽位名 | 默认动画片段名 | 用途 |
|-----------|-------------------|------|
| `Emote1` | `Wave` | 默认表情动作 1 |
| `Emote2` | `Bow` | 默认表情动作 2 |
| `Emote3` | `Die` | 默认表情动作 3，战斗死亡动画会临时占用此槽位（见下文） |
| `Emote4` | `Backflip` | 默认表情动作 4 |
| `Emote5` | `Point` | 默认表情动作 5 |
| `Emote6` | `Sad` | 默认表情动作 6 |
| `Emote7` | `Salute` | 默认表情动作 7 |
| `Emote8` | `Dance` | 默认表情动作 8 |

槽位名和默认动画片段名分别存放在两个数组中。`AvatarAnimatorManager.DefaultEmoteSlotNames` 保存槽位名，供 `AnimatorOverrideController` 查找，`AvatarAnimatorManager.DefaultEmoteNames` 则保存默认动画片段名。

初始化 avatar 时，`FindLegacyEmotesAndToggles()` 会遍历 `_originalOverrides`，将各个已覆盖槽位中的替换片段名写入 `_legacyOverrideEmoteNames`。菜单通过 `AvatarAnimatorManager.GetLegacyEmoteNames()` 读取这份列表，因此菜单上的表情动作名称就是对应的动画片段名。

## 切换槽位 [#toggle-slots]

| 槽位名 | 切换状态列表中的索引 |
|-----------|----------------------|
| `ToggleDefault` | `0`（Default） |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

菜单上的切换状态名称也取自替换片段名，由 `AvatarAnimatorManager.GetLegacyToggleNames()` 提供，默认名称为 `Default, State 1..State 7`。当前启用的槽位由 Animator 的整数参数 `Toggle` 决定，参见 [Animator 参数](/avatars/animator-parameters/)。

## 特殊槽位 [#special-slots]

### `LocSitting` [#locsitting]

如果座位提供了自定义坐姿动画（`overrideAnimation`），`CVRSeat` 会使用这个槽位。玩家所坐的座位发生变化时，`PlayerBase.SetSeat` 会按以下方式应用动画。

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

各客户端都会在就座玩家的 avatar 副本上执行此操作，因此其他玩家也能看到该坐姿动画。远端副本根据就座标志位和玩家所附着的移动父级识别座位。玩家保持就座时，如果 avatar 完成加载或被更换，游戏也会重新应用该动画片段。2026.4.0 之前，只有就座玩家自己客户端上的 avatar 副本会应用座位动画。

游戏自带的控制器没有同名的默认动画片段，此槽位只用于接收覆盖动画。

### `Emote3`（死亡动画） [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` 会将死亡动画临时设为 `Emote3` 的覆盖片段，播放完毕后恢复原来的覆盖配置。

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

如果 avatar 为 `Emote3`（「Die」）配置了自定义覆盖片段，死亡动画播放结束后，游戏会恢复该自定义片段。死亡动画片段由世界通过战斗系统提供，来源与 avatar 的覆盖配置无关。

## Animator 动画层名称常量 [#animator-layer-name-constants]

游戏引用的四个动画层名称定义在 `AvatarDefinitions` 中。

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

`Toggles` 的名称常量供默认 avatar 控制器和动画覆盖配置使用，游戏运行时不会修改该层的权重。

## 控制器初始化 [#controller-setup]

加载 avatar 时，`AvatarAnimatorManager.SetupManager` 会检查 Animator 使用的控制器。如果是 `AnimatorOverrideController`，游戏会通过 `CVRAnimatorManager.ReplaceDefaultAnimations` 为尚未覆盖的槽位填入默认动画。如果是其他类型，游戏会换用默认的 avatar 控制器。

## 旧版表情动作与手部动画层权重 [#legacy-emote-layer-weight-gating]

在每次后期更新中，游戏都会为本地 avatar 运行 `PlayerBase.LegacyEmoteCheck()`，并将 `AnimatorManager.IsLegacyEmotePlaying()` 的结果交给 `ApplyEmoteState`。

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` 根据 `Locomotion/Emotes` 层当前播放的片段名判断是否返回 `true`，条件是片段名包含 `Emote` 或与任一覆盖后的表情动作同名。因此，覆盖列表中的表情动作都会在播放时关闭手部动画层，自定义动作也不例外。

远端 avatar 的手部动画层状态由佩戴者的客户端决定。发送端在移动数据包中附带表示表情动作是否在播放的 IK 状态，各接收端据此调用 `ApplyEmoteState`，使远端副本的手部表现与佩戴者一致，无需在远端再次检查动画片段。

在 `Locomotion/Emotes` 层播放非表情动作片段时，如需保留手部动画层的效果，片段名须避开 `Emote`，也不得与任何覆盖片段同名。重命名时容易破坏这一条件，因此更稳妥的做法是将该片段放到单独的动画层。
