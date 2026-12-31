---
title: لعبة تقمّص أدوار عبر الشبكة
description: "لعبة تقمّص أدوار جماعية في عالم يدير فيها صاحب أدنى معرّف شبكة المجموعة، ويكتسب أعضاؤها نقاط الخبرة ويرتقون في المستوى ويرون إحصاءات بعضهم."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

هذا هو الإصدار الجماعي من [لعبة تقمّص الأدوار](rpg.md)، وفيه مجموعة مشتركة تضمّ ما يصل إلى 64 لاعبًا في عالم واحد. يحتفظ لاعب واحد، هو صاحب سلطة التحكّم، بالحالة المعتمدة (`List<PartyMember>`) ويعالج جميع الإجراءات. يرسل اللاعبون الآخرون طلبات `MSG_ATTACK` أو `MSG_REST` أو `MSG_JOIN_REQUEST`، فيتحقّق صاحب سلطة التحكّم منها وينفّذها ويبثّ لقطة كاملة من الحالة. يتولّى هذه السلطة اللاعب ذو أصغر معرّف شبكة، ويحدّده كل عميل بنفسه من `Player.GetAllPlayers()`. تُحفظ الحالة في الذاكرة فقط، فتدوم ما دام أحد اللاعبين الذين يملكون آخر لقطة موجودًا في الجلسة، وتضيع عند مغادرة الجميع. ويمكن استخدام `FileStorage` لحفظ الحالة مدة أطول. يستخدم النص البرمجي `LocalPlayer.PlayerObject` و`Player.GetAllPlayers()` و`Networking`، وهو مخصّص للعوالم.

## إعداد المشهد [#scene-setup]

يُضاف مكوّنا عرض نص من نوع TMP، هما `partyLabel` لسرد إحصاءات جميع الأعضاء و`statusLabel` لعرض نتائج الإجراءات، وزرّان باسم Attack وRest مرتبطان بالدالتين الموسومتين بالسمة `[ExternallyVisible]`، وهما `OnAttackClicked` و`OnRestClicked`. يُضاف مكوّن `NetworkedRpg` إلى كائن GameObject في العالم، ويُسحب مكوّنا عرض النص إلى حقليهما.

## نموذج سلطة التحكّم [#authority-model]

من الطبيعي الاعتماد على `Networking.GetInstanceOwner()` لتحديد صاحب سلطة التحكّم، لكنها في النسخة الحالية من اللعبة دالة صورية لا تعيد لاعبًا فعليًا، لذا لا يتحقّق شرط مثل `GetInstanceOwner() == LocalPlayer.PlayerObject` لدى أي عميل. يحدّد النص البرمجي صاحب السلطة بنفسه، إذ تعيد `GetAuthority()` اللاعب ذا أصغر معرّف شبكة من `Player.GetAllPlayers()`. ولأن الخادم يعيّن معرّفات الشبكة ويرى جميع العملاء المعرّفات نفسها، يتّفقون جميعًا على اللاعب نفسه. لا يصلح ترتيب عناصر `GetAllPlayers()` لهذا الغرض، لأنه يختلف بين العملاء.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## بروتوكول الرسائل [#message-protocol]

| الوسم | الاسم | من → إلى | حمولة البيانات |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | أي لاعب → صاحب سلطة التحكّم | (لا شيء) |
| 2 | `MSG_STATE` | صاحب سلطة التحكّم → الجميع | عدد أعضاء المجموعة من نوع `int` + 18 بايت لكل عضو |
| 3 | `MSG_ATTACK` | أي لاعب → صاحب سلطة التحكّم | (لا شيء) |
| 4 | `MSG_REST` | أي لاعب → صاحب سلطة التحكّم | (لا شيء) |

يشغل كل عضو 18 بايت.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

حجم لقطة حالة لأربعة لاعبين 77 بايت، منها بايت للوسم و4 بايتات للعدد و4 × 18 بايتًا للأعضاء. يُنشأ `BufferWriter` بهذه السعة تحديدًا (`5 + party.Count * 18`)، وتزداد سعته عند الحاجة.

## ملاحظات التصميم [#design-notes]

تُخزّن حالة المجموعة في بنية صغيرة (`PartyMember`) لا تتضمّن إلا الحقول التي يلزم نسخ قيمها بين العملاء. تُستبعد مراجع الكائنات مثل `Player` أو `Transform` من الحالة المتزامنة، لأن هذه المراجع لا تكون ذات معنى إلا لدى العميل الذي يحتفظ بها. يُرسل `netId` ويُبحث عنه محليًا باستخدام `Player.GetAllPlayers()` عند الحاجة إلى اللاعب. ولتحديد هوية اللاعب، تُستخدم `GetNetworkId()` (لكل جلسة) أو `GetUserId()` (معرّف دائم يتطلّب `AccessUserIdentity`)، ويُتجنّب استخدام `GetUsername()` لأن أسماء المستخدمين تتغيّر.

تبقى المجموعة قائمة عند انتقال سلطة التحكّم. فعندما يغادر لاعب، يستدعي `OnPlayerLeft` الدالة `IsAuthority(player)` مع استبعاد اللاعب المغادر، لأنه قد يظلّ مدرجًا في القائمة أثناء تنفيذ الحدث. وإذا كان المغادر هو صاحب سلطة التحكّم، يصبح اللاعب ذو معرّف الشبكة الأصغر بعده هو الذي يجتاز هذا الفحص. وتكون لديه بالفعل آخر لقطة تلقّاها، فيضيف نفسه إن لم يكن مدرجًا فيها، ويحذف العضو المغادر ويعيد البثّ. ويمكن أن تحلّ لقطة حالة محلّ أخرى. فإذا أرسل لاعب انضمّ متأخرًا طلب `MSG_JOIN_REQUEST` أثناء انتقال رسالة `MSG_STATE` عبر الشبكة، يتلقّى حالتين متقاربتين زمنيًا وتُعتمد الثانية.

لا تُقبل رسالة `MSG_STATE` إلا من صاحب سلطة التحكّم الحالي، وذلك بفحص `sender == GetAuthority()` قبل تغيير أي شيء. ويُتحقّق من حدود المصفوفة عند التلقّي، فمن الممكن أن يرسل عميل خبيث قيمة مثل `count = 2147483647`، لذا يُفرض حدّ أقصى معقول (64 هنا) قبل تخصيص الذاكرة.

يقتصر البثّ على تغيّر الحالة فعليًا، مثل وقوع هجوم أو انضمام لاعب أو مغادرته أو انتقال سلطة التحكّم، ولا يُجرى في كل إطار. إرسال لقطة كاملة أبسط من إرسال فروق منفصلة لكل إحصاء، وحجمها صغير بما يكفي في هذا المثال. تبدأ فائدة بروتوكولات إرسال الفروق بالظهور عندما يبلغ عدد الأعضاء المئات أو عند مزامنة المواضع بتفاصيل دقيقة.

يتطلّب حفظ `party` في `FileStorage` دراسة مسبقة، لأن حفظ البيانات بين الجلسات يرتبط بكيفية نقل الحالة عند مغادرة صاحب سلطة التحكّم. تُضاف هذه الإمكانية فقط عندما يتطلّبها تصميم اللعبة، بعد تحديد كيفية التعامل مع انتقال السلطة.

## اختبار المثال [#test-it]

يُرفع العالم ويُختبر بالانضمام إلى الجلسة نفسها من عميلين أو أكثر (لاعبون آخرون أو حسابات إضافية)، لأن Build & Test لا يحمّل العالم إلا لدى العميل المحلي.

1. يعرض مكوّن نص المجموعة لدى كل عميل جميع الأعضاء بحسب معرّفات الشبكة.
2. اضغط على Attack لدى عميل غير صاحب سلطة التحكّم. يزداد رصيد نقاط خبرته لدى جميع العملاء بعد تنفيذ الإجراء من صاحب السلطة.
3. اطلب من لاعب جديد الانضمام. يظهر في المجموعة بالمستوى 1.
4. اطلب من صاحب سلطة التحكّم المغادرة. يتولّى اللاعب ذو معرّف الشبكة الأصغر بعده السلطة، ويحتفظ بالمجموعة ويحذف اللاعب المغادر.

## أداة التحقّق [#validator]

يمكن فحص `NetworkedRpg.cs` بلصق محتواه في [أداة التحقّق](../../validator.mdx) مع اختيار سياق **World**. يعرّف النص البرمجي حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft`.

تتكوّن بنية `PartyMember` الموسومة بالسمة `[Serializable]` من أنواع أولية، ما يتيح وسم `List<PartyMember>` بالسمة `[WasmSerialized]`. وككل نوع مخصّص قابل للتسلسل، تُعرّف بالكلمة المفتاحية `partial` ليتمكّن CCK من توليد شيفرة حفظها.

## توسيع المثال [#extending-it]

| الإضافة | الفكرة |
| --- | --- |
| الاحتفاظ بالمجموعة بين الجلسات | يكتب صاحب سلطة التحكّم `party` إلى `FileStorage` عند كل بثّ، ثم يحمّلها صاحب السلطة التالي باستخدام `Load()` عند تولّيه. يلزم تحديد ما إذا كانت الحالة تخصّ العالم أم مستخدمين بعينهم. |
| شخصيات غير لاعبة معادية | تجري محاكاتها لدى صاحب سلطة التحكّم. تُدرج الشخصيات في `party` باستخدام بتّ إشارة يجعل `netId` سالبًا، ولا يمكن استهدافها بإجراءات العملاء. |
| مخزون الأغراض والغنائم | تُحفظ الأغراض في مصفوفة منفصلة لكل عضو (وجود حقل مصفوفة يمنع `PartyMember` من أن تكون بنية بسيطة)، ويُرسل فرق في الحالة عند ظهور الغنائم. |
| دردشة المجموعة | وسم `MSG_CHAT` يحمل سلسلة نصية تُكتب باستخدام `BufferWriter.Write(string)`. يعيد صاحب سلطة التحكّم بثّها، ما يتيح له تصفية الرسائل المزعجة. |

## الشيفرة المصدرية الكاملة [#full-source]

يتوفّر الملف أيضًا للتنزيل من [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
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

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## صفحات ذات صلة [#related]

تشرح صفحة [الاتصال عبر الشبكة](../../networking.md) أنواع SendType وعنونة الرسائل وحدود أحجامها، ويسرد قسم [أحداث اللاعبين](../../events.md#player-events) حدثَي `OnPlayerJoined` و`OnPlayerLeft` اللذين يديران انتقال السلطة. ويقدّم مثال [لعبة بالأدوار](turn-based.md) آلة حالات أبسط يديرها صاحب سلطة تحكّم واحد.
