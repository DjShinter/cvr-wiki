---
title: "02: عدّاد النقرات"
description: زر في الواجهة يزيد عدّادًا يعرض قيمته مكوّن TextMeshPro، ويرتبط بالنص البرمجي من قائمة On Click للزر.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

ينشئ هذا المثال زرًا في إحداثيات العالم يعدّ النقرات ويعرض مجموعها في مكوّن TextMeshPro. ويوضّح كيفية استدعاء دالة في النص البرمجي من زر في الواجهة أو أي UnityEvent آخر، إذ تُختار الدالة من قائمة On Click للزر، ويلزم أن تكون `public` وتحمل السمة `[ExternallyVisible]`. أُعدّ المثال للعوالم ويعمل أيضًا في العناصر القابلة للاستدعاء.

## إعداد المشهد [#scene-setup]

1. أنشئ مكوّن `Canvas` في العالم واضبط وضع التصيير على World Space.
2. أضف زرًا من نوع `Button` (`UnityEngine.UI.Button`) ومكوّن `TextMeshProUGUI` لعرض النص بوصفهما كائنين فرعيين منه. ويمكن إضافة زر ثانٍ من نوع `Button` لإعادة ضبط العدّاد.
3. أنشئ GameObject وأضف إليه مكوّن `ClickCounter`، ثم اسحب مكوّن عرض النص إلى الحقل `Display`.
4. أضف إدخالًا في قائمة On Click () للزر، واسحب إليه GameObject الذي يحمل `ClickCounter` واختر `ClickCounter > OnClicked`. وكرّر الإجراء مع زر إعادة الضبط باستخدام `OnResetClicked`.

لا يحتفظ النص البرمجي بمرجع إلى الزر. فالنوع `UnityEngine.UI.Button` غير متاح للنصوص البرمجية، لذا يتعذّر إضافة مستمعي الأحداث من الشيفرة. ويُعدّ الربط في لوحة Inspector.

## الشيفرة [#code]

يعمل هذا النص البرمجي في عالم أو عنصر قابل للاستدعاء.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

يمكن أيضًا تنزيل النص من [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## وصول حدث النقر إلى الدالة [#how-the-click-reaches-your-method]

عند البناء، يعيد CCK كتابة كل إدخال في UnityEvent يشير إلى أحد النصوص البرمجية حتى تتمكّن اللعبة من استدعاء الدالة باسمها. وتعرض نافذة Console في Unity سطرًا يحمل `[RewireUnityEvents]` لكل إدخال عالجه CCK. وفي اللعبة ينفّذ النقر الدالة شأنه شأن أي حدث آخر.

يعتمد نجاح الاستدعاء على شرطين. يجب أن تكون الدالة `public` لتظهر في قائمة Unity المنسدلة، وأن تحمل السمة `[ExternallyVisible]`، إذ لا يتيح CCK استدعاء الدوال من الأحداث إلا بهذه السمة، ولا يحدث شيء عند النقر إذا كانت الدالة المرتبطة تفتقر إليها.

| الدالة | طريقة الربط |
| --- | --- |
| `OnClicked()`، `OnResetClicked()` | بلا وسيط. تُختار الدالة من قائمة On Click (). |
| `AddAmount(int)` | تُختار الدالة ويُكتب العدد في الإدخال بوصفه وسيطًا ثابتًا، مثل `5`. |
| `SetLabel(string)` | بالطريقة نفسها، مع وسيط نصي ثابت. |

يمكن أن تكون الدالة بلا وسائط أو أن تتلقّى وسيطًا واحدًا من النوع `int` أو `float` أو `string` أو `bool` أو `UnityEngine.Object`. وإلى جانب القيمة الثابتة المكتوبة في الإدخال، يمكن تمرير قيمة من الحدث نفسه، كقيمة `float` في حدث On Value Changed لمكوّن `Slider` أو قيمة `string` في حقل إدخال. وتفصّل صفحة [الأحداث](../events.md#calling-your-methods-from-unity-events) القواعد كاملة.

## نطاق عمل المثال [#where-it-works]

في العالم، يكون مكوّن عرض النص جزءًا من مشهد العالم، لذا يمكن للنص البرمجي الكتابة إليه. وينطبق الأمر نفسه على العنصر القابل للاستدعاء ما دام مكوّن العرض داخله. وتطرح الكتابة إلى `text` في مكوّن عرض تابع لمحتوى آخر استثناءً يفيد بأن الهدف لا ينتمي إلى المحتوى الخاص بالنص البرمجي. أمّا في الأفاتار فتطرح الكتابة إلى مكوّن عرض النص استثناءً في النسخة الحالية من اللعبة ([أمثلة سياق الأفاتار](avatar/index.md)).

لكل عميل عدّاده الخاص، فلا يرى اللاعبون الآخرون أثر نقرات اللاعب عليه. وتوضّح صفحة [06: عدّاد متزامن عبر الشبكة](06-networked-counter.md) كيفية مشاركة قيمته.

## اختبار المثال [#test-it]

يُستخدم خيار Build & Test في أداة البناء ضمن CCK. وفي اللعبة يمكن النقر على الزر بشعاع الليزر أو بالفأرة ومتابعة زيادة العدّاد، ثم الضغط على زر إعادة الضبط. وإذا لم يحدث شيء عند النقر، يلزم التأكّد من أن الإدخال في قائمة On Click () ما زال يشير إلى `ClickCounter` وأن الدالة تحمل `[ExternallyVisible]`، ثم البحث عن استثناء في سجل اللعبة ([سجلات اللعبة](/logs/)).

## تجارب إضافية [#things-to-try]

يمكن إضافة مكوّن `TextMeshProUGUI` ثانٍ يعرض الزمن منذ آخر نقرة بحسابه من `Time.time` في `Update`. ويمكن ربط حدث On Value Changed (Single) لمكوّن `Slider` بدالة جديدة تكون `public` وتحمل السمة `[ExternallyVisible]` وتوقيعها `void SetStep(float)`، واختيار الإدخال الديناميكي لتمرير قيمة المنزلق. وللاحتفاظ بقيمة العدّاد بين الجلسات، يمكن دمج المثال مع [05: مفكّرة تستخدم تخزين الملفات](05-file-storage-notepad.md).

تتناول صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) خطوة البناء بمزيد من التفصيل.
