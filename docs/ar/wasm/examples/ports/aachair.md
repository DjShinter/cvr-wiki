---
title: نقل AAChair إلى CVR WASM
description: نسخة من AAChair، الذي طوّره Kamishiro باستخدام VRChat Udon، تعتمد على مقاعد CCK وارتفاع الأفاتار بدلًا من المحطّات وضبط المقعد بحسب العظام.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair كرسي في VRChat يضبط ارتفاع مقعده تلقائيًا بحسب مواضع عظام الأفاتار (القدم وأسفل الساق وأعلاها). ولا يتيح CVR WASM واجهة برمجية للمحطّات أو الوصول إلى عظام أفاتارات اللاعبين الآخرين. لذلك تستخدم النسخة المنقولة إجراء Sit At Position في مكوّن CVR Interactable بدلًا من المحطّة، وتستدعي أحداث المقعد النص البرمجي. وتُحسب إزاحة المقعد بعلاقة خطّية تعتمد على ارتفاع أفاتار اللاعب المحلي الذي تعيده `Player.GetCurrentHeight()`.

## آلية عمل النسخة الأصلية [#what-the-original-does]

1. ينقر اللاعب على الكرسي، فتستدعي `Interact()` الدالة `UseAttachedStation()`.
2. يتولّى `OnStationEntered` الملكية ويبثّ أمر تعطيل مكوّن Collider ويضبط معاملًا منطقيًا في `Animator` على صواب.
3. في كل استدعاء لـ `LateUpdate` أثناء الجلوس، يُحسب أصغر إحداثي `y` لأربع عظام في أسفل الساقين وأصغر إحداثي `z` لأربع عظام في القدمين، ثم تُحسب إزاحة موضع المقعد منهما وتُضبط نقطة دخول المحطّة.
4. تزامن `[UdonSynced]` الإزاحة لدى المشاهدين لكي يروا المقعد في الموضع نفسه.

## طريقة النقل [#port-strategy]

| الأصل | النسخة المنقولة |
| --- | --- |
| `VRCStation` مع `UseAttachedStation()` | إجراء Sit At Position في مكوّن CVR Interactable، والحدثان On Enter Seat وOn Exit Seat يستدعيان `OnSitClicked()` و`OnStandClicked()` على الترتيب |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (قيمة عددية مفردة فقط) |
| ضبط المقعد بحسب العظام | إزاحة خطّية: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` مع `RequestSerialization` | `BufferWriter` و`BufferReader` مع `Networking.SendMessage(..., Reliable)` |
| إعادة المزامنة عند `OnPlayerJoined` | اسم الحدث نفسه في WASM (دالة عادية) |

## إعداد الربط [#wiring]

1. أضف `AutoAdjustSeat` إلى جذر الكرسي.
2. أضف مكوّن Collider ومكوّن `CVR Interactable` إلى الكرسي. أضف مشغّل On Interact Down يتضمّن الإجراء Sit At Position، واضبط حقل Sitting Location للإجراء على الكائن الفرعي `enterPoint`، واربط الحدث On Enter Seat بالدالة `AutoAdjustSeat.OnSitClicked` والحدث On Exit Seat بالدالة `OnStandClicked`. يتبع المقعد موضع Sitting Location، لذا يتحرّك اللاعب الجالس معه حين يحرّك النص البرمجي `enterPoint`. ولا يُطلق الحدثان إلا لدى عميل اللاعب الذي يجلس أو ينهض، فيحسب ذلك العميل الإزاحة ويبثّها.
3. عيّن مرجع `Animator` ومكوّن Transform الخاص بـ `enterPoint` (الكائن الفرعي المحدّد في Sitting Location).
4. اضبط `referenceHeight` على الارتفاع المثالي للأفاتار في وضع الجلوس. وتحدّد `verticalGain` مقدار انخفاض المقعد للأفاتارات الأقصر.

## الاختبار [#test-it]

النص البرمجي للكرسي مخصّص للعوالم. يتطلّب الاختبار رفع العالم والانضمام إليه من عميلين، لأن موضع المقعد يُرسل إلى الجميع.

1. اجلس على الكرسي من العميل الأول. يرتفع المقعد أو ينخفض بحسب ارتفاع الأفاتار، ويرى العميل الثاني المقعد في الموضع نفسه.
2. انهض عن الكرسي. يعود المقعد إلى موضعه الأصلي لدى العميلين.
3. اجعل عميلًا آخر ينضمّ أثناء جلوس أحد اللاعبين. يتلقّى العميل المنضمّ موضع المقعد الحالي من صاحب سلطة التحكّم.

## الشيفرة المصدرية [#source]

النص البرمجي في الملف [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). يعيد صاحب سلطة التحكّم بثّ حالة المقعد الحالية في `OnPlayerJoined` لتتطابق لدى المنضمّين لاحقًا. وبما أن `Networking.GetInstanceOwner()` لا تعيد لاعبًا فعليًا في نسخة اللعبة الحالية، يختار كل عميل صاحب سلطة التحكّم بنفسه من `Player.GetAllPlayers()` وفق أدنى معرّف شبكة، فيقع الاختيار على اللاعب نفسه لدى الجميع.
