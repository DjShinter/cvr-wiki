---
title: نقل HnFClimbing إلى CVR WASM
description: نسخة من HnFClimbing، الذي طوّره HeroesNFools باستخدام VRChat Udon، تتيح تسلّق الجدران بالإمساك بها في CVR WASM بالاعتماد على محوري القبضة في CVRInput ونقطة رؤية الرأس.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

يتيح HnFClimbing للاعبي الواقع الافتراضي تسلّق الجدران بالإمساك بها، إذ يرصد ضغط زرّ القبضة في وحدة التحكّم ويربط حركة اللاعب باليد التي استخدمها للإمساك بالجدار أولًا. ويوفّر CVR WASM محورَي القبضة (`CVRInput.GripLeft` و`CVRInput.GripRight`)، لكنّه لا يتيح مكوّنات Transform لليدين. لذلك تتّخذ النسخة المنقولة نقطة رؤية الرأس (`Player.GetViewPoint()`) بديلًا عن اليد، وتحرّك اللاعب عبر `LocalPlayer.CharacterController`. وحُذفت ميزة إمساك لاعب بآخر لأنها تتطلّب الوصول إلى عظام أفاتار اللاعب الآخر.

## إمكانات نقل ميزات التسلّق [#what-ports-and-what-doesnt]

| الميزة | إمكانية النقل |
| --- | --- |
| رصد القبضة | نعم، عبر `CVRInput.GripLeft` و`GripRight`. |
| رصد دخول حيّز تشغيل الجدار | نعم، عبر `OnPlayerTriggerEnter` و`OnPlayerTriggerExit`. |
| حركة اللاعب أثناء الإمساك | جزئيًا. تقوم نقطة رؤية الرأس مقام اليد، ويُحرّك اللاعب عبر `LocalPlayer.CharacterController.SetPosition`. |
| شريط القدرة على التحمّل واستعادتها | نعم، فالحسابات رقمية فقط. |
| شاشة عرض مثبّتة على اليد | جزئيًا. تُثبّت على الرأس لأنّ مكوّنات Transform لليدين غير متاحة. |
| مزامنة مقياس اللاعب | جزئيًا. لا يوفّر CVR حدثًا لتغيّر مقياس الشخصية الافتراضية. |
| إمساك لاعبين آخرين من عظام شخصياتهم | غير ممكن، لأنّ الوصول إلى عظام الشخصيات البعيدة غير متاح. |
| ضبط ارتفاع القفزة | ممكن عبر `LocalPlayer.CharacterController.SetJumpImpulse`، لكنّه غير مضمّن في النسخة المنقولة. |

## آلية الحركة في النسخة المنقولة [#port-strategy]

عندما يدخل أي لاعب حيّز تشغيل الجدار، يقع حدث `OnPlayerTriggerEnter(Player player)` في مكوّن تشغيل الجدار. ولا يعالج النص البرمجي الحدث إلا للاعب المحلي (`LocalPlayer.PlayerObject`)، إذ يتتبّع وجوده في الحيّز عبر `insideTrigger`. وفي `Update`، ما دام `insideTrigger` مفعّلًا وتتجاوز قيمة أحد محورَي القبضة العتبة، يقيس النص البرمجي إزاحة نقطة رؤية الرأس عن الموضع الذي تعيده `LocalPlayer.CharacterController.GetPosition()`، ثم يحرّك اللاعب بمقدار تغيّر الإزاحة وفي الاتجاه المعاكس. وبهذا يبقى أثر الحركة التي يطبّقها النص البرمجي خارج حساب الفرق، لأن القياس يجري نسبةً إلى موضع اللاعب.

في كل إطار يستمرّ فيه الإمساك، يصفّر النص البرمجي متّجه السرعة كي لا تسحب الجاذبية اللاعب بعيدًا عن الجدار، ثم يستدعي `LocalPlayer.CharacterController.SetPosition(..., false)` و`SignalDiscontinuity()`. وتتراجع القدرة على التحمّل ما دام اللاعب ممسكًا بالجدار، ثم يستعيدها تدريجيًا حين يتوقّف عن الإمساك.

يثبّت مكوّن `HnFStaminaBar` شاشة العرض على الرأس في كل استدعاء لـ `LateUpdate`، بجمع `view.GetPointPosition()` مع `view.GetPointRotation() * headOffset`. واستُبعد خيار `renderOnLeftHand` من النسخة المنقولة لأن مكوّن Transform لليد غير متاح كي تُثبّت عليه الشاشة.

## إعداد الربط [#wiring]

1. أضف إلى الجدار القابل للتسلّق مكوّن Collider مضبوطًا على `IsTrigger = true`، وأضف إليه مكوّن `HnFClimbing`.
2. أنشئ كائنًا جذريًا مستقلًا لشاشة العرض وأضف إليه مكوّن `HnFStaminaBar`. عيّن في `currentStaminaOutput` و`maxStaminaOutput` مكوّنَي `Text` في إحداثيات العالم، وعيّن مرجع `staminaGraphicAnimator` إن وُجد، ثم اسحب جذر شاشة العرض إلى حقل `HnFClimbing.staminaBar`.
3. اضبط عتبة القبضة `GripThreshold`، وقيمة 0.75 مناسبة كبداية، ثم اضبط `MaxStamina` لمدّة الإمساك المتواصل بالثواني، واضبط `StaminaRecoveryRate`.

## الشيفرة المصدرية [#source]

تتألّف النسخة المنقولة من النصّين البرمجيين [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) و[`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
