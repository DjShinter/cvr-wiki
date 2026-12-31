---
title: "عنصر قابل للاستدعاء لرمي النرد"
description: عنصر قابل للاستدعاء يرميه اللاعب الذي استدعاه وتظهر نتيجة الرمية نفسها لجميع اللاعبين في الجلسة.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

يقدّم حجر النرد ذو عدد الأوجه القابل للضبط مثالًا موجزًا على توحيد حالة عنصر قابل للاستدعاء لدى جميع اللاعبين. يقتصر الرمي على اللاعب الذي استدعى العنصر، وتُرسل النتيجة في رسالة من نوع `Reliable`. لا تقبل أي نسخة من العنصر النتائج إلا من ذلك اللاعب. وإذا تأخّر تحميل نسخة أحد المشاهدين، فإنها تطلب منه الوجه الظاهر حاليًا.

## إعداد المشهد [#scene-setup]

1. أنشئ جذر العنصر بمكوّن `CVR Spawnable` وأضف إليه مكوّن `DiceRoller`.
2. أضف مكوّن `Canvas` بإحداثيات العالم تحت الجذر يضمّ مكوّن `TextMeshProUGUI` لعرض الوجه، واسحبه إلى حقل `Face Label`. ويمكن إضافة مكوّن عرض نص ثانٍ للحقل `Status Label` اختيارياً.
3. اضبط `Sides` (القيمة الافتراضية `6`).
4. أضف وسيلة لرمي النرد، إما مكوّن `Button` على Canvas يستدعي `Roll()` في حدث On Click ()، أو مكوّن `CVR Interactable` على كائن Collider بإجراء تستدعي عمليته Method Call الدالة `DiceRoller.Roll`. يلزم تعريف `Roll` باستخدام `public` ووسمها بالسمة `[ExternallyVisible]` (تشرح صفحة [إعادة توصيل أحداث Unity](../../unity-events-rewiring.md) سبب ذلك).

## مقتطف من الشيفرة [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

يُكتب الاسم المؤهّل بالكامل `UnityEngine.Random` لأن توجيه `using System;` يتيح أيضًا الاسم `System.Random` في النطاق نفسه.

## بروتوكول الرسائل [#message-protocol]

| الوسم | الاسم | المرسِل والمستلِم | حمولة البيانات |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | من اللاعب الذي استدعى العنصر إلى الجميع أو إلى صاحب طلب بعينه | قيمة `int` تمثّل الوجه |
| 2 | `MSG_REQUEST` | من المشاهد إلى اللاعب الذي استدعى العنصر | لا توجد |

## إسناد القرار إلى اللاعب الذي استدعى العنصر [#why-the-spawner-decides]

لكل مشاهد نسخة من العنصر في مشهده، لكن ينبغي أن ينفرد اللاعب الذي استدعاه بتغيير حالته. فلو أجرى كل عميل رميته بنفسه، لاختلف الرقم الظاهر بين العملاء. وعندما يقتصر الرمي على اللاعب الذي استدعى العنصر وتُرسل نتيجته، يرى الجميع النتيجة نفسها ويحول فحص المرسِل عند الاستلام دون تزوير لاعب آخر للرميات. وتحدّد اللعبة مرسِل الرسالة دون الاعتماد على محتواها، لذا يمكن الوثوق بهويته.

## المشاهدون الذين ينضمّون لاحقًا [#late-viewers]

عندما ينضمّ مشاهد إلى الجلسة بعد رمية، تُحمّل نسخته من العنصر بعد نسخة اللاعب الذي استدعاه، فتكون نتيجة الرمية قد أُرسلت قبل وجود نسخة المشاهد. ولهذا تبادر نسخة المشاهد بالطلب عند جاهزيتها دون الحاجة إلى تخمين موعد تحميلها. في `Start` ترسل كل نسخة سوى نسخة اللاعب الذي استدعى العنصر رسالة `MSG_REQUEST` إلى معرّف الشبكة لذلك اللاعب، فيردّ برسالة `MSG_RESULT` موجّهة إلى صاحب الطلب وحده. وبما أن الطلب يصدر من نسخة المشاهد نفسها، فلا يمكن أن يصل إلا بعد بدء تشغيلها.

## سياقات التشغيل [#where-it-works]

صُمّم النص البرمجي لعنصر قابل للاستدعاء. ولا يستخدم أي واجهة تقتصر على العوالم، لذا يمكن بناؤه وتشغيله في عالم أيضًا، لكن `WasmUtils.GetOwnerContext()` تُعيد في العالم `Any`، وتكون نتيجة `IsSpawner()` خاطئة على جميع العملاء. فلا يستطيع أحد رمي النرد ما لم يُستبدل فحص اللاعب الذي استدعى العنصر بآلية خاصة لتحديد صاحب سلطة التحكّم، كما في [06: عدّاد متزامن عبر الشبكة](../06-networked-counter.md). ويتعذّر تشغيله على أفاتار في نسخة اللعبة الحالية (انظر [أمثلة سياق الأفاتار](../avatar/index.md)). أما في العنصر القابل للاستدعاء فلا يعمل إلا لدى المشاهدين الذين يسمح مرشّح المحتوى Scripts لديهم بتشغيل نصوص العنصر، وهم افتراضيًا اللاعب الذي استدعاه وأصدقاؤه. ويرى سائر المشاهدين حجر النرد دون النص البرمجي، ولا تظهر لديهم أي رمية.

## الاختبار [#test-it]

لا يستدعي Build & Test العناصر القابلة للاستدعاء في نسخة اللعبة الحالية (تعرض ChilloutVR الرسالة "Loading local test prop" ولا يظهر شيء)، لذا يلزم رفع العنصر. يكفي استدعاؤه على العميل المحلي للتحقّق من الرمي. أما اختبار المزامنة فيتطلّب الانضمام إلى الجلسة نفسها من عميل ثانٍ بحساب ضمن أصدقاء اللاعب الأول، أو ضبط مرشّح Scripts للعناصر القابلة للاستدعاء على Show لدى العميل الثاني، وإلا فلن توجد لديه نسخة من النص البرمجي.

1. استدعِ حجر النرد على العميل الأول وارمه. يظهر الوجه نفسه على العميلين.
2. حاول رمي النرد من العميل الثاني. يعرض سطر الحالة لديه "only the spawner can roll" دون أن تتغيّر النتيجة.
3. أعد الانضمام إلى الجلسة من العميل الثاني. تعرض نسخته آخر وجه فور تحميلها.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

يُستخدم `WasmUtils.GetOwnerContext()` للتحقّق من أن اللاعب هو من استدعى العنصر، ويُقارَن مرسِل كل رسالة `MSG_RESULT` واردة باللاعب الذي تُعيده `Prop.GetCurrentProp().GetSpawner()`. وإغفال هذا الفحص في أي رسالة تغيّر الحالة يتيح للاعبين الآخرين تغييرها. ويلزم التحقّق من حمولة البيانات أيضًا، إذ يسقط المعالج نتائج الأوجه خارج النطاق `1..sides`. يناسب نوع الإرسال `Reliable` الأحداث المنفردة مثل الرميات، وبما أن اللاعب هو من يبدأ الرمي، تُرسَل رسالة واحدة لكل رمية دون إرسالها في كل `Update`. وعند الردّ على طلب، يُوجّه الردّ إلى صاحبه باستخدام `new short[] { sender.GetNetworkId() }` دون بثّه للجميع.

تعمل `Prop.Destroy()` على عميل اللاعب الذي استدعى العنصر فقط، وتطرح استثناءً على عميل المشاهد.

تتطلّب حدود `Random.Range` الانتباه، إذ تشمل صيغة التحميل الزائد للأعداد الصحيحة `min` وتستثني `max`. لذلك تُعيد `Random.Range(1, 7)` عددًا من 1 إلى 6، وهو سبب استخدام `sides + 1` في المثال.

## أداة التحقّق [#validator]

يُفحص النص البرمجي بلصقه في [أداة التحقّق](../../validator.mdx) وتحديد سياق Prop. ويجتاز التحقّق في سياق World أيضًا، إذ لا يستخدم واجهة تقتصر على العوالم.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| رمي عدة أحجار نرد | تُرمى N من أحجار النرد وتُرسل النتائج في `byte[]`. تضيف `BufferWriter.Write(byte[])` طول المصفوفة تلقائيًا. |
| حجر نرد بمحاكاة فيزيائية | يُستبدل الرمي بالنقر بحجر نرد يخضع للفيزياء ويُقرأ وجهه العلوي عند استقراره. |
| حركة تقليب الأوجه | يتغيّر الرقم المعروض على الوجه تباعًا لمدة 200 مللي ثانية قبل عرض النتيجة. |
| سجلّ الرميات | تُحفظ آخر 10 نتائج في مخزن حلقي وتُعرض في مكوّن عرض نص ثانٍ. |

## الشيفرة المصدرية الكاملة [#full-source]

النص البرمجي مخصّص لعنصر قابل للاستدعاء، ويمكن أيضًا تنزيله بصيغة ملف [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## صفحات ذات صلة [#related]

تعرض صفحة [سياق العناصر القابلة للاستدعاء](/wasm/examples/prop/) الإمكانات المتاحة، وتورد صفحة [الأحداث](../../events.md#prop-events) تواقيع أحداث العناصر القابلة للاستدعاء، وتشرح صفحة [الاتصال عبر الشبكة](../../networking.md) تفاصيل `SendType` وتوجيه الرسائل إلى مستلِميها.
