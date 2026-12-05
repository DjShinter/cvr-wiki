---
title: "01: مرحبًا بالعالم"
description: "نص WASM برمجي بسيط يكتب في السجل عند Start، ويعدّ الإطارات في Update، ثم يكتب في السجل مجددًا عند OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

ابدأ ببناء هذا النص البرمجي للتأكّد من أن مجموعة أدوات البناء تعمل قبل أن تبدأ كتابة نصك الخاص. يرث النص من `WasmBehaviour`، ويكتب في السجل عبر `Debug.Log`، ويقرأ `Time.time`، ويحفظ حقلًا خاصًا واحدًا من نوع `int` بالتسلسل. كل هذه العمليات متاحة لنصوص العوالم والعناصر القابلة للاستدعاء.

## إعداد المشهد

تحتاج إلى كائن GameObject واحد ضمن جذر المحتوى وإلى مكوّن `CCKWasmProjectDescriptor` على الجذر نفسه. أرفق النص البرمجي `HelloWorld` بكائن GameObject أو أضفه إلى `includedScripts` في المكوّن الواصف.

## الشيفرة

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

الملف المصدري هو `examples/01_HelloWorld.cs`.

## ماذا تراقب

بعد تحميل المحتوى، تعرض وحدة التحكّم `HelloWorld: script started.` ثم سطرًا في السجل كل `logEveryNFrames` إطارًا. القيمة الافتراضية 60، أي سطر واحد تقريبًا في الثانية عند معدل 60 إطارًا في الثانية. اضبط القيمة على `0` أو أقل لإيقاف التسجيل الدوري. وعند التخلّص من المثيل، مثلًا عند الانتقال آنيًا إلى مكان آخر أو إلغاء تحميل العالم، تظهر الرسالة `HelloWorld: script stopped.`

## شرح الشيفرة

الحقل `public int logEveryNFrames = 60;` عام، لذا يُحفظ بالتسلسل افتراضيًا ويمكنك تعديله في Inspector في Unity.

الحقل `[WasmSerialized] private int frames;` خاص، ولا يُحفظ بالتسلسل إلا بفضل هذه السمة. تُضمّن قيمته وقت البناء في الوحدة، وعند إعادة تحميل المحتوى يبدأ العدّ من تلك القيمة مجددًا.

الدالة `Debug.Log` مربوطة بشيفرة مكتوبة يدويًا في اللعبة (`DebugLinks`) وتكتب في سجل CVR. أما `Time.time` فهي خاصية مربوطة للقراءة فقط، تُرجع عدد الثواني منذ تحميل المشهد.

## نموذج الأذونات

لا تتحقّق `Debug.Log` من صلاحية الوصول. أما `Time.time` فتجري تحققًا يجتازه أي مالك وأي هدف. لذا يعمل `HelloWorld` في العوالم والعناصر القابلة للاستدعاء. لمعرفة وضع النصوص البرمجية للشخصيات الافتراضية حاليًا، راجع [سياق الشخصية الافتراضية](avatar/index.md).

## ما يمكنك تجربته

بعد تشغيل النص البرمجي، غيّر `logEveryNFrames` في Inspector وتحقّق من ظهور أثر التغيير بعد إعادة البناء. ويمكنك إضافة `void OnEnable() => Debug.Log("Enabled");` و`void OnDisable() => Debug.Log("Disabled");` لمراقبة انتقالات التفعيل والتعطيل. إذا وسمت بعد ذلك الحقل `logEveryNFrames` بالسمة `[NonWasmSerialized]`، فلن تصل تعديلات Inspector إلى بيئة التشغيل.

تسرد صفحة [الأحداث](../events.md) أحداث Unity الأخرى التي يمكنك إضافتها، وتشرح صفحة [الحفظ بالتسلسل](../serialization.md) قواعد السمات.
