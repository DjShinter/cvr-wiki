---
title: لعبة النقر
description: لعبة نقر فردية تُفعّل فيها كائنات من مشهد العالم كلما بلغ العدّاد عتبات محدّدة.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

تزيد كل نقرة على الزر قيمة العدّاد، وعندما تبلغ القيمة إحدى العتبات المضبوطة يظهر `GameObject` المرتبط بها، سواء كان منصّة عرض أو قطعة زينة أو بابًا. وتظلّ حالة اللعبة محلية بالكامل، لذلك يكون لكل لاعب عدّاده الخاص، من دون اتصال عبر الشبكة. يُضبط جدول المستويات في لوحة Inspector، وتُحفَظ الحالة في حقول تحمل السمة `[WasmSerialized]`، ولا تُحدَّث شاشة العرض إلا عند تغيّر الحالة.

## إعداد المشهد [#scene-setup]

يضمّ مكوّن Canvas داخل العالم زرّ «نقر» (`onClick` يستدعي `OnClicked`) وزرّ «إعادة الضبط» (`onClick` يستدعي `OnResetClicked`)، إلى جانب مكوّنَين من نوع `TextMeshProUGUI` باسمَي `countLabel` و`hintLabel`.

يوضع مكوّن `Clicker` على جذر العالم، ويُربط حقلا TMP بمكوّنَي عرض النص، وتُملأ مصفوفة `tiers[]` في لوحة Inspector. يحدّد كل مستوى `GameObject` يمكن تبديل حالة تفعيله، وقيمة العتبة، ونصًا واضحًا يظهر للاعب. ويبدأ المشهد مع تعطيل كائنات المستويات، فيفعّلها النص البرمجي تباعًا كلما بلغ العدّاد عتباتها.

## مقتطف من الشيفرة [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

يتوفّر المثال في ملف `examples/world/Clicker.cs`.

تتولّى أداة توليد الشيفرة في CCK إنشاء شيفرة التسلسل للبنية `Tier`، التي تحمل السمة `[Serializable]` وتضمّ حقلًا من نوع `GameObject` وآخر من نوع `string`. ويُصرَّح عن مثل هذه الأنواع المتداخلة باستخدام `partial` حتى يمكن ضمّ الجزء المولَّد إليها.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

تضمن السمة `[WasmSerialized]` على `count` انتقال القيمة الابتدائية من لوحة Inspector إلى بيئة التشغيل. ويُضبط جدول المستويات في اللوحة أيضًا، فالغرض منه إتاحة إعداد المستويات بالسحب والإفلات، من دون الحاجة إلى بنائها بالشيفرة وقت التشغيل.

لا يُعدَّل المشهد إلا عند تغيّر المستوى. فالمرور على مصفوفة المستويات عند كل نقرة قليل التكلفة لأنه يجري داخل البيئة الضيفة، بينما تُنفَّذ استدعاءات `SetActive` عند اختلاف `newUnlocked` عن `unlockedIndex` فقط. وبذلك يقتصر استدعاء `SetActive(...)` على مرّة واحدة عند كل انتقال بين المستويات. ويكفي أيضًا إدراج القيم في السلسلة النصية مرّة واحدة لكل حدث، من دون إنشاء `StringBuilder` لكل نقرة، حتى عند معالجة آلاف النقرات في الثانية.

لحفظ التقدّم بين الجلسات، يمكن كتابة `count` باستخدام `FileStorage` عند إعادة الضبط أو إتاحة مستوى أو انقضاء مهلة خمول قصيرة، كما في [لعبة التقدّم التلقائي](idle.md)، من دون تكرار الكتابة مع كل نقرة. وتقتصر الحاجة إلى مزامنة العدّاد عبر الشبكة على وضع اللعب الجماعي، فالتقدّم في ألعاب النقر يكون فرديًا في العادة، والاتصال عبر الشبكة يطرح مشكلات تتعلّق بالملكية.

## أداة التحقّق [#validator]

يُفحَص `Clicker.cs` بلصقه في [أداة التحقّق](../../validator.mdx) وتحديد سياق **World**. ويمكن تشغيل النص البرمجي على عنصر قابل للاستدعاء أيضًا، إذ لا يستخدم أيّ واجهة تقتصر على العوالم.

## توسيع المثال [#extending-it]

يمكن إضافة آلية نقر تلقائي تزيد العدّاد بمرور الوقت، على غرار [لعبة التقدّم التلقائي](idle.md). ولإضافة تكلفة للترقية، تُخصم من `count` عند إتاحتها وتُردّ عند إعادة الضبط. ويمكن إرفاق صوت بالنقرة بوضع مكوّن `AudioSource` على كائن فرعي وتشغيل مقطع صوتي في `OnClicked`، إذ يتوفّر ربط الدالة `AudioSource.Play()`.

## الشيفرة المصدرية الكاملة [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
