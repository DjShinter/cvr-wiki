---
title: القراءة والكتابة باستخدام BufferReader وBufferWriter
description: "يحزم BufferWriter القيم في بايتات ويستعيدها BufferReader لرسائل الشبكة وملفات الحفظ، مع بيان تخطيط البايتات بدقّة والأخطاء الناتجة."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

تحتاج رسائل الشبكة وملفات الحفظ إلى البيانات على هيئة بايتات. يحزم `WasmScripting.BufferWriter` الأعداد والمتّجهات والمصفوفات والسلاسل النصية في مخزن بايتات قابل للتوسعة، ويستعيد `WasmScripting.BufferReader` القيم بالترتيب نفسه. يعمل الاثنان داخل النص البرمجي من دون استدعاء اللعبة، لذا يتوفّران في نصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات، وتوفّر `Networking.SendMessage` صيغة تحميل زائد تقبل `BufferWriter` مباشرةً.

## الأعضاء [#members]

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, usually longer than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send or save
    public int Length { get; }         // size of Buffer, not the bytes written
    public int Position { get; set; }

    public void Write<T>(T value) where T : unmanaged;
    public void Write<T>(T? value) where T : unmanaged;
    public void Write<T>(ReadOnlySpan<T> value) where T : unmanaged;
    public void Write<T>(T[]? value) where T : unmanaged;
    public void Write(string? value, Encoding? encoding = null);
    public void Write(string[]? value, Encoding? encoding = null);
    public void WriteRaw(ReadOnlySpan<byte> value);
    public void Advance(int byteCount);
    public void Dispose();
}

public ref struct BufferReader
{
    public BufferReader(byte[] data);
    public BufferReader(ReadOnlySpan<byte> data);
    public BufferReader(ReadOnlyMemory<byte> data);
    public ReadOnlySpan<byte> Span { get; }
    public int Length { get; }
    public int Position { get; }
    public int Remaining { get; }
    public bool EndOfMessage { get; }

    public void Read<T>(out T value) where T : unmanaged;
    public void Read<T>(out T? value) where T : unmanaged;
    public void Read<T>(out ReadOnlySpan<T> value) where T : unmanaged;
    public void Read<T>(out T[]? value) where T : unmanaged;
    public void Read(out string? value, Encoding? encoding = null);
    public void Read(out string[]? value, Encoding? encoding = null);
    public void Advance(int byteCount);
}
```

يجب أن يكون `T` نوعًا غير مُدار، مثل الأعداد و`bool` و`char` والتعدادات والبنى البسيطة مثل `Vector3` و`Quaternion` و`Color`. لا يمكن كتابة مراجع الكائنات مثل `Player` أو `GameObject`، كما أنها بلا معنى لدى عميل آخر. ويمكن كتابة قيمة تعرّف الكائن عوضًا عن ذلك، مثل `Player.GetNetworkId()`.

عند تمرير البايتات المكتوبة يُستخدم `writer.Span` وحده دون `writer.Buffer` أو `writer.Length`، لأن المخزن مستعار من تجمّع مصفوفات مشترك وعادةً ما تكون سعته أكبر من حجم البيانات المكتوبة.

## ترتيب البايتات [#byte-layout]

يجب أن تستخدم شيفرتا الإرسال والقراءة الأنواع نفسها بالترتيب نفسه، لأن البايتات لا تحمل أي معلومات تدلّ على أنواعها.

| القيمة المكتوبة | البايتات |
| --- | --- |
| `T` (نوع غير مُدار) | `sizeof(T)` من البايتات، بترتيب البايت الأقل أهمية أولًا. ويشغل `bool` بايتًا واحدًا |
| `T?` | مؤشّر من نوع `bool` على وجود قيمة، ثم `T` إن وُجدت |
| `ReadOnlySpan<T>` | عدد البايتات من نوع `int`، ثم البايتات |
| `T[]?` | مؤشّر من نوع `bool` على وجود قيمة، ثم صيغة نطاق البيانات |
| `string?` | مؤشّر من نوع `bool` على وجود قيمة، ثم عدد البايتات من نوع `int`، ثم البايتات المرمّزة (بترميز UTF-8 ما لم يُمرّر ترميز آخر) |
| `string[]?` | مؤشّر من نوع `bool` على وجود قيمة، ثم عدد العناصر من نوع `int`، ثم كل عنصر بصيغة `string?` |
| `WriteRaw` | البايتات وحدها دون مؤشّر أو طول |

لا يمكن القراءة بالتبادل بين نطاق البيانات والمصفوفة، لأن المصفوفة تبدأ بمؤشّر على وجود قيمة بينما يخلو نطاق البيانات منه. فإذا كُتبت البيانات بصيغة `ReadOnlySpan<T>`، وجبت قراءتها أيضًا بصيغة `ReadOnlySpan<T>` دون `T[]`.

تطرح محاولة القراءة بعد نهاية البيانات الاستثناء `IndexOutOfRangeException` مع الرسالة `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (بالأعداد الموافقة للحالة الفعلية). وقد تكون الرسالة الواردة من عميل آخر أقصر من المتوقّع، مثلًا بعد تغيير صيغتها، لذا يلزم فحص `Remaining` قبل القراءة، أو وضع عمليات القراءة داخل `try` والتقاط `Exception` (في نسخة تصحيح الأخطاء لا تطابق عبارة `catch (IndexOutOfRangeException)` الاستثناء أبدًا، راجع [الاستثناءات التي يمكن التقاطها](index.md#errors-you-can-catch)).

## الإرسال والاستقبال [#sending-and-receiving]

يرسل هذا النص البرمجي، الذي يعمل في العوالم والعناصر القابلة للاستدعاء والأفاتارات، رسالة حالة تحمل وسمًا ويقرأها لدى العملاء الآخرين.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    const byte StateTag = 1;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write(StateTag);            // message tag
        w.Write(position);            // Vector3 is unmanaged
        w.Write(status);              // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }

    void OnMessage(Player sender, Span<byte> bytes)
    {
        var r = new BufferReader(bytes);
        r.Read(out byte tag);
        if (tag != StateTag) return;
        r.Read(out Vector3 position);
        r.Read(out string status);
        // Copy what you need into fields here: the bytes are only valid during this call.
    }
}
```

ترسل `SendMessage(BufferWriter, ...)` نطاق البيانات `writer.Span`، وتنسخ اللعبة البايتات أثناء الاستدعاء، لذا يمكن تحرير الكاتب فور انتهائه. تعيد `Dispose` المصفوفة إلى التجمّع المشترك وتزيل مرجع الكاتب إليها، لذا يجب التوقّف عن استخدام الكاتب بعدها.

ينتمي `BufferReader` إلى النوع `ref struct`، لذا يتعذّر تخزينه في حقل أو تغليف قيمته في كائن أو الاحتفاظ به عبر `await`. يُنشأ القارئ داخل المعالج وتكتمل القراءة فيه، وتُنسخ القيم اللازمة إلى حقول عادية. ولا يكون نطاق بيانات الرسالة نفسه صالحًا إلا أثناء تنفيذ المعالج.

## توسعة المخزن والتراجع وحجز المساحة [#growing-rewinding-and-reserving]

يبدأ الكاتب بمصفوفة تسع `initialSize` بايت على الأقل. وإذا بلغت الكتابة نهاية المصفوفة، يستعير مصفوفة بسعة تساوي ضعف الحجم المطلوب، وينسخ المحتوى القديم إليها ويعيد المصفوفة القديمة إلى التجمّع. لذا يجنّب ضبط `initialSize` على الحجم المعتاد للرسالة عمليات النسخ هذه.

يؤدّي ضبط `Position` إلى تغيير موضع الكتابة التالية، وينتهي `Span` دائمًا عند `Position`، لذا فإن إرجاع الموضع يقلّل حجم البيانات المُرسلة. وتتجاوز `Advance(int byteCount)` بعض البايتات دون مسحها. وقد يعيد التجمّع مصفوفة تحتوي على بيانات قديمة، لذا يجب ملء البايتات المتجاوزة من النص البرمجي، مثل كتابة الطول فيها بعد تحديده.

ينبغي إبقاء رسائل الشبكة صغيرة. تسقط اللعبة أي رسالة منفردة يزيد حجمها على 8113 بايت وأي رسالة من شأنها رفع حجم طابور الإرسال فوق 262144 بايت، دون إصدار خطأ (راجع [الاتصال عبر الشبكة](../networking.md)).

## حفظ الملفات [#saving-files]

تقبل `FileStorage.WriteFile(string, Span<byte>)` نطاق البيانات نفسه، لذا يصلح الكاتب أيضًا لإنشاء ملفات الحفظ في العوالم.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SaveGame : WasmBehaviour
{
    const int SaveVersion = 1;
    public int[] highScores = new int[10];

    void Save()
    {
        using var w = new BufferWriter(256);
        w.Write(SaveVersion);
        w.Write(highScores);                      // int[]: has-value flag, byte count, bytes
        FileStorage.WriteFile("save.bin", w.Span);
    }

    void Load()
    {
        if (!FileStorage.FileExists("save.bin")) return;
        CVRFile file = FileStorage.ReadFile("save.bin");
        var r = new BufferReader(file.Bytes);
        r.Read(out int version);
        if (version != SaveVersion) return;
        r.Read(out int[] scores);
        if (scores != null) highScores = scores;
    }
}
```

تُكتب أولًا قيمة تحدّد إصدار صيغة الحفظ كما في المثال، حتى يتسنّى لإصدار لاحق من العالم قراءة ملفات الحفظ القديمة. ويجب أن يمنح اللاعب إذن تخزين الملفات قبل تنفيذ هذه العمليات. وفي نسخة اللعبة الحالية، يتطلّب أول استدعاء لـ `WriteFile` باسم جديد إذن `FileStorageReadRawFiles` أيضًا. ترد الأذونات وحصص التخزين في صفحة [تخزين الملفات](../file-storage.md).

## صفحات ذات صلة [#related]

ترد التفاصيل في صفحتَي [الاتصال عبر الشبكة](../networking.md) و[تخزين الملفات](../file-storage.md). أما صفحة [التسلسل](../serialization.md) فتشرح النظام المستقلّ لتسلسل الحقول في لوحة Inspector.
