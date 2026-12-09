---
title: "오버라이드 슬롯과 레이어"
description: "Animator의 클립 오버라이드 이름(Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting)과 레이어 이름 상수, 레거시 이모트 재생 중에 손 레이어를 제어하는 방식을 설명합니다."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

게임은 이모트, 토글, 착석 애니메이션과 사망 애니메이션을 적용할 때 아바타의 `AnimatorOverrideController`에서 용도별로 정해진 클립 오버라이드 이름을 찾습니다. Animator 레이어 네 개도 이름으로 참조하는데, 레거시 이모트가 재생되는 동안에는 손동작이 이모트에 영향을 주지 않도록 `LeftHand`와 `RightHand` 레이어의 가중치를 `0`으로 설정합니다.

## 이모트 슬롯 [#emote-slots]

| 슬롯 이름 | 기본 클립 이름 | 용도 |
|-----------|-------------------|------|
| `Emote1` | `Wave` | 기본 이모트 1 |
| `Emote2` | `Bow` | 기본 이모트 2 |
| `Emote3` | `Die` | 기본 이모트 3이며, 아래의 사망 애니메이션 오버라이드에도 잠시 사용됩니다. |
| `Emote4` | `Backflip` | 기본 이모트 4 |
| `Emote5` | `Point` | 기본 이모트 5 |
| `Emote6` | `Sad` | 기본 이모트 6 |
| `Emote7` | `Salute` | 기본 이모트 7 |
| `Emote8` | `Dance` | 기본 이모트 8 |

슬롯 이름과 기본 클립 이름은 각각 배열로 제공됩니다. `AvatarAnimatorManager.DefaultEmoteSlotNames`에는 `AnimatorOverrideController`가 조회하는 슬롯 이름이, `AvatarAnimatorManager.DefaultEmoteNames`에는 해당 슬롯의 기본 클립 이름이 담겨 있습니다.

아바타를 설정할 때 `FindLegacyEmotesAndToggles()`는 `_originalOverrides`의 각 항목을 확인해 클립을 교체한 슬롯마다 오버라이드 클립 이름을 `_legacyOverrideEmoteNames`에 기록합니다. 이후 메뉴가 `AvatarAnimatorManager.GetLegacyEmoteNames()`로 이 목록을 읽어 이모트 이름으로 표시하므로, 제작자가 붙인 클립 이름이 플레이어에게 그대로 보입니다.

## 토글 슬롯 [#toggle-slots]

| 슬롯 이름 | 토글 목록 인덱스 |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

메뉴의 토글 이름도 `AvatarAnimatorManager.GetLegacyToggleNames()`로 가져온 오버라이드 클립 이름을 쓰며, 기본 이름은 `Default, State 1..State 7`입니다. 현재 사용할 슬롯은 정수 타입인 `Toggle` 값으로 정하며, 이 값의 범위는 [Animator 파라미터](/avatars/animator-parameters/)에 나와 있습니다.

## 특수 슬롯 [#special-slots]

### `LocSitting` [#locsitting]

좌석에 커스텀 착석 애니메이션(`overrideAnimation`)이 지정되어 있으면 `CVRSeat`는 이 슬롯을 사용합니다. 플레이어가 앉은 좌석이 바뀌면 `PlayerBase.SetSeat`가 다음과 같이 적용합니다.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

모든 클라이언트에서 착석한 플레이어의 아바타에 이 동작을 적용하므로 다른 플레이어에게도 착석 애니메이션이 보입니다. 원격 복사본은 착석 플래그와 플레이어가 연결된 이동 부모를 바탕으로 좌석을 찾습니다. 계속 앉아 있는 동안 아바타를 불러오거나 교체하면 클립을 다시 적용합니다. 2026.4.0 이전에는 착석한 플레이어의 로컬 아바타에만 좌석 애니메이션을 적용했습니다.

이 슬롯은 오버라이드 대상으로만 쓰이며, 게임의 기본 컨트롤러에는 이 이름의 기본 클립이 없습니다.

### `Emote3` 사망 애니메이션 오버라이드 [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)`은 `Emote3`의 클립을 사망 애니메이션으로 잠시 교체해 재생한 뒤 원래 클립을 복원합니다.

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

`Emote3` 슬롯의 기본 클립인 Die를 커스텀 클립으로 교체해 두었다면 사망 애니메이션이 끝났을 때 그 커스텀 클립을 복원합니다. 여기서 재생하는 사망 애니메이션은 아바타에 들어 있는 클립과 별개로, 월드가 전투 시스템을 통해 제공합니다.

## Animator 레이어 이름 상수 [#animator-layer-name-constants]

게임에서 참조하는 Animator 레이어 이름 네 개는 `AvatarDefinitions`에 상수로 정의되어 있습니다.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

`Toggles` 레이어 이름 상수는 기본 아바타 컨트롤러와 오버라이드 작업에 쓰이며, 게임은 이 레이어의 가중치를 변경하지 않습니다.

## 컨트롤러 설정 [#controller-setup]

아바타를 불러오면 `AvatarAnimatorManager.SetupManager`가 Animator의 컨트롤러를 확인합니다. `AnimatorOverrideController`를 사용 중이면 게임은 클립을 교체하지 않은 슬롯에 기본 애니메이션을 채워 넣고(`CVRAnimatorManager.ReplaceDefaultAnimations`), 그 밖의 컨트롤러는 게임의 기본 아바타 컨트롤러로 교체합니다.

## 레거시 이모트의 손 레이어 가중치 제어 [#legacy-emote-layer-weight-gating]

게임은 로컬 아바타의 Late Update마다 `PlayerBase.LegacyEmoteCheck()`를 실행해 `AnimatorManager.IsLegacyEmotePlaying()`으로 이모트 재생 여부를 확인하고, 그 결과를 `ApplyEmoteState`에 전달합니다.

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

`IsLegacyEmotePlaying()`은 `Locomotion/Emotes` 레이어에서 현재 재생 중인 클립의 이름에 `Emote`가 들어 있거나 그 이름이 오버라이드 이모트 이름과 일치하면 `true`를 반환합니다. 따라서 오버라이드 목록에 등록된 이모트는 커스텀 클립을 쓰더라도 재생 중에 손 레이어를 끕니다.

원격 아바타에서는 이 검사를 생략하고, 착용자의 클라이언트가 이동 패킷에 IK 상태로 담아 보낸 이모트 재생 여부를 사용합니다. 각 수신 클라이언트는 이 값으로 `ApplyEmoteState`를 호출하므로 원격 아바타의 손 레이어도 착용자 쪽 상태와 맞춰집니다.

`Locomotion/Emotes` 레이어에서 일반 클립을 재생하면서 손 레이어의 가중치를 유지하려면 클립 이름에 `Emote`가 없어야 하고 오버라이드 이름과도 겹치지 않아야 합니다. 클립 이름을 바꾸면 이 조건을 놓치기 쉬우므로 별도 레이어에 두는 편이 간단합니다.
