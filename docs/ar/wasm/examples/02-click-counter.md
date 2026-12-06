---
title: "02: عدّاد النقرات"
description: زر في الواجهة يزيد عدّادًا يعرض قيمته مكوّن TextMeshPro، وذلك بإعادة توصيل الاستدعاءات الدائمة في Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

يوضّح المثال كيف يستدعي زر في الواجهة دالة في نص برمجي يعمل في WASM. يستهدف الاستدعاء الدائم `UnityEngine.UI.Button.onClick` دالة عامة (`public`) تحمل السمة `[ExternallyVisible]` في مكوّن التشغيل `ClickCounter`. وعند البناء، يعيد CCK توصيل الاستدعاء كي يصل حدث النقر إلى بيئة WASM الضيفة على هيئة `TriggerScriptEvent("OnClicked")`، ويعرض مكوّن `TextMeshProUGUI` قيمة العدّاد.

## إعداد المشهد (سياق العالم) [#scene-setup-world-context]

يُضبط مكوّن `Canvas` على التصيير بإحداثيات العالم، ويُضاف إليه كائنان فرعيان: زر من نوع `Button` (`UnityEngine.UI.Button`)، ومكوّن `TextMeshProUGUI` لعرض العدّاد. ويمكن إضافة زر ثانٍ من نوع `Button` لإعادة ضبطه.

يحمل GameObject مكوّن `ClickCounter`، ويُسحب مكوّن عرض النص إلى الحقل `Display`. في قائمة **OnClick ()** لزر العدّ، يكون المكوّن `ClickCounter` هو الهدف وتُختار الدالة `OnClicked`، أمّا في قائمة زر إعادة الضبط فتُختار الدالة `OnResetClicked` على المكوّن نفسه. ويُضاف مكوّن `CCKWasmProjectDescriptor` إلى جذر المحتوى، وهو جذر العالم هنا.

لا يحتفظ النص البرمجي بمرجع إلى الزر، إذ لا تتضمّن واجهات Unity المربوطة النوع `UnityEngine.UI.Button`، ولذلك يعتمد الربط بالكامل على الاستدعاءات الدائمة.

## الشيفرة [#code]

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

ترد الشيفرة في الملف المصدري `examples/02_ClickCounter.cs`.

## إعادة توصيل الاستدعاء وقت البناء [#what-happens-at-build-time]

لكل استدعاء دائم من نوع `PersistentCall` في `Button.onClick` يستهدف مكوّنًا من نوع `WasmBehaviour`، يُعاد توجيه `m_Target` إلى المكوّن البديل `WasmRuntimeBehaviour` على GameObject نفسه. وفي الاستدعاءات الراجعة التي لا تُعيد قيمة، يُضبط `m_MethodName` على `TriggerScriptEvent`. في هذا المثال، الدالة هي `OnClicked`، ويُحفظ اسمها الأصلي `"OnClicked"` في `m_StringArgument`.

وقت التشغيل، يؤدّي النقر إلى استدعاء `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`، فيُمرَّر اسم الدالة إلى دالة التصدير `scripting_call_trigger_script_event` في البيئة الضيفة. ثم يعثر موزّع الاستدعاءات المولَّد على `OnClicked` في مكوّن التشغيل ويستدعيها. ولا يتيح الموزّع إلا الدوال التي تحمل السمة `[ExternallyVisible]`، لذا يلزم أن تحملها كل دالة يستهدفها UnityEvent.

توضّح صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) تفاصيل الآلية، ومنها صيغة الاستدعاءين المستخدمة لتمرير وسيط من نوع محدّد.

## أمثلة على تمرير وسائط من أنواع محدّدة [#typed-argument-examples]

| الدالة | إعادة التوصيل |
| --- | --- |
| `AddAmount(int)` | اربطها في Inspector بوسيط عدد صحيح ذي قيمة ثابتة. يدرج المعالج الاستدعاءين `set__InternalEventIntArg(42)` و`TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | تُطبّق الآلية نفسها باستخدام `set__InternalEventStringArg` و`TriggerScriptEventString`. |

تقتصر إعادة التوصيل في هذه الصيغة على الدوال التي تتلقّى وسيطًا واحدًا، وفق القواعد الواردة في صفحة [الأحداث](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## نموذج الأذونات [#permission-model]

يصل إدخال المستخدم في Unity إلى `Button.onClick`، ثم يمرّ الاستدعاء عبر الاستدعاء الدائم و`WasmRuntimeBehaviour` ودالة التصدير في البيئة الضيفة حتى يبلغ الدالة المستهدفة. وتتطلّب الكتابة إلى `TextMeshProUGUI.text` أن يكون مكوّن عرض النص داخل المحتوى الذي ينتمي إليه النص البرمجي (النطاق `Self`)، وهو ما يتحقّق عندما يكون المكوّن في العالم نفسه.

## تجارب على العدّاد [#things-to-try]

يمكن إضافة مكوّن `TextMeshProUGUI` ثانٍ يعرض الزمن منذ آخر نقرة، وذلك بحساب فروق `Time.time` في `Update`. ويمكن أيضًا ربط حدث المنزلق `onValueChanged(float)` بدالة عامة (`public`) تحمل السمة `[ExternallyVisible]` وتوقيعها `void SetStep(float)`، إذ تدعم إعادة التوصيل وسيطًا واحدًا من نوع عدد بفاصلة عائمة. وللاحتفاظ بقيمة العدّاد بين الجلسات، يمكن دمج هذا المثال مع [05: مفكّرة تستخدم تخزين الملفات](05-file-storage-notepad.md).

ترد أنواع الوسائط التي يمكن تمريرها إلى دوال النص البرمجي في صفحة [الأحداث](../events.md).
