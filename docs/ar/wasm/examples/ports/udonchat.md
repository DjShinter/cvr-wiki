---
title: نقل UdonChat إلى CVR WASM
description: نُقلت وحدة التحكّم الأساسية ومعالج الأحداث في UdonChat إلى CVR WASM، مع استدعاءات مباشرة للدوال وإرسال صريح عبر الشبكة بدل توجيه الأحداث بأسمائها عبر EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

تعمل آلية UdonChat الأساسية في CVR WASM بالطريقة نفسها. اقرأ النص من `InputField` وابثّ رسالة الدردشة ثم اعرضها في السجل. تستطيع النصوص البرمجية في WASM استدعاء دوال بعضها مباشرةً، لذا تستعيض النسخة المنقولة عن ناقل الأحداث UdonStringEvent في الحزمة (`EventReceiver.SendEvent(name, payload)`) بمرجع واستدعاء دالة. لم يُنقل نظام لوحة المفاتيح داخل العالم لأن CVR يتيح إدخال النصوص مباشرةً، فلا حاجة إلى نقل 13 نصًا برمجيًا لتتبّع المفاتيح.

## الميزات التي أمكن نقلها

| النص البرمجي من UdonChat | حالة النقل |
| --- | --- |
| `ChatController` | نُقل (`ChatController.cs`) |
| `ChatEventHandler` | نُقل (`ChatEventHandler.cs`) ويُستدعى مباشرةً من دون ناقل أحداث |
| `UdonLogger` مع `LoggerButtons` | نُقلا في `UdonChatLog.cs` باستخدام مخزن حلقي أبسط |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | حلّت الاستدعاءات المباشرة محل ناقل الأحداث |
| `InWorldKeyboardManager` مع 12 نصًا برمجيًا للوحة المفاتيح | لم تُنقل. استخدم لوحة المفاتيح المدمجة |
| `PlayerTracker` و`GenericButton*` و`KeyEventListener` | لم تُنقل لأنها تربط عناصر واجهة لوحة المفاتيح الخاصة بالحزمة |

## آلية النقل

### من توجيه الأحداث بأسمائها عبر EventReceiver إلى الاستدعاءات المباشرة

لا يتيح UdonSharp واجهة عامة لمؤشّرات الدوال أو المفوّضات لإجراء الاستدعاءات بين مكوّنات التشغيل، لذا يوجّه UdonChat الأحداث بأسمائها المخزّنة كسلاسل نصية.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

في WASM، احتفظ بمرجع واستدعِ الدالة مباشرةً.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### الشبكات

يتم البثّ باستدعاء صريح لـ `Networking.SendMessage` مع `loopback: true`، فيستقبل المرسِل رسالته أيضًا ويعرضها في السجل. تحمل الرسالة `[byte tag, string text]`. تضيف `BufferWriter.Write(string)` علم القيمة الفارغة والطول قبل النص، وتقرأهما `BufferReader.Read(out string)`. يُؤخذ اسم الكاتب من وسيط `sender` في الاستدعاء الراجع عند الاستلام، فلا يستطيع أحد النشر باسم لاعب آخر بتغيير حمولة البيانات. ويقصّ المستلِمون النص أيضًا عند الحدّ `maxMessageLength`.

### مرشّح الكلمات المحظورة

تحتفظ النسخة بالمرشّح. يعيد المرشّح الحروف التي تُستبدل عادةً بأرقام إلى صيغتها الأصلية (`1→i` و`3→e` وغيرهما)، ثم يحوّل النص إلى أحرف صغيرة ويفحصه بحثًا عن كل كلمة محظورة باستخدام `IndexOf(..., OrdinalIgnoreCase)`. يجري كل ذلك محليًا لدى المرسِل قبل البثّ.

## إعداد الربط

1. أنشئ Canvas فيه `InputField` للكتابة في إحداثيات العالم، و`Text` للسجل، و`Button` للإرسال.
2. أضف `ChatController` بجوار `InputField`. اربط `input` بـ `InputField` و`receiver` بـ `ChatEventHandler` (انظر أدناه)، واضبط مصفوفة `badWords` في Inspector.
3. اضبط OnClick لزر الإرسال ليستدعي `ChatController.OnSendClicked`.
4. ضع `ChatEventHandler` على GameObject ضمن الكائن الأصل نفسه واربط حقله `logger` بـ `UdonChatLog`.
5. اربط `output` في `UdonChatLog` بمكوّن `Text` الخاص بالسجل.

## المصدر

ملفات النسخة المنقولة هي [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs) و[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) و[`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
