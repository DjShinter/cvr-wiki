---
title: "عنصر قابل للاستدعاء لرمي النرد"
description: يرمي النردَ اللاعب الذي استدعى العنصر، ويرى جميع اللاعبين في الجلسة النتيجة نفسها.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

يمكنك ضبط عدد أوجه حجر النرد في هذا العنصر القابل للاستدعاء، وهو مثال بسيط على إبقاء حالة العنصر متطابقة لدى الجميع. لا يرمي النرد إلا اللاعب الذي استدعاه. تُرسل النتائج باستخدام `Reliable`، ولا يقبل كل مشاهد إلا الرسائل الواردة من اللاعب الذي استدعى العنصر. وإذا حُمّلت نسخة العنصر لدى مشاهد في وقت لاحق، فإنها تطلب من ذلك اللاعب الوجه الحالي. يتعرّف النص البرمجي على من استدعى العنصر باستخدام `WasmUtils.GetOwnerContext()`.

## إعداد المشهد (جذر العنصر)

تحتاج إلى GameObject في جذر العنصر عليه مكوّن `DiceRoller`، وكائن فرعي من نوع `TextMeshProUGUI` تربطه بالحقل `faceLabel` لعرض الرقم الناتج عن الرمية. ويمكنك إضافة نص TMP للحقل `statusLabel` لعرض الحالة.

أضف `Button` يستدعي `Roll()` عبر `OnClick ()`، أو `CVRInteractable` يستدعيها عبر عملية `MethodCall`. صُرّح عن `Roll` باستخدام `public` و`[ExternallyVisible]` حتى يمكن استدعاؤها من UnityEvent (تشرح صفحة [إعادة توصيل أحداث Unity](../../unity-events-rewiring.md) السبب).

## تفاصيل الشيفرة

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

كُتب الاسم `UnityEngine.Random` كاملًا لأن `using System;` يُتيح أيضًا الاسم `System.Random` في النطاق نفسه.

## بروتوكول الرسائل

| الوسم | الاسم | المرسِل والمستلِم | حمولة البيانات |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | من اللاعب الذي استدعى العنصر إلى الجميع أو إلى من طلب النتيجة | قيمة `int` تمثّل الوجه |
| 2 | `MSG_REQUEST` | من المشاهد إلى اللاعب الذي استدعى العنصر | فارغة |

## سبب إسناد سلطة التحكّم إلى من استدعى العنصر

يوجد العنصر في المشهد لدى كل مشاهد، لكن اللاعب الذي استدعاه هو وحده من ينبغي أن يغيّر حالته. لو رمى كل عميل النرد على حدة، لرأى كل لاعب رقمًا مختلفًا. عندما يرمي اللاعب الذي استدعى العنصر النرد ويبثّ النتيجة، يرى الجميع الرقم نفسه. والتحقّق من المرسِل عند الاستلام يمنع اللاعبين الآخرين من تزوير الرمية.

## إعادة المزامنة للمشاهدين المتأخّرين

إذا انضمّ مشاهد إلى الجلسة بعد رمية، تُحمّل نسخته من العنصر بعد نسخة اللاعب الذي استدعاه. تكون رسالة البثّ قد أُرسلت قبل إنشاء آلته الافتراضية. وعندما يصبح المشاهد جاهزًا، يطلب النتيجة بنفسه. في `Start`، ترسل نسخة المشاهد `MSG_REQUEST` إلى معرّف شبكة اللاعب الذي استدعى العنصر، فيرسل `MSG_RESULT` إلى صاحب الطلب وحده. بما أن الطلب يصدر من آلة المشاهد الافتراضية نفسها، فإن وصوله يعني أن المشاهد جاهز لتلقّي الردّ.

## نصائح وأخطاء شائعة

تحقّق مما إذا كنت من استدعى العنصر باستخدام `WasmUtils.GetOwnerContext()`، وقارن مرسِل كل رسالة `MSG_RESULT` واردة باللاعب الذي ترجعُه `Prop.GetCurrentProp().GetSpawner()`. إذا تجاوزت هذا الفحص لأي رسالة تغيّر الحالة، أمكن للاعبين الآخرين تغييرها. تحقّق من حمولة البيانات أيضًا، إذ يتجاهل المعالج قيم الأوجه خارج النطاق `1..sides`. يناسب نوع الإرسال `Reliable` الأحداث المنفردة مثل رمي النرد. وبما أن اللاعب هو من يرميه، أرسل النتيجة مرة واحدة لكل رمية، لا في كل استدعاء لـ `Update`. عند الردّ على طلب، وجّه الردّ باستخدام `new short[] { sender.GetNetworkId() }` إلى صاحب الطلب وحده.

يتطلّب `prop.Destroy()` سياق المالك `Self`، لذا يطرح استثناءً على عميل المشاهد. لا يجوز استدعاؤه إلا من الآلة الافتراضية للاعب الذي استدعى العنصر.

انتبه إلى حدود `Random.Range`. تشمل صيغة التحميل الزائد للأعداد الصحيحة `min` وتستبعد `max`، لذا ترجع `Random.Range(1, 7)` عددًا من 1 إلى 6. لهذا يستخدم المثال `sides + 1`.

## أداة التحقّق

الصق `DiceRoller.cs` في [أداة التحقّق](../../validator.mdx) واختر السياق **Prop**. يجتاز النص البرمجي التحقّق أيضًا في سياق **World** لأنه لا يستخدم أي واجهة مخصّصة للعوالم فقط.

## توسيع المثال

| الإضافة | طريقة التنفيذ |
| --- | --- |
| رمي عدة أحجار نرد | ارمِ N من أحجار النرد وأرسل النتائج في `byte[]`. تضيف `BufferWriter.Write(byte[])` طول المصفوفة تلقائيًا. |
| حجر نرد بمحاكاة فيزيائية | استبدل الرمي بالنقر بحجر نرد يخضع للفيزياء واقرأ وجهه العلوي عند استقراره. |
| حركة تقليب الأوجه | بدّل الرقم المعروض على الوجه على مدى 200 مللي ثانية قبل عرض النتيجة. |
| سجلّ الرميات | احتفظ بآخر 10 نتائج في مخزن حلقي واعرضها في مكوّن عرض نص آخر. |

## الشيفرة المصدرية الكاملة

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

## صفحات ذات صلة

تقدّم صفحة [سياق العناصر القابلة للاستدعاء](/wasm/examples/prop/) نظرة عامة على الإمكانات، وتعرض صفحة [الأحداث](../../events.md#prop-events) تواقيع أحداث العناصر، وتشرح صفحة [الشبكات](../../networking.md) تفاصيل `SendType` وتحديد وجهة الرسائل.
