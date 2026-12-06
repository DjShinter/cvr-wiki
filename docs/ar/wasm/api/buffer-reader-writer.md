---
title: القراءة والكتابة باستخدام BufferReader وBufferWriter
description: "يحوّل WasmScripting.BufferWriter القيم إلى بايتات يستعيدها BufferReader، سواء أكانت ضمن رسائل الشبكة أم ضمن كتل البيانات الثنائية المحفوظة في الملفات."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

تحتاج رسائل الشبكة وملفات الحفظ إلى البيانات على هيئة بايتات. ولتمثيلها بهذه الصيغة، يحزم الصنف `WasmScripting.BufferWriter` القيم غير المُدارة والمصفوفات والسلاسل النصية في مخزن بايتات قابل للتوسعة، يستعير مصفوفته من تجمّع مخصّص لإعادة الاستخدام. وتستعيد البنية `WasmScripting.BufferReader`، وهي من نوع `ref struct`، القيم بالترتيب الذي كُتبت به. يعمل الاثنان بالكامل داخل وحدة WASM من دون استدعاء دوال المضيف، وتوفّر الدالة `Networking.SendMessage` صيغة تحميل زائد تقبل `BufferWriter` مباشرةً. وقد أُزيل النوع القديم `BufferReaderWriter` الذي كان يجمع الوظيفتين.

## الأعضاء العامة [#shape]

ترد أدناه الأعضاء العامة للصنف `WasmScripting.BufferWriter` والبنية `WasmScripting.BufferReader`.

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, larger than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send
    public int Length { get; }         // capacity of Buffer, not bytes written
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

تُمرَّر البايتات المكتوبة عبر `writer.Span` وحده، من دون استخدام `writer.Buffer` أو `writer.Length`. فالمصفوفة `Buffer` مستعارة من تجمّع مصفوفات، وعادةً ما تكون سعتها أكبر من حجم البيانات المكتوبة فيها.

## صيغة النقل [#wire-format]

يعتمد القارئ والكاتب الصيغ المبيّنة في الجدول، لذا يلزم أن تتطابق الأنواع وترتيبها تمامًا في شيفرتَي الإرسال والاستقبال.

| القيمة المكتوبة | البايتات |
| --- | --- |
| `T` (نوع غير مُدار) | `sizeof(T)` من البايتات الخام بترتيب بايتات المضيف (البايت الأقل أهمية أولًا في WASM) |
| `T?` | علم من نوع `bool` يدل على وجود قيمة، تليه `T` إن وُجدت |
| `ReadOnlySpan<T>` | عدد البايتات من نوع `int`، ثم البايتات الخام |
| `T[]?` | علم من نوع `bool` يدل على وجود قيمة، تليها صيغة نطاق البيانات |
| `string?` | علم من نوع `bool` يدل على وجود قيمة، ثم عدد البايتات من نوع `int`، ثم البايتات المرمّزة (بترميز UTF-8 افتراضيًا) |
| `string[]?` | علم من نوع `bool` يدل على وجود قيمة، ثم عدد العناصر من نوع `int`، ثم السلاسل النصية واحدة تلو الأخرى |
| `WriteRaw` | البايتات وحدها دون بادئة |

يختلف تمثيل نطاق البيانات عن تمثيل المصفوفة، إذ تبدأ المصفوفة بمؤشّر على وجود قيمة، بينما يبدأ نطاق البيانات مباشرةً بعدد البايتات. فإذا كُتبت البيانات بصيغة `ReadOnlySpan<T>`، لزم أن تُقرأ بصيغة `ReadOnlySpan<T>` أيضًا، لأن قراءة `T[]` تتوقّع وجود المؤشّر.

عند محاولة القراءة بعد نهاية البيانات، يُطرح الاستثناء `IndexOutOfRangeException` ويبيّن موضع القراءة وعدد البايتات المتبقّية.

## الكتابة والإرسال [#writing-and-sending]

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write((byte)1);                 // message tag
        w.Write(position);                // Vector3 is unmanaged
        w.Write(status);                  // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }
}
```

تمرّر الدالة `SendMessage(BufferWriter, ...)` نطاق البيانات `writer.Span`، وبما أن المضيف ينسخ البايتات من ذاكرة الوحدة الضيفة أثناء الاستدعاء، يمكن تحرير الكاتب فور انتهاء الاستدعاء. وتعيد الدالة `Dispose` المصفوفة إلى `ArrayPool<byte>.Shared`، لذا يجب التوقّف عن استخدام الكاتب بعد استدعائها.

## القراءة [#reading]

```csharp
void Start()
{
    Networking.OnReceiveMessage += OnMessage;
}

void OnMessage(Player sender, Span<byte> bytes)
{
    var r = new BufferReader(bytes);
    r.Read(out byte tag);
    if (tag != 1) return;
    r.Read(out Vector3 position);
    r.Read(out string? status);
    // apply ...
}
```

لأن `BufferReader` من نوع `ref struct`، يتعذّر تخزينه في حقل أو تغليف قيمته في كائن أو الاحتفاظ به عبر `await` أو `yield`. لذلك يُنشأ القارئ داخل المعالج وتكتمل القراءة فيه، وإذا لزم استخدام البيانات لاحقًا، تُنسخ القيم المقروءة إلى حقول عادية.

## سعة المخزن وتوسعتها [#growth-and-capacity]

يستعير الكاتب أولًا مصفوفة تسع `initialSize` بايت. وإذا كانت الكتابة ستبلغ نهايتها، يستعير مصفوفة بسعة تساوي ضعف الحجم المطلوب، وينسخ إليها المحتوى ثم يعيد المصفوفة القديمة إلى التجمّع. ويمكن تفادي هذا النسخ بضبط `initialSize` على الحجم المعتاد للرسالة.

ينبغي إبقاء رسائل الشبكة صغيرة، فالمضيف يُسقط أي رسالة يزيد حجمها على 8113 بايت، ويضع حدًا أقصى قدره 262144 بايت لطابور الإرسال في كل آلة افتراضية. ترد التفاصيل في صفحة [الاتصال عبر الشبكة](../networking.md).

## تخزين الملفات [#file-storage]

يصلح الكاتب أيضًا لإنشاء ملفات الحفظ، إذ تقبل الدالة `FileStorage.WriteFile(string, Span<byte>)` نطاق البيانات نفسه كما يبيّن المثال التالي.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

ترد الأذونات وحصص التخزين في صفحة [تخزين الملفات](../file-storage.md).

## صفحات ذات صلة [#related]

ترد التفاصيل ذات الصلة في صفحتَي [الاتصال عبر الشبكة](../networking.md) و[تخزين الملفات](../file-storage.md). أمّا صفحة [الحفظ بالتسلسل](../serialization.md) فتشرح نظامًا مستقلًا لتسلسل الحقول في لوحة Inspector.
