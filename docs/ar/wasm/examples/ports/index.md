---
title: حزم منقولة من UdonSharp
description: خمس حزم من صنع مجتمع VRChat نُقلت من UdonSharp إلى برمجة WASM في CVR، مع شرح لما أمكن الإبقاء عليه وما استلزم تعديلًا في كل حزمة.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

تعرض الصفحة خمس حزم طوّرها مجتمع VRChat باستخدام UdonSharp ونُقلت إلى CVR WASM، ولكل حزمة شيفرتها المصدرية وملاحظات تبيّن ما أمكن نقله وما استلزم تعديلًا. ولمن اعتاد العمل بـ UdonSharp، يقدّم [مرجع المقابلات بين UdonSharp وCVR WASM](/wasm/udonsharp-mapping/) مدخلًا إلى الواجهات البرمجية قبل الانتقال إلى هذه الصفحات للاطّلاع على تطبيق الأنماط عمليًا.

## مقتطفات برمجية منقولة [#snippets]

لتحويل نمط برمجي قصير من دون نقل حزمة كاملة، تعرض صفحة [مقتطفات منقولة من UdonSharp](/wasm/examples/ports/snippets/) ستة مقتطفات قصيرة من وثائق VRChat إلى جانب ما يقابلها في CVR WASM، ومنها تدوير مكعّب، والنقل الآني، وجلب قائمة اللاعبين، والتواصل بين مكوّنات التشغيل.

## الحزم المنقولة [#the-packages]

| الحزمة | الآلية الأساسية | إمكانية النقل |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | كرسي يضبط نفسه تلقائيًا حسب الشخصية الافتراضية | جزئيًا. حُذفت المحطّة، وصار الحساب يعتمد على ارتفاع الشخصية بدلًا من مواضع العظام. |
| [OpenFlight](/wasm/examples/ports/openflight/) | طيران بالأجنحة مع رصد الرفرفة | نُقلت الآلية الأساسية فقط، فالطيران بالرفرفة يعتمد على تتبّع اليدين. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | تسلّق الجدران بالإمساك بها | جزئيًا. تُستخدم نقطة الرؤية لتقريب موضع اليد وحركتها. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | إمساك اللاعبين الآخرين وتحريكهم | تغيّرت آلية الربط. يمرّر CVR هذه العمليات عبر رسائل صريحة. |
| [UdonChat](/wasm/examples/ports/udonchat/) | دردشة داخل العالم بلوحة مفاتيح | نُقلت وحدة التحكّم فقط، وتُرك إعداد واجهة لوحة المفاتيح لك. |

## قيود النقل المشتركة بين الحزم [#what-doesnt-translate-regardless-of-package]

تستند بعض الحزم إلى مفاهيم في Udon لا مقابل مباشر لها في CVR WASM، ولذلك يتطلّب نقلها تعديل طريقة عملها بما يتجاوز البحث عن الأسماء واستبدالها.

| المفهوم في Udon | ما تستخدمه في CVR WASM |
| --- | --- |
| محطّات VRChat | لا يوفّر WASM واجهة برمجية للمحطّات. استخدم مكوّن `CVRSeat` من CCK وحدثَي UnityEvents فيه، `onEnterSeat` و`onExitSeat`. |
| مكوّنات Transform لليدين وبيانات التتبّع | لا مقابل لـ `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. استخدم نقطة رؤية الرأس التي تعيدها `Player.GetViewPoint()`، أو حرّك الكائن اعتمادًا على محاور `CVRInput`. |
| مواضع العظام | لا مقابل لـ `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. استخدم قيمة الارتفاع العددية التي تعيدها `Player.GetCurrentHeight()` أو احذف الميزة. |
| حقول `UdonSynced` | عليك إجراء المزامنة صراحةً في WASM. استبدل هذه الحقول بـ `Networking.SendMessage` و`Networking.OnReceiveMessage`، واستخدم `BufferWriter` لحزم البيانات و`BufferReader` لقراءتها. |
| `OnDeserialization` و`RequestSerialization` | لا مقابل لهما. أعد البثّ عند تغيّر الحالة. |
| دوال التنزيل المساعدة في VRChat | تتضمّن أذونات العالم في CVR علم HTTP ‏(`HttpApiAllowed` مع `HttpAllowedDomains`) يجب أن يوافق عليه المستخدم. ولا يوجد مكوّن لتنزيل السلاسل النصية أو الصور. |

يرد جدول المقابلات الكامل في الصفحة المرجعية.

## تشغيل النسخ المنقولة [#running-the-ports]

تتوفّر الشيفرة المصدرية للنسخ المنقولة تحت المسار `/assets/examples/ports/<package>/`. ولتشغيل حزمة، تُضاف ملفات `.cs` اللازمة إلى مجلد `Assets/` في مشروع Unity المعدّ لـ CVR WASM، وتُربط حقول GameObject بالطريقة الموضّحة في صفحة الحزمة.

