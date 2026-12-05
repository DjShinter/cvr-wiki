---
title: نقل OpenFlight إلى CVR WASM
description: نُقلت حزمة OpenFlight التي طوّرها Mattshark89 باستخدام VRChat Udon إلى CVR WASM، مع الإبقاء على منطق أوضاع الطيران وحذف نموذج الرفرفة المعتمد على سرعة اليد.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

تتولّد قوة الرفع في OpenFlight من فروق مواضع اليدين. يرصد النص البرمجي الرفرفة ويطبّق دفعًا إلى أعلى يتناسب مع سرعة اليد. لا يتيح CVR WASM مكوّنات Transform لليدين للنصوص البرمجية، لذا يتعذّر إعادة إنتاج نموذج الرفرفة. تُبقي النسخة المنقولة على منطق تحديد من يمكنه الطيران ومتى، بما فيه آلة الحالات `FlightMode` والتحقّق من قائمة السماح للشخصيات الافتراضية ونقطتا الربط `CanFly` و`CannotFly`. وتضيف `SimpleHoverFlight` كبديل يعتمد على محاور `CVRInput`.

## الميزات التي أمكن نقلها

| الجزء | إمكانية النقل | ملاحظات |
| --- | --- | --- |
| تعداد `FlightMode` وآلة الحالات | نعم | كما في الأصل. |
| قائمة السماح في `AvatarDetection` | نعم | تستخدم `Player.GetWornAvatar().GetContentId()` بدلًا من معرّف الشخصية الافتراضية في VRChat. |
| تبديل حالة GameObject فرعي باستخدام `SwitchFlight(bool)` | نعم | تستخدم آلية `SetActive(bool)` نفسها. |
| قوة الرفع بالرفرفة في `WingFlightPlusGlide` | لا | تتطلّب السرعة المتّجهة لليد، وهي غير متاحة. |
| الطيران في الواقع الافتراضي فقط | جزئيًا | لا يوجد مقابل مباشر لـ `IsUserInVR()`، لكن يمكنك الاستدلال على وضع اللعب من `LocalPlayer.GetPlaySpaceOffset()`. تعيد الدالة دائمًا `Vector3.zero` في وضع سطح المكتب، وتعيد في الواقع الافتراضي إزاحة غير صفرية لمساحة اللعب. إذا كان اللاعب في الواقع الافتراضي عند مركز التتبّع تمامًا، فتظلّ القيمة صفرًا حتى يتحرّك. |
| تنزيل قائمة السماح للشخصيات الافتراضية بصيغة JSON وقت التشغيل | لا | تتضمّن أذونات العالم علم HTTP ‏(`HttpApiAllowed`)، ويمكنك إعداد التنزيل بنفسك. |

## طريقة النقل

تتضمّن النسخة الأصلية ثلاثة نصوص برمجية لوقت التشغيل تحتاج إليها (`OpenFlight.cs` و`AvatarDetection.cs` و`WingFlightPlusGlide.cs`)، إلى جانب دوال مساعدة للواجهة والتكامل والتسجيل. وتضمّ النسخة المنقولة ثلاثة نصوص برمجية أيضًا. يتولّى `OpenFlight` آلة الحالات والربط بالبنية نفسها. ويحتفظ `AvatarDetection` بالدالة العامة `ReevaluateFlight()` كنقطة دخول، مع قائمة سماح من نوع `string[]` تُضبط في Inspector وتبقى ثابتة أثناء التشغيل. ويحلّ `SimpleHoverFlight` محلّ `WingFlightPlusGlide`. يقرأ `CVRInput.Movement` وزرَّي `Jump` و`Sprint`، ويطبّق متّجه السرعة باستخدام `LocalPlayer.CharacterController.SetVelocity()` بعد تدويره وفق الدوران الذي تعيده `LocalPlayer.CharacterController.GetRotation()`.

حُذفت الأجزاء الأخرى (`PoolController` و`PlayerInfoStore` ومنظومة واجهة المستخدم والتكامل مع `CyanPlayerObjectPool`). تتولّى هذه النصوص البرمجية مزامنة تجمّعات كائنات اللاعبين في VRChat، وليس لها مقابل مباشر في CVR.

## إعداد الربط

1. ضع `OpenFlight` على كائن جذري فارغ. يجب أن يكون مقياسه في إحداثيات العالم 1.
2. ضع `SimpleHoverFlight` على GameObject فرعي، وعيّن ذلك الكائن في `OpenFlight.wingedFlight`.
3. ضع `AvatarDetection` على GameObject آخر، واربطه بـ `OpenFlight.avatarDetection`، واملأ `flightWhitelist` بمعرّفات محتوى الشخصيات الافتراضية.
4. استدعِ `avatarDetection.ReevaluateFlight()` عند تبديل اللاعب شخصيته الافتراضية. لا تتلقّى النصوص البرمجية حدثًا لتغيّر الشخصية، لذا استدعِ الدالة من زرّ أو مؤقّت أو من `OnPlayerRespawned`.

## الشيفرة المصدرية

تجد النصوص البرمجية للنسخة المنقولة في [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs) و[`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) و[`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
