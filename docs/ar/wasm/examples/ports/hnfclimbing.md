---
title: نقل HnFClimbing إلى CVR WASM
description: نسخة من HnFClimbing، الذي طوّره HeroesNFools باستخدام VRChat Udon، تتيح تسلّق الجدران بالإمساك بها في CVR WASM اعتمادًا على محوري القبضة في CVRInput ونقطة رؤية الرأس.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

يتيح HnFClimbing تسلّق الجدران في الواقع الافتراضي بالإمساك بها، إذ يرصد ضغط القبضة في وحدة التحكّم ويربط حركة اللاعب باليد التي بدأ الإمساك بها. ويتيح CVR WASM محورَي القبضة (`CVRInput.GripLeft` و`CVRInput.GripRight`)، لكن مكوّنات Transform لليدين غير متاحة. لذلك تستعيض النسخة المنقولة عن اليد بنقطة رؤية الرأس (`Player.GetViewPoint()`) وتحرّك اللاعب عبر `LocalPlayer.CharacterController`. واستُبعدت ميزة إمساك لاعب بآخر لأنها تتطلّب الوصول إلى عظام أفاتار اللاعب الآخر.

## إمكانات نقل الميزات [#what-ports-and-what-doesnt]

| الميزة | إمكانية النقل |
| --- | --- |
| رصد القبضة | نعم، عبر `CVRInput.GripLeft` و`GripRight` |
| رصد دخول حيّز تشغيل الجدار | نعم، عبر `OnPlayerTriggerEnter` و`OnPlayerTriggerExit` |
| حركة اللاعب أثناء الإمساك | جزئيًا، تُستخدم نقطة رؤية الرأس بدل اليد، ويُحرّك اللاعب عبر `LocalPlayer.CharacterController.SetPosition` |
| شريط القدرة على التحمّل واستعادتها | نعم، فالحسابات رقمية فقط |
| شاشة عرض مثبّتة على اليد | جزئيًا، تُثبّت على الرأس لأن مكوّنات Transform لليدين غير متاحة |
| مزامنة مقياس اللاعب | جزئيًا، لا يوفّر CVR حدثًا لتغيّر مقياس الأفاتار |
| إمساك لاعبين آخرين من عظام أفاتاراتهم | لا، فالوصول إلى عظام أفاتارات الآخرين غير متاح |
| ضبط ارتفاع القفزة | ممكن عبر `LocalPlayer.CharacterController.SetJumpImpulse`، لكنه غير مضمّن في النسخة المنقولة |

## طريقة النقل [#port-strategy]

يقع حدث `OnPlayerTriggerEnter(Player player)` على مكوّن التشغيل الخاص بالجدار حين يدخل أي لاعب حيّز تشغيله. ويقتصر النص البرمجي في معالجة الحدث على اللاعب المحلي (`LocalPlayer.PlayerObject`) ويتتبّع وجوده في الحيّز عبر `insideTrigger`. وفي `Update`، ما دام `insideTrigger` مفعّلًا وتتجاوز قيمة أحد محورَي القبضة العتبة، يقيس النص إزاحة نقطة رؤية الرأس نسبةً إلى `LocalPlayer.CharacterController.GetPosition()` ويحرّك اللاعب بمقدار تغيّر تلك الإزاحة في الاتجاه المعاكس. ويمنع القياس نسبةً إلى اللاعب دخول أثر الحركة التي أحدثها النص نفسه في حساب الفرق.

يصفّر النص البرمجي السرعة في كل إطار أثناء الإمساك كي لا تسحب الجاذبية اللاعب بعيدًا عن الجدار، ثم يستدعي `LocalPlayer.CharacterController.SetPosition(..., false)` و`SignalDiscontinuity()`. وتنخفض القدرة على التحمّل تدريجيًا أثناء الإمساك وتُستعاد في بقية الوقت.

تثبّت شاشة العرض (`HnFStaminaBar`) نفسها على الرأس في كل استدعاء لـ `LateUpdate` بجمع `view.GetPointPosition()` مع `view.GetPointRotation() * headOffset`. وحُذف الخيار `renderOnLeftHand` الموجود في الأصل لعدم إتاحة مكوّن Transform لليد يمكن تثبيت الشاشة عليه.

## إعداد الربط [#wiring]

1. أضف إلى الجدار القابل للتسلّق مكوّن Collider مضبوطًا على `IsTrigger = true`، وأضف إليه `HnFClimbing`.
2. أنشئ جذرًا مستقلًا لشاشة العرض يحمل `HnFStaminaBar`. عيّن في `currentStaminaOutput` و`maxStaminaOutput` مكوّنَي `Text` في إحداثيات العالم، وعيّن `staminaGraphicAnimator` إن توفّر، ثم اسحب الجذر إلى `HnFClimbing.staminaBar`.
3. اضبط `GripThreshold` (تصلح 0.75 قيمة افتراضية)، و`MaxStamina` (مدة الإمساك المتواصل بالثواني)، و`StaminaRecoveryRate`.

## الاختبار [#test-it]

النص البرمجي للتسلّق مخصّص للعوالم. يُجرى الاختبار في الواقع الافتراضي باستخدام Build & Test في أداة البناء في CCK. يدخل اللاعب حيّز تشغيل الجدار ويضغط زرّ القبضة بما يتجاوز العتبة ويحرّك رأسه إلى أسفل، فيصعد على الجدار. ينقص شريط القدرة على التحمّل أثناء الإمساك ويمتلئ مجددًا عند الإفلات. ويسقط اللاعب عند نفاد القدرة على التحمّل.

## الشيفرة المصدرية [#source]

تتألّف النسخة المنقولة من [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) و[`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
