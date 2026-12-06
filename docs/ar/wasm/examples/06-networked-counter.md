---
title: "06: عدّاد متزامن عبر الشبكة"
description: يعرض المثال عدّادًا مشتركًا في الجلسة، يتولّى فيه اللاعب صاحب أدنى معرّف شبكة سلطة التحكّم، ويرسل تحديثات من نوع Reliable تُحزم بياناتها باستخدام BufferWriter وتُقرأ باستخدام BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

يوسّع هذا المثال عدّاد النقرات ليعرض القيمة نفسها للجميع في الجلسة. يتولّى لاعب واحد سلطة التحكّم، فيغيّر قيمة `count` ويبثّها، بينما يطبّق سائر العملاء التحديثات من نوع `Reliable` الواردة منه. ويوضّح المثال كيفية الإرسال عبر `Networking.SendMessage` والاستقبال عبر `Networking.OnReceiveMessage`، وكيفية حزم البيانات وقراءتها باستخدام `BufferWriter` و`BufferReader`، ونقل سلطة التحكّم عند وقوع حدث `OnPlayerLeft`.

## إعداد المشهد (سياق العالم) [#scene-setup-world-context]

يُعدّ المشهد بالطريقة نفسها الموضّحة في [02: عدّاد النقرات](02-click-counter.md)، وفيه Canvas وزرّ واحد أو زرّان من نوع Button ومكوّن `TextMeshProUGUI` لعرض القيمة. تُربط الأزرار بالدالتين `OnClicked` و`OnResetClicked`، ويُضاف مكوّن `NetworkedCounter` بدلًا من `ClickCounter`.

## شيفرة المثال [#code]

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

ملف الشيفرة المصدرية هو `examples/06_NetworkedCounter.cs`.

## آلية سلطة التحكّم [#the-authority-pattern]

من أصعب مشكلات النصوص البرمجية التي تعمل عبر الشبكة أن يُسمح للجميع بتعديل الحالة، فقد تتعارض التعديلات أو تتباين الحالة بين العملاء أو تتسابق عمليات الكتابة فتطغى آخر كتابة على ما سبقها. وتظهر مشكلة أخرى حين يبثّ العملاء الذين لا يملكون سلطة التحكّم رسائل لا يُعتدّ بها ويقبلها سائر العملاء.

يتفادى النص البرمجي المشكلتين بإسناد تعديل الحالة إلى لاعب واحد. قد يبدو `Networking.GetInstanceOwner()` الخيار الطبيعي لتحديده، لكنه في نسخة اللعبة الحالية تنفيذ صوري لا يعيد لاعبًا فعليًا، ولذلك لا تساوي قيمته `LocalPlayer.PlayerObject` لدى أي عميل. وبدلًا من ذلك، يحدّد كل عميل صاحب سلطة التحكّم محليًا، إذ تفحص الدالة `GetAuthority` قائمة `Player.GetAllPlayers()`، التي تضمّ اللاعب المحلي وسائر اللاعبين، وتعيد اللاعب صاحب أدنى معرّف شبكة. يعيّن الخادم هذه المعرّفات، فتتطابق قيمها لدى جميع العملاء ويصلون إلى الاختيار نفسه من دون تبادل رسالة. وقد يختلف ترتيب اللاعبين في القائمة من عميل إلى آخر، ولهذا يقارن النص البرمجي المعرّفات عوضًا عن أخذ أول عنصر فيها.

وتعتمد أربعة مواضع في الشيفرة على اختيار هذا اللاعب.

1. لا يُسمح بالكتابة محليًا إلا لصاحب سلطة التحكّم، إذ تنتهي الدالتان `OnClicked` و`OnResetClicked` فورًا ما لم يتحقّق الشرط `IsAuthority()`، فلا يكون للنقر أثر لدى بقية العملاء.
2. يتولّى `HandleMessage` التحقّق من الرسائل الواردة، فيُسقط كل رسالة لا يطابق فيها `sender` اللاعب الذي تعيده الدالة `GetAuthority()`.
3. عند وقوع حدث `OnPlayerJoined`، يبثّ صاحب سلطة التحكّم قيمة العدّاد الحالية كي يتلقّاها اللاعب الذي انضمّ للتو.
4. تُعاد المزامنة عند نقل سلطة التحكّم. ففي `OnPlayerLeft` يُستدعى `IsAuthority(player)` مع تمرير اللاعب المغادر في المعامل `ignore`، لأنه قد يظلّ مدرجًا في القائمة أثناء معالجة الحدث. ويعيد عميل صاحب سلطة التحكّم الجديد بثّ القيمة فورًا كي يعتمد جميع العملاء قيمته.

## التسلسل باستخدام BufferWriter وBufferReader [#serialization-with-bufferwriter-and-bufferreader]

تُرسل الرسالة بصيغة النقل الآتية.

```text
[1 byte tag][4 bytes int count]
```

يستعير `BufferWriter` المصفوفة التي يكتب فيها من تجمّع مصفوفات مشترك لإعادة استخدامها، ويضمن التصريح `using var` ردّها إلى التجمّع بعد إرسال الرسالة. وتقتصر `Networking.SendMessage(BufferWriter, ...)` على إرسال البايتات التي كُتبت بالفعل (`writer.Span`). عند الاستقبال، يقرأ `BufferReader`، وهو من نوع `ref struct`، البيانات مباشرةً من `Span<byte>` الذي يمرّره المضيف، من دون نسخها. وترد صيغة حزم البيانات في مرجع [قارئ المخزن وكاتبه](../api/buffer-reader-writer.md).

يتيح البايت المخصّص لوسم الرسالة توسيع البروتوكول مع إبقاء شيفرة قراءة الرسائل الحالية صالحة. فمن الممكن تعريف وسوم لرسائل جديدة مثل `MSG_RESET = 2` و`MSG_SNAPSHOT = 3`، إذ يتجاهل معالج الرسائل كل وسم لا يعرفه.

## اختيار SendType [#sendtype-choice]

لأن كل نقرة على الزرّ حدث مستقل، يستخدم المثال `SendType.Reliable` كي يتلقّى كل عميل جميع التحديثات بالترتيب. ولتدفّق مستمرّ، مثل إرسال الموضع في كل إطار، يُستخدم `SendType.Unreliable` أو `SendType.UnreliableSequenced`.

## نموذج الأذونات [#permission-model]

تتوفّر `Networking.SendMessage` و`Networking.OnReceiveMessage` و`Player.GetAllPlayers` و`Player.GetNetworkId` و`LocalPlayer.PlayerObject` ضمن الواجهات المربوطة للعوالم والعناصر القابلة للاستدعاء، وكلّها تعمل من دون التحقّق من صلاحية الوصول. ويُقيّد معدّل الإرسال لكل آلة افتراضية، وترد الحدود وأنواع الإرسال وطرق تحديد المستلِمين في مرجع [الاتصال عبر الشبكة](../networking.md).

## توسيع المثال [#extending-it]

يمكن تخصيص عدّاد لكل لاعب من دون تعيين صاحب سلطة تحكّم، وذلك باستخدام `Dictionary<short, int>` تُؤخذ مفاتيحه من `Player.GetNetworkId()`، على أن يبثّ كل لاعب قيمة عدّاده.

عند انضمام لاعب، يبثّ النص البرمجي القيمة للجميع، وتظلّ كلفة ذلك ضئيلة ما دامت القيمة عددًا صحيحًا واحدًا. وإذا زاد حجم بيانات الحالة، فيمكن لصاحب سلطة التحكّم إرسال `MSG_COUNT` إلى اللاعب المنضمّ وحده بتحديد المستلِمين عبر `new short[] { player.GetNetworkId() }` في `OnPlayerJoined(Player player)`. وقد يظلّ العالم قيد التحميل لدى اللاعب الجديد حينها، لذا فإن طلب القيمة من دالة `Start` في نسخته أكثر موثوقية.

عند تتابع النقرات بسرعة، يمكن استخدام `Time.time` لقياس الفاصل بينها وتجميع النقرات المتقاربة في عدد أقل من الرسائل. ولإظهار أثر النقرة في الواجهة قبل وصول التأكيد، يمكن للعملاء الآخرين إرسال طلب يفيد بحدوث نقرة إلى صاحب سلطة التحكّم، فيطبّق التغيير ويبثّ النتيجة.

يوثّق مرجع [الأحداث](../events.md) الحدثين `OnPlayerJoined` و`OnPlayerLeft` والمفوّض `Networking.OnReceiveMessage`، ويشرح مرجع [الاتصال عبر الشبكة](../networking.md) آلية سلطة التحكّم بمزيد من التفصيل.
