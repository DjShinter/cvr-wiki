---
title: ネットワーク同期 RPG
description: ネットワーク ID が最も小さいプレイヤーがパーティーを管理する、ワールド向けの複数人用 RPG です。メンバーは XP を獲得してレベルアップし、同期されたスナップショットで互いの能力値を確認できます。
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

[RPG](rpg.md) の複数人向けサンプルで、ワールド内の最大 64 人が同じパーティーで遊べます。更新権限を持つ 1 人のプレイヤーがパーティーの状態（`List<PartyMember>`）を保持し、全員の行動を処理します。ほかのプレイヤーから `MSG_ATTACK`、`MSG_REST`、`MSG_JOIN_REQUEST` のいずれかが届くと、リクエストを検証して状態に反映し、状態全体のスナップショットを全員に配信します。

各クライアントは `Player.GetAllPlayers()` の結果をもとに、ネットワーク ID が最も小さいプレイヤーを更新権限の割り当て先として特定します。状態はメモリにだけ保持するため、最後のスナップショットを持つプレイヤーがインスタンスに残っている間は引き継げますが、全員が退出すると消えます。全員の退出後も状態を残す場合は、`FileStorage` で永続化します。このサンプルで使う API は `LocalPlayer.PlayerObject`、`Player.GetAllPlayers()`、`Networking` です。

## シーンの設定 [#scene-setup]

全メンバーの能力値を表示する `partyLabel` と、行動の結果を表示する `statusLabel` を TMP ラベルとして追加します。「Attack」と「Rest」のボタンも用意し、それぞれのクリックで `[ExternallyVisible]` が付いた `OnAttackClicked` と `OnRestClicked` が呼ばれるように設定します。ワールドのルートには `NetworkedRpg` コンポーネントを追加します。

## 更新権限の割り当て [#authority-model]

更新権限の割り当て先にはインスタンスのオーナーが適していますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` がプレースホルダーで、実際のプレイヤーを返さないため、`GetInstanceOwner() == LocalPlayer.PlayerObject` のように判定しても、どのクライアントでも成立しません。

そこで、このサンプルでは `GetAuthority()` が `Player.GetAllPlayers()` の結果から、ネットワーク ID が最も小さいプレイヤーを返します。ネットワーク ID はサーバーが割り当てるため、どのクライアントでも同じプレイヤーが選ばれます。`GetAllPlayers()` が返す一覧の並び順はクライアントごとに異なるため、選出の基準には使いません。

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

## メッセージプロトコル [#message-protocol]

| タグ | 名前 | 送信元 → 宛先 | ペイロード |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |
| 2 | `MSG_STATE` | 更新権限を持つプレイヤー → 全員 | パーティーの人数を表す `int` と、メンバー１人につき１８バイト |
| 3 | `MSG_ATTACK` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |
| 4 | `MSG_REST` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |

メンバー 1 人分のデータは、次の構成で計 18 バイトです。

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4 人分のスナップショットは、タグに 1 バイト、人数に 4 バイト、各メンバーのデータに 18 バイトずつ使うため、合計 77 バイトになります。`BufferWriter` の初期容量には必要な分だけ（`5 + party.Count * 18`）を指定します。容量が足りなくなれば自動で拡張されます。

## 設計上の注意点 [#design-notes]

パーティーの状態は、同期に必要なフィールドだけを持つ小さな構造体（`PartyMember`）にまとめます。`Player` や `Transform` などの Unity のハンドルは同期対象から外し、`netId` を送信します。プレイヤーの参照が必要になった時点で、各クライアントが `Player.GetAllPlayers()` の結果から、受け取った ID に対応するプレイヤーを探します。プレイヤーの識別には、セッション内で有効な `GetNetworkId()` か、セッションをまたいで使える `GetUserId()`（`AccessUserIdentity` 権限が必要）を使います。ユーザー名は変わるため、`GetUsername()` は識別に使いません。

更新権限を持つプレイヤーが交代しても、パーティーの状態は引き継がれます。イベントの処理中は退出したプレイヤーがまだ一覧に残っていることがあるため、`OnPlayerLeft` はそのプレイヤーを `IsAuthority(player)` に渡し、選出の対象から外します。退出したプレイヤーが更新権限を持っていた場合は、次にネットワーク ID が小さいプレイヤーがこの判定を通ります。そのプレイヤーは最後に受け取ったスナップショットをもとに、パーティーに自分が含まれていなければ追加し、退出したメンバーを削除してから再配信します。

スナップショットは受信するたびに上書きできるので、途中参加したプレイヤーの `MSG_JOIN_REQUEST` と送信中の `MSG_STATE` が行き違い、短い間隔で 2 つの状態が届いた場合は、後から届いた状態が採用されます。

`MSG_STATE` を受信したら、状態を変更する前に `sender == GetAuthority()` で送信元を照合し、その時点で更新権限を持つプレイヤーからのメッセージだけを受け入れます。受信時には配列の範囲も検証します。悪意のある送信元が人数を `count = 2147483647` と偽る可能性があるため、メモリを確保する前に妥当な上限（この例では 64 人）を適用します。

配信は毎フレーム行わず、攻撃が当たったときや、プレイヤーの参加・退出、更新権限の引き継ぎなどで、状態が実際に変わったときに限ります。この規模なら状態全体のスナップショットでもデータ量は十分に小さく、能力値ごとの差分を送るより実装が簡単です。数百人規模のパーティーや、位置情報を細かく同期する場合には、差分を送る利点が出てきます。

`party` を `FileStorage` に保存すると、更新権限を持つプレイヤーが退出した際の状態の引き継ぎが複雑になります。永続化はゲームの設計上必要な場合に限り、保存した状態をどう引き継ぐかを決めてから実装します。

## バリデーター [#validator]

[バリデーター](../../validator.mdx) では、コンテキストに **World** を選び、`NetworkedRpg.cs` を貼り付けます。このサンプルで定義しているゲームイベントは `OnPlayerJoined` と `OnPlayerLeft` です。

`PartyMember` は基本型のフィールドだけを持ち、`[Serializable]` を付けた構造体です。このため、`List<PartyMember>` に `[WasmSerialized]` を付けられます。シリアライズ可能な独自型は、CCK のソースジェネレーターが生成したコードを組み込めるように、`partial` で宣言します。

## 拡張例 [#extending-it]

| 拡張 | 実装案 |
| --- | --- |
| セッションをまたいだパーティーの保持 | 更新権限を持つプレイヤーは配信するたびに `party` を `FileStorage` に書き込みます。次のプレイヤーは更新権限を引き継ぐときに `Load()` で読み込みます。状態をワールドにひも付けるのか、特定のユーザーにひも付けるのかを決めてください。 |
| 敵 NPC | 更新権限を持つプレイヤー側で敵 NPC の動作を処理します。NPC は `party` の一員として扱い、`netId` の符号ビットを立てて区別します。どのクライアントも NPC を行動の対象に指定できません。 |
| 所持品とアイテムドロップ | アイテムはメンバーごとに別の配列で管理し、アイテムがドロップしたら差分を送ります。`PartyMember` に配列フィールドを持たせると、基本型だけで構成される構造体ではなくなります。 |
| パーティーチャット | `MSG_CHAT` タグを使い、文字列を `BufferWriter.Write(string)` で書き込みます。更新権限を持つプレイヤーが再配信するので、迷惑メッセージを除外できます。 |

## ソースコード全文 [#full-source]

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

## 関連ページ [#related]

SendType による送信方式の選択、宛先の指定、MTU については [ネットワーク通信](../../networking.md) で説明しています。更新権限の引き継ぎに使う `OnPlayerJoined` と `OnPlayerLeft` の詳細は [ネットワーク通信のイベント](../../events.md#networking-events) で確認できます。同じように 1 人のプレイヤーに更新権限を持たせる、より単純なステートマシンの実装例は [ターン制ゲーム](turn-based.md) にあります。
