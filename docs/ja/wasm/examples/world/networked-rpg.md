---
title: ネットワーク同期 RPG
description: ワールドで遊ぶ複数人向けの RPG です。ネットワーク ID が最も小さいプレイヤーがパーティーを管理し、メンバーは XP を獲得してレベルアップします。互いの能力値はスナップショットで同期します。
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

[RPG](rpg.md) の複数人向けサンプルです。ワールド内で最大６４人が同じパーティーに参加できます。更新権限を持つ１人のプレイヤーがパーティーの正式な状態（`List<PartyMember>`）を保持し、すべての行動を処理します。ほかのプレイヤーが `MSG_ATTACK`、`MSG_REST`、`MSG_JOIN_REQUEST` のいずれかを送ると、更新権限を持つプレイヤーはリクエストを検証して反映し、状態全体のスナップショットを全員に配信します。更新権限を持つのはネットワーク ID が最も小さいプレイヤーです。各クライアントは `Player.GetAllPlayers()` の結果から、そのプレイヤーを自分で特定します。状態はメモリ内にだけ保持します。最後のスナップショットを持つプレイヤーがインスタンスにいる間は状態が残り、全員が退出すると消えます。退出後も状態を残すには `FileStorage` で永続化してください。このスクリプトでは `LocalPlayer.PlayerObject`、`Player.GetAllPlayers()`、`Networking` を使います。

## シーンの設定

TMP ラベルを２つ追加してください。`partyLabel` には全メンバーの能力値を表示し、`statusLabel` には行動の結果を表示します。「Attack」と「Rest」のボタンを追加し、それぞれ `[ExternallyVisible]` が付いた `OnAttackClicked` と `OnRestClicked` に接続してください。ワールドのルートに `NetworkedRpg` コンポーネントを追加してください。

## 更新権限の決め方

更新権限の割り当てには `Networking.GetInstanceOwner()` が使えそうですが、現行のゲームビルドではプレースホルダーで、実際のプレイヤーを返しません。そのため `GetInstanceOwner() == LocalPlayer.PlayerObject` のような判定は、どのクライアントでも成立しません。このスクリプトでは `GetAuthority()` が `Player.GetAllPlayers()` からネットワーク ID が最も小さいプレイヤーを選びます。ネットワーク ID はサーバーが割り当て、すべてのクライアントで同じ値が見えるので、各クライアントが同じプレイヤーを選びます。`GetAllPlayers()` の戻り値の並び順はクライアントごとに異なるので、選出には使わないでください。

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

## メッセージプロトコル

| タグ | 名前 | 送信元 → 宛先 | ペイロード |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |
| 2 | `MSG_STATE` | 更新権限を持つプレイヤー → 全員 | パーティーの人数を表す `int` と、メンバー１人につき１８バイト |
| 3 | `MSG_ATTACK` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |
| 4 | `MSG_REST` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |

メンバー１人分のデータは１８バイトです。

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

４人分のスナップショットは７７バイトです。内訳は、タグが１バイト、人数が４バイト、メンバーのデータが４人分で１８バイトずつです。`BufferWriter` の初期容量には必要なサイズ（`5 + party.Count * 18`）を指定します。足りなければ容量は自動的に増えます。

## 設計上の注意点

パーティーの状態は、実際に同期するフィールドだけを持つ小さな構造体（`PartyMember`）にまとめてください。`Player` や `Transform` などの Unity のハンドルは同期する状態から外してください。`netId` を送り、プレイヤーが必要になったときにローカルで `Player.GetAllPlayers()` の結果から探します。プレイヤーを識別するには `GetNetworkId()`（セッションごと）か、セッションをまたいで使える `GetUserId()`（`AccessUserIdentity` が必要）を使ってください。ユーザー名は変わるので `GetUsername()` は使わないでください。

更新権限を引き継いでもパーティーの状態は維持されます。プレイヤーが退出すると、`OnPlayerLeft` は退出者を選出の対象から外すため、`IsAuthority(player)` にそのプレイヤーを渡します。イベントの処理中は、退出者がまだ一覧に残っていることがあるためです。更新権限を持つプレイヤーが退出した場合は、次にネットワーク ID が小さいプレイヤーがこの判定を通ります。そのプレイヤーは最後に受け取ったスナップショットを保持しているので、自分がパーティーにいなければ追加し、退出したメンバーを削除してから再配信します。スナップショットは後から届いたもので上書きできます。途中参加のプレイヤーが送った `MSG_JOIN_REQUEST` と送信中の `MSG_STATE` が行き違うと、そのプレイヤーは短時間に２つの状態を受け取り、後から届いた方を採用します。

`MSG_STATE` を受け取ったら、状態を変更する前に `sender == GetAuthority()` で送信元を確認し、現在の更新権限を持つプレイヤーからのメッセージだけを受け入れてください。受信時には配列の範囲も検証してください。悪意のある送信元が `count = 2147483647` を送ることもあるので、メモリを確保する前に妥当な上限（この例では６４人）を設けます。

毎フレーム配信する必要はありません。攻撃が当たったとき、プレイヤーが参加または退出したとき、更新権限を引き継いだときなど、状態が実際に変わったときだけ配信してください。この規模ならスナップショット全体を送っても十分に小さく、能力値ごとの差分を送るより実装が簡単です。数百人規模になったり、位置を細かく同期したりする場合は、差分を送るメリットが出てきます。

`party` を `FileStorage` に永続化する場合は、更新権限を持つプレイヤーが退出したときに、保存済みの状態をどう引き継ぐかを先に決めてください。永続化を加えるのは、ゲームの設計上必要な場合に限ります。

## バリデーター

[バリデーター](../../validator.mdx) に `NetworkedRpg.cs` を貼り付け、**World** コンテキストを選択してください。このスクリプトはゲームイベントの `OnPlayerJoined` と `OnPlayerLeft` を定義します。

`PartyMember` は基本型だけで構成される `[Serializable]` な構造体なので、`List<PartyMember>` に `[WasmSerialized]` を付けられます。ほかのシリアライズ可能な独自型と同様に、CCK のソースジェネレーターがコードを追加できるよう `partial` として宣言します。

## 応用

| 拡張 | 実装案 |
| --- | --- |
| セッションをまたいだパーティーの保持 | 更新権限を持つプレイヤーは配信するたびに `party` を `FileStorage` に書き込みます。次のプレイヤーは更新権限を引き継ぐときに `Load()` で読み込みます。状態をワールドにひも付けるのか、特定のユーザーにひも付けるのかを決めてください。 |
| 敵 NPC | 更新権限を持つプレイヤー側で敵 NPC の動作を処理します。NPC は `party` の一員として扱い、`netId` の符号ビットを立てて区別します。どのクライアントも NPC を行動の対象に指定できません。 |
| 所持品とアイテムドロップ | アイテムはメンバーごとに別の配列で管理し、アイテムがドロップしたら差分を送ります。`PartyMember` に配列フィールドを持たせると、基本型だけで構成される構造体ではなくなります。 |
| パーティーチャット | `MSG_CHAT` タグを使い、文字列を `BufferWriter.Write(string)` で書き込みます。更新権限を持つプレイヤーが再配信するので、迷惑メッセージを除外できます。 |

## ソースコード全文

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

## 関連ページ

送信方式の SendType、宛先の指定、MTU は [ネットワーク通信](../../networking.md) を参照してください。更新権限の引き継ぎに使う `OnPlayerJoined` と `OnPlayerLeft` は、[ネットワーク通信のイベント](../../events.md#networking-events) に載っています。１人に更新権限を持たせる、より単純なステートマシンの例は [ターン制ゲーム](turn-based.md) を参照してください。
