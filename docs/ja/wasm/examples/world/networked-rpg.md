---
title: ネットワーク同期 RPG
description: ネットワーク ID が最も小さいプレイヤーがパーティーを管理するワールド向けの複数人用 RPG です。メンバーは XP を獲得してレベルアップし、スナップショットの同期を通じて互いの能力値を確認できます。
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "597ec4b47e64"
---

[RPG](rpg.md) を複数人向けにしたサンプルで、ワールド内で最大 64 人のプレイヤーが同じパーティーを組めます。更新権限を持つ 1 人のプレイヤーがパーティーの正式な状態（`List<PartyMember>`）を管理し、すべての行動を処理します。ほかのプレイヤーが `MSG_ATTACK`、`MSG_REST`、`MSG_JOIN_REQUEST` のリクエストを送ると、更新権限を持つプレイヤーがその内容を検証して状態に反映し、状態全体のスナップショットを配信します。各クライアントは `Player.GetAllPlayers()` からネットワーク ID が最も小さいプレイヤーを特定し、そのプレイヤーに更新権限を割り当てます。状態はメモリにのみ保持するため、直近のスナップショットを持つプレイヤーがインスタンスに残っている間は維持されますが、全員が退出すると消えます。さらに長く状態を残すには `FileStorage` で永続化します。このスクリプトはワールド向けで、`LocalPlayer.PlayerObject`、`Player.GetAllPlayers()`、`Networking` を使います。

## シーンの設定 [#scene-setup]

全メンバーの能力値を一覧表示する `partyLabel` と、行動の結果を表示する `statusLabel` の 2 つの TMP ラベルを追加します。Attack と Rest のボタンを用意し、それぞれ `[ExternallyVisible]` が付いたメソッド `OnAttackClicked` と `OnRestClicked` を呼び出すように設定します。ワールド内のゲームオブジェクトに `NetworkedRpg` コンポーネントを追加し、両方のラベルをドラッグして割り当てます。

## 更新権限の割り当て [#authority-model]

本来は `Networking.GetInstanceOwner()` で更新権限を持つプレイヤーを決めるのが自然ですが、現行のゲームビルドではプレースホルダーで、実際のプレイヤーを返さないため、`GetInstanceOwner() == LocalPlayer.PlayerObject` のような判定はどのクライアントでも成立しません。このスクリプトでは独自に選出します。`GetAuthority()` は `Player.GetAllPlayers()` で取得した一覧の中からネットワーク ID が最も小さいプレイヤーを返します。ネットワーク ID はサーバーが割り当て、どのクライアントでも同じ値が見えるため、全クライアントの選出結果が一致します。`GetAllPlayers()` の一覧の順序はクライアントによって異なるので、選出の基準には使いません。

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
| 2 | `MSG_STATE` | 更新権限を持つプレイヤー → 全員 | パーティーの人数を表す `int` とメンバー 1 人につき 18 バイト |
| 3 | `MSG_ATTACK` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |
| 4 | `MSG_REST` | 任意のプレイヤー → 更新権限を持つプレイヤー | なし |

メンバー 1 人分のデータは次の構成で、合計 18 バイトです。

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

4 人のスナップショットは、タグ 1 バイト、人数 4 バイト、メンバーのデータ 4 × 18 バイトで合計 77 バイトです。`BufferWriter` はちょうどその容量（`5 + party.Count * 18`）で作成し、必要に応じて容量が増えます。

## 設計上の注意点 [#design-notes]

パーティーの状態は、実際に同期するフィールドだけを持つ小さな構造体（`PartyMember`）に格納します。`Player` や `Transform` などのオブジェクト参照は保持しているクライアント内でしか通用しないため、同期対象に含めません。`netId` を送信し、プレイヤーの参照が必要になった時点で各クライアントが `Player.GetAllPlayers()` から取得します。プレイヤーの識別には `GetNetworkId()`（セッション単位）または `GetUserId()`（永続的な ID、`AccessUserIdentity` が必要）を使います。ユーザー名は変わることがあるので `GetUsername()` は使いません。

更新権限を持つプレイヤーが変わってもパーティーは維持されます。プレイヤーの退出時、`OnPlayerLeft` は退出するプレイヤーを除外対象として `IsAuthority(player)` を呼び出します。イベントの実行中は、そのプレイヤーがまだ一覧に含まれている場合があるためです。更新権限を持つプレイヤーが退出した場合は、次にネットワーク ID が小さいプレイヤーでこの判定が成立します。そのプレイヤーは最後に受信したスナップショットをすでに持っているので、自分がパーティーにいなければ追加し、退出したメンバーを削除して再配信します。スナップショットは上書きできます。途中参加したプレイヤーの `MSG_JOIN_REQUEST` と送信中の `MSG_STATE` が行き違い、立て続けに 2 つの状態が届いた場合は、後から届いた状態を採用します。

`MSG_STATE` を受信したら、状態を変更する前に `sender == GetAuthority()` で照合し、その時点で更新権限を持つプレイヤーからのメッセージだけを受け付けます。受信時には配列の範囲も検証します。悪意のある送信元は `count = 2147483647` と人数を偽ることもできるので、メモリを割り当てる前に妥当な上限（この例では 64 人）を適用します。

配信するのは攻撃が当たったときや、プレイヤーの参加・退出、更新権限の引き継ぎなどで実際に状態が変わったときだけです。毎フレームは配信しません。この規模なら状態全体のスナップショットは十分に小さく、能力値ごとに差分を送るより実装も簡単です。メンバーが数百人に増えたり、細かな位置情報を同期したりする場合は、差分を送る方式の利点が出てきます。

`party` を `FileStorage` で永続化する場合、更新権限を持つプレイヤーの退出に伴う状態の引き継ぎが複雑になります。ゲームの設計上必要な場合に限り、状態をどう引き継ぐかを先に決めて実装します。

## 動作確認 [#test-it]

ワールドをアップロードし、2 つ以上のクライアント（ほかのプレイヤーまたは別のアカウント）から同じインスタンスに参加します。Build & Test はローカルクライアントにしかワールドを読み込みません。

1. 全クライアントのパーティーのラベルに、全メンバーがネットワーク ID で一覧表示されることを確認します。
2. 更新権限を持たないクライアントで Attack を押します。更新権限を持つプレイヤーが処理を反映すると、攻撃したプレイヤーの XP が全クライアントで増えます。
3. 新しいプレイヤーに参加してもらいます。パーティーにレベル 1 のメンバーとして表示されます。
4. 更新権限を持つプレイヤーに退出してもらいます。次にネットワーク ID が小さいプレイヤーが更新権限を引き継ぎ、パーティーを維持して退出したプレイヤーを削除します。

## バリデーター [#validator]

[バリデーター](../../validator.mdx)に `NetworkedRpg.cs` を貼り付け、コンテキストに **World** を選択します。このスクリプトはゲームイベントの `OnPlayerJoined` と `OnPlayerLeft` を定義しています。

`PartyMember` はプリミティブ型のフィールドで構成される `[Serializable]` な構造体なので、`List<PartyMember>` に `[WasmSerialized]` を付けられます。ほかのシリアライズ可能な独自型と同様に、CCK が保存用のコードを生成できるよう `partial` で宣言しています。

## 拡張例 [#extending-it]

| 拡張 | 実装案 |
| --- | --- |
| セッションをまたいだパーティーの維持 | 更新権限を持つプレイヤーが配信するたびに `party` を `FileStorage` に書き込み、次のプレイヤーが更新権限を引き継ぐときに `Load()` で読み込みます。状態をワールドと特定のユーザーのどちらにひも付けるかを決めます。 |
| 敵 NPC | 更新権限を持つプレイヤー側で動作をシミュレートします。NPC は `party` に含め、`netId` の符号ビットを立てて区別します。クライアントからの行動では NPC を対象にできません。 |
| 所持品とアイテムドロップ | アイテムはメンバーごとに別の配列で保持し（`PartyMember` に配列フィールドを追加すると単純な構造体でなくなるため）、アイテムがドロップしたときに差分を送信します。 |
| パーティーチャット | `MSG_CHAT` タグに文字列を持たせ、`BufferWriter.Write(string)` で書き込みます。更新権限を持つプレイヤーが再配信することで、迷惑メッセージを除外できます。 |

## ソースコード全文 [#full-source]

[/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs) からもダウンロードできます。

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

SendType による送信方式、宛先指定、メッセージサイズの上限は[ネットワーク通信](../../networking.md)で確認できます。[プレイヤーイベント](../../events.md#player-events)の節には、更新権限の引き継ぎに使う `OnPlayerJoined` と `OnPlayerLeft` が掲載されています。1 人が更新権限を持つ、より単純なステートマシンの実装例は[ターン制ゲーム](turn-based.md)にあります。
