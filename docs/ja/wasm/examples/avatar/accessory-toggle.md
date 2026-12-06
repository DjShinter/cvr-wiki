---
title: "アバター用アクセサリーの切り替え"
description: "現行のゲームビルドでアバターのアクセサリーを切り替える 2 つの方法を紹介します。Advanced Settings のトグルで設定する方法と、アバターに取り付けたプロップのスクリプトで順に切り替え、表示をすべてのクライアントで同期する方法です。"
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

現行のゲームビルドでは、アバター本体に置いたスクリプトでオブジェクトの表示を切り替えられません。このサンプルでは、現在利用できる 2 つの方法を紹介します。`CVR Avatar` コンポーネントの Advanced Settings にトグルを追加する方法では、コードを書かずにアクセサリーの表示を切り替えられ、表示状態はゲームが同期します。スクリプトを使う場合は、アクセサリーをアバターに取り付けるプロップにまとめます。プロップをスポーンしたプレイヤーがスプリントボタンでアクセサリーを順に切り替えると、その選択が `Reliable` で配信されます。後からプロップのコピーを読み込んだクライアントは、スポーンしたプレイヤーに現在の状態を問い合わせます。

## アバター上でのスクリプトの制約 [#why-the-script-is-not-on-the-avatar]

現行のゲームビルドでは、次の 3 つの制約があり、どれか一つでも当てはまると、アバタースクリプトからアクセサリーの表示を切り替えられません。

まず、アバターのルートにはオーナーコンテキストが割り当てられないため、アクセスチェックのあるメンバーを呼び出すと必ず `WasmAccessDeniedException` が発生します。`GameObject.SetActive`、`Renderer.enabled`、`transform` もこのチェックの対象なので、スクリプトが属するアバターの子オブジェクトであっても変更できません。

また、`WasmUtils.GetOwnerContext()` はすべてのクライアントで `None` を返すため、この戻り値ではアバターを使用しているプレイヤーと、表示する側のプレイヤーを区別できません。`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` はどちらもアクセスチェックを行わないので、両者を比較すればローカルプレイヤーがそのアバターを使用しているかどうかを判定できます。

さらに、アバターを使用しているプレイヤーが送ったメッセージは、ほかのクライアントにあるそのアバターのコピーには届きません。各 VM のネットワーク ID はルートオブジェクトの名前から決まります。アバターの親にあたるプレイヤーオブジェクトの名前が、ほかのクライアントではそのプレイヤーのユーザー ID、アバターを使用しているプレイヤーのクライアントでは `_PLAYERLOCAL` になるため、後者のコピーだけ別のネットワーク ID を持ちます。その ID が付いたバッチは、受信側で破棄されるか、受信側のプレイヤー自身のアバターにスクリプトがある場合はそちらに届きます。アバターを表示する側のクライアント同士は、コピーの ID が共通なので通信できます。

アバターで実行できる呼び出しの一覧は、[アバターコンテキストのサンプル](index.md#current-state-on-402-preview3-wasm44)にあります。

## Advanced Settings のトグルによる切り替え [#without-a-script-advanced-settings-toggle]

表示と非表示を切り替えるだけなら、アクセサリーの数にかかわらず、スクリプトなしで設定できます。

アバターのルートを選択して `CVR Avatar` コンポーネントを開き、**Advanced Settings** を展開してエントリーを追加します。種類には **Toggle** を選び、`Hat` などの名前を付けます。帽子を初期状態で非表示にする場合は、**Default Value** をオフのままにします。**Autogeneration Options** の **GameObject Targets** に帽子を追加し、各アクセサリーに同じ設定を行ったら **Create Controller** を押します。CCK が Animator のレイヤーとパラメーターを作成します。

ゲーム内では Quick Menu のアバター用 Advanced Settings にトグルが表示されます。パラメーターはゲームが同期するため、途中参加したプレイヤーも含め、どのクライアントにも同じ状態が表示されます。一度に 1 つのアクセサリーだけを表示する場合は、**Dropdown** のエントリーを作り、アクセサリーごとに選択肢を 1 つ設定します。

## アバターに取り付けるプロップでの切り替え [#with-a-script-a-wearable-accessory-prop]

ボタンやタイマーで表示を順に切り替えたり、ほかのプレイヤーに反応して表示を変えたりするには、スクリプトを使います。プロップにはオーナーコンテキストが割り当てられ、スポーンしたプレイヤーのクライアントでは `Self`、表示する側のクライアントでは `Other` になります。どのクライアントでもプロップの子オブジェクトに対して `SetActive` を使うことができ、すべてのコピーが同じネットワーク ID を共有します。

### シーンの設定（プロップの階層） [#scene-setup-prop-hierarchy]

空のルートオブジェクトに `CVR Spawnable` を追加し、帽子、眼鏡、しっぽなどのアクセサリーを子にします。スクリプトがインデックスに応じてアクセサリーを有効にするため、アップロード時はすべて非アクティブにしておきます。ルートに `CVR Attachment` を追加し、**Attachment Type** で **Bone** を選びます。**Bone Type** には **Head** など、アクセサリーを取り付けるボーンを指定します。プロップをつかんでそのボーンの位置で放せるように、コライダーと `CVR Pickup Object` も追加します。最後にルートに `AccessoryToggle` コンポーネントを追加し、`accessories[]` にアクセサリーを割り当てます。

スポーンしたプロップをつかみ、対象のボーンの位置まで持っていくと取り付けられます。取り付けたプロップは、どのクライアントでもアバターに追従します。

### コードの要点 [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### ボタンを押したフレームの判定 [#why-the-press-is-detected-by-hand]

現行の CCK モジュールでは、ボタンの状態が変わるたびに `WasPressedThisFrame` と `WasReleasedThisFrame` がともに真を返します。そのまま使うと押したときと離したときの両方で反応し、1 回の操作で表示が 2 回切り替わります。このスクリプトは直前のフレームの状態を `_wasDown` に保持し、ボタンが押されていない状態から押された状態に変わったフレームだけ切り替えます。詳しい挙動は [CVR の入力に関する注意点](/wasm/api/cvr-input/#caveats-in-module-0086)で確認できます。

### スポーンしたプレイヤーの入力判定 [#why-only-the-spawner-reads-input]

各 VM の `CVRInput` に入るのは、そのクライアントのローカルプレイヤーの入力です。表示する側のクライアントでは、スプリントボタンの入力もそのプレイヤーの操作を表します。`Update` はオーナーコンテキストが `Self` でなければすぐに処理を終えるため、アクセサリーを切り替えられるのはプロップをスポーンしたプレイヤーだけです。

### メッセージの送信元の検証 [#why-verify-the-sender]

どのクライアントからも `MSG_SET_INDEX` を送信できるため、各クライアントのプロップは `Prop.GetCurrentProp().GetSpawner()` が返すプレイヤーからのメッセージだけを受け入れます。これにより、ほかのプレイヤーがアクセサリーの表示を変更するのを防ぎます。

### プロップの読み込み後の状態取得 [#why-viewers-ask-for-the-state]

途中参加したプレイヤーがプロップを読み込むのは直前の配信より後なので、そのメッセージは届いていません。そこで、表示する側のプロップのコピーが `Start` から `MSG_REQUEST` を送り、プロップをスポーンしたプレイヤーのクライアントは、リクエストを送ったプレイヤーだけに応答します。問い合わせが表示する側の VM から送られる時点で、その VM はすでに応答を受け取れる状態にあります。

## 実装時の注意点 [#tips-and-common-mistakes]

オーナーコンテキストは `Start` で一度だけ読み取り、その結果を使って入力を処理するかどうかを決めます。表示の更新が届かないと目につきやすく、再送に必要な通信量は少ないので、配信には `Reliable` を使います。`MSG_SET_INDEX` を受信するたびに送信元を検証し、インデックスが有効な範囲に収まるようにしてから使います。`activeIndex` の `[WasmSerialized]` によって、Inspector で選んだ初期表示のアクセサリーが実行時にも反映されます。`Cycle` は `[ExternallyVisible]` なので、プロップの `CVR Interactable` や UI ボタンからも呼び出せますが、切り替えが反映されるのはプロップをスポーンしたプレイヤーが呼び出した場合に限ります。

現行のゲームビルドでは、このスクリプトをアバターのルートに移すと、`SetActive` が例外をスローし、オーナーコンテキストの判定を通過できず、アバターを使用しているプレイヤーが送ったメッセージも破棄されるため、スクリプトはプロップに置きます。プロップの外にあるオブジェクトの切り替えも、スコープチェックで拒否されます。通信は `Cycle` とリクエストへの応答に絞り、`Update` のたびに送信することは避けます。`Debug.Log` は出力ごとにホスト呼び出しが発生するため、頻繁に実行する処理には置きません。

## バリデーターでの確認 [#validator]

[スクリプトバリデーター](../../validator.mdx)にスクリプトを貼り付け、コンテキストに **Prop** を選択します。スクリプトにワールド専用の呼び出しはありません。**Avatar** に切り替えると `GameObject.SetActive` が例外をスローすると表示されるので、スクリプトをプロップに置く必要があることも確認できます。

## 拡張例 [#extending-it]

名前付きの衣装を選べるようにするには、`int activeIndex` を、子オブジェクトのグループに対応する衣装番号に置き換えます。ジェスチャーで切り替える場合は、`CVRInput.GripLeft` と `CVRInput.GripRight` を読み取り、設定した組み合わせを検出したときに `Cycle` を呼び出します。アクセサリーごとに音を鳴らすなら、`Apply` で子オブジェクトにある `AudioSource` から単発で再生します。

## ソースコード全文 [#full-source]

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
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
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## 関連ページ [#related]

現行のゲームビルドで利用できるアバタースクリプトの呼び出しは[アバターコンテキストのサンプル](/wasm/examples/avatar/)、プロップの入力とオーナーの扱いは[プロップのスクリプティングガイド](/wasm/prop-scripting/)で確認できます。[サイコロ](/wasm/examples/prop/dice-roller/)では、状態をリクエストして同期する同じ方法を使っています。入力の読み書きの規則は [CVR の入力](../../api/cvr-input.md)、アクセスの仕組みは[権限](../../permissions.md)にまとまっています。
