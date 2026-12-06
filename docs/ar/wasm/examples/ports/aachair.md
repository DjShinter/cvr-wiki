---
title: نقل AAChair إلى CVR WASM
description: نسخة من AAChair، الذي طوّره Kamishiro باستخدام VRChat Udon، تستخدم في CVR WASM مقاعد CCK عوضًا عن المحطّات، وتضبط المقعد بحسب ارتفاع الأفاتار عوضًا عن مواضع عظامه.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

يضبط كرسي AAChair في VRChat ارتفاع مقعده تلقائيًا ليلائم الأفاتار، اعتمادًا على مواضع عظام القدم وأسفل الساق وأعلاها. ولأن CVR WASM لا يوفّر واجهة برمجية للمحطّات ولا يتيح الوصول إلى عظام الأفاتارات لدى اللاعبين الآخرين، تستخدم النسخة المنقولة مكوّن `CVRSeat` من CCK وتربطه بأحداث UnityEvent الخاصة به. وتحسب إزاحة المقعد بعلاقة خطّية تعتمد على ارتفاع أفاتار اللاعب المحلي الذي تعيده `Player.GetCurrentHeight()` بدلًا من مواضع العظام.

## آلية عمل النسخة الأصلية [#what-the-original-does]

1. عندما ينقر اللاعب على الكرسي، تستدعي `Interact()` الدالة `UseAttachedStation()`.
2. يتولّى النص البرمجي الملكية في `OnStationEntered`، ويبثّ أمر تعطيل مكوّن Collider ويضبط معاملًا منطقيًا في `Animator` على «صواب».
3. ما دام اللاعب جالسًا، يأخذ النص البرمجي في كل استدعاء لـ `LateUpdate` أدنى قيمة للإحداثي `y` من أربع عظام في أسفل الساقين، وأدنى قيمة للإحداثي `z` من أربع عظام في القدمين، ثم يحسب منهما إزاحة المقعد ويضبط نقطة دخول المحطّة.
4. تصل الإزاحة إلى المشاهدين عبر `[UdonSynced]`، فيظهر المقعد في الموضع نفسه لدى عملائهم.

## مقابلات المكوّنات والآليات في النسخة المنقولة [#port-strategy]

| الأصل | النسخة المنقولة |
| --- | --- |
| `VRCStation` مع `UseAttachedStation()` | `CVRSeat` من CCK. يستدعي `onEnterSeat` و`onExitSeat` الدالتين `OnSitClicked()` و`OnStandClicked()` على الترتيب. |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (قيمة عددية مفردة فقط) |
| ضبط المقعد بحسب مواضع العظام | إزاحة خطّية وفق `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` مع `RequestSerialization` | `BufferWriter` و`BufferReader` مع `Networking.SendMessage(..., Reliable)` |
| إعادة المزامنة عند `OnPlayerJoined` | الاسم نفسه للحدث في WASM (دالة عادية) |

## إعداد الربط [#wiring]

1. أضف `AutoAdjustSeat` إلى جذر الكرسي.
2. أضف مكوّن `CVRSeat` من CCK إلى GameObject نفسه، ثم اربط حدث UnityEvent المسمّى **On Enter Seat** بالدالة `AutoAdjustSeat.OnSitClicked`، والحدث **On Exit Seat** بالدالة `OnStandClicked`. يطلق `CVRSeat` هذين الحدثين لدى عميل اللاعب الذي يجلس أو ينهض وحده، فيتولّى ذلك العميل حساب الإزاحة وبثّها.
3. عيّن مرجع مكوّن `Animator`، ثم عيّن في `enterPoint` مكوّن Transform للكائن الفرعي الذي يتّخذه المقعد نقطة تثبيت.
4. اضبط `referenceHeight` على الارتفاع المرجعي المناسب للأفاتار وهو جالس. وتحدّد قيمة `verticalGain` مدى انخفاض المقعد للأفاتارات الأقصر.

## الشيفرة المصدرية [#source]

يضمّ الملف [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) النص البرمجي الذي ينفّذ هذه الآلية. وفيه يعيد صاحب سلطة التحكّم بثّ حالة المقعد الحالية في `OnPlayerJoined`، كي يظهر المقعد في الموضع نفسه لمن ينضمّ لاحقًا. وبما أن `Networking.GetInstanceOwner()` لا تعيد لاعبًا فعليًا في نسخة اللعبة الحالية، يحدّد كل عميل صاحب سلطة التحكّم محليًا باختيار اللاعب صاحب أدنى معرّف شبكة في `Player.GetAllPlayers()`، فيصل جميع العملاء إلى الاختيار نفسه.
