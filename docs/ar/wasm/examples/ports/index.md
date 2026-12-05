---
title: أمثلة منقولة من UdonSharp
description: خمس حزم من صنع مجتمع VRChat نُقلت من UdonSharp إلى CVR WASM، مع ملاحظات عمّا أمكن نقله وما تطلّب تعديلًا في كل حزمة.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

تجد هنا خمس حزم من صنع مجتمع VRChat نُقلت من UdonSharp إلى CVR WASM، ولكلّ منها شيفرتها المصدرية وملاحظات عمّا أمكن نقله وما تطلّب تعديلًا. إذا كنت قادمًا من UdonSharp، فابدأ بمرجع [المقابلات بين UdonSharp وCVR WASM](/wasm/udonsharp-mapping/) للاطّلاع على الواجهات البرمجية، ثم استخدم هذه الصفحات لترى كيف تطبّقها عمليًا.

## مقتطفات برمجية

إذا كنت تريد تحويل أنماط برمجية قصيرة، فصفحة [مقتطفات منقولة من UdonSharp](/wasm/examples/ports/snippets/) تعرض ستة مقتطفات من وثائق VRChat إلى جانب نسخها في CVR WASM. تشمل الأمثلة تدوير مكعّب، والنقل الآني، وجلب قائمة اللاعبين، والتواصل بين مكوّنات التشغيل.

## الحزم

| الحزمة | الآلية الأساسية | إمكانية النقل |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | كرسي يضبط نفسه تلقائيًا حسب الشخصية الافتراضية | جزئيًا. حُذفت المحطّة، وصار الحساب يعتمد على ارتفاع الشخصية بدلًا من مواضع العظام. |
| [OpenFlight](/wasm/examples/ports/openflight/) | طيران بالأجنحة مع رصد الرفرفة | نُقلت الآلية الأساسية فقط، فالطيران بالرفرفة يعتمد على تتبّع اليدين. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | تسلّق الجدران بالإمساك بها | جزئيًا. تُستخدم نقطة الرؤية لتقريب موضع اليد وحركتها. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | إمساك اللاعبين الآخرين وتحريكهم | تغيّرت آلية الربط. يمرّر CVR هذه العمليات عبر رسائل صريحة. |
| [UdonChat](/wasm/examples/ports/udonchat/) | دردشة داخل العالم بلوحة مفاتيح | نُقلت وحدة التحكّم فقط، وتُرك إعداد واجهة لوحة المفاتيح لك. |

## قيود النقل المشتركة بين الحزم

بعض مفاهيم Udon ليس لها مقابل مباشر في CVR WASM. إذا اعتمدت الحزمة عليها، فسيتطلّب نقلها تعديل طريقة عملها.

| المفهوم في Udon | ما تستخدمه في CVR WASM |
| --- | --- |
| محطّات VRChat | لا يوفّر WASM واجهة برمجية للمحطّات. استخدم مكوّن `CVRSeat` من CCK وحدثَي UnityEvents فيه، `onEnterSeat` و`onExitSeat`. |
| مكوّنات Transform لليدين وبيانات التتبّع | لا مقابل لـ `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. استخدم نقطة رؤية الرأس التي تعيدها `Player.GetViewPoint()`، أو حرّك الكائن اعتمادًا على محاور `CVRInput`. |
| مواضع العظام | لا مقابل لـ `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. استخدم قيمة الارتفاع العددية التي تعيدها `Player.GetCurrentHeight()` أو احذف الميزة. |
| حقول `UdonSynced` | عليك إجراء المزامنة صراحةً في WASM. استبدل هذه الحقول بـ `Networking.SendMessage` و`Networking.OnReceiveMessage`، واستخدم `BufferWriter` لحزم البيانات و`BufferReader` لقراءتها. |
| `OnDeserialization` و`RequestSerialization` | لا مقابل لهما. أعد البثّ عند تغيّر الحالة. |
| دوال التنزيل المساعدة في VRChat | تتضمّن أذونات العالم في CVR علم HTTP ‏(`HttpApiAllowed` مع `HttpAllowedDomains`) يجب أن يوافق عليه المستخدم. ولا يوجد مكوّن لتنزيل السلاسل النصية أو الصور. |

تجد جدول المقابلات الكامل في صفحة المرجع.

## تشغيل النسخ المنقولة

تتوفّر الشيفرة المصدرية للنسخ المنقولة تحت `/assets/examples/ports/<package>/`. ضع ملفات `.cs` المناسبة في مجلد `Assets/` في مشروع CVR WASM في Unity، واربط حقول GameObject كما توضّح صفحة الحزمة.

