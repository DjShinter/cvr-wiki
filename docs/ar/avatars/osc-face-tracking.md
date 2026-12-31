---
title: "تتبّع الوجه عبر OSC"
description: "كيفية وصول بيانات تتبّع الوجه عبر OSC إلى الأفاتار، من قيم الفاصلة العائمة على /avatar/parameters التي تغذّي Animator وتتبّع الوجه، إلى أسماء معاملات العينين وUnified Expressions التي تتعرّف عليها وحدات OSC، والبادئة v2/ والمهلة وOSCQuery وترتيب بايتات كتلة بيانات الوجه."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "035d3e909d4f"
---

تستطيع تطبيقات تتبّع الوجه على الحاسوب تحريك وجه الأفاتار عبر OSC بطريقتين، إما بإرسال قيم منفردة بفاصلة عائمة إلى `/avatar/parameters/<Name>`، أو بإرسال كتلة بيانات ثنائية واحدة بطول 102 بايت إلى `/tracking/face/v1`. تقرأ اللعبة البيانات بأيّ من الطريقتين عند اختيار OSC بوصفه وحدة تتبّع الوجه، وتظهر التعبيرات على الأفاتار من خلال مكوّنات [CVR Face Tracking](/cck/components/cvr-face-tracking) فيه. ترد أسماء المعاملات وترتيب البايتات في هذه الصفحة، أما المنافذ وسائر واجهات OSC فترد في صفحة [OSC](/avatars/osc/).

## تفعيل التتبّع [#turning-it-on]

يُختار OSC من Settings > Implementation > Face tracking > Eye Tracking Module وMouth Tracking Module، ويمكن اختيار كل وحدة على حدة. ويجب تفعيل OSC نفسه (انظر [OSC](/avatars/osc/)). لا تبلّغ وحدة OSC عن البيانات إلا أثناء تشغيل الخادم، وتتوقّف عن الإبلاغ بعد مرور 5 ثوانٍ على آخر قيمة تتعرّف عليها حتى تصل بيانات جديدة. ويقرأ نوعا [تدفّق المعاملات](/avatars/parameter-streams/) Local Player Eye Tracking وLocal Player Mouth Tracking الحالة نفسها.

## قيم الفاصلة العائمة في Animator وتتبّع الوجه [#floats-feed-the-animator-and-face-tracking]

لكل قيمة بفاصلة عائمة تُرسَل إلى `/avatar/parameters/<Name>` وظيفتان. تكتب اللعبة القيمة في معامل Animator الذي يطابق الاسم حرفيًا إذا كان معرّفًا في الأفاتار، كما في أي كتابة لمعامل عبر OSC. وتمرّر القيمة أيضًا إلى وحدات تتبّع الوجه النشطة عبر OSC، والتي تطابق آخر جزء من الاسم بعد آخر علامة `/`. لذا يتحكّم كلّ من `/avatar/parameters/EyeLidRight` و`/avatar/parameters/v2/EyeLidRight` في قيمة تتبّع الوجه الخاصة بـ `EyeLidRight`، سواء عُرّف أحد الاسمين في مكوّن Animator أم لا.

أما في Animator فيُستخدم الاسم كاملًا، فلا تكتب `v2/EyeLidRight` إلا في معامل اسمه حرفيًا `v2/EyeLidRight`. وهكذا لا تتعارض الأسماء ذات البادئة مع أسماء المعاملات التي بلا بادئة في الأفاتار. ولا تؤدّي الرسائل التي تحمل أعدادًا صحيحة أو قيمًا منطقية أو تخلو من الوسائط إلا إلى الكتابة في معاملات Animator، إذ يقتصر تتبّع الوجه على قيم الفاصلة العائمة.

## معاملات العينين والحاجبين [#eye-and-brow-parameters]

تتعرّف وحدة تتبّع العينين عبر OSC على الأسماء التالية.

| المعامل | التأثير |
| --- | --- |
| `EyeLeftX`، `EyeLeftY`، `EyeRightX`، `EyeRightY` | اتجاه النظر لكل عين، من `-1` إلى `1`. تُجمع القيم لتحديد نقطة النظر وتُوزّع أيضًا بحسب إشارتها على تعبيرات النظر إلى اليسار واليمين والأعلى والأسفل. |
| `EyeLidRight`، `EyeLidLeft` | تُغلق العين عند `0`، وتكون مفتوحة في وضع الاسترخاء عند `0.75`، ومتّسعة عند `1`. يزداد الإغلاق من `0.75` نزولًا إلى `0`، ويزداد الاتّساع من `0.75` صعودًا إلى `1`. |
| `EyeSquintRight`، `EyeSquintLeft` | تضييق العين، وتُكتب القيمة كما هي. |
| `PupilDiameterRight`، `PupilDiameterLeft` | حجم حدقة كل عين. تتتبّع الوحدة أصغر قيمة وأكبر قيمة تلقتها. توسّع القيم فوق منتصف النطاق الحدقة، وتضيّقها القيم دونه. |
| `BrowPinchRight`، `BrowPinchLeft` | شدّ الحاجب نحو الداخل. |
| `BrowLowererRight`، `BrowLowererLeft` | خفض الحاجب. |
| `BrowInnerUpRight`، `BrowInnerUpLeft` | رفع الطرف الداخلي للحاجب. |
| `BrowOuterUpRight`، `BrowOuterUpLeft` | رفع الطرف الخارجي للحاجب. |

حلّ المعاملان `PupilDiameterRight` و`PupilDiameterLeft` محلّ المعامل الوحيد `PupilDilation` في النسخ السابقة من اللعبة. ولأن الوحدة تستنتج نطاق القيم أثناء تشغيلها، فقد تتحوّل القيم الأولى بعد بدء التشغيل إلى درجات غير متّسقة من اتّساع الحدقة وتضيّقها.

## الفم والفك واللسان (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

تربط وحدة تتبّع الفم عبر OSC كل اسم من Unified Expressions v2 بتعبير واحد للفم. وتتعرّف على الأسماء التالية.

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

تُعدّ `SoftPalateClose` و`ThroatSwallow` و`NeckFlexRight` و`NeckFlexLeft` إضافات جديدة في النسخة الحالية من اللعبة.

### معاملات الفم ذات الإشارة [#signed-mouth-parameters]

تأخذ بعض المعاملات عددًا واحدًا بفاصلة عائمة ذا إشارة، وتوزّع الوحدة قيمته على تعبيرين بحسب إشارته.

| المعامل | ما تحرّكه القيمة الموجبة | ما تحرّكه القيمة السالبة |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | نفخ الخد الأيمن | شفط الخد الأيمن |
| `CheekPuffSuckLeft` | نفخ الخد الأيسر | شفط الخد الأيسر |
| `JawX` | إزاحة الفك يمينًا | إزاحة الفك يسارًا |
| `JawZ` | دفع الفك إلى الأمام | إرجاع الفك إلى الخلف |
| `MouthUpperX` | إزاحة أعلى الفم يمينًا | إزاحة أعلى الفم يسارًا |
| `MouthLowerX` | إزاحة أسفل الفم يمينًا | إزاحة أسفل الفم يسارًا |
| `TongueX` | تحريك اللسان يمينًا | تحريك اللسان يسارًا |
| `TongueY` | رفع اللسان | خفض اللسان |
| `TongueArchY` | تقوّس اللسان إلى الأعلى | تقوّس اللسان إلى الأسفل |
| `TongueShape` | شكل اللسان المقابل للإشارة الموجبة | شكل اللسان المقابل للإشارة السالبة |

إذا عرّف الأفاتار معاملًا بأحد هذه الأسماء، يظلّ معامل Animator يتلقّى قيمة الفاصلة العائمة الأصلية بإشارتها. ويقتصر توزيع القيمة على التعبيرين على تتبّع الوجه.

## OSCQuery [#oscquery]

تعرض OSCQuery جميع المعاملات المعرّفة في الأفاتار تحت `/avatar/parameters/`. وأثناء تشغيل وحدة تتبّع العينين عبر OSC تعرض أيضًا `v2/EyeLeftX` و`v2/EyeLeftY` و`v2/EyeRightX` و`v2/EyeRightY` و`v2/EyeLidRight` و`v2/EyeLidLeft`. وإذا كان الأفاتار يضمّ مكوّن CVR Face Tracking، تضيف OSCQuery بقية أسماء معاملات العينين ذات البادئة `v2/` (مثل `v2/EyeSquintRight` و`v2/PupilDiameterRight`) أثناء تشغيل وحدة تتبّع العينين عبر OSC، وجميع أسماء معاملات الفم ذات البادئة `v2/` أثناء تشغيل وحدة تتبّع الفم عبر OSC. ويُستثنى الاسم إذا كان أحد المعاملات المعرّفة في الأفاتار ينتهي به بالفعل. وبذلك يجد التطبيق الذي يدعم OSCQuery قناة لكل شكل من أشكال التعبير حتى دون تعريف معامل له في الأفاتار.

تعرض OSCQuery أيضًا `/avatar/avatarfullfacetracking`، وهو مؤشّر منطقي للقراءة فقط، تكون قيمته صحيحة إذا كان الأفاتار يضمّ مكوّن CVR Face Tracking ولا يحتوي على معامل متزامن يبدأ اسمه بـ `v2/` أو يتضمّن `/v2/`، وكانت وحدة تتبّع العينين أو الفم عبر OSC قيد التشغيل. ويمكن للتطبيق المرسِل قراءة هذا المؤشّر (ترسله اللعبة أيضًا بعد كل تبديل للأفاتار) للاختيار بين كتلة بيانات الوجه وقناة `/avatar/parameters/`.

## كتلة بيانات الوجه [#face-blob]

تستقبل اللعبة أيضًا بيانات تتبّع الوجه في رسالة OSC واحدة على العنوان `/tracking/face/v1`، بوسيط وحيد هو كتلة بيانات ثنائية بطول 102 بايت بالضبط. ويقابل كل شكل من أشكال Unified Expressions بايت واحد، بحيث تُحوّل القيم من `0` إلى `255` إلى قيم من `0` إلى `1`. تقرأ وحدة تتبّع العينين عبر OSC أول 26 بايت، وتقرأ وحدة تتبّع الفم عبر OSC البايتات الـ76 المتبقية. تتجاهل اللعبة أي كتلة بطول آخر وأي رسالة تحمل أكثر من وسيط واحد. وإذا وصلت عدة كتل في إطار واحد، تستخدم أحدثها فقط. وتستنتج اتجاه النظر من أشكال النظر الأربعة لكل عين.

| البايتات | أشكال التعبير بالترتيب |
|-------|------------------|
| `0` إلى `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` إلى `9` | EyeClosedRight, EyeClosedLeft |
| `10` إلى `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` إلى `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` إلى `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` إلى `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` إلى `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` إلى `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` إلى `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` إلى `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` إلى `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## اختبار التتبّع [#testing]

يُفعّل خيار Settings > Implementation > OSC > Enable Verbose Logging، ثم يُفحص سجل اللعبة بحثًا عن `[Receiving] Found handler and Queued action for /tracking/face/v1` أو عناوين المعاملات (انظر [OSC](/avatars/osc/#testing-your-setup)). ولا يرى اللاعبون الآخرون حركة وجه الأفاتار إلا حين يكونون على مقربة منه وينظرون إليه، كما توضّح صفحة [التحجيم والاستبعاد من العرض](/avatars/scaling-and-culling/#network-ik-interest).
