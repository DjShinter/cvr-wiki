---
title: "خانات الاستبدال والطبقات"
description: "أسماء خانات استبدال مقاطع Animator مثل Emote1..Emote8 وToggleDefault..ToggleState7 وLocSitting، وثوابت أسماء الطبقات التي يستخدمها المحرّك، وكيف تعطّل الحركات التعبيرية القديمة طبقتَي اليدين."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

تبحث اللعبة عن خانات استبدال المقاطع بأسماء محدّدة في `AnimatorOverrideController` لشخصيتك لتشغيل الحركات التعبيرية وحالات التبديل وحركتَي الجلوس والموت. وتشير اللعبة أيضًا إلى أربع طبقات في Animator بأسمائها. وعند تشغيل حركة تعبيرية قديمة، تضبط وزن طبقتَي `LeftHand` و`RightHand` على `0` حتى لا تتداخل حركة اليدين مع الحركة التعبيرية.

## خانات الحركات التعبيرية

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

يتوفّر عمودا الأسماء على هيئة مصفوفتين. تحتوي `AvatarAnimatorManager.DefaultEmoteSlotNames` على أسماء الخانات التي يبحث عنها `AnimatorOverrideController`، وتحتوي `AvatarAnimatorManager.DefaultEmoteNames` على أسماء المقاطع الافتراضية.

عند إعداد الشخصية الافتراضية، تمرّ `FindLegacyEmotesAndToggles()` على `_originalOverrides` وتسجّل اسم المقطع البديل لكل خانة استُبدل مقطعها في `_legacyOverrideEmoteNames`. وتعرض القائمة لاحقًا هذه الأسماء للحركات التعبيرية عبر `AvatarAnimatorManager.GetLegacyEmoteNames()`، فيرى اللاعبون الاسم الذي أعطيته للمقطع.

## خانات حالات التبديل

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

تأتي التسميات الظاهرة في القائمة أيضًا من أسماء المقاطع البديلة عبر `AvatarAnimatorManager.GetLegacyToggleNames()`، وتكون افتراضيًا `Default, State 1..State 7`. ويحدّد معامل Animator الصحيح `Toggle` الخانة النشطة (انظر [معاملات Animator](/avatars/animator-parameters/)).

## خانات خاصة

### `LocSitting`

يستخدم `CVRSeat` هذه الخانة إذا وفّر المقعد حركة جلوس مخصّصة. وتنفّذ `PlayerSetup.SetSittingAnimation(AnimationClip clip)` الاستدعاء التالي.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

لا تحتوي وحدة التحكم الأصلية على مقطع افتراضي بهذا الاسم. وتُستخدم الخانة لتعيين مقطع بديل فقط.

:::note[Coming in public-nightly]
منذ البنية 27075534 (2026-12-02)، توضع حركة الجلوس المخصّصة للمقعد في خانة `LocSitting` في جميع نسخ شخصيتك، فيراها اللاعبون الآخرون أيضًا. وتُعيّن الحركة من جديد إذا حمّلت شخصيتك أو بدّلتها وأنت جالس.
:::

### `Emote3` (حركة الموت)

تضع `PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` مقطعًا مؤقتًا في خانة `Emote3` وتشغّله ثم تعيد المقطع السابق.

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

إذا كنت قد عيّنت مقطعًا بديلًا في `Emote3` (Die)، فستعيده اللعبة عند انتهاء حركة الموت. ويأتي مقطع حركة الموت نفسه من العالم عبر نظام القتال.

## ثوابت أسماء طبقات Animator

تعرّف `AvatarDefinitions` الأسماء الأربعة للطبقات التي تشير إليها اللعبة.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

لا تغيّر اللعبة وزن طبقة `Toggles`. ويُستخدم الثابت في وحدة التحكم الافتراضية للشخصيات الافتراضية وعند استبدال المقاطع.

## إعداد وحدة التحكم

عند تحميل الشخصية الافتراضية، تتحقّق `AvatarAnimatorManager.SetupManager` من وحدة تحكم Animator. إذا كانت من نوع `AnimatorOverrideController`، تملأ اللعبة الخانات التي لم تستبدل مقاطعها بحركاتها الافتراضية عبر `CVRAnimatorManager.ReplaceDefaultAnimations`. وتستبدل اللعبة أي وحدة تحكم أخرى بوحدة التحكم الافتراضية للشخصيات.

## أوزان طبقتَي اليدين أثناء الحركات التعبيرية القديمة

على الشخصية المحلية، تعمل `PlayerBase.LegacyEmoteCheck()` في كل تحديث متأخّر، وتمرّر نتيجة `AnimatorManager.IsLegacyEmotePlaying()` إلى `ApplyEmoteState`.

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

تفحص `IsLegacyEmotePlaying()` المقطع الحالي في طبقة `Locomotion/Emotes` وتُرجع `true` إذا احتوى اسمه على `Emote` أو طابق اسم إحدى الحركات التعبيرية البديلة. لذا تتعطّل طبقتا اليدين أثناء تشغيل أي حركة تعبيرية في قائمة الاستبدال، بما فيها حركاتك المخصّصة.

لا تنفّذ الشخصيات البعيدة هذا الفحص. يرسل عميل اللاعب الذي يستخدم الشخصية حالة «حركة تعبيرية قيد التشغيل» ضمن حالة الحركيّات العكسية (IK) في حزمة الحركة. ويستدعي كل عميل بعيد `ApplyEmoteState` بهذه الحالة، فتتبع اليدان في النسخ البعيدة حالة صاحب الشخصية.

إذا أردت تشغيل مقطع عادي في طبقة `Locomotion/Emotes` مع إبقاء طبقتَي اليدين نشطتين، فاختر له اسمًا يخلو من `Emote` ولا يطابق اسم مقطع بديل. وقد تتغيّر النتيجة بمجرد إعادة تسمية المقطع، فوضعه في طبقة منفصلة أسهل في الصيانة.
