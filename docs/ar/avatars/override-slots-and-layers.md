---
title: "خانات الاستبدال والطبقات"
description: "أسماء خانات استبدال مقاطع الحركة في Animator، من Emote1 إلى Emote8، ومن ToggleDefault إلى ToggleState7، وLocSitting، وثوابت أسماء الطبقات التي يستخدمها المحرّك، وتعطيل طبقتَي اليدين أثناء الحركات التعبيرية القديمة."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

تشغّل اللعبة الحركات التعبيرية وحالات التبديل وحركتَي الجلوس والموت بالبحث عن المقاطع البديلة بأسماء محدّدة في `AnimatorOverrideController` للأفاتار. كما تشير إلى أربع طبقات في مكوّن Animator بأسمائها، وتضبط وزن كلّ من طبقتَي `LeftHand` و`RightHand` على `0` أثناء تشغيل حركة تعبيرية قديمة حتى لا تتداخل معها حركة اليدين.

## خانات الحركات التعبيرية [#emote-slots]

| اسم الخانة | اسم المقطع الافتراضي | الدور |
|-----------|-------------------|------|
| `Emote1` | `Wave` | الحركة التعبيرية الافتراضية 1 |
| `Emote2` | `Bow` | الحركة التعبيرية الافتراضية 2 |
| `Emote3` | `Die` | الحركة التعبيرية الافتراضية 3. تُستخدم أيضًا مؤقتًا لتشغيل حركة الموت (انظر أدناه). |
| `Emote4` | `Backflip` | الحركة التعبيرية الافتراضية 4 |
| `Emote5` | `Point` | الحركة التعبيرية الافتراضية 5 |
| `Emote6` | `Sad` | الحركة التعبيرية الافتراضية 6 |
| `Emote7` | `Salute` | الحركة التعبيرية الافتراضية 7 |
| `Emote8` | `Dance` | الحركة التعبيرية الافتراضية 8 |

تتاح أسماء العمودين على هيئة مصفوفتين، إذ تضمّ `AvatarAnimatorManager.DefaultEmoteSlotNames` أسماء الخانات التي يبحث عنها `AnimatorOverrideController`، وتضمّ `AvatarAnimatorManager.DefaultEmoteNames` أسماء المقاطع الافتراضية.

عند إعداد الأفاتار، تفحص الدالة `FindLegacyEmotesAndToggles()` عناصر `_originalOverrides` وتدوّن في `_legacyOverrideEmoteNames` اسم كلّ مقطع بديل عُيّن في إحدى الخانات. وتسترجع قائمة الحركات التعبيرية هذه الأسماء لاحقًا عبر `AvatarAnimatorManager.GetLegacyEmoteNames()`، فيظهر للاعب اسم المقطع البديل نفسه.

## خانات حالات التبديل [#toggle-slots]

| اسم الخانة | الفهرس في قائمة حالات التبديل |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

وتستمدّ القائمة تسميات حالات التبديل أيضًا من أسماء المقاطع البديلة عبر `AvatarAnimatorManager.GetLegacyToggleNames()`، وتعرض الأسماء الافتراضية `Default, State 1..State 7` عند غياب الأسماء البديلة. ويحدّد معامل Animator من النوع Int، واسمه `Toggle`، الخانة النشطة كما تبيّن صفحة [معاملات Animator](/avatars/animator-parameters/).

## خانات خاصة [#special-slots]

### `LocSitting` [#locsitting]

يستخدم `CVRSeat` هذه الخانة عندما يوفّر المقعد حركة جلوس مخصّصة في `overrideAnimation`. وعند تغيّر المقعد الذي يجلس فيه اللاعب، تطبّق `PlayerBase.SetSeat` الحركة كما يلي.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

تطبّق اللعبة الحركة في جميع نسخ الأفاتار، فيراها اللاعبون الآخرون أيضًا. ويحدّد عملاؤهم المقعد من بتّ حالة الجلوس وكائن الحركة الأب الذي يتبعه اللاعب. وتعيد اللعبة تطبيق المقطع إذا حُمّل الأفاتار أو تبدّل بينما ظلّ اللاعب جالسًا. قبل 2026.4.0، كانت اللعبة تطبّق حركة المقعد في النسخة المحلية من الأفاتار وحدها.

لا تضمّ وحدة التحكّم القياسية مقطعًا افتراضيًا بهذا الاسم، فهذه الخانة مخصّصة لاستقبال مقطع بديل فقط.

### `Emote3` (حركة الموت) [#emote3-death-animation]

تعيّن الدالة `PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` مقطع الموت مؤقتًا بدل المقطع المعيّن في خانة `Emote3`، ثم تشغّله وتعيد المقطع السابق عند الانتهاء.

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

إذا كان لخانة `Emote3` (Die) مقطع بديل مخصّص، تعيده اللعبة عند انتهاء حركة الموت. أمّا مقطع حركة الموت نفسه فيأتي من العالم عبر نظام القتال، ولا يؤخذ من الأفاتار.

## ثوابت أسماء طبقات Animator [#animator-layer-name-constants]

ترد أسماء الطبقات الأربع التي تشير إليها اللعبة في `AvatarDefinitions`.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

يُستخدم ثابت اسم الطبقة `Toggles` في وحدة التحكّم الافتراضية للأفاتار وفي عمليات استبدال المقاطع، ولا تغيّر اللعبة وزن هذه الطبقة.

## إعداد وحدة التحكّم في الحركة [#controller-setup]

عند تحميل الأفاتار، تفحص `AvatarAnimatorManager.SetupManager` وحدة التحكّم في الحركة التي يستخدمها مكوّن Animator. وإذا كانت من نوع `AnimatorOverrideController`، تملأ اللعبة كلّ خانة لم يُعيّن لها مقطع بديل بالحركة الافتراضية المقابلة عبر `CVRAnimatorManager.ReplaceDefaultAnimations`، وفي سائر الحالات تستبدل وحدة التحكّم بوحدة التحكّم الافتراضية للأفاتار.

## أوزان طبقتَي اليدين أثناء الحركات التعبيرية القديمة [#legacy-emote-layer-weight-gating]

في الأفاتار المحلي، تُنفَّذ `PlayerBase.LegacyEmoteCheck()` في كلّ تحديث متأخّر، وتمرّر نتيجة `AnimatorManager.IsLegacyEmotePlaying()` إلى `ApplyEmoteState`.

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

تفحص الدالة `IsLegacyEmotePlaying()` اسم المقطع الجاري تشغيله في طبقة `Locomotion/Emotes`، وتعيد `true` إذا تضمّن الاسم `Emote` أو طابق اسم إحدى الحركات التعبيرية البديلة. لذا تتعطّل طبقتا اليدين طوال تشغيل أيّ حركة تعبيرية مدرجة في قائمة الاستبدال، بما فيها الحركات المخصّصة.

يتولّى عميل اللاعب الذي يستخدم الأفاتار إرسال حالة «حركة تعبيرية قيد التشغيل» ضمن حالة الحركيات العكسية (IK) في حزمة الحركة، ويستدعي كلّ عميل مستقبِل `ApplyEmoteState` بهذه القيمة بدل إجراء الفحص على نسخته من الأفاتار. وهكذا تتبع حركة اليدين في تلك النسخ حالة اللاعب الذي يستخدم الأفاتار.

لتشغيل مقطع غير مخصّص لحركة تعبيرية في طبقة `Locomotion/Emotes` مع بقاء وزن طبقتَي اليدين فوق الصفر، يجب أن يخلو اسم المقطع من `Emote` وألا يطابق اسم أيّ مقطع بديل. وقد يكفي تغيير اسم المقطع للإخلال بهذا الشرط، لذا يسهل ضبط هذا السلوك باستخدام طبقة منفصلة للمقطع.
