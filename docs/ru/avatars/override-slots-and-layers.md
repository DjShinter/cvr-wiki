---
title: "Слоты переопределения и слои"
description: "Имена слотов переопределения клипов в Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), константы имён слоёв и управление весом слоёв рук при воспроизведении эмоций старого формата."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Для эмоций, переключателей и анимаций посадки и смерти игра ищет нужные слоты переопределения по имени в `AnimatorOverrideController` аватара. К четырём слоям Animator игра тоже обращается по имени. Пока воспроизводится эмоция старого формата, вес слоёв `LeftHand` и `RightHand` равен `0`, чтобы движения рук из этих слоёв не накладывались на анимацию эмоции.

## Слоты эмоций [#emote-slots]

| Имя слота | Имя клипа по умолчанию | Назначение |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Эмоция 1 по умолчанию |
| `Emote2` | `Bow` | Эмоция 2 по умолчанию |
| `Emote3` | `Die` | Эмоция 3 по умолчанию. В этот слот также временно подставляется анимация смерти (см. ниже). |
| `Emote4` | `Backflip` | Эмоция 4 по умолчанию |
| `Emote5` | `Point` | Эмоция 5 по умолчанию |
| `Emote6` | `Sad` | Эмоция 6 по умолчанию |
| `Emote7` | `Salute` | Эмоция 7 по умолчанию |
| `Emote8` | `Dance` | Эмоция 8 по умолчанию |

Имена из первых двух столбцов хранятся в массивах. В `AvatarAnimatorManager.DefaultEmoteSlotNames` перечислены имена слотов, по которым `AnimatorOverrideController` ищет клипы, а в `AvatarAnimatorManager.DefaultEmoteNames` указаны имена клипов по умолчанию.

При настройке аватара `FindLegacyEmotesAndToggles()` просматривает `_originalOverrides` и собирает в `_legacyOverrideEmoteNames` имена клипов для всех переопределённых слотов. Меню получает этот список через `AvatarAnimatorManager.GetLegacyEmoteNames()`, поэтому игроки видят имя подставленного клипа как название эмоции.

## Слоты переключателей [#toggle-slots]

| Имя слота | Индекс в списке переключателей |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Названия состояний в меню тоже берутся из имён подставленных клипов (`AvatarAnimatorManager.GetLegacyToggleNames()`), а подписи по умолчанию заданы как `Default, State 1..State 7`. Какой слот активен, определяет целочисленный параметр Animator `Toggle` (см. [Параметры Animator](/avatars/animator-parameters/)).

## Особые слоты [#special-slots]

### `LocSitting` [#locsitting]

Если для сиденья задана пользовательская анимация посадки (`overrideAnimation`), `CVRSeat` использует этот слот. Когда игрок меняет сиденье, `PlayerBase.SetSeat` применяет анимацию следующим образом.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Клип применяется ко всем копиям аватара, поэтому анимацию посадки видят и другие игроки. На удалённых копиях игра определяет сиденье по флагу посадки и родительскому объекту, относительно которого синхронизируется движение игрока. Если игрок остаётся на сиденье, игра повторно подставляет клип при загрузке или смене аватара. До версии 2026.4.0 анимация сиденья применялась только к локальному аватару.

В стандартном контроллере этот слот служит только для переопределения, и клипа с таким именем в нём по умолчанию нет.

### `Emote3` (анимация смерти) [#emote3-death-animation]

Метод `PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` временно подставляет в слот `Emote3` клип анимации смерти и после его воспроизведения возвращает прежний клип.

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

Если для слота `Emote3` (Die) задан пользовательский клип, по окончании анимации смерти игра восстановит именно его. Сам клип анимации смерти передаёт боевая система мира, в котором находится аватар.

## Константы имён слоёв Animator [#animator-layer-name-constants]

Имена четырёх слоёв, к которым обращается игра, заданы в `AvatarDefinitions`.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Вес слоя `Toggles` игра оставляет прежним, а константа с его именем нужна для стандартного контроллера аватара и переопределения клипов.

## Настройка контроллера [#controller-setup]

При загрузке аватара `AvatarAnimatorManager.SetupManager` проверяет, какой контроллер назначен компоненту Animator. Для `AnimatorOverrideController` игра заполняет слоты без переопределений стандартными анимациями с помощью `CVRAnimatorManager.ReplaceDefaultAnimations`, а любой другой контроллер заменяет стандартным контроллером аватара.

## Вес слоёв рук во время эмоций старого формата [#legacy-emote-layer-weight-gating]

При каждом позднем обновлении игра вызывает для локального аватара `PlayerBase.LegacyEmoteCheck()`. Этот метод получает результат `AnimatorManager.IsLegacyEmotePlaying()` и передаёт его в `ApplyEmoteState`.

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

Метод `IsLegacyEmotePlaying()` проверяет имя текущего клипа в слое `Locomotion/Emotes` и возвращает `true`, если в нём есть `Emote` или оно совпадает с одним из имён клипов, подставленных в слоты эмоций. Поэтому слои рук отключаются на время воспроизведения любой эмоции из списка переопределений, в том числе пользовательской.

Для удалённых аватаров эта проверка не выполняется, поскольку пакет движения уже содержит состояние IK, которое показывает, воспроизводится ли эмоция у игрока, использующего аватар. Каждый принимающий клиент передаёт это состояние в `ApplyEmoteState`, чтобы включать и отключать слои рук так же, как на клиенте этого игрока.

Если в слое `Locomotion/Emotes` используется клип, который не должен отключать слои рук, задайте ему имя без `Emote`, отличное от имён клипов в списке переопределений. Это условие легко нарушить при переименовании, поэтому такой клип проще поместить в отдельный слой.
