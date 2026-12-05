---
title: "02: عدّاد النقرات"
description: زر في الواجهة يزيد قيمة عدّاد يعرضها نص من نوع TextMeshPro، ويرتبط به عبر إعادة توصيل الأحداث الدائمة في Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

يوضّح هذا المثال كيف يستدعي زر في الواجهة دالة في نص WASM برمجي. يستهدف الاستدعاء الدائم `UnityEngine.UI.Button.onClick` دالة `public` تحمل السمة `[ExternallyVisible]` في مكوّن التشغيل `ClickCounter`. عند البناء باستخدام CCK، يُعاد توصيل هذا الاستدعاء ليصل النقر إلى بيئة WASM الضيفة على هيئة `TriggerScriptEvent("OnClicked")`. يظهر العدد في نص من نوع `TextMeshProUGUI`.

## إعداد المشهد (سياق العالم)

أنشئ `Canvas` يُصيّر بإحداثيات العالم، وأضف إليه كائنين فرعيين، أحدهما زر `Button` (`UnityEngine.UI.Button`) والآخر `TextMeshProUGUI` لعرض العدد. يمكنك إضافة `Button` ثانٍ لإعادة ضبط العدّاد.

أضف كائن GameObject يحمل المكوّن `ClickCounter` واسحب مكوّن عرض النص إلى الحقل `Display`. في قائمة **OnClick ()** للزر، حدّد المكوّن `ClickCounter` هدفًا واختر `OnClicked`. وفي قائمة زر إعادة الضبط، حدّد المكوّن نفسه هدفًا واختر `OnResetClicked`. ضع مكوّن `CCKWasmProjectDescriptor` على جذر المحتوى (جذر العالم).

لا يحتفظ النص البرمجي بمرجع إلى الزر. فنوع `UnityEngine.UI.Button` غير متاح ضمن واجهات Unity المربوطة، ولهذا يجري التوصيل بالكامل عبر نظام الاستدعاءات الدائمة.

## الشيفرة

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

الملف المصدري هو `examples/02_ClickCounter.cs`.

## ما يحدث وقت البناء

لكل `PersistentCall` في `Button.onClick` يستهدف `WasmBehaviour`، يُعاد توجيه `m_Target` إلى المكوّن البديل `WasmRuntimeBehaviour` على كائن GameObject نفسه. وتُستبدل قيمة `m_MethodName` بـ `TriggerScriptEvent` للاستدعاءات الراجعة التي لا تُرجع قيمة، مثل `OnClicked`، ويُخزّن اسم الدالة الأصلي `"OnClicked"` في `m_StringArgument`.

وقت التشغيل، يستدعي النقر `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`، فيصل اسم الدالة إلى دالة التصدير `scripting_call_trigger_script_event` في البيئة الضيفة. ثم يبحث موزّع الاستدعاءات المولّد عن `OnClicked` في مكوّن التشغيل هذا ويستدعيها. لا يتيح الموزّع سوى الدوال التي تحمل السمة `[ExternallyVisible]`، لذا أضفها إلى كل دالة تستهدفها عبر UnityEvent.

تشرح صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) الآلية كاملة، بما فيها صيغة الاستدعاء المزدوج للوسائط ذات النوع المحدّد.

## أمثلة على الوسائط ذات النوع المحدّد

| الدالة | إعادة التوصيل |
| --- | --- |
| `AddAmount(int)` | اربطها في Inspector بوسيط عدد صحيح ذي قيمة ثابتة. يدرج المعالج الاستدعاءين `set__InternalEventIntArg(42)` و`TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | تُطبّق الآلية نفسها باستخدام `set__InternalEventStringArg` و`TriggerScriptEventString`. |

يمكن إعادة توصيل الدوال التي تتلقّى وسيطًا واحدًا فقط. تجد القواعد في صفحة [الأحداث](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## نموذج الأذونات

ينتقل الاستدعاء من نظام الإدخال في Unity إلى `Button.onClick`، ثم يمر بالاستدعاء الدائم و`WasmRuntimeBehaviour` ودالة التصدير في البيئة الضيفة قبل الوصول إلى دالتك. تتطلّب الكتابة إلى `TextMeshProUGUI.text` أن يكون مكوّن عرض النص ضمن محتواك (النطاق `Self`). ويتحقّق ذلك إذا كان المكوّن في العالم نفسه.

## ما يمكنك تجربته

يمكنك إضافة مكوّن `TextMeshProUGUI` ثانٍ لعرض الوقت المنقضي منذ آخر نقرة، بحساب فروق `Time.time` في `Update`. ويمكنك أيضًا استخدام منزلق وتوجيه `onValueChanged(float)` إلى دالة `public` تحمل السمة `[ExternallyVisible]` ويكون توقيعها `void SetStep(float)`، إذ يمكن إعادة توصيل دالة تتلقّى قيمة عشرية واحدة. وللاحتفاظ بالعدد بين الجلسات، اجمع هذا المثال مع [05: مفكّرة تستخدم تخزين الملفات](05-file-storage-notepad.md).

تسرد صفحة [الأحداث](../events.md) أنواع الوسائط التي يمكن أن تتلقّاها دوال النص البرمجي.
