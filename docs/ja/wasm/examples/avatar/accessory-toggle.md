---
title: "アバター用アクセサリーの切り替え"
description: "現行のゲームビルドでアバターのアクセサリーを切り替える 2 つの方法。スクリプト不要の Advanced Settings のトグルと、スクリプトを実行するクライアント間で表示を同期する装着型プロップを紹介します。"
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

このサンプルでは、アバターの帽子、眼鏡、しっぽなどのアクセサリーの表示を切り替えます。現行のゲームビルドではアバター本体に置いたスクリプトから表示を切り替えられないため、実際に動作する 2 つの方法を紹介します。 1 つはコードを書かずにアバターの Advanced Settings にトグルを追加する方法です。もう 1 つはアバターにプロップを装着し、そのスクリプトでダッシュボタンを押すたびにアクセサリーを切り替え、スクリプトを実行するクライアント間で表示を同期する方法です。

## アバター上でのスクリプトの制約 [#why-the-script-is-not-on-the-avatar]

現行のゲームビルドでは、アバタースクリプトからアクセサリーを切り替える際に 3 つの制約があります。どれか 1 つでも該当すると実装できません。

まず、アバタースクリプトから Unity のオブジェクトを読み書きする呼び出しは、同じアバター内の子オブジェクトに対してもすべて失敗します。`GameObject.SetActive`、`Renderer.enabled`、`transform` はいずれも例外が発生します。例外メッセージには理由が表示され、例えば書き込み時は `requires Self scope, the target object is ExternalContent.`、読み取り時は `requires Any owner context, this script runs as None.` となります。

次に、`WasmUtils.GetOwnerContext()` はすべてのクライアントで `None` を返すため、アバターを使用しているプレイヤーと表示する側のプレイヤーを区別できません。`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` を比較する方法なら判定できます。

最後に、アバターを使用しているプレイヤーのクライアントと、ほかのクライアント上にあるアバターのコピーとの間では、どちらの方向にもネットワークメッセージが届きません。表示する側のクライアント同士なら通信できますが、本来アクセサリーを選択するはずのプレイヤーとは通信できません。

アバタースクリプトから現在利用できる呼び出しは、[アバターコンテキストのサンプル](index.md#what-runs-on-an-avatar-today)で確認できます。

## Advanced Settings のトグルによる切り替え（スクリプト不要） [#without-a-script-advanced-settings-toggle]

オブジェクトの表示を切り替えるだけなら、この方法を使います。アクセサリーの数に関係なく使え、コードも不要で、ゲームのデフォルトブランチでも動作します。

1. アバターのルートを選択し、`CVR Avatar` コンポーネントを開きます。
2. Advanced Settings を展開し、項目を追加します。種類を Toggle に設定し、`Hat` などの名前を付けます。初期状態で帽子を非表示にする場合は Default Value をオフのままにします。
3. Autogeneration Options の GameObject Targets に帽子を追加します。
4. アクセサリーごとに同じ操作を繰り返し、Create Controller を押します。CCK が Animator のレイヤーとパラメーターを書き込みます。

ゲーム内では、Quick Menu のアバターの Advanced Settings にトグルが表示されます。ゲームがパラメーターを同期するため、途中参加したプレイヤーも含め、表示する側のすべてのプレイヤーに同じ状態が見えます。一度に表示するアクセサリーを 1 つに限定したい場合は、アクセサリーごとに選択肢を用意した Dropdown を使います。

## スクリプトを使った装着型アクセサリープロップ [#with-a-script-a-wearable-accessory-prop]

ボタンで順に切り替える、タイマーを使う、ほかのプレイヤーの行動に反応するなど、処理を組み込みたい場合はスクリプトを使います。プロップではアバターで使えない機能が利用できます。`WasmUtils.GetOwnerContext()` はプロップをスポーンしたプレイヤーのクライアントで `Self`、それ以外で `Other` を返します。`SetActive` はすべてのクライアントで同じプロップ内の子オブジェクトに対して動作し、スポーンした同一のプロップのコピー同士でメッセージを受信できます。

選択したアクセサリーが見えるのは、コンテンツフィルターの Scripts でプロップのスクリプトの実行を許可しているプレイヤーだけです。既定のフィルターでは、スポーンしたプレイヤー本人とそのフレンドが該当します。それ以外のプレイヤーにはスクリプトのコピーがなく、作成時のまますべてのアクセサリーが非アクティブになったプロップが見えます。フレンド以外にもアクセサリーを表示する必要がある場合は、前節の Advanced Settings のトグルを使います。

### シーンの設定（プロップ） [#scene-setup-prop]

1. プロップのルートとなる空の GameObject を作成し、`CVR Spawnable` コンポーネントを追加します。
2. アクセサリーを子オブジェクトとして配置し、非アクティブにしておきます。スクリプトが選択中のアクセサリーをアクティブにします。
3. ルートに `CVR Attachment` を追加します。Attachment Type を Bone、Bone Type を Head（またはアクセサリーを取り付けるボーン）に設定し、Max Attachment Distance を小さく設定します。対象のボーンの近くに持っていったときだけ取り付けられるようになります。
4. プロップをつかめるように、ルートにコライダーと `CVR Pickup Object` を追加します。
5. `CVR Interactable` を追加し、`OnPickupDrop` トリガーに Method Call 操作で `CVRAttachment.Attach` を呼び出すアクションを設定します。`OnPickupGrab` には `CVRAttachment.DeAttach` を呼び出すアクションを設定します。フィールドの詳細は [CVR Attachment](/cck/components/cvr-attachment) で確認できます。
6. ルートに `AccessoryToggle` コンポーネントを追加し、アクセサリーを `Accessories` にドラッグします。`Active Index` でスポーン時に表示するアクセサリーを指定します。`-1` なら何も表示しません。

プロップをスポーンしたらつかみ、頭の位置に持っていって手を離します。以降はすべてのクライアントでアバターに追従します。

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

`CVRInput.GetButtonDown` は、Unity の `Input.GetButtonDown` のように押したフレームだけでなく、ボタンを押している間ずっと true になります。現行の CCK モジュールでは `CVRInput.WasPressedThisFrame` と `WasReleasedThisFrame` はどちらもボタンの状態が変化するたびに true を返し、押したときと離したときの両方で反応します。そのため、一度ボタンを押して離すだけでアクセサリーが 2 回切り替わります。このスクリプトは前のフレームの状態を `_wasDown` に保存し、ボタンを押したフレームだけで切り替えます。`CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` でも、フィールドを使わずに同じ判定ができます。詳細は [CVR Input の注意点](/wasm/api/cvr-input/#caveats-in-module-0086)で確認できます。

### スポーンしたプレイヤーに限定した入力判定 [#why-only-the-spawner-reads-input]

`CVRInput` が保持するのは常にローカルプレイヤーの入力です。表示する側のクライアントでダッシュボタンを押した場合、そのプレイヤーの入力になります。`Update` はプロップをスポーンしたプレイヤーのクライアント以外では早期に処理を終了するため、アクセサリーの操作はスポーンしたプレイヤーに限定されます。

### メッセージの送信元の検証 [#why-verify-the-sender]

どのクライアントからでも `MSG_SET_INDEX` を送信できます。各コピーは `Prop.GetCurrentProp().GetSpawner()` が返すプレイヤーからのメッセージだけを受け付けるため、ほかのプレイヤーがアクセサリーを変更することはできません。

### プロップの読み込み後の状態取得 [#why-viewers-ask-for-the-state]

途中参加したプレイヤーは最後の配信より後にプロップを読み込むため、現在の状態を受信していません。そこで、受信の準備ができるタイミングを送信側で推測する代わりに、表示する側のコピーが `Start` でスポーンしたプレイヤーへ `MSG_REQUEST` を送り、スポーンしたプレイヤーは問い合わせた相手にだけ返答します。問い合わせは表示する側のコピー自身が送信するため、そのコピーが動作を開始し、返答を受信できる状態になってから届きます。

## 動作確認 [#test-it]

現行のゲームビルドでは Build & Test でプロップをスポーンできません（ChilloutVR に "Loading local test prop" と表示されるものの、何も出現しません）。プロップをアップロードします。ダッシュボタンでアクセサリーが切り替わるかは、 1 つのクライアントでスポーンして装着するだけで確認できます。同期を確認するには、 2 つ目のクライアント（別のプレイヤーまたは別アカウント）で同じインスタンスに入り、 1 つ目のクライアントでプロップをスポーンして装着します。 2 人目のプレイヤーのクライアントでスクリプトが実行されるには、スポーンしたプレイヤーのフレンドであるか、プロップの Scripts フィルターを Show に設定している必要があります。

1. プロップをスポーンしたプレイヤーのクライアントでダッシュボタンを押します。両方のクライアントでアクセサリーが切り替わります。
2. 2 つ目のクライアントでダッシュボタンを押します。スポーンしたプレイヤーの入力だけが有効なため、何も変わりません。
3. 2 つ目のクライアントでインスタンスから退出し、再参加します。現在のアクセサリーを問い合わせ、対応するアクセサリーが表示されます。

何も起きない場合はゲームログを開き（[ゲームログ](/logs/)を参照）、スクリプトの例外が記録されていないか確認します。

## 実装時の注意点 [#tips-and-common-mistakes]

`Start` でオーナーコンテキストを一度読み取り、その結果に応じて入力を処理します。アクセサリーの表示更新が失われると目につきやすく、再送の負荷も小さいため、`Reliable` で送信します。`MSG_SET_INDEX` を受信するたびに送信元を検証し、インデックスを使用する前に範囲内に収めます。`activeIndex` に付けた `[WasmSerialized]` 属性により、Inspector で選択した初期アクセサリーがゲーム内に反映されます。`Cycle` には `[ExternallyVisible]` が付いているため、プロップの `CVR Interactable` や UI ボタンからも呼び出せます。ただし、有効なのはスポーンしたプレイヤーからの呼び出しだけです。

現行のゲームビルドでこのスクリプトをアバターのルートに移してはいけません。`SetActive` で例外が発生し、オーナーの判定条件を満たすこともなく、アバターを使用しているプレイヤーからのメッセージも誰にも届きません。プロップスクリプトが変更できるのは同じプロップ内のオブジェクトだけなので、プロップの外にあるオブジェクトの表示を切り替えることもできません。送信頻度は低く保ちます（このスクリプトは `Cycle` と問い合わせへの応答時だけ送信し、`Update` のたびには送信しません）。また、毎フレーム実行する処理には `Debug.Log` を入れないようにします。

## バリデーターでの確認 [#validator]

スクリプトを[バリデーター](../../validator.mdx)に貼り付け、Prop コンテキストを選択します。このスクリプトにワールド専用の機能は含まれていません。Avatar コンテキストに切り替えると、バリデーターは `GameObject.SetActive` で例外が発生することを示します。これがプロップにスクリプトを配置する理由です。

## 拡張例 [#extending-it]

名前の付いた衣装を切り替えるには、`int activeIndex` を子オブジェクトのグループに対応する衣装番号に置き換えます。ジェスチャーで切り替える場合は `CVRInput.GripLeft` と `CVRInput.GripRight` を読み取り、任意の組み合わせで `Cycle` を呼び出します。アクセサリーごとに効果音を鳴らすには、`Apply` で子オブジェクトの `AudioSource` をワンショットで再生します。

## ソースコード全文 [#full-source]

このスクリプトはプロップ用です。[/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs) からもダウンロードできます。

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

[アバターコンテキストのサンプル](/wasm/examples/avatar/)では現在アバタースクリプトから呼び出せる機能を、[プロップスクリプトの実装ガイド](/wasm/prop-scripting/)ではプロップの入力とオーナーについて説明しています。[サイコロ](/wasm/examples/prop/dice-roller/)でも同じ問い合わせ方式の同期を使っています。入力の読み書きについては [CVR Input](../../api/cvr-input.md)、アクセス制御については[権限とアクセス制御](../../permissions.md)を参照します。
