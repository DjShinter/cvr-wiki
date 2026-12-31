---
title: لعبة النقر
description: لعبة نقر فردية للعوالم تُتاح فيها كائنات من المشهد كلما بلغ العدّاد عتبة محدّدة.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

هذه لعبة نقر فردية في عالم. يزيد زر قيمة العدّاد، وكلما تجاوزت القيمة إحدى العتبات المضبوطة ظهر `GameObject` المقابل لها (منصّة عرض أو قطعة زينة أو باب). تظلّ الحالة محلية بالكامل دون اتصال عبر الشبكة، لذا يكون لكل لاعب عدّاده الخاص. يُضبط جدول المستويات في لوحة Inspector، وتُخزّن حالة النص البرمجي في حقول، ولا تُحدّث شاشة العرض إلا عند تغيّر الحالة. ولا يستخدم النص البرمجي أيّ واجهة تقتصر على العوالم، لذا يعمل على عنصر قابل للاستدعاء أيضًا.

## إعداد المشهد [#scene-setup]

1. أنشئ Canvas بإحداثيات العالم يضمّ زرّين باسمَي Click وReset ومكوّنَي `TextMeshProUGUI` لعرض العدّاد والتلميح.
2. ضع مكوّن `Clicker` على كائن GameObject في العالم واسحب مكوّنَي عرض النص إلى الحقلين `Count Label` و`Hint Label`.
3. اربط حدث On Click () لزر Click بالدالة `OnClicked` وحدث زر Reset بالدالة `OnResetClicked`.
4. املأ مصفوفة `Tiers`. لكل مستوى حقل `Threshold` للعتبة وحقل `Unlock` لكائن GameObject المطلوب إظهاره وحقل `Label` لنص التلميح.
5. عطّل كائنات GameObject الخاصة بالمستويات. يفعّلها النص البرمجي عند تجاوز العدّاد عتباتها.

## الشيفرة [#code]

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

يمكن أيضًا تنزيل النص البرمجي من [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` بنية تحمل السمة `[Serializable]`، ويولّد CCK شيفرة حفظ قيمها المضبوطة في لوحة Inspector. لذا تُعرّف الأنواع المتداخلة من هذا القبيل باستخدام `partial` كما في مكوّن التشغيل نفسه. وفي غياب `partial`، تُصرّف الشيفرة لكن لا تُولّد شيفرة الحفظ للبنية، فبمجرد وجود عنصر في `Tiers` يتوقّف بناء CCK باستثناء `InvalidCastException` أثناء حفظ قيم لوحة Inspector.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

تبدأ `count` بالقيمة `0` عند كل تحميل. ولتحديد قيمة ابتدائية من لوحة Inspector، يلزم تعريف الحقل بصيغة `[SerializeField] private int count;` لأن Unity لا يعرض الحقل الخاص الموسوم بالسمة `[WasmSerialized]`. وتُضبط المستويات في لوحة Inspector عوضًا عن إنشائها بالشيفرة وقت التشغيل، إذ يهدف الجدول إلى تسهيل إعدادها بالسحب والإفلات.

يُعدّل المشهد عند تغيّر المستوى فقط. فالمرور على مصفوفة المستويات مع كل نقرة قليل التكلفة، ولا تُنفّذ استدعاءات `SetActive` إلا عند اختلاف `newUnlocked` عن `unlockedIndex`، فيقتصر تنفيذ `SetActive(...)` على انتقال المستوى دون تكراره مع كل نقرة. ولا يلزم إنشاء `StringBuilder` لكل نقرة أيضًا، إذ يكفي إدراج القيم في السلسلة النصية مرة واحدة لكل حدث، وحتى آلاف النقرات في الثانية يمكن معالجتها بذلك.

لحفظ التقدّم بين الجلسات لا تُكتب قيمة `count` باستخدام `FileStorage` مع كل نقرة، بل يُحفظ التقدّم عند إعادة الضبط أو إتاحة مستوى أو انقضاء مهلة خمول قصيرة، كما في [لعبة التقدّم التلقائي](idle.md). وتُستبعد مزامنة العدّاد عبر الشبكة ما لم تتضمّن اللعبة وضعًا جماعيًا، إذ يكون التقدّم في ألعاب النقر فرديًا عادةً، وتترتّب على الاتصال عبر الشبكة مشكلات تتعلّق بالملكية.

## الاختبار [#test-it]

يمكن اختبار المثال باستخدام Build & Test في أداة البناء في CCK. عند النقر حتى يتجاوز العدّاد العتبة الأولى، يظهر كائن المستوى الأول وينتقل التلميح إلى المستوى التالي. ويعيد زر Reset إخفاء جميع الكائنات. يبدأ العدّاد من الصفر عند كل تحميل لأن التقدّم لا يُحفظ.

## أداة التحقّق [#validator]

يُفحص `Clicker.cs` بلصقه في [أداة التحقّق](../../validator.mdx) مع تحديد سياق **World**. ويمكن تشغيله على عنصر قابل للاستدعاء أيضًا، إذ لا يستخدم أيّ واجهة تقتصر على العوالم.

## توسيع المثال [#extending-it]

يمكن إضافة آلية نقر تلقائي تزيد قيمة العدّاد بمرور الوقت، وهو ما يتناوله مثال [لعبة التقدّم التلقائي](idle.md). ولإضافة تكلفة للترقية، تُخصم من `count` عند إتاحتها وتُردّ عند إعادة الضبط. ولإضافة استجابة صوتية للنقر، يُضاف مكوّن `AudioSource` على كائن فرعي ويُشغّل مقطع صوتي في `OnClicked` (يتوفّر ربط `AudioSource.Play()`).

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
