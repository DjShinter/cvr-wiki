---
title: "Слоты переопределения и слои"
description: "Имена слотов переопределения клипов Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), константы имён слоёв и отключение слоёв рук во время эмоций старого формата."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Для эмоций, переключателей, анимаций посадки и смерти игра ищет в `AnimatorOverrideController` аватара слоты переопределения клипов с заданными именами. Игра также обращается по имени к четырём слоям Animator. Пока проигрывается эмоция старого формата, игра ставит вес слоёв `LeftHand` и `RightHand` в `0`, чтобы анимация рук не перебивала эмоцию.

## Слоты эмоций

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

Имена из первых двух столбцов доступны в массивах. В `AvatarAnimatorManager.DefaultEmoteSlotNames` хранятся имена слотов, которые ищет `AnimatorOverrideController`. В `AvatarAnimatorManager.DefaultEmoteNames` хранятся имена клипов по умолчанию.

При настройке аватара `FindLegacyEmotesAndToggles()` обходит `_originalOverrides` и записывает в `_legacyOverrideEmoteNames` имя клипа, подставленного в каждый переопределённый слот. Меню получает этот список через `AvatarAnimatorManager.GetLegacyEmoteNames()` и показывает имя вашего клипа как название эмоции.

## Слоты переключателей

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

Подписи в меню также берутся из имён подставленных клипов (`AvatarAnimatorManager.GetLegacyToggleNames()`). По умолчанию используются `Default, State 1..State 7`. Целочисленный параметр Animator `Toggle` выбирает активный слот (см. [Параметры Animator](/avatars/animator-parameters/)).

## Особые слоты

### `LocSitting`

`CVRSeat` использует этот слот, если у сиденья задана своя анимация посадки. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` вызывает следующий метод:

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

В стандартном контроллере нет клипа с таким именем. Слот нужен только для подстановки клипа.

:::note[Coming in public-nightly]
Со сборки 27075534 (2026-12-02) пользовательская анимация посадки записывается в слот `LocSitting` у всех копий вашего аватара. Её видят и другие игроки. Игра также восстанавливает анимацию, если ваш аватар загружается или меняется, пока вы сидите.
:::

### `Emote3` (анимация смерти)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` временно подставляет в `Emote3` другой клип, проигрывает его, затем восстанавливает прежний:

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

Если вы назначили свой клип для `Emote3` («Die»), игра восстановит его после анимации смерти. Клип анимации смерти поступает через боевую систему из мира, в котором находится аватар.

## Константы имён слоёв Animator

В `AvatarDefinitions` объявлены четыре имени слоёв, к которым обращается игра:

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Игра не меняет вес слоя `Toggles`. Константа предусмотрена для стандартного контроллера аватара и работы с переопределениями.

## Настройка контроллера

При загрузке аватара `AvatarAnimatorManager.SetupManager` проверяет контроллер компонента Animator. Если это `AnimatorOverrideController`, игра подставляет стандартные анимации в слоты, которые вы не переопределили (`CVRAnimatorManager.ReplaceDefaultAnimations`). Любой другой контроллер игра заменяет стандартным контроллером аватара.

## Вес слоёв рук во время эмоций старого формата

На локальном аватаре `PlayerBase.LegacyEmoteCheck()` выполняется при каждом позднем обновлении и передаёт результат `AnimatorManager.IsLegacyEmotePlaying()` в `ApplyEmoteState`:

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

`IsLegacyEmotePlaying()` проверяет текущий клип на слое `Locomotion/Emotes` и возвращает `true`, если имя клипа содержит `Emote` или совпадает с именем одного из клипов, подставленных в слоты эмоций. Поэтому любая эмоция из списка переопределений, в том числе ваша, отключает слои рук на время воспроизведения.

Удалённые аватары эту проверку не выполняют. Клиент игрока, использующего аватар, передаёт в пакете движения состояние IK, показывающее, проигрывается ли эмоция. Каждый принимающий клиент вызывает `ApplyEmoteState` с этим значением, поэтому вес слоёв рук на удалённых копиях аватара следует состоянию локального аватара.

Если вам нужен обычный клип на слое `Locomotion/Emotes` и вы хотите сохранить вес слоёв рук, имя клипа не должно содержать `Emote` или совпадать с именем клипа из списка переопределений. Это условие легко нарушить при переименовании, поэтому проще вынести клип на отдельный слой.
