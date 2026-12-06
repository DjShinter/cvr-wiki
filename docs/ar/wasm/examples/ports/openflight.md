---
title: نقل OpenFlight إلى CVR WASM
description: نسخة من OpenFlight، الذي طوّره Mattshark89 باستخدام VRChat Udon، تحتفظ في CVR WASM بمنطق أوضاع الطيران وتحذف نموذج الرفرفة المعتمد على سرعة اليد.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

يستدلّ النص البرمجي في OpenFlight على الرفرفة من تغيّر مواضع اليدين، ثم يطبّق دفعة إلى أعلى تتناسب مع سرعة اليد. ويتعذّر تنفيذ هذا النموذج في CVR WASM لأن مكوّنات Transform لليدين غير متاحة للنصوص البرمجية. وتحتفظ النسخة المنقولة بالمنطق الذي يحدّد من يحقّ له الطيران ومتى، ويشمل آلة الحالات `FlightMode` والتحقّق من قائمة السماح للأفاتارات ونقطتَي الربط `CanFly` و`CannotFly`. وتضيف `SimpleHoverFlight` بديلًا يعتمد على محاور `CVRInput`.

## إمكانات نقل ميزات الطيران [#what-ports-and-what-doesnt]

| الجزء | إمكانية النقل | ملاحظات |
| --- | --- | --- |
| تعداد `FlightMode` وآلة الحالات | نعم | كما في الأصل. |
| قائمة السماح في `AvatarDetection` | نعم | تستخدم `Player.GetWornAvatar().GetContentId()` بدلًا من معرّف الشخصية الافتراضية في VRChat. |
| تبديل حالة GameObject فرعي باستخدام `SwitchFlight(bool)` | نعم | تستخدم آلية `SetActive(bool)` نفسها. |
| قوة الرفع بالرفرفة في `WingFlightPlusGlide` | لا | تتطلّب السرعة المتّجهة لليد، وهي غير متاحة. |
| الطيران في الواقع الافتراضي فقط | جزئيًا | لا يوجد مقابل مباشر لـ `IsUserInVR()`، لكن يمكنك الاستدلال على وضع اللعب من `LocalPlayer.GetPlaySpaceOffset()`. تعيد الدالة دائمًا `Vector3.zero` في وضع سطح المكتب، وتعيد في الواقع الافتراضي إزاحة غير صفرية لمساحة اللعب. إذا كان اللاعب في الواقع الافتراضي عند مركز التتبّع تمامًا، فتظلّ القيمة صفرًا حتى يتحرّك. |
| تنزيل قائمة السماح للشخصيات الافتراضية بصيغة JSON وقت التشغيل | لا | تتضمّن أذونات العالم علم HTTP ‏(`HttpApiAllowed`)، ويمكنك إعداد التنزيل بنفسك. |

## بنية النسخة المنقولة [#port-strategy]

تضمّ النسخة الأصلية ثلاثة نصوص برمجية لازمة وقت التشغيل (`OpenFlight.cs` و`AvatarDetection.cs` و`WingFlightPlusGlide.cs`)، إلى جانب مجموعة من الأدوات المساعدة لواجهة المستخدم والتكامل وتسجيل الرسائل. وتضمّ النسخة المنقولة ثلاثة نصوص برمجية أيضًا، إذ يحتفظ `OpenFlight` ببنية آلة الحالات والربط، ويُبقي `AvatarDetection` على الدالة العامة `ReevaluateFlight()` بوصفها نقطة دخول، مع قائمة سماح ثابتة من نوع `string[]` تُضبط في لوحة Inspector. ويحلّ `SimpleHoverFlight` محلّ `WingFlightPlusGlide`، فيقرأ قيم `CVRInput.Movement` وحالة زرَّي `Jump` و`Sprint`، ويضبط متّجه السرعة عبر `LocalPlayer.CharacterController.SetVelocity()` بعد تدويره بحسب قيمة الدوران التي تعيدها `LocalPlayer.CharacterController.GetRotation()`.

استُبعدت سائر الأجزاء (`PoolController` و`PlayerInfoStore` ومنظومة واجهة المستخدم والتكامل مع `CyanPlayerObjectPool`)، لأنها تخدم مزامنة تجمّعات كائنات اللاعبين في VRChat ولا مقابل مباشر لها في CVR.

## إعداد الربط [#wiring]

1. أضف `OpenFlight` إلى كائن جذري فارغ، على أن يكون مقياسه في إحداثيات العالم 1.
2. أضف `SimpleHoverFlight` إلى GameObject فرعي، ثم عيّن الكائن الفرعي في حقل `OpenFlight.wingedFlight`.
3. أضف `AvatarDetection` إلى GameObject آخر، وعيّن مرجعه في حقل `OpenFlight.avatarDetection`، ثم املأ `flightWhitelist` بمعرّفات محتوى الأفاتارات.
4. استدعِ `avatarDetection.ReevaluateFlight()` عند تبديل اللاعب الأفاتار الذي يستخدمه. ولأن النصوص البرمجية لا تتلقّى حدثًا عند تبديل الأفاتار، اربط الاستدعاء بزرّ أو مؤقّت أو بحدث `OnPlayerRespawned`.

## الشيفرة المصدرية [#source]

تتألّف النسخة المنقولة من ثلاثة نصوص برمجية، هي [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs) و[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) و[`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
