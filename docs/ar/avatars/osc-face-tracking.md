---
title: "تتبّع الوجه عبر OSC"
description: "مسارا كتابة معاملات OSC إلى مكوّن Animator ومخزن بيانات تتبّع الوجه، والقائمة الكاملة لمعاملات العين والحاجب والفم والفك واللسان من Unified Expressions التي تقبلها وحدات OSC في ChilloutVR."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

لكل عدد بفاصلة عائمة يصل عبر OSC إلى `/avatar/parameters/<Name>` وجهتان، هما طابور معاملات Animator للأفاتار وطابور معاملات تتبّع الوجه. لذا تُستخدم أسماء المعاملات الواردة هنا في تتبّع الوجه متى كانت وحدة تتبّع العينين أو الفم عبر OSC هي الوحدة النشطة، سواء وردت تلك الأسماء في تعريف معاملات مكوّن Animator أم لا. أمّا قيم `int` و`bool` الواردة عبر OSC فتحدّث معامل Animator وحده، وتتوقّف وحدتا تتبّع العينين والفم عن الإبلاغ عن توفّر البيانات إذا انقضت 5 ثوانٍ من دون وصول معامل تتعرّف عليه الوحدة.

## مسارا كتابة قيم OSC [#how-the-dual-write-works]

تقرأ الدالة `OSCAvatarModule.HandleIncoming` عنوان الرسالة وتحدّد نوع القيمة الواردة فيها.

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

لاشتقاق قيمة تجزئة حمولة بيانات تتبّع الوجه، يُؤخذ آخر مقطع في المسار بعد الفاصل `/`، أو الاسم كاملًا إذا لم يتضمّن هذا الفاصل.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

لهذا يعطي المساران `/avatar/parameters/EyeLidRight` و`/avatar/parameters/v2/EyeLidRight` قيمة التجزئة نفسها لتتبّع الوجه. أمّا في طابور معاملات Animator فيُستخدم الجزء الكامل بعد بادئة العنوان (`v2/EyeLidRight`) اسمًا للمعامل، لذا لا تتعارض الأسماء المسبوقة ببادئة على نمط VRC مع أسماء المعاملات من دون بادئة، إلا إذا عرّف الأفاتار معاملًا يحمل الاسم الكامل حرفيًا، مثل `v2/Foo`.

تُكتب القيمة في مكوّن Animator دائمًا باستدعاء `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`، وترد تفاصيل هذا المسار في صفحة [طرق ضبط المعاملات](/avatars/parameter-setters/).

## معاملات العينين والحاجبين [#eye-and-brow-parameters]

تقبل وحدة تتبّع العينين عبر OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) أسماء المعاملات الواردة في الجدول.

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

حلّ المعاملان `PupilDiameterRight` و`PupilDiameterLeft` محلّ المعامل `PupilDilation`، الذي كان يُستخدم وحده في النسخ السابقة من اللعبة. ولأن الوحدة تستنتج نطاق القيم وقت التشغيل، فقد لا تنعكس القيم الأولى بعد تشغيلها بصورة متّسقة على اتّساع الحدقة أو تضييقها.

## الفم والفك واللسان (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

تربط وحدة تتبّع الفم عبر OSC (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) كل اسم تتعرّف عليه من Unified Expressions v2 بتعبير واحد للفم، وترد الأسماء التي تقبلها أدناه.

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

تشمل الإضافات في النسخة الحالية من اللعبة المعاملات `SoftPalateClose` و`ThroatSwallow` و`NeckFlexRight` و`NeckFlexLeft`.

### معاملات الفم ذات الاتجاهَين [#bipolar-mouth-parameters]

تأخذ بعض المعاملات عددًا واحدًا بفاصلة عائمة يحمل إشارة، وتحدّد وحدة تتبّع الفم بحسب إشارته أيًّا من خانتَي التعبير في Unified Expressions تكتب فيها القيمة.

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

يتلقّى معامل Animator العدد ذا الفاصلة العائمة كما ورد، بما في ذلك إشارته، إذ يقتصر توزيع القيم على خانتَي التعبير على تتبّع الوجه.

## مهلة توفّر بيانات التتبّع [#timeout]

تسجّل كلّ من الوحدتين وقت آخر وصول لمعامل تتعرّف عليه. فإذا انقضت 5 ثوانٍ من دون وصول معامل من هذا القبيل، أعادت الدالة `IsDataAvailable()` القيمة `false` إلى أن تصل بيانات جديدة، وتعيد `false` أيضًا ما دام خادم OSC لا يعمل.

## المعاملات المتاحة عبر OSCQuery [#oscquery-surface]

عند ربط خادم OSC بعنوان، تعرض الدالة `OSCAvatarModule.SetupOSCQuery` جميع معاملات الأفاتار تحت `/avatar/parameters/...`. وإذا كانت وحدة تتبّع العينين النشطة تعمل عبر OSC، أضافت الدالة أسماء معاملات العينين ذات البادئة `v2/`، ومنها `v2/EyeLeftX` و`v2/EyeLidRight` و`v2/PupilDiameterRight`. وينطبق الأمر نفسه على أسماء معاملات الفم حين تكون وحدة تتبّع الفم عبر OSC هي النشطة، حتى إن لم تكن هذه الأسماء معرّفة في مكوّن Animator للأفاتار. وبذلك يستطيع عميل OSCQuery بعيد إرسال بيانات تتبّع الوجه عبر القناة المعتادة `/avatar/parameters/` من غير أن يضطر منشئ الأفاتار إلى تعريف معامل لكلّ شكل من أشكال التعبير.

:::note[قريبًا في public-nightly]
بدءًا من النسخة 27002562 (2026-11-29)، تستقبل اللعبة أيضًا بيانات تتبّع الوجه في رسالة OSC واحدة على العنوان `/tracking/face/v1`. ولا تحمل الرسالة سوى وسيط واحد، هو كتلة بيانات ثنائية طولها 102 بايت بالضبط، فيها بايت واحد لكلّ شكل من أشكال Unified Expressions. وتقابل قيمة كل بايت في النطاق من 0 إلى 255 قيمةً في النطاق من 0 إلى 1. تقرأ وحدة تتبّع العينين عبر OSC البايتات الستة والعشرين الأولى، وتقرأ وحدة تتبّع الفم عبر OSC البايتات الستة والسبعين المتبقّية، وتتجاهل اللعبة أيّ كتلة بطول آخر. وتعرض OSCQuery أيضًا `/avatar/name`، وهو اسم الأفاتار الحالي في سلسلة نصية للقراءة فقط، و`/avatar/avatarfullfacetracking`، وهو مؤشّر حالة منطقي للقراءة فقط، تكون قيمته صحيحة إذا كان الأفاتار يدعم تتبّع الوجه، ولم يكن فيه معامل متزامن يبدأ اسمه بالبادئة `v2/`، وكانت وحدة تتبّع العينين أو الفم عبر OSC قيد التشغيل. ويمكن للتطبيق المرسِل قراءة هذا المؤشّر لاختيار طريقة الإرسال بين كتلة البيانات وقناة `/avatar/parameters/`.
:::
