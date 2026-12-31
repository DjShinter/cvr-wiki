---
title: "サイコロのプロップ"
description: プロップをスポーンしたプレイヤーがサイコロを振り、インスタンス内の全員に同じ出目が表示されます。
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

面の数を自由に設定できるサイコロのプロップを例に、全員で同じプロップの状態を共有する方法を簡潔に示します。サイコロを振れるのはスポーンしたプレイヤーだけです。出目は `Reliable` メッセージで配信され、各クライアントではプロップをスポーンしたプレイヤーから届いた出目だけを反映します。プロップをあとから読み込んだクライアントは、スポーンしたプレイヤーに現在の出目を問い合わせます。

## シーンの設定 [#scene-setup]

1. `CVR Spawnable` コンポーネントを備えたプロップのルートを作成し、`DiceRoller` コンポーネントを追加します。
2. ルートの下にワールド空間の `Canvas` を追加し、出目を表示する `TextMeshProUGUI` を設置して `Face Label` にドラッグします。`Status Label` 用のラベルは任意です。
3. `Sides` を設定します（既定値は `6`）。
4. サイコロを振るための操作を用意します。Canvas 上の `Button` の On Click () から `Roll()` を呼び出すか、コライダーに `CVR Interactable` を追加してアクションの Method Call 操作で `DiceRoller.Roll` を呼び出します。どちらの場合も `Roll` は `public` で宣言し、`[ExternallyVisible]` を付ける必要があります（理由は [UnityEvent の参照先の付け替え](../../unity-events-rewiring.md) を参照）。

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

`using System;` によって `System.Random` もスコープに入るため、型名は `UnityEngine.Random` と完全修飾名で記述します。

## メッセージプロトコル [#message-protocol]

| タグ | 名前 | 送信元と送信先 | ペイロード |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | スポーンしたプレイヤーから全員、または問い合わせ元の 1 人へ | `int` 型の出目 |
| 2 | `MSG_REQUEST` | 表示する側からスポーンしたプレイヤーへ | なし |

## スポーンしたプレイヤーに更新権限を持たせる理由 [#why-the-spawner-decides]

プロップは表示する側のクライアントごとにシーン上に存在しますが、状態を変更するのはスポーンしたプレイヤーに限ります。各クライアントが個別にサイコロを振ると、出目がばらばらになります。スポーンした側だけで出目を決め、その結果を送信すれば全員に同じ出目が表示されます。受信時に送信元を確認することで、ほかのプレイヤーによる出目の偽装も防げます。メッセージの送信元はメッセージ自体に含まれる情報ではなくゲームが設定する情報なので、信頼できます。

## あとからプロップを読み込むプレイヤー [#late-viewers]

サイコロを振ったあとにインスタンスへ参加するプレイヤーのクライアントには、出目を配信した時点でプロップがまだ存在しません。受信の準備ができる時点を送信側で見計らう必要がないように、読み込み側から問い合わせます。スポーンした側以外のクライアントでは `Start` で、そのプロップをスポーンしたプレイヤーのネットワーク ID 宛てに `MSG_REQUEST` を送信し、スポーンした側は問い合わせ元だけに `MSG_RESULT` を返します。問い合わせは受信側のプロップから送るため、そのコピーのスクリプトが実行を開始したあとに応答が届きます。

## 動作するコンテンツ [#where-it-works]

このスクリプトはプロップ用です。ワールド専用の機能を使っていないため、ワールドでもビルドして実行できます。ただしワールドでは `WasmUtils.GetOwnerContext()` が `Any` を返し、全クライアントで `IsSpawner()` が false になるので、判定を独自の更新権限の仕組みに置き換えるまでは誰もサイコロを振れません。[06: ネットワーク同期カウンター](../06-networked-counter.md)がその実装例です。現在のゲームビルドではアバター上での実行に失敗します（[アバターコンテキストのサンプル](../avatar/index.md)を参照）。プロップでは、コンテンツフィルターの Scripts でそのプロップのスクリプトの実行を許可しているプレイヤーのクライアントでのみ動作します。既定ではスポーンしたプレイヤーとそのフレンドが対象で、それ以外のプレイヤーにもサイコロ自体は表示されますが、出目は変化しません。

## 動作確認 [#test-it]

現在のゲームビルドでは Build & Test でプロップがスポーンしません（ChilloutVR に「Loading local test prop」と表示されたまま何も現れません）。プロップをアップロードして確認します。サイコロを振る処理だけなら、1 台のクライアントでスポーンするだけで確認できます。同期の確認には、フレンドのアカウントを使うか、プロップの Scripts フィルターを Show に設定した 2 つ目のクライアントから同じインスタンスに参加します。この条件を満たさないと、2 つ目のクライアントではスクリプトが実行されません。

1. 1 つ目のクライアントでサイコロをスポーンして振ります。両方のクライアントに同じ出目が表示されます。
2. 2 つ目のクライアントでサイコロを振ります。ステータス欄に「only the spawner can roll」と表示され、出目は変わりません。
3. 2 つ目のクライアントでインスタンスに入り直します。プロップの読み込み直後に、最後の出目が表示されます。

## 実装の要点と注意点 [#tips-and-common-mistakes]

`WasmUtils.GetOwnerContext()` でローカルプレイヤーがスポーンした側かを判定し、`MSG_RESULT` を受信するたびに送信元が `Prop.GetCurrentProp().GetSpawner()` と一致することを確認します。状態を変更するメッセージの確認を 1 つでも省くと、ほかのプレイヤーが状態を変更できてしまいます。ペイロードも検証し、出目が `1..sides` の範囲外ならハンドラーで破棄します。サイコロを振るような単発のイベントには `Reliable` が適しています。プレイヤーが振るごとに 1 回だけ送信し、毎回の `Update` では送信しません。問い合わせに応答するときは全員に配信せず、`new short[] { sender.GetNetworkId() }` で返信先を指定します。

`Prop.Destroy()` を使えるのはプロップをスポーンした側のクライアントだけです。表示する側のクライアントで呼び出すと例外が発生します。

`Random.Range` の範囲指定に注意します。整数値を受け取るオーバーロードの範囲は `min` 以上、`max` 未満です。`Random.Range(1, 7)` で返るのは 1 から 6 までなので、この例では `sides + 1` を指定します。

## バリデーターでの検証 [#validator]

[バリデーター](../../validator.mdx)にスクリプトを貼り付け、コンテキストに Prop を選択します。ワールド専用の機能を使っていないため、World を選んでも検証に通ります。

## 拡張例 [#extending-it]

| 応用例 | 実装方法 |
| --- | --- |
| 複数のサイコロ | N 個のサイコロを振り、出目を `byte[]` で送ります。`BufferWriter.Write(byte[])` が長さを自動で付加します。 |
| 物理演算を使ったサイコロ | クリックで振る処理を物理演算で転がすサイコロに置き換え、静止したときに上を向いている面を読み取ります。 |
| 出目の切り替えアニメーション | 結果を表示する前に 200 ms 間、出目のラベルを次々と切り替えます。 |
| 出目の履歴 | 直近 10 回の出目をリングバッファーに保持し、別のラベルに表示します。 |

## ソースコード全文 [#full-source]

これはプロップ用のスクリプトです。[/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs) からもダウンロードできます。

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

利用できる機能の概要は[プロップコンテキストのサンプル](/wasm/examples/prop/)、プロップ用イベントのシグネチャは[イベント](../../events.md#prop-events)、`SendType` や送信先の指定の詳細は[ネットワーク通信](../../networking.md)で確認できます。
