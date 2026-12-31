---
title: حزم منقولة من UdonSharp
description: خمس حزم UdonSharp من صنع مجتمع VRChat نُقلت إلى برمجة CVR WASM، مع ملاحظات حول الميزات التي أمكن نقلها والتغييرات اللازمة في كل حزمة.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

تضمّ هذه الصفحات خمس حزم من صنع مجتمع VRChat نُقلت من UdonSharp إلى CVR WASM، مع الشيفرة المصدرية لكل حزمة وملاحظات حول ما أمكن نقله وما تطلّب تغييرًا. ولمن اعتاد العمل بـ UdonSharp، يمكن البدء بـ [مرجع المقابلات بين UdonSharp وCVR WASM](/wasm/udonsharp-mapping/) للاطّلاع على الواجهات البرمجية، ثم الانتقال إلى الحزم لمعرفة كيفية تطبيق الأنماط البرمجية عمليًا.

## مقتطفات برمجية [#snippets]

لتسهيل نقل الأنماط البرمجية القصيرة دون الحاجة إلى نقل حزمة كاملة، تعرض صفحة [مقتطفات منقولة من UdonSharp](/wasm/examples/ports/snippets/) ستة مقتطفات قصيرة من وثائق VRChat (تدوير مكعّب والنقل الآني وجلب اللاعبين والتواصل بين مكوّنات التشغيل وغيرها) بجانب النسخ المقابلة في CVR WASM.

## الحزم [#the-packages]

| الحزمة | الآلية الأساسية | إمكانية النقل |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | كرسي يتكيّف تلقائيًا مع الأفاتار | جزئيًا، أُزيلت المحطّة واستُبدلت حسابات مواضع العظام بحسابات الارتفاع |
| [OpenFlight](/wasm/examples/ports/openflight/) | طيران بالأجنحة مع رصد الرفرفة | الآلية الأساسية فقط، فالطيران بالرفرفة يعتمد على تتبّع اليدين |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | تسلّق الجدران بالإمساك بها | جزئيًا، تُستخدم نقطة الرؤية لتقريب موضع اليد وحركتها |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | الإمساك باللاعبين الآخرين وتحريكهم | تغيّر الربط، إذ يمرّر CVR هذه العمليات عبر رسائل صريحة |
| [UdonChat](/wasm/examples/ports/udonchat/) | دردشة داخل العالم بلوحة مفاتيح | وحدة التحكّم فقط، وأُبقي إعداد واجهة لوحة المفاتيح تمرينًا تطبيقيًا |

## قيود النقل المشتركة [#what-doesnt-translate-regardless-of-package]

لبعض مفاهيم Udon وظائف لا مقابل مباشر لها في CVR WASM، ويتطلّب نقل الحزم التي تعتمد عليها تغيير طريقة العمل بما يتجاوز استبدال الأسماء.

| المفهوم في Udon | المقابل في CVR WASM |
| --- | --- |
| محطّات VRChat | لا توجد واجهة WASM برمجية للمحطّات. يُضاف مكوّن CVR Interactable يتضمّن الإجراء Sit At Position، ويُربط الحدثان On Enter Seat وOn Exit Seat بدوال النص البرمجي التي تحمل السمة `[ExternallyVisible]`. |
| مكوّنات Transform لليدين وبيانات التتبّع | لا مقابل لـ `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. يمكن الاستعانة بنقطة رؤية الرأس التي تعيدها `Player.GetViewPoint()` أو توليد الحركة من محاور `CVRInput`. |
| مواضع العظام | لا مقابل لـ `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. يمكن استخدام قيمة الارتفاع العددية التي تعيدها `Player.GetCurrentHeight()` أو استبعاد الميزة. |
| حقول `UdonSynced` | تجري المزامنة صراحةً في WASM. ويُستعاض عنها بـ `Networking.SendMessage` و`Networking.OnReceiveMessage`، مع حزم البيانات وقراءتها باستخدام `BufferWriter` و`BufferReader`. |
| `OnDeserialization` و`RequestSerialization` | لا مقابل لهما. يُعاد البثّ كلما تغيّرت الحالة. |
| أدوات التنزيل المساعدة في VRChat | لا توجد أداة لتنزيل السلاسل النصية أو الصور. تتضمّن أذونات العالم إذن HTTPS Requests (`HttpApiAllowed` مع `HttpAllowedDomains`)، لكن وحدة CCK الحالية لا تتيح واجهة برمجية لإرسال تلك الطلبات من النصوص البرمجية. |

يرد الجدول الكامل في صفحة المقابلات.

## تشغيل الحزم المنقولة [#running-the-ports]

تتوفّر الشيفرات المصدرية لجميع الحزم تحت المسار `/assets/examples/ports/<package>/`. تُضاف النصوص البرمجية للحزمة إلى مجلد `Assets/` في مشروع Unity، وتُربط الحقول وفق التعليمات في صفحة الحزمة. والحزم الخمس جميعها مخصّصة للعوالم.

يحمّل Build & Test في أداة البناء في CCK العالم على العميل المحلي، ويكفي ذلك لاختبار OpenFlight وHnFClimbing. أما AAChair وPlayerPicker وUdonChat فترسل رسائل بين اللاعبين، لذا يتطلّب اختبارها رفع العالم والانضمام إلى الجلسة نفسها من عميل ثانٍ (لاعب آخر أو حساب ثانٍ). وتحدّد كل صفحة ما يلزم التحقّق منه.
