---
title: لعبة تقمّص أدوار عبر الشبكة
description: لعبة تقمّص أدوار متعددة اللاعبين في عالم. يدير المجموعة صاحب أصغر معرّف شبكة، ويكسب أعضاؤها نقاط خبرة ويرتقون في المستوى ويطّلعون على إحصاءات بعضهم عبر لقطة حالة متزامنة.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

هذه نسخة متعددة اللاعبين من [لعبة تقمّص الأدوار](rpg.md)، تتيح لك اللعب ضمن مجموعة مشتركة تضمّ حتى 64 لاعبًا في العالم. يحتفظ لاعب واحد، هو صاحب سلطة التحكّم، بالحالة المعتمدة (`List<PartyMember>`) ويعالج كل إجراء. يرسل باقي اللاعبين طلبات `MSG_ATTACK` أو `MSG_REST` أو `MSG_JOIN_REQUEST`، فيتحقّق منها صاحب سلطة التحكّم ويطبّقها ويبثّ لقطة حالة كاملة. يحدّد كل عميل صاحب السلطة بنفسه من `Player.GetAllPlayers()` باختيار اللاعب ذي أصغر معرّف شبكة. تبقى الحالة في الذاكرة ما دام أحد ممّن يحتفظون بآخر لقطة في الجلسة، وتزول عندما يغادر الجميع. إذا أردت الاحتفاظ بها مدة أطول، فاحفظها باستخدام `FileStorage`. يستخدم النص البرمجي `LocalPlayer.PlayerObject` و`Player.GetAllPlayers()` و`Networking`.

## إعداد المشهد

أضف مكوّنَي عرض نص من نوع TMP، هما `partyLabel` لعرض إحصاءات كل عضو و`statusLabel` لعرض نتيجة الإجراء. أضف زرَّي «هجوم» و«راحة»، واربطهما بالدالتين `OnAttackClicked` و`OnRestClicked` اللتين تحملان السمة `[ExternallyVisible]`. ضع مكوّن `NetworkedRpg` على جذر العالم.

## نموذج سلطة التحكّم

يبدو أن `Networking.GetInstanceOwner()` هو الخيار الطبيعي لتحديد صاحب سلطة التحكّم، لكنّه في بنية اللعبة الحالية تنفيذ صوري لا يرجع لاعبًا فعليًا، فلا يتحقّق شرط مثل `GetInstanceOwner() == LocalPlayer.PlayerObject` لدى أي عميل. لذلك يختار النص البرمجي صاحب السلطة بنفسه. تُرجع `GetAuthority()` اللاعب صاحب أصغر معرّف شبكة من `Player.GetAllPlayers()`. ويتّفق العملاء جميعًا على اللاعب نفسه لأن الخادم يعيّن معرّفات الشبكة وتظهر القيم نفسها لكل عميل. تجنّب الاعتماد على ترتيب `GetAllPlayers()`، فهو يختلف من عميل إلى آخر.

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

## بروتوكول الرسائل

| الوسم | الاسم | من المرسِل إلى المستلِم | حمولة البيانات |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | من أي لاعب إلى صاحب السلطة | (لا توجد) |
| 2 | `MSG_STATE` | من صاحب السلطة إلى الجميع | عدد أعضاء المجموعة من نوع `int` + 18 بايت لكل عضو |
| 3 | `MSG_ATTACK` | من أي لاعب إلى صاحب السلطة | (لا توجد) |
| 4 | `MSG_REST` | من أي لاعب إلى صاحب السلطة | (لا توجد) |

يشغل كل عضو 18 بايت.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

تشغل لقطة حالة تضمّ 4 لاعبين 77 بايت. يشغل الوسم 1 بايت، ويشغل العدد 4 بايت، وتشغل بيانات الأعضاء 4 × 18 بايت. يُنشأ `BufferWriter` بهذه السعة بالضبط (`5 + party.Count * 18`) ويمكن أن يتّسع عند الحاجة.

## ملاحظات على التصميم

خزّن حالة المجموعة في بنية مدمجة (`PartyMember`) لا تضمّ سوى الحقول التي تزامنها فعليًا. أبقِ مراجع Unity مثل `Player` أو `Transform` خارج الحالة المتزامنة. أرسل `netId` وابحث به محليًا في `Player.GetAllPlayers()` عندما تحتاج إلى اللاعب. لتحديد الهوية، استخدم `GetNetworkId()` (خاص بالجلسة) أو `GetUserId()` (ثابت بين الجلسات ويتطلّب `AccessUserIdentity`). تجنّب `GetUsername()` لأن أسماء المستخدمين تتغيّر.

تستمر المجموعة عند نقل سلطة التحكّم. عندما يغادر لاعب، يستدعي `OnPlayerLeft` الدالة `IsAuthority(player)` لتستثني اللاعب المغادر، لأنه قد يبقى مدرجًا في القائمة أثناء معالجة الحدث. إذا غادر صاحب السلطة، ينجح التحقّق لدى صاحب أصغر معرّف شبكة بين الباقين. يكون لديه بالفعل آخر لقطة تلقّاها، فيضيف نفسه إن غاب عنها، ويحذف منها العضو المغادر، ثم يعيد بثّها. يمكن أن تحلّ لقطة محلّ أخرى. فإذا تزامن إرسال `MSG_JOIN_REQUEST` من لاعب انضمّ متأخرًا مع وصول `MSG_STATE` إليه، فسيتلقّى حالتين متتاليتين ويعتمد الثانية.

اقبل `MSG_STATE` من صاحب سلطة التحكّم الحالي فقط. تحقّق من `sender == GetAuthority()` قبل تغيير أي شيء، وتحقّق من حدود المصفوفة عند الاستلام. قد يرسل طرف خبيث قيمة مثل `count = 2147483647`، فقيّد العدد بحدّ معقول (64 هنا) قبل تخصيص الذاكرة.

ابثّ الحالة عند تغيّرها فعليًا فقط، مثل إصابة هدف بهجوم، أو انضمام لاعب أو مغادرته، أو نقل سلطة التحكّم. تجنّب البثّ في كل إطار. إرسال لقطة كاملة أبسط من إرسال فروق منفصلة لكل إحصاء، وحجمها صغير في مجموعة كهذه. تبدأ بروتوكولات إرسال الفروق بتوفير البيانات عندما يصل عدد الأعضاء إلى المئات أو تتطلّب الحالة تفاصيل دقيقة عن المواضع.

فكّر في تبعات حفظ `party` باستخدام `FileStorage`. سيؤثّر الحفظ في طريقة نقل الحالة عندما يغادر صاحب سلطة التحكّم. حدّد أولًا كيف تريد أن تنتقل الحالة، وأضف الحفظ بين الجلسات إذا اقتضاه تصميم اللعبة.

## أداة التحقّق

الصق `NetworkedRpg.cs` في [أداة التحقّق](../../validator.mdx) واختر سياق **World**. يعرّف النص البرمجي حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft`.

تتكوّن بنية `PartyMember` التي تحمل السمة `[Serializable]` من أنواع أولية، لذا يمكنك وضع السمة `[WasmSerialized]` على `List<PartyMember>`. يُصرَّح عنها باستخدام `partial` كأي نوع مخصّص قابل للحفظ بالتسلسل حتى يتمكّن مولّد الشيفرة في CCK من توسيعها.

## توسيع المثال

| الإضافة | الفكرة |
| --- | --- |
| حفظ المجموعة بين الجلسات | يكتب صاحب سلطة التحكّم `party` إلى `FileStorage` عند كل بثّ، ويحمّلها من يتولّى السلطة لاحقًا باستدعاء `Load()`. حدّد ما إذا كانت الحالة تخصّ العالم أو مستخدمين معيّنين. |
| شخصيات غير لاعبة معادية | شغّل محاكاتها لدى صاحب سلطة التحكّم. أدرجها في `party` مع تمييزها ببتّ الإشارة السالبة في `netId`، وامنع إجراءات العملاء من استهدافها. |
| مخزون الأغراض والغنائم | احتفظ بأغراض كل عضو في مصفوفة منفصلة، فوجود حقل مصفوفة في `PartyMember` يخرجها من البنى البسيطة. أرسل الفرق عند ظهور الغنائم. |
| دردشة المجموعة | أضف وسم `MSG_CHAT` يحمل سلسلة نصية تكتبها باستخدام `BufferWriter.Write(string)`. يعيد صاحب سلطة التحكّم بثّها، ما يتيح له تصفية الرسائل المزعجة. |

## الشيفرة المصدرية الكاملة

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

## صفحات ذات صلة

تشرح صفحة [الشبكات](../../networking.md) خيارات SendType والعنونة وMTU. ويعرض قسم [أحداث الشبكة](../../events.md#networking-events) الحدثين `OnPlayerJoined` و`OnPlayerLeft` اللذين يُستخدمان لنقل سلطة التحكّم. للاطّلاع على آلة حالات أبسط يديرها صاحب سلطة واحد، راجع [لعبة بالأدوار](turn-based.md).
