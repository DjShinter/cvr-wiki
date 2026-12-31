---
title: نقل UdonChat إلى CVR WASM
description: "نقل وحدة التحكّم ومعالج الأحداث في UdonChat إلى ChilloutVR WASM باستدعاءات مباشرة للدوال واتصال صريح عبر الشبكة بدلًا من إرسال الأحداث بأسمائها النصية."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

يمكن نقل آلية UdonChat الأساسية مباشرة إلى CVR WASM، وهي قراءة النص من `InputField` وبثّ رسالة الدردشة وعرضها في السجل. وبما أن نصوص WASM البرمجية تستطيع استدعاء دوال بعضها مباشرة، تكتفي النسخة المنقولة بمرجع إلى المكوّن واستدعاء دالته عوضًا عن ناقل الأحداث UdonStringEvent في الحزمة (`EventReceiver.SendEvent(name, payload)`). أما نظام لوحة المفاتيح داخل العالم فلم يُنقل، إذ يدعم CVR إدخال النصوص مباشرة، فلا فائدة إضافية من نقل النصوص البرمجية الثلاثة عشر التي تتتبّع المفاتيح.

## إمكانات النقل وحدوده [#what-ports-and-what-doesnt]

| النص البرمجي من UdonChat | حالة النقل |
| --- | --- |
| `ChatController` | نُقل (`ChatController.cs`) |
| `ChatEventHandler` | نُقل (`ChatEventHandler.cs`) ويُستدعى مباشرةً من دون ناقل أحداث |
| `UdonLogger` و`LoggerButtons` | نُقلا في `UdonChatLog.cs` بمخزن حلقي أبسط |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | أُزيلا، إذ تحلّ الاستدعاءات المباشرة محلّ الناقل |
| `InWorldKeyboardManager` و12 نصًا برمجيًا للوحة المفاتيح | لم تُنقل، إذ تُستخدم لوحة المفاتيح المدمجة |
| `PlayerTracker` و`GenericButton*` و`KeyEventListener` | لم تُنقل، فهي معنيّة بربط عناصر واجهة لوحة المفاتيح الخاصة بالحزمة |

## آلية النقل [#port-strategy]

### الاستدعاءات المباشرة بدل توجيه الأحداث بأسمائها عبر EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

لا يوفّر UdonSharp واجهة عامة لمؤشّرات الدوال أو المفوّضات لإجراء الاستدعاءات بين مكوّنات التشغيل، لذا يوجّه UdonChat الأحداث بحسب أسمائها في صورة سلاسل نصية.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

في WASM يكفي الاحتفاظ بمرجع إلى المكوّن لاستدعاء دالته.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### الاتصال عبر الشبكة [#networking]

يتمّ البثّ باستدعاء `Networking.SendMessage` صراحةً مع `loopback: true`، فتصل الرسالة إلى مرسِلها أيضًا ويعرضها في السجل. تحمل الرسالة `[byte tag, string text]`، وتضيف `BufferWriter.Write(string)` مؤشّر القيمة الفارغة والطول قبل النص، ثم تقرأهما `BufferReader.Read(out string)` عند الاستلام. يؤخذ اسم كاتب الرسالة من وسيط `sender` في الاستدعاء الراجع عند الاستلام دون الاعتماد على حمولة البيانات، فلا يستطيع أحد النشر باسم لاعب آخر. ويقصّ العملاء المستلِمون النص عند حدّ `maxMessageLength` أيضًا.

### مرشّح الكلمات المحظورة [#bad-word-filter]

تحتفظ النسخة المنقولة بالمرشّح. يعيد الحروف المستبدلة بأرقام شبيهة بها إلى صورتها المعتادة (`1→i` و`3→e` وغيرهما)، ويحوّل النص إلى أحرف صغيرة ثم يفحص وجود كل كلمة محظورة باستخدام `IndexOf(..., OrdinalIgnoreCase)`. تتمّ هذه العمليات كلّها محليًا لدى المرسِل قبل البثّ.

## إعداد الربط [#wiring]

1. أنشئ Canvas يضمّ مكوّن `InputField` في إحداثيات العالم للكتابة، ومكوّن `Text` لعرض السجل، ومكوّن `Button` للإرسال.
2. أضف `ChatController` بجوار `InputField`. اربط `input` بمكوّن `InputField` و`receiver` بمكوّن `ChatEventHandler` (انظر الخطوات التالية)، واضبط مصفوفة `badWords` في لوحة Inspector.
3. اضبط حدث OnClick لزر الإرسال لاستدعاء `ChatController.OnSendClicked`.
4. ضع `ChatEventHandler` على كائن GameObject يشترك مع كائن وحدة التحكّم في الكائن الذي يعلوهما مباشرة، واربط حقله `logger` بمكوّن `UdonChatLog`.
5. اربط الحقل المخصّص للإخراج في `UdonChatLog`، وهو `output`، بمكوّن `Text` الخاص بالسجل.

## الاختبار [#test-it]

الدردشة نص برمجي للعالم، لذا يتطلّب اختبارها رفع العالم والانضمام إليه من عميلين. عند كتابة رسالة على أحدهما والضغط على زر الإرسال، تظهر في السجل لدى العميلين مع اسم المستخدم للمرسِل. وللتحقّق من المرشّح تُرسل كلمة واردة في `badWords` ويُتأكّد من عدم وصولها إلى العميل الآخر.

## الشيفرة المصدرية [#source]

تتألّف النسخة المنقولة من [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs) و[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) و[`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
