---
title: "عنصر قابل للاستدعاء لرمي النرد"
description: عنصر قابل للاستدعاء لرمي النرد، يتولّى رميه اللاعب الذي استدعاه فتظهر النتيجة نفسها للجميع في الجلسة.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

يقدّم حجر النرد هذا، الذي يمكن ضبط عدد أوجهه، مثالًا موجزًا على مزامنة حالة عنصر قابل للاستدعاء لدى جميع اللاعبين. ينفرد اللاعب الذي استدعى العنصر برمي النرد، وتُرسَل النتيجة إلى المشاهدين باستخدام `Reliable`، ولا يقبل أيّ مشاهد إلا الرسائل الواردة من ذلك اللاعب. وإذا تأخّر تحميل نسخة العنصر لدى أحد المشاهدين، طلبت نسخته من اللاعب الذي استدعى العنصر الرقم الظاهر حاليًا. ويحدّد النص البرمجي ما إذا كان يعمل لدى ذلك اللاعب باستخدام `WasmUtils.GetOwnerContext()`.

## إعداد جذر العنصر في المشهد [#scene-setup-prop-root]

يوضع مكوّن `DiceRoller` على GameObject الجذري للعنصر، ويُربط مكوّن `TextMeshProUGUI` على كائن فرعي بالحقل `faceLabel` لعرض نتيجة الرمية. ويمكن تخصيص مكوّن TMP للحقل `statusLabel` لعرض الحالة.

يُستخدم مكوّن `Button` يستدعي `Roll()` عند وقوع الحدث `OnClick ()`، أو مكوّن `CVRInteractable` يؤدّي الاستدعاء نفسه بعملية `MethodCall`. ولكي تكون `Roll` هدفًا لحدث UnityEvent، تُعرّف باستخدام `public` وتُوسَم بالسمة `[ExternallyVisible]`، كما توضّح صفحة [إعادة توصيل أحداث Unity](../../unity-events-rewiring.md).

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

يظهر الاسم المؤهَّل بالكامل `UnityEngine.Random` لأن التوجيه `using System;` يُدخل أيضًا `System.Random` في نطاق الأسماء المتاحة.

## بروتوكول الرسائل [#message-protocol]

| الوسم | الاسم | المرسِل والمستلِم | حمولة البيانات |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | من اللاعب الذي استدعى العنصر إلى الجميع أو إلى من طلب النتيجة | قيمة `int` تمثّل الوجه |
| 2 | `MSG_REQUEST` | من المشاهد إلى اللاعب الذي استدعى العنصر | فارغة |

## إسناد سلطة التحكّم إلى اللاعب الذي استدعى العنصر [#why-spawner-authoritative]

لكل مشاهد نسخة من العنصر في مشهده، لكن تغيير حالته من اختصاص اللاعب الذي استدعاه. فلو أجرى كل عميل الرمية على حدة، لاختلف الرقم الذي يظهر لكل لاعب. وعندما ينفرد اللاعب الذي استدعى العنصر بالرمي ويبثّ النتيجة، يظهر الرقم نفسه للجميع، ويحول التحقّق من المرسِل عند الاستلام دون تزوير الرمية من لاعب آخر.

## مزامنة النتيجة عند انضمام مشاهد لاحقًا [#late-viewer-re-sync]

عندما ينضمّ مشاهد إلى الجلسة بعد رمية، تُحمَّل نسخته من العنصر بعد نسخة اللاعب الذي استدعاه، فتكون النتيجة قد بُثّت قبل إنشاء آلة المشاهد الافتراضية. لذلك تطلب نسخة المشاهد النتيجة حالما تصبح جاهزة. في `Start`، ترسل `MSG_REQUEST` إلى معرّف الشبكة للاعب الذي استدعى العنصر، فيردّ برسالة `MSG_RESULT` موجّهة إلى صاحب الطلب وحده. وبما أن الطلب يصدر من آلة المشاهد الافتراضية نفسها، يضمن وصوله أن تلك الآلة جاهزة لتلقّي الردّ.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

يُحدَّد ما إذا كان العميل تابعًا للاعب الذي استدعى العنصر باستخدام `WasmUtils.GetOwnerContext()`، ويُقارَن مرسِل كل رسالة `MSG_RESULT` واردة باللاعب الذي تُعيده `Prop.GetCurrentProp().GetSpawner()`. وإغفال هذا الفحص في أيّ رسالة تغيّر الحالة يتيح للاعبين الآخرين تغييرها. ويشمل التحقّق حمولة البيانات أيضًا، إذ يسقط معالج الرسالة أيّ نتيجة تقع خارج النطاق `1..sides`. يناسب نوع الإرسال `Reliable` أحداثًا منفردة مثل الرميات، وبما أن اللاعب هو من يبدأ الرمية، يكفي إرسال نتيجتها مرّة واحدة عند حدوثها من دون تكرار الإرسال في كل استدعاء لـ `Update`. ويُوجَّه الردّ على كل طلب إلى صاحبه وحده باستخدام `new short[] { sender.GetNetworkId() }`.

يقتصر استدعاء `prop.Destroy()` على الآلة الافتراضية لدى اللاعب الذي استدعى العنصر، لأن الدالة تتطلّب سياق المالك `Self` وتطرح استثناءً إذا استدعاها عميل أحد المشاهدين.","59":"في صيغة `Random.Range` للأعداد الصحيحة، يشمل نطاق النتائج الحدّ الأدنى `min` ويستثني الحدّ الأعلى `max`. لذلك تُعيد `Random.Range(1, 7)` عددًا من 1 إلى 6، ويُستخدم `sides + 1` حدًّا أعلى في المثال.

## أداة التحقّق [#validator]

يُفحَص `DiceRoller.cs` بلصقه في [أداة التحقّق](../../validator.mdx) وتحديد سياق **Prop**. ويجتاز النص البرمجي التحقّق في سياق **World** أيضًا، إذ لا يستخدم واجهات تقتصر على العوالم.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| رمي عدة أحجار نرد | ارمِ N من أحجار النرد وأرسل النتائج في `byte[]`. تضيف `BufferWriter.Write(byte[])` طول المصفوفة تلقائيًا. |
| حجر نرد بمحاكاة فيزيائية | استبدل الرمي بالنقر بحجر نرد يخضع للفيزياء واقرأ وجهه العلوي عند استقراره. |
| حركة تقليب الأوجه | بدّل الرقم المعروض على الوجه على مدى 200 مللي ثانية قبل عرض النتيجة. |
| سجلّ الرميات | احتفظ بآخر 10 نتائج في مخزن حلقي واعرضها في مكوّن عرض نص آخر. |

## الشيفرة المصدرية الكاملة [#full-source]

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

توضّح صفحة [سياق العناصر القابلة للاستدعاء](/wasm/examples/prop/) ما تتيحه هذه العناصر، وتورد صفحة [الأحداث](../../events.md#prop-events) تواقيع دوال أحداثها. وتشرح صفحة [الاتصال عبر الشبكة](../../networking.md) خيارات `SendType` وكيفية تحديد مستلِمي الرسائل.
