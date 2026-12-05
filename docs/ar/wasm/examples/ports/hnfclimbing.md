---
title: نقل HnFClimbing إلى CVR WASM
description: نُقلت حزمة HnFClimbing التي طوّرها HeroesNFools باستخدام VRChat Udon إلى CVR WASM. تعتمد آلية التسلق بالإمساك على محوري القبضة في CVRInput ونقطة رؤية الرأس.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

يتيح HnFClimbing للاعبي الواقع الافتراضي تسلّق الجدران بالإمساك بها. ترصد الشيفرة القبضة من أداة التحكّم وتربط حركة اللاعب باليد التي بدأت الإمساك. يتيح CVR WASM محوري القبضة (`CVRInput.GripLeft` و`CVRInput.GripRight`)، لكنه لا يتيح مكوّنات Transform لليدين. لذا تستخدم النسخة المنقولة نقطة رؤية الرأس (`Player.GetViewPoint()`) بدلًا من اليد، وتحرّك اللاعب عبر `LocalPlayer.CharacterController`. حُذفت ميزة إمساك اللاعبين بعضهم ببعض لأنها تتطلّب الوصول إلى عظام الشخصيات البعيدة.

## الميزات التي أمكن نقلها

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

## طريقة النقل

ينطلق `OnPlayerTriggerEnter(Player player)` على مكوّن تشغيل الجدار حين يدخل أي لاعب حيّز التشغيل. يقتصر النص البرمجي على اللاعب المحلي (`LocalPlayer.PlayerObject`) ويتتبّع وجوده في الحيّز عبر `insideTrigger`. في `Update`، ما دام `insideTrigger` مفعّلًا وقيمة أحد محوري القبضة أعلى من العتبة، يقيس النص البرمجي إزاحة نقطة رؤية الرأس نسبةً إلى الموضع الذي تعيده `LocalPlayer.CharacterController.GetPosition()`. ثم يحرّك اللاعب بمقدار تغيّر تلك الإزاحة في الاتجاه المعاكس. وبالقياس نسبةً إلى اللاعب، لا تدخل الحركة التي يطبّقها النص البرمجي نفسه في حساب الفرق.

في كل إطار أثناء الإمساك، يصفّر النص البرمجي السرعة المتّجهة كي لا تسحب الجاذبية اللاعب بعيدًا عن الجدار، ثم يستدعي `LocalPlayer.CharacterController.SetPosition(..., false)` و`SignalDiscontinuity()`. تتناقص القدرة على التحمّل أثناء الإمساك وتعود تدريجيًا عند الإفلات.

تثبّت شاشة العرض (`HnFStaminaBar`) نفسها على الرأس في كل `LateUpdate` باستخدام `view.GetPointPosition()` مع `view.GetPointRotation() * headOffset`. حُذف خيار `renderOnLeftHand` الموجود في النسخة الأصلية لأنّ مكوّن Transform لليد غير متاح للتثبيت عليه.

## إعداد الربط

1. ضع Collider مضبوطًا على `IsTrigger = true` على الجدار القابل للتسلّق، وأضف إليه `HnFClimbing`.
2. أنشئ جذرًا مستقلًا لشاشة العرض مع `HnFStaminaBar`. عيّن `currentStaminaOutput` و`maxStaminaOutput` (مكوّنا `Text` في إحداثيات العالم)، وعيّن `staminaGraphicAnimator` إن كان لديك واحد. ثم اسحب جذر شاشة العرض إلى `HnFClimbing.staminaBar`.
3. اضبط `GripThreshold` (القيمة 0.75 مناسبة كبداية)، و`MaxStamina` (عدد ثواني الإمساك المتواصل)، و`StaminaRecoveryRate`.

## الشيفرة المصدرية

تجد النسخة المنقولة في [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) و[`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
