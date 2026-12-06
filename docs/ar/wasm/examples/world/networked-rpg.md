---
title: لعبة تقمّص أدوار عبر الشبكة
description: لعبة تقمّص أدوار جماعية للعوالم، يتولّى فيها صاحب أصغر معرّف شبكة إدارة المجموعة، ويكتسب أعضاؤها نقاط الخبرة ويرتقون في المستوى، وتتيح لهم لقطة حالة متزامنة الاطّلاع على إحصاءات بعضهم.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

تجمع النسخة الجماعية من [لعبة تقمّص الأدوار](rpg.md) ما يصل إلى 64 لاعبًا في مجموعة واحدة داخل العالم. يتولّى لاعب واحد سلطة التحكّم، فيحتفظ بالحالة المعتمدة للمجموعة في `List<PartyMember>` ويعالج جميع الإجراءات. وعندما يرسل أحد اللاعبين الآخرين طلبًا من نوع `MSG_ATTACK` أو `MSG_REST` أو `MSG_JOIN_REQUEST`، يتحقّق صاحب السلطة من صلاحيته قبل تنفيذه وبثّ لقطة كاملة من الحالة. يحدّد كل عميل صاحب السلطة بالبحث عن اللاعب ذي أصغر معرّف شبكة في القائمة التي تُرجعها `Player.GetAllPlayers()`. ولأن الحالة محفوظة في الذاكرة وحدها، فهي تبقى ما دام في الجلسة لاعب يحتفظ بآخر لقطة، وتضيع عند مغادرة الجميع. ويمكن حفظها مدة أطول باستخدام `FileStorage`. يعتمد النص البرمجي على `LocalPlayer.PlayerObject` و`Player.GetAllPlayers()` و`Networking`.

## إعداد المشهد [#scene-setup]

يتضمّن المشهد مكوّنَي عرض نص من نوع TMP، هما `partyLabel` لإحصاءات أعضاء المجموعة و`statusLabel` لبيان نتيجة الإجراء. ويرتبط زرّا «هجوم» و«راحة» بالدالتين `OnAttackClicked` و`OnRestClicked` على الترتيب، وكلتاهما تحمل السمة `[ExternallyVisible]`. ويُضاف مكوّن `NetworkedRpg` إلى جذر العالم.

## نموذج سلطة التحكّم [#authority-model]

يُفترض أن تتيح `Networking.GetInstanceOwner()` إسناد سلطة التحكّم إلى مالك الجلسة، لكن الدالة في النسخة الحالية من اللعبة مجرّد تنفيذ صوري لا يُرجع لاعبًا فعليًا، ولذلك لا يتحقّق شرط مثل `GetInstanceOwner() == LocalPlayer.PlayerObject` لدى أي عميل. لهذا يختار النص البرمجي صاحب السلطة بنفسه، إذ تُرجع `GetAuthority()` اللاعب صاحب أصغر معرّف شبكة من بين اللاعبين الذين تُرجعهم `Player.GetAllPlayers()`. ويتّفق العملاء على اللاعب نفسه لأن الخادم يعيّن المعرّفات ويرى الجميع القيم نفسها، في حين يختلف ترتيب اللاعبين في قائمة `GetAllPlayers()` من عميل إلى آخر، فلا يصلح أساسًا للاختيار.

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

| الوسم | الاسم | من المرسِل إلى المستلِم | حمولة البيانات |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | من أي لاعب إلى صاحب السلطة | (لا توجد) |
| 2 | `MSG_STATE` | من صاحب السلطة إلى الجميع | عدد أعضاء المجموعة من نوع `int` + 18 بايت لكل عضو |
| 3 | `MSG_ATTACK` | من أي لاعب إلى صاحب السلطة | (لا توجد) |
| 4 | `MSG_REST` | من أي لاعب إلى صاحب السلطة | (لا توجد) |

تشغل بيانات كل عضو 18 بايت وفق التوزيع الآتي.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

يبلغ حجم لقطة الحالة لأربعة لاعبين 77 بايت، منها بايت واحد للوسم و4 بايت لعدد الأعضاء و4 × 18 بايت لبياناتهم. يبدأ `BufferWriter` بالسعة اللازمة بالضبط (`5 + party.Count * 18`) ويتّسع عند الحاجة.

## ملاحظات على التصميم [#design-notes]

تُحفظ حالة المجموعة في بنية صغيرة (`PartyMember`) تقتصر على الحقول التي تُزامَن فعليًا. وتبقى مراجع Unity، مثل `Player` أو `Transform`، خارج الحالة المتزامنة، إذ يكفي إرسال `netId` ليعثر العميل عند الحاجة على اللاعب المقابل في قائمة `Player.GetAllPlayers()`. وتُحدَّد الهوية إما باستخدام `GetNetworkId()` للجلسة الحالية أو `GetUserId()` لهوية ثابتة بين الجلسات تتطلّب إذن `AccessUserIdentity`. أما `GetUsername()` فلا تصلح لهذا الغرض لأن أسماء المستخدمين قابلة للتغيير.

تستمر المجموعة عند انتقال سلطة التحكّم إلى لاعب آخر. فعند مغادرة أحد اللاعبين، يستدعي معالج `OnPlayerLeft` الدالة `IsAuthority(player)` مع تمرير اللاعب المغادر لاستبعاده من الاختيار، إذ قد يبقى اسمه في القائمة أثناء معالجة الحدث. وإذا كان المغادر صاحب السلطة، تحقّق الشرط لدى اللاعب صاحب أصغر معرّف شبكة بين الباقين، فيضيف نفسه إلى آخر لقطة تلقّاها إن لم يكن فيها، ويحذف منها العضو المغادر ثم يعيد بثّها. ويمكن لكل لقطة أن تحلّ محلّ سابقتها، فإذا تقاطع طلب `MSG_JOIN_REQUEST` من لاعب انضمّ متأخرًا مع رسالة `MSG_STATE` قيد الإرسال، تلقّى اللاعب لقطتين متعاقبتين خلال وقت قصير واعتمد الثانية.

لا تُقبل رسالة `MSG_STATE` إلا من صاحب سلطة التحكّم الحالي، لذا يتحقّق العميل عند الاستلام من الشرط `sender == GetAuthority()` قبل إجراء أي تغيير، ويتحقّق كذلك من حدود المصفوفة. وقد يدّعي مرسِل خبيث عددًا مثل `count = 2147483647`، لذا يجب تقييد العدد بحدّ معقول (64 في هذا المثال) قبل تخصيص الذاكرة.

يقتصر بثّ الحالة على التغييرات الفعلية، مثل إصابة هجوم لهدفه أو انضمام لاعب أو مغادرته أو نقل سلطة التحكّم، فلا حاجة إلى البثّ في كل إطار. وإرسال لقطة كاملة أبسط من إرسال فرق منفصل لكل إحصاء، كما أن حجم اللقطة صغير بما يكفي لمجموعة بهذا الحجم. وتبدأ فائدة بروتوكولات إرسال الفروق بالظهور حين يبلغ عدد الأعضاء المئات أو تتضمّن الحالة بيانات دقيقة عن المواضع.

يتطلّب حفظ `party` باستخدام `FileStorage` تحديد كيفية نقل الحالة عند مغادرة صاحب سلطة التحكّم، لأن آلية الحفظ تؤثّر في هذا الانتقال. لذا يُحدَّد مسار نقل الحالة أولًا، ويُضاف الحفظ بين الجلسات فقط إذا اقتضاه تصميم اللعبة.

## أداة التحقّق [#validator]

يُفحص محتوى الملف `NetworkedRpg.cs` بلصقه في [أداة التحقّق](../../validator.mdx) واختيار سياق **World**. ويتضمّن النص البرمجي تعريف حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft`.

تقتصر بنية `PartyMember`، التي تحمل السمة `[Serializable]`، على حقول من أنواع أولية، مما يتيح استخدام السمة `[WasmSerialized]` مع `List<PartyMember>`. وكأي نوع مخصّص قابل للتسلسل، تُعرَّف البنية باستخدام `partial` حتى يتمكّن مولّد الشيفرة في CCK من توسيعها.

## توسيع المثال [#extending-it]

| الإضافة | الفكرة |
| --- | --- |
| حفظ المجموعة بين الجلسات | يكتب صاحب سلطة التحكّم `party` إلى `FileStorage` عند كل بثّ، ويحمّلها من يتولّى السلطة لاحقًا باستدعاء `Load()`. حدّد ما إذا كانت الحالة تخصّ العالم أو مستخدمين معيّنين. |
| شخصيات غير لاعبة معادية | شغّل محاكاتها لدى صاحب سلطة التحكّم. أدرجها في `party` مع تمييزها ببتّ الإشارة السالبة في `netId`، وامنع إجراءات العملاء من استهدافها. |
| مخزون الأغراض والغنائم | احتفظ بأغراض كل عضو في مصفوفة منفصلة، فوجود حقل مصفوفة في `PartyMember` يخرجها من البنى البسيطة. أرسل الفرق عند ظهور الغنائم. |
| دردشة المجموعة | أضف وسم `MSG_CHAT` يحمل سلسلة نصية تكتبها باستخدام `BufferWriter.Write(string)`. يعيد صاحب سلطة التحكّم بثّها، ما يتيح له تصفية الرسائل المزعجة. |

## الشيفرة المصدرية الكاملة [#full-source]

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

تتناول صفحة [الاتصال عبر الشبكة](../../networking.md) خيارات SendType والعنونة وMTU، ويورد قسم [أحداث الشبكة](../../events.md#networking-events) الحدثين `OnPlayerJoined` و`OnPlayerLeft` اللذين يستند إليهما نقل سلطة التحكّم. ويقدّم مثال [لعبة بالأدوار](turn-based.md) آلة حالات أبسط يتولّى فيها لاعب واحد سلطة التحكّم.
