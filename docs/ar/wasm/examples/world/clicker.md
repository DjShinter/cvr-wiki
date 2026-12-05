---
title: لعبة النقر
description: لعبة نقر فردية للعوالم تتيح كائنات في المشهد عندما يبلغ العدّاد قيمًا محدّدة.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

يزيد زرّ قيمة عدّاد، وكلما بلغت القيمة عتبة محدّدة ظهر كائن `GameObject` المرتبط بها، مثل منصّة عرض أو زينة أو باب. تبقى الحالة محلية بالكامل، فيكون لكل لاعب عدّاده الخاص. اضبط جدول المستويات في Inspector. تُحفظ الحالة في حقول `[WasmSerialized]`، ولا تُحدّث شاشة العرض إلا عند تغيّر الحالة.

## إعداد المشهد

أنشئ Canvas للعالم فيه زرّان، «انقر» (`onClick` يستدعي `OnClicked`) و«إعادة الضبط» (`onClick` يستدعي `OnResetClicked`)، ومكوّنان من نوع `TextMeshProUGUI` باسمَي `countLabel` و`hintLabel`.

ضع مكوّن `Clicker` على جذر العالم واربط حقلَي TMP واملأ مصفوفة `tiers[]` في Inspector. يشير كل مستوى إلى كائن `GameObject` لتبديل حالة تفعيله، ويضمّ عتبة ونصًا يوضّح المستوى للاعب. ابدأ بكائنات GameObject للمستويات معطّلة، وسيفعّلها النص البرمجي عندما يبلغ العدّاد عتباتها.

## الشيفرة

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

ملف المصدر هو `examples/world/Clicker.cs`.

`Tier` بنية تحمل السمة `[Serializable]`، وفيها `GameObject` و`string`، لذا يولّد مولّد الشيفرة في CCK شيفرة الحفظ بالتسلسل لها. صرّح عن الأنواع المتداخلة كهذه باستخدام `partial` حتى يمكن ضمّ الجزء المولّد إليها.

## نصائح وأخطاء شائعة

أبقِ السمة `[WasmSerialized]` على `count` كي تنتقل القيمة الابتدائية التي تضبطها في Inspector إلى بيئة التشغيل. اضبط المستويات في Inspector حتى تستفيد من الغرض من الجدول، وهو إعدادها بالسحب والإفلات من دون بنائها بالشيفرة وقت التشغيل.

عدّل المشهد عند تغيّر المستوى فقط. تكلفة المرور على مصفوفة المستويات عند كل نقرة منخفضة لأنه يجري داخل البيئة الضيفة. ولا تُنفّذ استدعاءات `SetActive` إلا إذا اختلفت قيمة `newUnlocked` عن `unlockedIndex`، فيحدث استدعاء `SetActive(...)` واحد لكل انتقال بين المستويات. يكفي أيضًا إدراج القيم في السلسلة النصية مرةً واحدة لكل حدث من دون إنشاء `StringBuilder` عند كل نقرة، حتى مع آلاف النقرات في الثانية.

إذا أردت حفظ البيانات بين الجلسات، فلا تكتب `count` إلى `FileStorage` عند كل نقرة. احفظه عند إعادة الضبط أو إتاحة مستوى أو بعد مهلة خمول قصيرة، كما في مثال [لعبة التقدّم التلقائي](idle.md). ولا تزامن العدّاد عبر الشبكة إلا إذا كان لديك وضع لعب جماعي. عادةً ما يكون التقدّم في ألعاب النقر فرديًا، وتضيف الشبكة مسألة تحديد المالك.

## أداة التحقّق

الصق `Clicker.cs` في [أداة التحقّق](../../validator.mdx) واختر سياق **World**. ويمكن تشغيله أيضًا على عنصر قابل للاستدعاء لأنه لا يستخدم أي واجهة مخصّصة للعوالم فقط.

## توسيع المثال

يمكنك إضافة نقر تلقائي يزيد العدّاد بمرور الوقت كما في مثال [لعبة التقدّم التلقائي](idle.md). وإذا أردت فرض تكلفة على ترقية، فاطرحها من `count` عند إتاحتها وأعِدها عند إعادة الضبط. ولتشغيل صوت عند النقر، أضف كائنًا فرعيًا عليه مكوّن `AudioSource` وشغّل مقطعًا صوتيًا في `OnClicked` (تتوفر دالة الربط `AudioSource.Play()`).

## الشيفرة المصدرية الكاملة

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
