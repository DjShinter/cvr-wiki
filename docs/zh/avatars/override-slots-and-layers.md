---
title: "覆盖槽位与动画层"
description: "Animator 动画片段覆盖名（Emote1..Emote8、ToggleDefault..ToggleState7、LocSitting）、游戏使用的动画层名称常量，以及旧版表情动作如何控制手部动画层。"
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

播放表情动作、切换状态、坐下或播放死亡动画时，游戏会在你角色的 `AnimatorOverrideController` 上按指定名称查找动画片段覆盖。游戏还会按名称访问四个 Animator 动画层。播放旧版表情动作时，游戏会把 `LeftHand` 和 `RightHand` 层的权重设为 `0`，避免手势动画干扰表情动作。

## 表情动作槽位

| 槽位名 | 默认动画片段名 | 用途 |
|-----------|-------------------|------|
| `Emote1` | `Wave` | 默认表情动作 1 |
| `Emote2` | `Bow` | 默认表情动作 2 |
| `Emote3` | `Die` | 默认表情动作 3，也会临时用于覆盖死亡动画，见下文 |
| `Emote4` | `Backflip` | 默认表情动作 4 |
| `Emote5` | `Point` | 默认表情动作 5 |
| `Emote6` | `Sad` | 默认表情动作 6 |
| `Emote7` | `Salute` | 默认表情动作 7 |
| `Emote8` | `Dance` | 默认表情动作 8 |

这两列各有一个对应的数组。`AvatarAnimatorManager.DefaultEmoteSlotNames` 保存槽位名，供 `AnimatorOverrideController` 查找。`AvatarAnimatorManager.DefaultEmoteNames` 保存默认动画片段名。

初始化角色时，`FindLegacyEmotesAndToggles()` 会遍历 `_originalOverrides`，把每个已覆盖槽位的替换片段名记到 `_legacyOverrideEmoteNames`。菜单通过 `AvatarAnimatorManager.GetLegacyEmoteNames()` 取出这份列表作为表情动作名称，所以玩家看到的就是你给动画片段起的名字。

## 切换槽位

| 槽位名 | 在切换列表中的索引 |
|-----------|----------------------|
| `ToggleDefault` | `0`（Default） |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

菜单标签同样来自替换片段名（`AvatarAnimatorManager.GetLegacyToggleNames()`），默认使用 `Default, State 1..State 7`。整数 Animator 参数 `Toggle` 用来选择当前槽位，参见 [Animator 参数](/avatars/animator-parameters/)。

## 特殊槽位

### `LocSitting`

座位提供自定义坐姿动画时，`CVRSeat` 会使用此槽位。`PlayerSetup.SetSittingAnimation(AnimationClip clip)` 会执行以下调用。

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

游戏自带的控制器中没有这个名称的默认片段。该槽位只用作覆盖目标。

:::note[Coming in public-nightly]
从构建版本 27075534（2026-12-02）起，每个客户端都会在自己的角色副本上，把座位的自定义坐姿动画写入 `LocSitting` 槽位，所以其他玩家也能看到。如果你在保持坐姿时加载或更换角色，游戏也会重新写入该动画。
:::

### `Emote3`（死亡动画）

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` 会临时替换 `Emote3` 的覆盖片段，播放结束后再恢复原来的片段。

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

如果你给 `Emote3`（「Die」）设了自定义覆盖，死亡动画播完后就会恢复成你的版本。死亡动画片段由世界通过战斗系统提供。

## Animator 动画层名称常量

`AvatarDefinitions` 声明了游戏会引用的四个动画层名称。

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

游戏不会调整 `Toggles` 层的权重。这个常量供默认角色控制器和配置覆盖动画时使用。

## 控制器初始化

角色加载时，`AvatarAnimatorManager.SetupManager` 会检查 Animator 的控制器。如果它是 `AnimatorOverrideController`，游戏就会用 `CVRAnimatorManager.ReplaceDefaultAnimations` 给你没有覆盖的槽位补上默认动画。其他类型的控制器都会被替换成游戏的默认角色控制器。

## 旧版表情动作对手部动画层权重的控制

对本地角色，`PlayerBase.LegacyEmoteCheck()` 会在每次延迟更新时运行，并把 `AnimatorManager.IsLegacyEmotePlaying()` 的结果传给 `ApplyEmoteState`。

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

`IsLegacyEmotePlaying()` 会检查 `Locomotion/Emotes` 层当前播放的动画片段。返回 `true` 的条件是片段名包含 `Emote`，或与任一覆盖后的表情动作同名。因此，覆盖列表里的任何表情动作在播放时都会关闭手部动画层，包括你自己制作的动作。

远端角色不会运行这项检查。使用角色的玩家客户端会在移动数据包中发送表示表情动作正在播放的 IK 状态。各远端客户端用收到的状态调用 `ApplyEmoteState`，从而让远端的手部表现与角色使用者一致。

如果你想在 `Locomotion/Emotes` 层播放普通片段，并让手部动画层继续生效，片段名就不能包含 `Emote`，也不能与任何覆盖片段同名。以后给片段改名时很容易打破这个条件，放到单独的动画层更稳妥。
