---
title: "오버라이드 슬롯과 레이어"
description: "Animator 클립 오버라이드 이름(Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), 게임이 참조하는 레이어 이름 상수, 레거시 이모트 재생 중에 손 레이어를 끄는 방식을 설명합니다."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

이모트, 토글, 앉기, 사망 애니메이션을 적용할 때 게임은 아바타의 `AnimatorOverrideController`에서 정해진 클립 오버라이드 이름을 찾습니다. 게임은 Animator 레이어 네 개도 이름으로 참조합니다. 레거시 이모트가 재생되는 동안에는 손동작이 이모트와 충돌하지 않도록 `LeftHand`와 `RightHand` 레이어의 가중치를 `0`으로 설정합니다.

## 이모트 슬롯

| 슬롯 이름 | 기본 클립 이름 | 용도 |
|-----------|-------------------|------|
| `Emote1` | `Wave` | 기본 이모트 1 |
| `Emote2` | `Bow` | 기본 이모트 2 |
| `Emote3` | `Die` | 기본 이모트 3. 사망 애니메이션 오버라이드에도 잠시 사용합니다(아래 참고). |
| `Emote4` | `Backflip` | 기본 이모트 4 |
| `Emote5` | `Point` | 기본 이모트 5 |
| `Emote6` | `Sad` | 기본 이모트 6 |
| `Emote7` | `Salute` | 기본 이모트 7 |
| `Emote8` | `Dance` | 기본 이모트 8 |

두 열의 값은 각각 배열로 제공됩니다. `AvatarAnimatorManager.DefaultEmoteSlotNames`에는 `AnimatorOverrideController`가 찾는 슬롯 이름이, `AvatarAnimatorManager.DefaultEmoteNames`에는 기본 클립 이름이 들어 있습니다.

아바타를 설정할 때 `FindLegacyEmotesAndToggles()`는 `_originalOverrides`를 순회하며 교체된 각 슬롯의 오버라이드 클립 이름을 `_legacyOverrideEmoteNames`에 기록합니다. 메뉴는 나중에 `AvatarAnimatorManager.GetLegacyEmoteNames()`에서 이 목록을 가져와 이모트 이름으로 표시합니다. 플레이어에게는 제작자가 붙인 클립 이름이 그대로 보입니다.

## 토글 슬롯

| 슬롯 이름 | 토글 목록의 인덱스 |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

메뉴에 표시되는 토글 이름도 `AvatarAnimatorManager.GetLegacyToggleNames()`가 가져오는 오버라이드 클립 이름을 따릅니다. 기본 이름은 `Default, State 1..State 7`입니다. 현재 사용할 슬롯은 정수형 Animator 파라미터 `Toggle`로 선택합니다([Animator 파라미터](/avatars/animator-parameters/) 참고).

## 특수 슬롯

### `LocSitting`

좌석에서 커스텀 앉기 애니메이션을 제공하면 `CVRSeat`가 이 슬롯을 사용합니다. `PlayerSetup.SetSittingAnimation(AnimationClip clip)`에서 다음을 호출합니다.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

기본 컨트롤러에는 이 이름의 기본 클립이 없습니다. 이 슬롯은 오버라이드 대상으로만 쓰입니다.

:::note[public-nightly 반영 예정]
빌드 27075534(2026-12-02)부터 좌석의 커스텀 앉기 애니메이션은 각 클라이언트에 있는 내 아바타의 `LocSitting` 슬롯에 들어갑니다. 따라서 다른 플레이어에게도 같은 애니메이션이 보입니다. 앉은 상태에서 아바타를 불러오거나 교체해도 애니메이션이 다시 적용됩니다.
:::

### `Emote3`(사망 애니메이션)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)`은 `Emote3` 오버라이드를 잠시 교체하고, 새 클립을 재생한 뒤 기존 클립으로 되돌립니다.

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

`Emote3`("Die")의 오버라이드를 직접 만들었다면 사망 애니메이션이 끝났을 때 그 오버라이드로 돌아갑니다. 재생할 사망 애니메이션 클립은 월드의 전투 시스템에서 제공하며, 아바타의 클립을 사용하지 않습니다.

## Animator 레이어 이름 상수

`AvatarDefinitions`는 게임이 참조하는 레이어 이름 네 개를 정의합니다.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

게임은 `Toggles` 레이어의 가중치를 변경하지 않습니다. 이 상수는 기본 아바타 컨트롤러와 오버라이드 작업에 사용됩니다.

## 컨트롤러 설정

아바타를 불러올 때 `AvatarAnimatorManager.SetupManager`가 Animator의 컨트롤러를 확인합니다. 컨트롤러가 `AnimatorOverrideController`이면 게임은 오버라이드하지 않은 슬롯을 기본 애니메이션으로 채웁니다(`CVRAnimatorManager.ReplaceDefaultAnimations`). 다른 유형의 컨트롤러는 게임의 기본 아바타 컨트롤러로 교체됩니다.

## 레거시 이모트 재생 중 레이어 가중치 조정

로컬 아바타에서는 Late Update마다 `PlayerBase.LegacyEmoteCheck()`가 실행되어 `AnimatorManager.IsLegacyEmotePlaying()`의 결과를 `ApplyEmoteState`에 넘깁니다.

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

`IsLegacyEmotePlaying()`은 `Locomotion/Emotes` 레이어의 현재 클립을 확인합니다. 클립 이름에 `Emote`가 들어 있거나 오버라이드 이모트 이름 중 하나와 일치하면 `true`를 반환합니다. 따라서 직접 만든 이모트를 포함해 오버라이드 목록에 있는 이모트는 재생 중에 손 레이어를 끕니다.

원격 아바타에서는 이 검사를 실행하지 않습니다. 아바타를 사용하는 플레이어의 클라이언트가 이모트 재생 여부를 IK 상태로 이동 패킷에 담아 보내면, 원격 클라이언트는 그 값으로 `ApplyEmoteState`를 호출합니다. 이렇게 원격 아바타의 손 레이어도 착용자 쪽 상태를 따릅니다.

`Locomotion/Emotes` 레이어에서 이모트가 아닌 클립을 재생하면서 손 레이어를 유지하려면 클립 이름에 `Emote`가 들어가면 안 되며 오버라이드 이름과도 일치하면 안 됩니다. 이름을 바꾸다가 이 조건을 어기기 쉬우므로 해당 클립은 별도 레이어에 두는 편이 깔끔합니다.
