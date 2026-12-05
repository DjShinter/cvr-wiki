---
title: "تتبّع الوجه عبر OSC"
description: "كيف تُكتب معاملات OSC في Animator وفي المخزن المؤقت لتتبّع الوجه، مع القائمة الكاملة لمعاملات Unified Expressions التي تتعرّف عليها وحدات OSC في CVR للعين والحاجب والفم والفك واللسان."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

تدخل كل قيمة عشرية تُرسل عبر OSC إلى `/avatar/parameters/<Name>` في طابورين، أحدهما لمعاملات Animator في الشخصية الافتراضية والآخر لمعاملات تتبّع الوجه. فإذا كانت وحدة تتبّع العين أو الفم عبر OSC هي الوحدة النشطة لتتبّع الوجه، تحرّك الأسماء الواردة هنا تعابير الوجه سواء عرّفتها في Animator لشخصيتك أم لا. أما قيم `int` و`bool` عبر OSC فتحدّث معامل Animator وحده. وتتوقف وحدتا العين والفم عن الإبلاغ عن توفر البيانات إذا مضت 5 ثوانٍ دون وصول معامل تتعرّفان عليه.

## كيف تُكتب القيمة في الطابورين

تحلّل `OSCAvatarModule.HandleIncoming` العنوان ونوع القيمة.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

تُحسب قيمة تجزئة حمولة تتبّع الوجه من آخر جزء في المسار بعد الفاصل `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

لذلك يعطي المساران `/avatar/parameters/EyeLidRight` و`/avatar/parameters/v2/EyeLidRight` قيمة التجزئة نفسها لتتبّع الوجه. أما طابور Animator فيستخدم الجزء الكامل (`v2/EyeLidRight`) اسمًا للمعامل. وهكذا تبقى الأسماء ذات بادئة VRC منفصلة عن أسماء معاملات Animator بلا بادئة، إلا إذا عرّفت في شخصيتك معاملًا يطابق الاسم كاملًا، مثل `v2/Foo`.

تمرّ الكتابة إلى Animator دائمًا عبر `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`، كما توضّح صفحة [طرق ضبط المعاملات](/avatars/parameter-setters/).

## معاملات العين والحاجب

تتعرّف وحدة تتبّع العين عبر OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) على الأسماء التالية.

| المعامل | التأثير |
| --- | --- |
| `EyeLeftX`، `EyeLeftY`، `EyeRightX`، `EyeRightY` | اتجاه النظر لكل عين، من `-1` إلى `1`. تُجمع القيم لتحديد نقطة النظر، وتُوزّع بحسب إشارتها على تعابير النظر إلى اليسار واليمين والأعلى والأسفل. |
| `EyeLidRight`، `EyeLidLeft` | يُحسب الرمش بـ `InverseLerp(0.75, 0, value)` (تُغلق العين تمامًا عند `0`)، ويُحسب اتّساع العين بـ `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`، `EyeSquintLeft` | تضييق العين. تُكتب القيمة كما هي. |
| `PupilDiameterRight`، `PupilDiameterLeft` | حجم حدقة كل عين. تتتبّع الوحدة أصغر قيمة وأكبر قيمة وصلتا إليها. توسّع القيم فوق منتصف النطاق الحدقة، وتضيّقها القيم دونه. |
| `BrowPinchRight`، `BrowPinchLeft` | شدّ الحاجب نحو الداخل. |
| `BrowLowererRight`، `BrowLowererLeft` | خفض الحاجب. |
| `BrowInnerUpRight`، `BrowInnerUpLeft` | رفع الطرف الداخلي للحاجب. |
| `BrowOuterUpRight`، `BrowOuterUpLeft` | رفع الطرف الخارجي للحاجب. |

يحلّ `PupilDiameterRight` و`PupilDiameterLeft` محل المعامل الواحد `PupilDilation` في البنى السابقة. ولأن الوحدة تتعرّف على النطاق وقت التشغيل، فقد لا تعطي أولى القيم بعد تشغيل الوحدة نتائج متّسقة.

## الفم والفك واللسان (Unified Expressions)

تربط وحدة تتبّع الفم عبر OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) كل اسم في Unified Expressions v2 بتعبير واحد للفم. وتتعرّف على الأسماء التالية.

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

أُضيفت المعاملات `SoftPalateClose` و`ThroatSwallow` و`NeckFlexRight` و`NeckFlexLeft` في البنية الحالية من اللعبة.

### معاملات الفم ذات الاتجاهين

تستقبل بعض المعاملات قيمة عشرية واحدة بإشارة، وتختار الوحدة بحسب الإشارة أيّ خانة من خانتَي التعبير تتلقّى القيمة.

| المعامل | ما تحرّكه القيمة الموجبة | ما تحرّكه القيمة السالبة |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | نفخ الخد الأيمن | شفط الخد الأيمن |
| `CheekPuffSuckLeft` | نفخ الخد الأيسر | شفط الخد الأيسر |
| `JawX` | دفع الفك يمينًا | دفع الفك يسارًا |
| `JawZ` | دفع الفك إلى الأمام | إرجاع الفك إلى الخلف |
| `MouthUpperX` | إزاحة أعلى الفم يمينًا | إزاحة أعلى الفم يسارًا |
| `MouthLowerX` | إزاحة أسفل الفم يمينًا | إزاحة أسفل الفم يسارًا |
| `TongueX` | تحريك اللسان يمينًا | تحريك اللسان يسارًا |
| `TongueY` | رفع اللسان | خفض اللسان |
| `TongueArchY` | تقوّس اللسان إلى الأعلى | تقوّس اللسان إلى الأسفل |
| `TongueShape` | شكل اللسان المقابل للإشارة الموجبة | شكل اللسان المقابل للإشارة السالبة |

يظل معامل Animator يستقبل القيمة العشرية الخام بإشارتها. ويقتصر توزيع القيم على الخانتين على وحدة تتبّع الوجه.

## مهلة انقطاع البيانات

تحتفظ كل وحدة بوقت آخر معامل تعرّفت عليه. إذا مضت 5 ثوانٍ دون وصول معامل معروف، تُرجع `IsDataAvailable()` القيمة `false` حتى تصل بيانات جديدة. وتُرجع أيضًا `false` ما دام خادم OSC متوقفًا.

## المعاملات المتاحة عبر OSCQuery

عند ربط خادم OSC بعنوان، تتيح `OSCAvatarModule.SetupOSCQuery` كل معاملات الشخصية تحت `/avatar/parameters/...`. وإذا كانت وحدة تتبّع العين النشطة تعمل عبر OSC، تضيف أسماء معاملات العين ذات البادئة `v2/`، مثل `v2/EyeLeftX` و`v2/EyeLidRight` و`v2/PupilDiameterRight`. وينطبق الأمر نفسه على وحدة الفم، حتى إذا لم تُعرّف هذه الأسماء في Animator للشخصية. عندئذ يستطيع عميل OSCQuery بعيد إرسال بيانات تتبّع الوجه عبر القناة المعتادة `/avatar/parameters/` دون أن تضطر إلى تعريف كل شكل في شخصيتك.

:::note[قريبًا على public-nightly]
بدءًا من البنية 27002562 (2026-11-29)، تقبل اللعبة أيضًا بيانات تتبّع الوجه في رسالة OSC واحدة على العنوان `/tracking/face/v1`. وسيطها الوحيد كتلة بيانات ثنائية طولها 102 بايت بالضبط، بواقع بايت واحد لكل شكل من أشكال Unified Expressions، ويُحوَّل النطاق من 0 إلى 255 إلى النطاق من 0 إلى 1. تقرأ وحدة العين عبر OSC أول 26 بايت، وتقرأ وحدة الفم عبر OSC الـ76 بايت الباقية، وتتجاهل اللعبة أي كتلة بطول آخر. يعرض OSCQuery أيضًا `/avatar/name`، وهو اسم الشخصية الحالية كسلسلة نصية للقراءة فقط، و`/avatar/avatarfullfacetracking`، وهو قيمة منطقية للقراءة فقط. تكون هذه القيمة صحيحة عندما تدعم الشخصية تتبّع الوجه، ولا تحتوي على أي معامل متزامن يبدأ اسمه بـ`v2/`، وتكون وحدة العين أو الفم عبر OSC قيد التشغيل. يمكنك قراءة هذه القيمة في تطبيق الإرسال للاختيار بين إرسال كتلة البيانات واستخدام قناة `/avatar/parameters/`.
:::
