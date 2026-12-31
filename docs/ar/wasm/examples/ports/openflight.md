---
title: نقل OpenFlight إلى CVR WASM
description: نسخة من OpenFlight، الذي طوّره Mattshark89 باستخدام VRChat Udon، تحتفظ بمنطق أوضاع الطيران في CVR WASM وتستبعد نموذج الرفرفة المعتمد على سرعة اليد.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

تنتج قوة الرفع في OpenFlight عن تغيّر مواضع اليدين، إذ يرصد النص البرمجي الرفرفة ويطبّق دفعة إلى أعلى تتناسب مع سرعة اليد. ولا يمكن تطبيق نموذج الرفرفة نفسه في CVR WASM لأن مكوّنات Transform لليدين غير متاحة للنصوص البرمجية. وتحتفظ النسخة المنقولة بالمنطق الذي يحدّد من يُسمح له بالطيران ومتى (آلة الحالات `FlightMode` والتحقّق من قائمة السماح للأفاتارات ونقطتا الربط `CanFly` و`CannotFly`)، وتضيف `SimpleHoverFlight` بديلًا للطيران يعتمد على محاور `CVRInput`.

## إمكانات نقل الميزات [#what-ports-and-what-doesnt]

| الجزء | إمكانية النقل | ملاحظات |
| --- | --- | --- |
| تعداد `FlightMode` وآلة الحالات | نعم | مطابق للأصل |
| قائمة السماح في `AvatarDetection` | نعم | تُستخدم `Player.GetWornAvatar().GetContentId()` بدلًا من معرّف الأفاتار في VRChat |
| تبديل حالة GameObject فرعي عبر `SwitchFlight(bool)` | نعم | تُستخدم آلية `SetActive(bool)` نفسها |
| قوة الرفع بالرفرفة في `WingFlightPlusGlide` | لا | تتطلّب معرفة السرعة المتّجهة لليد، وهي غير متاحة |
| الطيران في الواقع الافتراضي فقط | جزئيًا | لا مقابل مباشر لـ `IsUserInVR()`، لكن `LocalPlayer.GetPlaySpaceOffset()` تعيد دائمًا `Vector3.zero` في وضع سطح المكتب (وتعيد إزاحة غير صفرية لمساحة اللعب في الواقع الافتراضي)، لذا يمكن الاستدلال على وضع اللعب منها. ومن الحالات الاستثنائية وقوف لاعب الواقع الافتراضي عند مركز التتبّع بالضبط، إذ تظلّ القيمة صفرًا حتى يتحرّك. |
| تنزيل قائمة السماح للأفاتارات بصيغة JSON وقت التشغيل | لا | تتضمّن أذونات العالم إذن HTTPS Requests، لكن وحدة CCK الحالية لا تحتوي على واجهة برمجية تتيح للنصوص إرسال تلك الطلبات |

## طريقة النقل [#port-strategy]

تضمّ النسخة الأصلية ثلاثة نصوص برمجية لازمة وقت التشغيل (`OpenFlight.cs` و`AvatarDetection.cs` و`WingFlightPlusGlide.cs`) إلى جانب أدوات مساعدة كثيرة للواجهة والتكامل وتسجيل الرسائل. وتتألّف النسخة المنقولة أيضًا من ثلاثة نصوص برمجية. يحتفظ `OpenFlight` ببنية آلة الحالات وإعداد الربط، ويحتفظ `AvatarDetection` بنقطة الدخول العامة `ReevaluateFlight()` مع قائمة سماح ثابتة من نوع `string[]` تُضبط في لوحة Inspector. ويحلّ `SimpleHoverFlight` محلّ `WingFlightPlusGlide`، فيقرأ `CVRInput.Movement` وحالة زرَّي `Jump` و`Sprint` ويضبط متّجه السرعة عبر `LocalPlayer.CharacterController.SetVelocity()` بعد تدويره وفق `LocalPlayer.CharacterController.GetRotation()`.

واستُبعدت بقية الأجزاء (`PoolController` و`PlayerInfoStore` ومنظومة واجهة المستخدم والتكامل مع `CyanPlayerObjectPool`)، فوظيفتها مزامنة تجمّعات كائنات اللاعبين في VRChat ولا مقابل مباشر لها في CVR.

## إعداد الربط [#wiring]

1. أضف `OpenFlight` إلى كائن جذري فارغ (يجب أن يكون مقياسه في إحداثيات العالم 1).
2. أضف `SimpleHoverFlight` إلى GameObject فرعي وعيّن ذلك الكائن الفرعي في `OpenFlight.wingedFlight`.
3. أضف `AvatarDetection` إلى GameObject آخر، واربطه بـ `OpenFlight.avatarDetection`، واملأ `flightWhitelist` بمعرّفات محتوى الأفاتارات، ثم اسحب كائن `OpenFlight` إلى حقل Open Flight في `AvatarDetection` لأن `ReevaluateFlight` لا تؤدّي أي عمل ما دام الحقل فارغًا.
4. استدعِ `avatarDetection.ReevaluateFlight()` عند تبديل اللاعب للأفاتار. لا تتلقّى النصوص البرمجية حدثًا عند تغيّر الأفاتار، لذا اربط الاستدعاء بزرّ أو مؤقّت أو بحدث `OnPlayerRespawned`.

## الاختبار [#test-it]

OpenFlight نص برمجي للعوالم يتيح الطيران في الواقع الافتراضي فقط. عند بدء تشغيله، يعتبر الإزاحة الصفرية لمساحة اللعب دليلًا على وضع سطح المكتب ويضبط وضعه على Off، فلا تُحدث `ReevaluateFlight` أي تغيير بعد ذلك. وللاختبار في وضع سطح المكتب باستخدام Build & Test، يلزم تفعيل Ignore VR Check في `OpenFlight` أولًا. ثم يُستخدم أفاتار يرد معرّف محتواه في `flightWhitelist` وتُستدعى الدالة `ReevaluateFlight`، من زرّ مثلًا. يصبح الطيران مفعّلًا، ويتيح زرّا القفز والركض الصعود والهبوط، بينما تتحكّم مفاتيح الحركة بالاتجاه. وعند الانتقال إلى أفاتار خارج القائمة واستدعاء `ReevaluateFlight` مجددًا، يتوقّف الطيران.

## الشيفرة المصدرية [#source]

النصوص البرمجية للنسخة المنقولة هي [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs) و[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) و[`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
