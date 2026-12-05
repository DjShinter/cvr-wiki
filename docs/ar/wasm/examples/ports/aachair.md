---
title: نقل AAChair إلى CVR WASM
description: نُقلت حزمة AAChair التي طوّرها Kamishiro باستخدام VRChat Udon إلى CVR WASM. تستخدم النسخة مقاعد CCK وتضبط ارتفاع المقعد بحسب ارتفاع الشخصية الافتراضية.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair كرسي في VRChat يضبط ارتفاع مقعده ليلائم الشخصية الافتراضية بناءً على مواضع عظام القدم وأسفل الساق وأعلاها. لا يتيح CVR WASM واجهة برمجية لمحطات VRChat ولا الوصول إلى عظام الشخصيات البعيدة. لذا يستخدم هذا النقل مكوّن `CVRSeat` من CCK، ويربطه عبر UnityEvents. ويحسب إزاحة خطّية اعتمادًا على ارتفاع شخصية اللاعب المحلي الذي تعيده `Player.GetCurrentHeight()` بدلًا من حسابها من مواضع العظام.

## آلية النسخة الأصلية

1. ينقر اللاعب على الكرسي، فتستدعي `Interact()` الدالة `UseAttachedStation()`.
2. تتولّى `OnStationEntered` الملكية وتبثّ أمر تعطيل Collider وتفعّل معاملًا منطقيًا في `Animator`.
3. في كل `LateUpdate` أثناء الجلوس، تحسب الشيفرة أدنى قيمة لـ `y` بين أربع عظام في أسفل الساقين وأدنى قيمة لـ `z` بين أربع عظام في القدمين. ثم تحوّل النتيجة إلى إزاحة لموضع المقعد وتضبط نقطة دخول المحطّة.
4. ترسل `[UdonSynced]` الإزاحة إلى المشاهدين البعيدين ليروا موضع المقعد نفسه.

## طريقة النقل

| الأصل | النسخة المنقولة |
| --- | --- |
| `VRCStation` مع `UseAttachedStation()` | `CVRSeat` من CCK. يستدعي `onEnterSeat` و`onExitSeat` الدالتين `OnSitClicked()` و`OnStandClicked()` على الترتيب. |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (قيمة عددية مفردة فقط) |
| ضبط المقعد بحسب مواضع العظام | إزاحة خطّية وفق `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` مع `RequestSerialization` | `BufferWriter` و`BufferReader` مع `Networking.SendMessage(..., Reliable)` |
| إعادة المزامنة عند `OnPlayerJoined` | الاسم نفسه للحدث في WASM (دالة عادية) |

## إعداد الربط

1. ضع `AutoAdjustSeat` على جذر الكرسي.
2. أضف `CVRSeat` من CCK إلى GameObject نفسه، واربط حدث UnityEvent المسمّى **On Enter Seat** بالدالة `AutoAdjustSeat.OnSitClicked`، والحدث **On Exit Seat** بالدالة `OnStandClicked`. لا يطلق `CVRSeat` هذين الحدثين إلا على عميل اللاعب الذي يجلس أو ينهض، فيحسب ذلك العميل الإزاحة ويبثّها.
3. عيّن `Animator` ومكوّن Transform المسمّى `enterPoint`، وهو للكائن الفرعي الذي يستخدمه المقعد نقطة تثبيت.
4. اضبط `referenceHeight` على الارتفاع الذي تراه مثاليًا للشخصية عند الجلوس. يتحكّم `verticalGain` في مقدار انخفاض المقعد للشخصيات القصيرة.

## الشيفرة المصدرية

تجد النص البرمجي في [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). يعيد صاحب سلطة التحكّم بثّ الحالة الحالية للمقعد في `OnPlayerJoined` ليشاهد من ينضمّ لاحقًا الموضع نفسه. لا تعيد `Networking.GetInstanceOwner()` لاعبًا فعليًا في بنية اللعبة الحالية، لذا يختار كل عميل صاحب سلطة التحكّم بنفسه. يختار الجميع اللاعب صاحب أدنى معرّف شبكة في `Player.GetAllPlayers()`.
