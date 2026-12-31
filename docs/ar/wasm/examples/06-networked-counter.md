---
title: "06: عدّاد متزامن عبر الشبكة"
description: "عدّاد مشترك بين جميع لاعبي الجلسة. يتولّى اللاعب ذو أدنى معرّف شبكة سلطة التحكّم ويرسل تحديثات Reliable محزومة باستخدام BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

يشارك هذا المثال قيمة عدّاد النقرات مع جميع اللاعبين في الجلسة. يتولّى لاعب واحد سلطة التحكّم، فيغيّر قيمة `count` ويرسلها للجميع، ويطبّق كل عميل آخر التحديثات الواردة من ذلك اللاعب. يوضّح المثال استخدام `Networking.SendMessage` و`Networking.OnReceiveMessage` و`BufferWriter` و`BufferReader`، ونقل سلطة التحكّم عند مغادرة اللاعب الذي يتولّاها. وهو مصمّم للعوالم.

## إعداد المشهد [#scene-setup]

يُعدّ المشهد بالطريقة الموضّحة في مثال [02: عدّاد النقرات](02-click-counter.md)، باستخدام مكوّن Canvas بإحداثيات العالم وزرّ واحد أو زرّين من نوع Button ومكوّن `TextMeshProUGUI` لعرض القيمة، مع إضافة مكوّن `NetworkedCounter` بدلًا من `ClickCounter`. يُسحب مكوّن عرض النص إلى حقل `Display` وتُربط الأزرار بالدالتين `OnClicked` و`OnResetClicked`.

## الشيفرة [#code]

هذا النص البرمجي مخصّص للعوالم، ويعمل أيضًا في العناصر القابلة للاستدعاء.

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

يتوفّر النص البرمجي أيضًا للتنزيل من [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## آلية سلطة التحكّم [#the-authority-pattern]

من المشكلات الشائعة في النصوص البرمجية التي تعمل عبر الشبكة السماح لجميع اللاعبين بتعديل الحالة، مما يؤدّي إلى تعارض التعديلات واختلاف الحالة بين العملاء. وتظهر مشكلة أخرى حين يرسل العملاء الذين لا يملكون سلطة التحكّم تحديثات يقبلها سائر العملاء.

يتفادى النص البرمجي المشكلتين بإسناد تعديل الحالة إلى لاعب واحد. قد يبدو `Networking.GetInstanceOwner()` الخيار الطبيعي لتحديده، لكن الدالة لا تعيد لاعبًا فعليًا في النسخة الحالية من اللعبة، لذا لا تتحقّق المساواة بينها وبين `LocalPlayer.PlayerObject` لدى أي عميل. ويحدّد كل عميل صاحب سلطة التحكّم بنفسه، إذ تفحص `GetAuthority` قائمة `Player.GetAllPlayers()` (اللاعبون الآخرون واللاعب المحلي)، وتعيد اللاعب صاحب أدنى معرّف شبكة. يعيّن الخادم معرّفات الشبكة وتتطابق قيمها لدى جميع العملاء، فيختار كل عميل اللاعب نفسه من دون إرسال رسالة. وقد يختلف ترتيب العناصر في القائمة بين العملاء، لذلك يقارن النص البرمجي المعرّفات بدلًا من اختيار العنصر الأول.

تعتمد أربعة مواضع في الشيفرة على هذه الآلية.

1. تقتصر الكتابة المحلية على صاحب سلطة التحكّم. تنتهي الدالتان `OnClicked` و`OnResetClicked` فورًا ما لم يتحقّق الشرط `IsAuthority()`، فلا يكون للنقر لدى أي عميل آخر أثر.
2. تُفحص الرسائل الواردة. يُسقط `HandleMessage` كل رسالة لا يطابق فيها `sender` اللاعب الذي تعيده `GetAuthority()`. وتعيّن اللعبة قيمة `sender` بنفسها، فلا يمكن لعميل انتحال هوية لاعب آخر.
3. تصل القيمة إلى اللاعبين الجدد. يُنفَّذ `OnPlayerJoined` لدى كل عميل عند انضمام لاعب (وكذلك لدى العميل المحلي عند انضمام لاعبه)، ويرسل صاحب سلطة التحكّم قيمة العدّاد الحالية ليتلقّاها اللاعب الجديد.
4. تُعاد المزامنة عند نقل سلطة التحكّم. يستدعي `OnPlayerLeft` الدالة `IsAuthority(player)` مع تمرير اللاعب المغادر في المعامل `ignore`، إذ قد يظلّ هذا اللاعب مدرجًا في القائمة أثناء تنفيذ الحدث. ويرسل العميل الذي يتولّى سلطة التحكّم القيمة لديه فورًا، كي يعتمد جميع العملاء القيمة نفسها.

## حزم بيانات الرسالة [#packing-the-message]

تتألّف الرسالة من بايت للوسم تليه قيمة العدّاد.

```text
[1 byte tag][4 bytes int count]
```

يكتب `BufferWriter` قيم الأنواع الأولية في مخزن بايتات يستعيره من تجمّع مشترك لإعادة الاستخدام، ويعيد التصريح `using var` المخزن إلى التجمّع فور إرسال الرسالة. تقتصر `Networking.SendMessage(BufferWriter, ...)` على إرسال البايتات المكتوبة حتى تلك اللحظة. عند الاستقبال، يقرأ `BufferReader` القيم بالترتيب نفسه من `Span<byte>` الذي يتلقّاه معالج الحدث. وتطرح القراءة بعد نهاية المخزن استثناء `IndexOutOfRangeException`. ترد تفاصيل الصيغة في مرجع [قارئ المخزن وكاتبه](../api/buffer-reader-writer.md).

يتيح البايت المخصّص لوسم الرسالة توسيع البروتوكول مع إبقاء الشيفرة القديمة صالحة. يمكن استخدام `MSG_RESET = 2` و`MSG_SNAPSHOT = 3` وما شابه ذلك للرسائل اللاحقة، ويتجاهل معالج الرسائل الوسوم التي لا يعرفها.

## اختيار نوع الإرسال [#choosing-a-send-type]

كل نقرة على الزرّ حدث مستقلّ، لذا يمرّر النص البرمجي `SendType.Reliable` لضمان وصول كل تحديث إلى جميع العملاء بالترتيب. وإذا لم يُحدّد هذا الوسيط، تستخدم `SendMessage` القيمة `SendType.Unreliable`. أمّا عند إرسال تدفّق مستمرّ من البيانات، مثل الموضع في كل إطار، فالأنسب استخدام `Unreliable` أو `UnreliableSequenced`.

## الحدود [#limits]

تشترك جميع النصوص البرمجية في العالم، أو في النسخة الواحدة من عنصر قابل للاستدعاء بعد استدعائه، في ميزانية إرسال تبلغ نحو 8 كيلوبايت في الثانية، مع حدّ إرسال لحظي يبلغ 32 كيلوبايت. وتُسقَط أي رسالة يتجاوز حجمها 8113 بايت دون إظهار خطأ. لا يتلقّى المرسِل رسالته إلا عند تمرير `loopback: true`. وترد الحدود وقواعد تحديد المستلِمين في صفحة [الاتصال عبر الشبكة](../networking.md).

## أنواع المحتوى المدعومة [#where-it-works]

تتيح العوالم والعناصر القابلة للاستدعاء استخدام `Networking`. وفي حالة العناصر القابلة للاستدعاء، تتبادل النسخ لدى العملاء للعنصر الذي استُدعي مرة واحدة الرسائل فيما بينها. أمّا في الأفاتارات، فلا تصل رسائل اللاعب الذي يستخدم الأفاتار إلى اللاعبين الآخرين في النسخة الحالية من اللعبة (انظر [أمثلة سياق الأفاتار](avatar/index.md)).

## اختبار المثال [#test-it]

يقتصر Build & Test على تحميل العالم لدى العميل المحلي، لذا يتطلّب الاختبار رفع العالم والانضمام إلى الجلسة نفسها من عميلين (بمساعدة لاعب آخر أو باستخدام حساب ثانٍ).

1. انقر على الزرّ لدى العميلين. يتغيّر العدد لدى عميل واحد فقط، وهو صاحب سلطة التحكّم، ويعرض مكوّنا عرض النص القيمة نفسها.
2. اطلب من لاعب ثالث الانضمام أو أعد الانضمام من العميل الثاني. يعرض مكوّن عرض النص لدى اللاعب المنضمّ القيمة الحالية للعدّاد فورًا.
3. اجعل صاحب سلطة التحكّم يغادر الجلسة. يتولّى العميل المتبقّي سلطة التحكّم، ويحتفظ بقيمة العدّاد، وتصبح نقراته مؤثّرة.

إذا اختلفت القيم المعروضة، فيمكن البحث في سجل اللعبة لدى كل عميل (انظر [سجلات اللعبة](/logs/)) عن استثناءات في `HandleMessage`.

## توسيع المثال [#extending-it]

لا تتطلّب العدّادات المخصّصة لكل لاعب تعيين صاحب سلطة تحكّم. يمكن استخدام `Dictionary<short, int>` بمفاتيح تُؤخذ من `Player.GetNetworkId()`، على أن يرسل كل لاعب قيمة عدّاده.

يرسل النص البرمجي القيمة للجميع عند انضمام لاعب، وتظلّ كلفة ذلك ضئيلة ما دامت القيمة عددًا صحيحًا واحدًا. ومع ازدياد حجم بيانات الحالة، يمكن لصاحب سلطة التحكّم إرسال `MSG_COUNT` إلى `new short[] { player.GetNetworkId() }` وحدها في `OnPlayerJoined(Player player)`. وقد يظلّ العالم قيد التحميل لدى اللاعب المنضمّ حينها، لذا فإن طلب القيمة من دالة `Start` في نسخته أكثر موثوقية.

عند تتابع النقرات بسرعة، يمكن استخدام `Time.time` لتحديد فاصل زمني يجمع النقرات المتقاربة في عدد أقل من الرسائل. ولإتاحة النقر للجميع، يمكن للعملاء الآخرين إرسال طلب إلى صاحب سلطة التحكّم يفيد بحدوث نقرة، فيطبّق التغيير ويرسل النتيجة.

يوثّق مرجع [الأحداث](../events.md) الحدثين `OnPlayerJoined` و`OnPlayerLeft` والمفوّض `Networking.OnReceiveMessage`، وتشرح صفحة [الاتصال عبر الشبكة](../networking.md) آلية سلطة التحكّم بمزيد من التفصيل.
