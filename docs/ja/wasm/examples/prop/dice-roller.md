---
title: "サイコロのプロップ"
description: プロップをスポーンしたプレイヤーがサイコロを振り、その出目をインスタンス内の全員に表示するサンプルです。
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

面の数を設定できるサイコロを題材に、プロップの状態を全員のクライアントでそろえる方法を示すシンプルなサンプルです。サイコロを振れるのはプロップをスポーンしたプレイヤーに限られ、そのクライアントが出目を `Reliable` で配信します。受信側はそのプレイヤーが送ったメッセージだけを反映し、プロップをあとから読み込んだ場合は、現在の出目をそのプレイヤーに問い合わせます。ローカルプレイヤーがプロップをスポーンしたかどうかは、`WasmUtils.GetOwnerContext()` で判定します。

## シーンの設定（プロップのルート） [#scene-setup-prop-root]

プロップのルートにあるゲームオブジェクトに `DiceRoller` コンポーネントを追加します。出目を表示するには、子に `TextMeshProUGUI` を用意して `faceLabel` に割り当てます。操作に応じたメッセージも表示する場合は、別の TMP を用意して `statusLabel` に割り当てます。

`Button` の `OnClick ()` または `CVRInteractable` の `MethodCall` 操作で `Roll()` を呼び出すように設定します。UnityEvent の呼び出し先となる `Roll` は、`public` で宣言し、`[ExternallyVisible]` を付ける必要があります。理由は [UnityEvent の参照先の付け替え](../../unity-events-rewiring.md) で確認できます。

## コードの要点 [#code-highlights]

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

`using System;` によって `System.Random` もスコープに入るため、使用する型は完全修飾名の `UnityEngine.Random` で指定します。

## メッセージプロトコル [#message-protocol]

| タグ | 名前 | 送信元と送信先 | ペイロード |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | スポーンしたプレイヤーから全員、または問い合わせ元の１人へ | 出目（`int`） |
| 2 | `MSG_REQUEST` | プロップを読み込んだプレイヤーからスポーンしたプレイヤーへ | なし |

## スポーンしたプレイヤーに更新権限を持たせる理由 [#why-spawner-authoritative]

プロップを読み込んだクライアントのシーンにはそれぞれプロップのコピーがあり、各クライアントで独立にサイコロを振ると出目がそろいません。そこで、状態の更新はプロップをスポーンしたプレイヤーに限り、そのクライアントで決まった出目を全員に配信します。受信側でも送信元を確認すれば、ほかのプレイヤーが偽の出目を送っても表示には反映されません。

## あとから読み込んだクライアントの再同期 [#late-viewer-re-sync]

サイコロを振ったあとにインスタンスへ参加したプレイヤーのクライアントでは、プロップの読み込みがスポーンした側より遅いため、出目の配信時にはまだ受信側の仮想マシン（VM）が存在しません。受信できる時点を送信側で見計らう必要がないよう、読み込みを終えたクライアントから現在の出目を問い合わせます。プロップをスポーンしていない側の VM は `Start` で、スポーンしたプレイヤーのネットワーク ID 宛てに `MSG_REQUEST` を送ります。スポーンした側が `MSG_RESULT` を返すのは問い合わせ元だけです。問い合わせを送る時点で受信側の VM はすでに動いているので、応答が届いたときに処理できます。

## 実装の要点と注意点 [#tips-and-common-mistakes]

ローカルプレイヤーがプロップをスポーンしたかどうかは、`WasmUtils.GetOwnerContext()` で確認します。`MSG_RESULT` を受信するたびに、送信元が `Prop.GetCurrentProp().GetSpawner()` で取得したプレイヤーと一致するかを確かめます。状態を変更するメッセージでこの確認を省くと、ほかのプレイヤーから状態を書き換えられるためです。ペイロードも検証し、このハンドラーでは出目が `1..sides` の範囲外ならメッセージを破棄します。サイコロを振るような単発のイベントには、信頼性ありの送信（`Reliable`）が適しています。結果はプレイヤーが振るたびに 1 回だけ送り、`Update` では送信しません。問い合わせに応答する場合は、`new short[] { sender.GetNetworkId() }` で送信先を問い合わせ元だけに絞ります。

`prop.Destroy()` にはオーナーコンテキスト `Self` が必要なので、呼び出せるのはプロップをスポーンした側の VM に限られます。それ以外のクライアントで呼び出すと、例外が発生します。

`Random.Range` の整数型のオーバーロードが返す値の範囲は、`min` 以上、`max` 未満です。たとえば `Random.Range(1, 7)` で出るのは 1 から 6 までなので、このサンプルでは上限の引数に `sides + 1` を渡します。

## バリデーターでの検証 [#validator]

[バリデーター](../../validator.mdx)に `DiceRoller.cs` を貼り付け、コンテキストに **Prop** を選択します。ワールド専用の機能を使っていないため、**World** を選んだ場合も検証に通ります。

## 拡張例 [#extending-it]

| 応用例 | 実装方法 |
| --- | --- |
| 複数のサイコロ | サイコロを必要な個数だけ振り、結果を `byte[]` で送ります。`BufferWriter.Write(byte[])` が配列の長さを付けます。 |
| 物理演算で振るサイコロ | クリックで出目を決める処理を物理演算に置き換え、サイコロが止まったときの上面を読み取ります。 |
| 出目が切り替わるアニメーション | 結果を表示する前に、２００ミリ秒の間、出目のラベルを順に切り替えます。 |
| 出目の履歴 | 直近１０回の出目をリングバッファーに保持し、別のラベルに表示します。 |

## ソースコード全文 [#full-source]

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

## 関連ページ [#related]

プロップで利用できる機能は[プロップコンテキストのサンプル](/wasm/examples/prop/)、プロップ用イベントのシグネチャは[イベント](../../events.md#prop-events)で確認できます。`SendType` と送信先の指定方法については、[ネットワーク通信](../../networking.md)に詳しい説明があります。
