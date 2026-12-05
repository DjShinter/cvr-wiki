---
title: "06: عدّاد متزامن عبر الشبكة"
description: يشترك جميع اللاعبين في الجلسة في عدّاد واحد. يملك اللاعب صاحب أدنى معرّف شبكة سلطة التحكّم ويرسل تحديثات من نوع Reliable باستخدام BufferWriter وBufferReader لحزم البيانات وقراءتها.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

يشارك هذا المثال قيمة عدّاد النقرات مع كل من في الجلسة. يغيّر لاعب واحد، هو صاحب سلطة التحكّم، قيمة `count` ويبثّها. ويطبّق كل عميل آخر التحديثات من نوع `Reliable` التي تصله من ذلك اللاعب. يوضّح المثال استخدام `Networking.SendMessage` و`Networking.OnReceiveMessage` وحزم البيانات باستخدام `BufferWriter` و`BufferReader` ونقل سلطة التحكّم عبر `OnPlayerLeft`.

## إعداد المشهد (سياق العالم)

أعدّ المشهد كما في [02: عدّاد النقرات](02-click-counter.md)، باستخدام Canvas وزرّ واحد أو زرّين من نوع Button ومكوّن `TextMeshProUGUI` لعرض القيمة. اربط الأزرار بالدالتين `OnClicked` و`OnResetClicked`، وأضف مكوّن `NetworkedCounter` بدلًا من `ClickCounter`.

## الشيفرة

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

ملف المصدر هو `examples/06_NetworkedCounter.cs`.

## آلية سلطة التحكّم

من أصعب أخطاء النصوص البرمجية التي تعمل عبر الشبكة أن يغيّر الجميع الحالة، فتتعارض القيم أو تختلف بين العملاء أو تتسابق عمليات الكتابة فتطغى آخر كتابة على سابقاتها. وقد يقبل العملاء أيضًا رسائل لا يُعتدّ بها من عملاء لا يملكون سلطة التحكّم.

يتجنّب النص البرمجي المشكلتين بقصر الكتابة على لاعب واحد. قد يبدو `Networking.GetInstanceOwner()` الخيار البديهي، لكنّه تنفيذ صوري في بنية اللعبة الحالية ولا يعيد لاعبًا فعليًا، لذا لا تتطابق قيمته مع `LocalPlayer.PlayerObject` على أي عميل. يحدّد كل عميل صاحب سلطة التحكّم بنفسه. تمرّ `GetAuthority` على قائمة `Player.GetAllPlayers()` التي تضمّك وتضمّ اللاعبين البعيدين، وتعيد صاحب أدنى معرّف شبكة. يعيّن الخادم هذه المعرّفات، وهي نفسها لدى الجميع، فيختار كل عميل اللاعب نفسه دون إرسال رسالة. أمّا ترتيب القائمة فقد يختلف بين العملاء، ولذلك يقارن النص البرمجي المعرّفات بدلًا من اختيار أول لاعب في القائمة.

تعتمد أربعة أجزاء من الشيفرة على هذه الآلية.

1. تقتصر الكتابة المحلية على صاحب سلطة التحكّم. تنتهي `OnClicked` و`OnResetClicked` فورًا ما لم يتحقّق شرط `IsAuthority()`، فلا يؤثّر النقر على أي عميل آخر.
2. تُفحص الرسائل الواردة. يتجاهل `HandleMessage` كل رسالة لا يطابق فيها `sender` اللاعب الذي تعيده `GetAuthority()`.
3. يتلقّى المنضمّون الجدد القيمة. يبثّ صاحب سلطة التحكّم قيمة العدّاد الحالية في `OnPlayerJoined` ليتلقّاها اللاعب الذي انضمّ للتو.
4. تُستأنف المزامنة عند نقل سلطة التحكّم. تستدعي `OnPlayerLeft` الدالة `IsAuthority(player)` وتمرّر اللاعب المغادر في المعامل `ignore`، إذ قد يظلّ في القائمة أثناء معالجة الحدث. يعيد عميل صاحب سلطة التحكّم الجديد البثّ فورًا لكي يعتمد الجميع قيمته.

## الحفظ بالتسلسل باستخدام BufferWriter وBufferReader

تتّبع البيانات صيغة النقل التالية.

```text
[1 byte tag][4 bytes int count]
```

يستعير `BufferWriter` المصفوفة التي يخزّن فيها البيانات من تجمّع مصفوفات مشترك لإعادة استخدامها، ويضمن تصريح `using var` إعادتها بعد إرسال الرسالة. لا ترسل `Networking.SendMessage(BufferWriter, ...)` سوى البايتات المكتوبة حتى تلك اللحظة (`writer.Span`). عند الاستقبال، يكون `BufferReader` من نوع `ref struct` ويقرأ مباشرةً من `Span<byte>` الذي يمرّره المضيف دون نسخ البيانات. راجع [قارئ المخزن وكاتبه](../api/buffer-reader-writer.md) لمعرفة صيغة حزم البيانات.

يتيح لك بايت نوع الرسالة توسيع البروتوكول دون تعطيل الشيفرة التي تفكّ ترميزه. يمكنك تعريف رسائل أخرى لاحقًا، مثل `MSG_RESET = 2` و`MSG_SNAPSHOT = 3`، وستتجاهل دالة المعالجة الأنواع التي لا تعرفها.

## اختيار SendType

كل نقرة على زرّ حدث مستقل، لذا استخدم `SendType.Reliable` كي يتلقّى كل عميل جميع التحديثات بالترتيب. أمّا للتدفّقات المستمرّة، مثل إرسال الموضع في كل إطار، فاستخدم `SendType.Unreliable` أو `SendType.UnreliableSequenced`.

## نموذج الأذونات

تتوفّر `Networking.SendMessage` و`Networking.OnReceiveMessage` و`Player.GetAllPlayers` و`Player.GetNetworkId` و`LocalPlayer.PlayerObject` للعوالم والعناصر القابلة للاستدعاء، ولا تتحقّق من صلاحية الوصول. لكل آلة افتراضية حدّ أقصى لمعدّل الإرسال. تجد الحدود وأنواع الإرسال وكيفية تحديد المستلِمين في [الاتصال عبر الشبكة](../networking.md).

## توسيع المثال

إذا أردت عدّادًا مستقلًا لكل لاعب، فلن تحتاج إلى صاحب سلطة تحكّم. استخدم `Dictionary<short, int>` بمفاتيح من `Player.GetNetworkId()`، واجعل كل لاعب يبثّ قيمته.

يبثّ النص البرمجي إلى الجميع عند انضمام لاعب، وتكلفة بثّ عدد صحيح واحد ضئيلة. إذا كبرت بيانات الحالة، فاجعل صاحب سلطة التحكّم يرسل `MSG_COUNT` إلى اللاعب المعني وحده عبر `new short[] { player.GetNetworkId() }` في `OnPlayerJoined(Player player)`. قد يظلّ العالم قيد التحميل لدى اللاعب الجديد حينها. لزيادة موثوقية وصول القيمة، اجعل اللاعب الجديد يطلبها من دالة `Start` في نسخته.

إذا نقر اللاعبون بسرعة، فاستخدم `Time.time` لدمج النقرات المتقاربة وإرسال رسائل أقل. وإذا أردت أن تستجيب الواجهة فورًا قبل وصول التأكيد، فدع العملاء الآخرين يرسلون طلبًا يفيد بحدوث نقرة إلى صاحب سلطة التحكّم ليطبّقها ويبثّ النتيجة.

يوثّق مرجع [الأحداث](../events.md) الحدثين `OnPlayerJoined` و`OnPlayerLeft` والمفوّض `Networking.OnReceiveMessage`، وتجد شرحًا أوسع لآلية سلطة التحكّم في [الاتصال عبر الشبكة](../networking.md).
