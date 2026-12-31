---
title: "01: مثال «مرحبًا بالعالم»"
description: "نص برمجي بسيط يعمل في WASM، يكتب في السجل عند Start، ويعدّ الإطارات في Update، ثم يكتب في السجل مجددًا عند OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

يُبنى هذا المثال أولًا للتأكّد من سلامة الإعداد قبل البدء بكتابة نص برمجي لمشروع فعلي. يكتب النص سطرًا في سجل اللعبة عند بدء تشغيله، وسطرًا كل 60 إطارًا، وسطرًا أخيرًا عند إتلافه. ويعمل في عالم أو عنصر قابل للاستدعاء.

## إعداد المشهد [#scene-setup]

1. أنشئ GameObject فارغًا في العالم أو العنصر القابل للاستدعاء (في العنصر القابل للاستدعاء، ضعه تحت الكائن الذي يحمل مكوّن `CVR Spawnable`).
2. أضف إليه مكوّن `HelloWorld`.
3. اترك قيمة `Log Every N Frames` عند `60` أو غيّرها.

## الشيفرة [#code]

يعمل هذا النص البرمجي في عالم أو عنصر قابل للاستدعاء.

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

يمكن أيضًا تنزيل النص من [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## الرسائل المتوقّعة في السجل [#what-you-should-see]

بعد تحميل المحتوى، يظهر في سجل اللعبة السطر `HelloWorld: script started.`، ثم سطر كل `logEveryNFrames` إطارًا، أي نحو مرة في الثانية عند 60 إطارًا في الثانية. ويمكن إيقاف التسجيل الدوري بضبط الحقل على `0` أو أقل. وعند إتلاف الكائن، كما يحدث عند إلغاء تحميل العالم أو حذف العنصر القابل للاستدعاء، يظهر السطر `HelloWorld: script stopped.`

## اختبار المثال [#test-it]

يتيح خيار Build & Test في أداة البناء ضمن CCK تحميل العالم في ChilloutVR على العميل المحلي. وفي النسخة الحالية من اللعبة، لا يستدعي Build & Test العناصر القابلة للاستدعاء (تعرض ChilloutVR الرسالة "Loading local test prop" ولا يظهر شيء)، لذا يتطلّب اختبار النص في عنصر قابل للاستدعاء رفع العنصر ثم استدعاءه. بعد ذلك يمكن فتح سجل اللعبة بالطريقة الموضّحة في صفحة [سجلات اللعبة](/logs/) والبحث عن `HelloWorld`. ولا تحمل أسطر سجل WASM وسمًا خاصًا بها، لذا تبدأ الرسائل باسم النص البرمجي.

إذا لم تظهر أي رسالة، يلزم التأكّد من تشغيل فرع يدعم البرمجة (public-scripting أو public-nightly)، والبحث في السجل عن استثناء قرب وقت تحميل المحتوى.

## شرح الشيفرة [#walkthrough]

الحقل `public int logEveryNFrames = 60;` عام، لذا تُحفظ القيمة المضبوطة في لوحة Inspector عند البناء ويبدأ النص البرمجي بهذه القيمة.

الحقل `[WasmSerialized] private int frames;` خاص، لذا لا يُحفظ إلا بفضل السمة. ويبدأ من قيمته وقت البناء عند كل تحميل للمحتوى، فلا تبقى أي قيمة بين الجلسات.

تكتب `Debug.Log` في سجل اللعبة. وتشير `Time.time` إلى خاصية Unity نفسها `Time.time`، أي عدد الثواني منذ بدء تشغيل اللعبة، لذا لا تكون قيمتها صفرًا عند تحميل المحتوى.

## نطاق عمل المثال [#where-it-works]

يعمل النص البرمجي كما هو في العوالم والعناصر القابلة للاستدعاء. وفي الأفاتار تعمل `Debug.Log`، لكن `Time.time` تطرح استثناءً في النسخة الحالية من اللعبة، فيفشل التسجيل الدوري. وتوضّح صفحة [أمثلة سياق الأفاتار](avatar/index.md) السبب.

## تجارب إضافية [#things-to-try]

يمكن تعديل `logEveryNFrames` في لوحة Inspector ثم إعادة البناء والتأكّد من استخدام القيمة الجديدة. وتتيح إضافة `void OnEnable() => Debug.Log("Enabled");` و`void OnDisable() => Debug.Log("Disabled");` ومتابعة السجل عند تفعيل GameObject وتعطيله ملاحظة تنفيذ الدالتين. وإذا وُسم الحقل `logEveryNFrames` بالسمة `[NonWasmSerialized]`، فلن تُحفظ قيمة لوحة Inspector وسيستخدم النص القيمة الافتراضية من الشيفرة.

تسرد صفحة [الأحداث](../events.md) أحداث Unity الأخرى التي يمكن إضافتها، وتوضّح صفحة [التسلسل](../serialization.md) قواعد السمات.
