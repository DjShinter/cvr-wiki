---
title: "01: مثال «مرحبًا بالعالم»"
description: "مثال بسيط لنص برمجي يعمل في WASM، يسجّل رسالة عند Start، ويعدّ الإطارات في Update، ثم يسجّل رسالة أخرى عند OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

يُبنى هذا المثال أولًا للتأكّد من سلامة مجموعة أدوات البناء قبل استخدامها في مشروع فعلي. يرث النص البرمجي من `WasmBehaviour`، ويكتب في السجل عبر `Debug.Log`، ويقرأ `Time.time`، ويسلسل حقلًا خاصًا واحدًا من نوع `int`. ولا تمنع الأذونات أيًّا من هذه العمليات في نصوص العوالم والعناصر القابلة للاستدعاء.

## إعداد المشهد [#scene-setup]

يلزم GameObject واحد ضمن جذر المحتوى، ومكوّن `CCKWasmProjectDescriptor` على الجذر نفسه. ويمكن إرفاق النص البرمجي `HelloWorld` بذلك الكائن أو إدراجه في `includedScripts` على المكوّن الواصف.

## الشيفرة [#code]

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

ترد الشيفرة في الملف المصدري `examples/01_HelloWorld.cs`.

## الرسائل المتوقّعة في السجل [#what-to-look-for]

بعد تحميل المحتوى، تعرض وحدة التحكّم الرسالة `HelloWorld: script started.`، ثم يظهر سطر جديد في السجل كل `logEveryNFrames` إطارًا. والقيمة الافتراضية 60، أي ما يقارب سطرًا في الثانية عند 60 إطارًا في الثانية، ويتوقّف التسجيل الدوري عند ضبط القيمة على `0` أو أقل. أمّا عند إنهاء تشغيل المثيل وتحرير موارده، كما يحدث عند الانتقال الآني إلى مكان آخر أو إلغاء تحميل العالم، فتظهر الرسالة `HelloWorld: script stopped.`.

## شرح الشيفرة [#walkthrough]

بما أن `public int logEveryNFrames = 60;` حقل عام، فهو يخضع للتسلسل افتراضيًا ويمكن تعديله من لوحة Inspector في Unity.

الحقل `[WasmSerialized] private int frames;` خاص، والسمة هي التي تُدرجه في التسلسل. تُضمّن عملية البناء قيمة الحقل في الوحدة، فيبدأ النص البرمجي العدّ من تلك القيمة عند كل إعادة تحميل للمحتوى.

تكتب `Debug.Log` في سجل CVR عبر ربط تنفّذه اللعبة بشيفرة مكتوبة يدويًا (`DebugLinks`)، بينما تُعيد الخاصية المربوطة `Time.time`، المتاحة للقراءة فقط، عدد الثواني المنقضية منذ تحميل المشهد.

## نموذج الأذونات [#permission-model]

يعمل `Debug.Log` من دون التحقّق من صلاحية الوصول، ويجتاز أي مالك وأي هدف التحقّق الذي تجريه `Time.time`. لذلك يعمل `HelloWorld` في العوالم والعناصر القابلة للاستدعاء، وتوضّح صفحة [سياق الأفاتار](avatar/index.md) الوضع الحالي للنصوص البرمجية في الأفاتارات.

## تجارب على التسجيل والتسلسل [#things-to-try]

بعد تشغيل المثال، يمكن تعديل `logEveryNFrames` من لوحة Inspector، ثم إعادة البناء للتأكّد من تطبيق القيمة الجديدة. وتتيح إضافة `void OnEnable() => Debug.Log("Enabled");` و`void OnDisable() => Debug.Log("Disabled");` تتبّع لحظتي التفعيل والتعطيل. وإذا أُضيفت بعد ذلك السمة `[NonWasmSerialized]` إلى `logEveryNFrames`، فلن تصل التعديلات التي تُجرى في لوحة Inspector إلى بيئة التشغيل.

تسرد صفحة [الأحداث](../events.md) أحداث Unity الأخرى التي يمكن إضافتها، وتبيّن صفحة [التسلسل](../serialization.md) قواعد استخدام السمات.
