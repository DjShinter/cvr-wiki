---
title: نقل UdonChat إلى CVR WASM
description: تعمل وحدة التحكّم الأساسية ومعالج الأحداث في UdonChat على CVR WASM باستدعاءات مباشرة للدوال وإرسال صريح عبر الشبكة، بعدما كان EventReceiver يوجّه الأحداث بأسمائها النصية.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

تعمل آلية الدردشة الأساسية في UdonChat بالطريقة نفسها على CVR WASM، إذ يقرأ النص البرمجي المدخل من `InputField`، ثم يبثّ الرسالة ويعرضها في سجل الدردشة. وبما أن النصوص البرمجية في WASM تستطيع استدعاء دوال بعضها مباشرةً، يكفي في النسخة المنقولة الاحتفاظ بمرجع واستدعاء الدالة عليه، وهو ما يغني عن ناقل الأحداث UdonStringEvent في الحزمة (`EventReceiver.SendEvent(name, payload)`). ولم يُنقل نظام لوحة المفاتيح داخل العالم، لأن إدخال النصوص مدمج في CVR، فلا حاجة إلى نقل النصوص البرمجية الثلاثة عشر المعنيّة بتتبّع المفاتيح.

## حالة نقل النصوص البرمجية [#what-ports-and-what-doesnt]

| النص البرمجي من UdonChat | حالة النقل |
| --- | --- |
| `ChatController` | نُقل (`ChatController.cs`) |
| `ChatEventHandler` | نُقل (`ChatEventHandler.cs`) ويُستدعى مباشرةً من دون ناقل أحداث |
| `UdonLogger` مع `LoggerButtons` | نُقلا في `UdonChatLog.cs` باستخدام مخزن حلقي أبسط |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | حلّت الاستدعاءات المباشرة محل ناقل الأحداث |
| `InWorldKeyboardManager` مع 12 نصًا برمجيًا للوحة المفاتيح | لم تُنقل. استخدم لوحة المفاتيح المدمجة |
| `PlayerTracker` و`GenericButton*` و`KeyEventListener` | لم تُنقل لأنها تربط عناصر واجهة لوحة المفاتيح الخاصة بالحزمة |

## آلية النقل [#port-strategy]

### الاستدعاءات المباشرة بدل توجيه الأحداث بأسمائها عبر EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

لا يوفّر UdonSharp آلية عامة لاستخدام مؤشّرات الدوال أو المفوّضات في الاستدعاءات بين مكوّنات التشغيل، لذلك يحدّد UdonChat الحدث المطلوب من اسمه المُمثّل بسلسلة نصية.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

في WASM، يكفي أن يحتفظ مكوّن التشغيل بمرجع إلى المكوّن الآخر ليستدعي دالته مباشرةً.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### الاتصال عبر الشبكة [#networking]

يستدعي النص البرمجي `Networking.SendMessage` صراحةً مع `loopback: true`، فيتلقّى العميل المرسِل رسالته أيضًا ويعرضها في السجل. تتألّف الرسالة من `[byte tag, string text]`، وتكتب `BufferWriter.Write(string)` قبل محتوى السلسلة النصية مؤشّر القيمة الفارغة وطول السلسلة، ثم تقرأهما `BufferReader.Read(out string)` عند فكّ الرسالة. ويحدّد وسيط `sender` في الاستدعاء الراجع عند الاستلام اسم كاتب الرسالة، فلا يمكن انتحال اسم لاعب آخر بتغيير حمولة البيانات. ويقتطع كل عميل مستلِم ما يتجاوز `maxMessageLength` من النص.

### مرشّح الكلمات المحظورة [#bad-word-filter]

تحتفظ النسخة المنقولة بمرشّح الكلمات المحظورة، ويعمل كلّه محليًا لدى العميل المرسِل قبل البثّ. يعيد المرشّح الحروف التي تُستبدل عادةً بأرقام شبيهة بها إلى صورتها المعتادة (`1→i` و`3→e` وغيرهما)، ثم يحوّل النص إلى أحرف صغيرة ويبحث فيه عن كل كلمة محظورة باستخدام `IndexOf(..., OrdinalIgnoreCase)`.

## إعداد الربط [#wiring]

1. أنشئ Canvas يضمّ حقلًا للكتابة من نوع `InputField` في إحداثيات العالم، ومكوّن `Text` لعرض السجل، ومكوّن `Button` للإرسال.","59":"2. أضف `ChatController` بجوار `InputField`. اربط `input` بـ `InputField` و`receiver` بـ `ChatEventHandler` المبيّن أدناه، واضبط مصفوفة `badWords` في لوحة Inspector.
3. اضبط حدث OnClick لزر الإرسال بحيث يستدعي `ChatController.OnSendClicked`.
4. ضع `ChatEventHandler` على GameObject يشترك مع GameObject وحدة التحكّم في الكائن الذي يعلوهما مباشرةً، واربط الحقل `logger` بمكوّن `UdonChatLog`.
5. اربط حقل `output` في `UdonChatLog` بمكوّن `Text` الذي يعرض السجل.

## ملفات النسخة المنقولة [#source]

تتألّف النسخة المنقولة من ملفات [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs) و[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) و[`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
