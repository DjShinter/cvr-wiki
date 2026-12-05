---
title: "アバター：アクセサリーの切り替え"
description: "現行のゲームビルドでアバターのアクセサリーを切り替える方法を２つ紹介します。スクリプト不要の Advanced Settings のトグルと、表示を全員で同期する装着型プロップです。"
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

現行のゲームビルドでは、アバター上のスクリプトからオブジェクトの表示を切り替えられません。このサンプルでは、今使える２つの方法を紹介します。コードを書かずに設定する場合は、`CVR Avatar` コンポーネントの Advanced Settings のトグルでアクセサリーの表示を切り替えます。状態はゲームが同期します。スクリプトを使う場合は、アクセサリーをアバターに取り付けるプロップにまとめます。プロップをスポーンしたプレイヤーがスプリントボタンで順番に切り替えると、その選択が `Reliable` で配信されます。後からプロップを読み込んだクライアントは、スポーンしたプレイヤーに現在の状態を問い合わせます。

## アバター上にスクリプトを置かない理由

現行のゲームビルドでは、アバタースクリプトからアクセサリーを切り替えるうえで、次の３点がそれぞれ障害になります。

まず、アバターのルートにはオーナーコンテキストが割り当てられないため、アクセスチェックを行うメンバーはすべて `WasmAccessDeniedException` をスローします。`GameObject.SetActive`、`Renderer.enabled`、`transform` はいずれもチェックの対象です。このため、スクリプトはアバター自身の子オブジェクトも変更できません。

次に、`WasmUtils.GetOwnerContext()` はどのクライアントでも `None` を返すため、装着者とほかのプレイヤーを区別できません。`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` はどちらもアクセスチェックを行わないので、この２つを比較すれば装着者を判別できます。

最後に、装着者からのメッセージは、ほかのクライアントにある同じアバターのコピーには届きません。各 VM のネットワーク ID はルートオブジェクトの名前から決まります。ほかのクライアントでは、あなたのアバターはあなたのユーザー ID が名前になっているプレイヤーオブジェクトの下にあります。自分のクライアントでは `_PLAYERLOCAL` の下にあるため、ほかのクライアントとは別の ID になります。装着者が送るメッセージのバッチにはその ID が付くので、ほかのクライアントでは破棄されるか、受信側のプレイヤー自身のアバターにスクリプトがあれば、そちらに届きます。装着者以外のクライアントではコピーの ID が共通なので、互いに通信できます。

アバターで実行できる呼び出しは、[アバターコンテキストのサンプル](index.md#current-state-on-402-preview3-wasm44)にまとまっています。

## スクリプトを使わない方法：Advanced Settings のトグル

表示と非表示を切り替えるだけなら、この方法を使ってください。アクセサリーの数にかかわらず、コードを書かずに設定できます。

アバターのルートを選択し、`CVR Avatar` コンポーネントを開いてください。**Advanced Settings** を展開してエントリーを追加し、種類を **Toggle** に設定して、`Hat` などの名前を付けてください。帽子を最初は非表示にする場合は、**Default Value** をオフのままにしてください。**Autogeneration Options** の **GameObject Targets** に帽子を追加してください。アクセサリーごとに同じ設定を行い、**Create Controller** を押して、CCK で Animator のレイヤーとパラメーターを作成してください。

ゲーム内では、Quick Menu にあるアバターの Advanced Settings にトグルが表示されます。ゲームがパラメーターを同期するので、途中参加のプレイヤーにも同じ状態が表示されます。一度に１つのアクセサリーだけを表示したい場合は、**Dropdown** のエントリーを使い、アクセサリーごとに選択肢を１つ用意してください。

## スクリプトを使う方法：装着型アクセサリープロップ

ボタンやタイマーで順番に切り替えたり、ほかのプレイヤーの動きに反応させたりする場合は、スクリプトを使います。プロップのオーナーコンテキストは、スポーンしたプレイヤーのクライアントでは `Self`、ほかのクライアントでは `Other` です。プロップ自身の子オブジェクトに対する `SetActive` はどのクライアントでも使え、プロップのコピーはすべて同じネットワーク ID を共有します。

### シーンの設定（プロップの階層）

空のルートオブジェクトを作成して `CVR Spawnable` コンポーネントを追加し、帽子、眼鏡、しっぽなどのアクセサリーを子として配置してください。表示するアクセサリーはスクリプトがインデックスに応じて有効にするため、アップロード時はすべて無効にしておいてください。ルートに `CVR Attachment` を追加し、**Attachment Type** を Bone に、**Bone Type** を Head（またはアクセサリーを取り付けるボーン）に設定してください。プロップをつかんでボーンに取り付けられるように、コライダーと `CVR Pickup Object` も追加してください。最後に、ルートに `AccessoryToggle` コンポーネントを追加し、`accessories[]` に各アクセサリーを登録してください。

プロップをスポーンしたら、つかんで対象のボーンの位置まで持っていき、取り付けてください。取り付け後は、どのクライアントでもプロップがアバターに追従します。

### コードの要点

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

### ボタンを押した瞬間を自前で判定する理由

現行の CCK モジュールでは、ボタンの状態が変わるたびに `WasPressedThisFrame` と `WasReleasedThisFrame` がどちらも真を返します。押したときと離したときの両方で反応するため、１回押すだけでアクセサリーが２つ先まで進んでしまいます。そこで、スクリプトは前のフレームの状態を `_wasDown` に記録し、ボタンを押したフレームだけ処理します。詳しくは [CVR の入力に関する注意点](/wasm/api/cvr-input/#caveats-in-module-0086)を参照してください。

### スポーンしたプレイヤーだけが入力を処理する理由

どの VM でも、`CVRInput` に入るのはそのクライアントのユーザーの入力です。ほかのプレイヤーのクライアントでは、そのプレイヤーがスプリントボタンを押したことを表します。`Update` はオーナーコンテキストが `Self` でなければすぐに処理を終えます。この条件を満たすのはスポーンしたプレイヤーのクライアントだけなので、アクセサリーを操作できるのはあなた自身です。

### 送信元を検証する理由

`MSG_SET_INDEX` はどのクライアントからも送信できます。各クライアントのプロップは `Prop.GetCurrentProp().GetSpawner()` が返すプレイヤーからのメッセージだけを受け入れるため、ほかのプレイヤーがあなたのアクセサリーを変更することはできません。

### ほかのクライアントが状態を問い合わせる理由

途中参加のプレイヤーは、前回の配信が終わってからプロップを読み込むため、そのメッセージを受け取っていません。そこで、読み込みを終えた側のプロップが `Start` から `MSG_REQUEST` を送り、スポーンしたプレイヤーはその送信元にだけ応答します。リクエストが出るのは受信側自身の VM が動き始めてからなので、その VM が応答を受け取れる段階で問い合わせが届きます。

## ヒントとよくある間違い

オーナーコンテキストは `Start` で一度だけ読み取り、それを基に入力を処理するか決めてください。見た目の更新が欠けると気づきやすく、再送にかかる通信量も少ないので、送信には `Reliable` を使ってください。`MSG_SET_INDEX` は毎回送信元を検証し、インデックスを有効な範囲に収めてから使ってください。`activeIndex` に `[WasmSerialized]` を付けると、Inspector で選んだ初期アクセサリーが実行時に反映されます。`Cycle` には `[ExternallyVisible]` が付いているので、プロップ上の `CVR Interactable` や UI ボタンからも呼び出せます。ただし、反映されるのはスポーンしたプレイヤーからの呼び出しだけです。

現行のゲームビルドでは、このスクリプトをアバターのルートに移さないでください。`SetActive` が例外をスローし、オーナーのチェックを通過せず、装着者からのメッセージも破棄されます。プロップの外にあるオブジェクトの切り替えも、スコープチェックで拒否されます。送信は必要なときだけにしてください。このスクリプトは `Cycle` とリクエストへの応答でだけ送信し、毎回の `Update` では送りません。`Debug.Log` は１回の出力ごとにホストを呼び出すため、頻繁に通る処理には置かないでください。

## バリデーター

[バリデーター](../../validator.mdx)にスクリプトを貼り付け、コンテキストに **Prop** を選んでください。このスクリプトにワールド専用の呼び出しはありません。**Avatar** コンテキストに切り替えると、`GameObject.SetActive` が例外をスローすると指摘されます。このため、スクリプトはプロップに置きます。

## 応用

名前付きの衣装を扱うには、`int activeIndex` を、子オブジェクトのグループに対応する衣装番号に置き換えてください。ジェスチャーで切り替えるには、`CVRInput.GripLeft` と `CVRInput.GripRight` を読み取り、選んだ組み合わせで `Cycle` を呼び出してください。アクセサリーごとに音を鳴らすには、`Apply` で子オブジェクトの `AudioSource` を使って音を１回再生してください。

## ソースコード全文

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

## 関連ページ

[アバターコンテキストのサンプル](/wasm/examples/avatar/)では、現行のアバタースクリプトで使える呼び出しをまとめています。[プロップのスクリプティングガイド](/wasm/prop-scripting/)では、プロップでの入力とオーナーの扱いを説明しています。[サイコロ](/wasm/examples/prop/dice-roller/)も同じリクエスト方式で同期します。入力の読み書きの規則は [CVR の入力](../../api/cvr-input.md)、アクセスの仕組みは[権限](../../permissions.md)を参照してください。
