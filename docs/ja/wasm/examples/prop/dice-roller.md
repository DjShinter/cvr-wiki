---
title: "プロップ：サイコロ"
description: スポーンしたプレイヤーがサイコロを振ると、インスタンス内の全員に同じ出目が表示されるプロップです。
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

面の数を変更できるサイコロのプロップです。プロップの状態を全員で揃える方法を、小さなサンプルで確認できます。サイコロを振れるのは、プロップをスポーンしたプレイヤーだけです。出目は `Reliable` で送信し、各受信側はそのプレイヤーからのメッセージだけを受け付けます。プロップをあとから読み込んだクライアントは、現在の出目をスポーンしたプレイヤーに問い合わせます。自分がスポーンしたかどうかの判定には `WasmUtils.GetOwnerContext()` を使います。

## シーンの設定（プロップのルート）

プロップのルートの GameObject に `DiceRoller` コンポーネントを追加してください。子に `TextMeshProUGUI` を作り、出目を表示する `faceLabel` に割り当てます。操作に応じたメッセージも表示するなら、TMP を追加して `statusLabel` に割り当ててください。

`Button` の `OnClick ()` か、`CVRInteractable` の `MethodCall` 操作から `Roll()` を呼び出すように設定してください。UnityEvent の呼び出し先にするには、`Roll` を `public` にして `[ExternallyVisible]` を付ける必要があります（理由は [UnityEvent の接続の書き換え](../../unity-events-rewiring.md) を参照）。

## コードの要点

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

`using System;` で `System.Random` もスコープに入るため、`UnityEngine.Random` は完全修飾名で書きます。

## メッセージのプロトコル

| タグ | 名前 | 送信元と送信先 | ペイロード |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | スポーンしたプレイヤーから全員、または問い合わせ元の１人へ | 出目（`int`） |
| 2 | `MSG_REQUEST` | プロップを読み込んだプレイヤーからスポーンしたプレイヤーへ | なし |

## スポーンしたプレイヤーだけが状態を更新する理由

プロップは読み込んだ各クライアントのシーンに存在しますが、状態の更新はスポーンしたプレイヤーだけが行います。各クライアントが個別にサイコロを振ると、クライアントごとに出目が変わります。スポーンしたプレイヤーだけが振って結果を配信すれば、全員に同じ出目が表示されます。受信時に送信元を確認すれば、ほかのプレイヤーが偽の出目を送っても反映されません。

## あとから読み込んだクライアントとの再同期

サイコロを振ったあとにインスタンスへ参加したプレイヤーは、プロップをスポーンした側よりあとに読み込みます。出目が配信された時点では、そのプレイヤーの仮想マシン（VM）はまだありません。そこで、読み込みが終わった受信側から出目を問い合わせます。`Start` で、プロップをスポーンしたプレイヤー以外のクライアントは、そのプレイヤーのネットワーク ID 宛てに `MSG_REQUEST` を送ります。スポーンした側は、問い合わせ元だけに `MSG_RESULT` を返します。受信側の VM が起動してから問い合わせを送るので、応答を受け取る準備ができています。

## ヒントとよくあるミス

自分がプロップをスポーンしたかどうかは `WasmUtils.GetOwnerContext()` で確認してください。`MSG_RESULT` を受信するたびに、送信元が `Prop.GetCurrentProp().GetSpawner()` と一致するか確認します。状態を変更するメッセージでこの確認を省くと、ほかのプレイヤーが状態を書き換えられます。ペイロードも検証してください。このハンドラーは出目が `1..sides` の範囲外なら破棄します。サイコロを振るような単発のイベントには、信頼性ありの送信（`Reliable`）が適しています。プレイヤーが振ったときに一度だけ送り、`Update` のたびに送らないでください。問い合わせへの応答は、`new short[] { sender.GetNetworkId() }` で問い合わせ元にだけ送ってください。

`prop.Destroy()` の呼び出しにはオーナーコンテキスト `Self` が必要です。呼び出せるのはスポーンした側の VM だけで、ほかのクライアントで呼ぶと例外が発生します。

`Random.Range` の範囲に注意してください。整数型のオーバーロードは `min` を含み、`max` を含みません。`Random.Range(1, 7)` が返すのは１から６までなので、このサンプルでは上限に `sides + 1` を指定します。

## バリデーター

[バリデーター](../../validator.mdx) に `DiceRoller.cs` を貼り付け、**Prop** コンテキストを選択してください。ワールド専用の機能を使っていないので、**World** でも検証に通ります。

## 応用

| 応用例 | 実装方法 |
| --- | --- |
| 複数のサイコロ | サイコロを必要な個数だけ振り、結果を `byte[]` で送ります。`BufferWriter.Write(byte[])` が配列の長さを付けます。 |
| 物理演算で振るサイコロ | クリックで出目を決める処理を物理演算に置き換え、サイコロが止まったときの上面を読み取ります。 |
| 出目が切り替わるアニメーション | 結果を表示する前に、２００ミリ秒の間、出目のラベルを順に切り替えます。 |
| 出目の履歴 | 直近１０回の出目をリングバッファーに保持し、別のラベルに表示します。 |

## ソースコード全文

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

## 関連ページ

[プロップコンテキストのサンプル](/wasm/examples/prop/) では利用できる機能を、[イベント](../../events.md#prop-events) ではプロップ用イベントのシグネチャを、[ネットワーク通信](../../networking.md) では `SendType` と送信先の指定方法を説明します。
