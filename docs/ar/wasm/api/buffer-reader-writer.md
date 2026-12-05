---
title: القراءة والكتابة باستخدام BufferReader وBufferWriter
description: "تحوّل WasmScripting.BufferWriter القيم إلى بايتات وتقرأها BufferReader، لتستخدمها في رسائل الشبكة أو لتخزّنها كبيانات ثنائية في الملفات."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

عندما ترسل رسالة عبر الشبكة أو تكتب ملف حفظ، تحتاج إلى تمثيل بياناتك على هيئة بايتات. يكتب الصنف `WasmScripting.BufferWriter` القيم غير المُدارة والمصفوفات والسلاسل النصية في مخزن بايتات قابل للتوسعة ويستعين بتجمّع مصفوفات لإعادة استخدامها. وتقرأ البنية `WasmScripting.BufferReader`، وهي من نوع `ref struct`، هذه البيانات بالترتيب نفسه. يعمل كلاهما بالكامل داخل وحدتك دون استدعاء دوال المضيف، وتوفّر `Networking.SendMessage` صيغة تحميل زائد تقبل `BufferWriter` مباشرةً. أُزيل النوع القديم `BufferReaderWriter` الذي كان يجمع الوظيفتين.

## الأعضاء العامة

إليك الأعضاء العامة في `WasmScripting.BufferWriter` و`WasmScripting.BufferReader`.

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

عندما تمرّر البايتات إلى دالة أخرى، استخدم `writer.Span` بدلًا من `writer.Buffer` أو `writer.Length`. المصفوفة `Buffer` مستعارة من تجمّع مصفوفات، وعادةً ما تكون سعتها أكبر من حجم البيانات التي كتبتها.

## صيغة البيانات الثنائية

يستخدم القارئ والكاتب الصيغ التالية. احرص على تطابق الأنواع وترتيبها تمامًا في شيفرتي الإرسال والاستقبال.

| القيمة المكتوبة | البايتات |
| --- | --- |
| `T` (نوع غير مُدار) | `sizeof(T)` من البايتات الخام بترتيب بايتات المضيف (البايت الأقل أهمية أولًا في WASM) |
| `T?` | علم من نوع `bool` يدل على وجود قيمة، تليه `T` إن وُجدت |
| `ReadOnlySpan<T>` | عدد البايتات من نوع `int`، ثم البايتات الخام |
| `T[]?` | علم من نوع `bool` يدل على وجود قيمة، تليها صيغة نطاق البيانات |
| `string?` | علم من نوع `bool` يدل على وجود قيمة، ثم عدد البايتات من نوع `int`، ثم البايتات المرمّزة (بترميز UTF-8 افتراضيًا) |
| `string[]?` | علم من نوع `bool` يدل على وجود قيمة، ثم عدد العناصر من نوع `int`، ثم السلاسل النصية واحدة تلو الأخرى |
| `WriteRaw` | البايتات وحدها دون بادئة |

يبدأ تمثيل المصفوفة بعلم يدل على وجود قيمة، بينما يبدأ تمثيل نطاق البيانات مباشرةً بعدد البايتات. إذا كتبت قيمة من نوع `ReadOnlySpan<T>`، فاقرأها بصيغة `ReadOnlySpan<T>` بدلًا من `T[]`.

إذا تجاوزت نهاية البيانات أثناء القراءة، يُطرح الاستثناء `IndexOutOfRangeException` ويبيّن موضع القراءة وعدد البايتات المتبقية.

## الكتابة والإرسال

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

تمرّر `SendMessage(BufferWriter, ...)` القيمة `writer.Span`، وينسخ المضيف البايتات من ذاكرة الضيف أثناء الاستدعاء. لذا يمكنك تحرير الكاتب فور انتهاء الاستدعاء. تعيد `Dispose` المصفوفة إلى `ArrayPool<byte>.Shared`، فتوقّف عن استخدام الكاتب بعد استدعائها.

## القراءة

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

بما أن `BufferReader` من نوع `ref struct`، فلا يمكنك تخزينه في حقل أو تغليفه في كائن، ولا إبقاؤه صالحًا عبر `await` أو `yield`. أنشئه داخل دالة المعالجة وأكمل القراءة فيها. إذا احتجت إلى البيانات لاحقًا، فانسخ القيم التي قرأتها إلى حقول عادية.

## توسعة المخزن وسعته

يبدأ الكاتب باستعارة مصفوفة تسع `initialSize` من البايتات. عندما تصل عملية الكتابة إلى نهاية المصفوفة، يستعير مصفوفة تسع ضعف الحجم المطلوب، وينسخ إليها المحتوى ثم يعيد المصفوفة القديمة إلى التجمّع. اضبط `initialSize` على الحجم المعتاد لرسائلك لتجنّب هذا النسخ.

أبقِ رسائل الشبكة صغيرة. يُسقط المضيف أي رسالة يتجاوز حجمها 8113 بايت، ويحدّ حجم طابور الرسائل في كل آلة افتراضية بـ262144 بايت. راجع [الاتصال عبر الشبكة](../networking.md).

## تخزين الملفات

تقبل `FileStorage.WriteFile(string, Span<byte>)` نطاق البيانات نفسه، لذا يمكنك أيضًا استخدام الكاتب لإنشاء ملفات الحفظ.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

راجع [تخزين الملفات](../file-storage.md) لمعرفة الأذونات وحصص التخزين.

## صفحات ذات صلة

راجع [الاتصال عبر الشبكة](../networking.md) و[تخزين الملفات](../file-storage.md). تشرح صفحة [الحفظ بالتسلسل](../serialization.md) نظامًا منفصلًا لحفظ حقول Inspector بالتسلسل.
