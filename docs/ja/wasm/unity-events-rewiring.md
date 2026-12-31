---
title: UnityEvent からのスクリプトの呼び出し
description: ChilloutVR の WASM スクリプトのメソッドを UI の Button、Toggle、Slider、入力フィールド、CVR Interactable などの UnityEvent から呼び出す方法と、対応する引数の型、呼び出しても何も起きない場合の調べ方を解説します。
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "48e545845276"
---

ワールドやプロップでは、通常の Unity スクリプトと同じように、Inspector で UI の `Button`、`Toggle`、`Slider`、`Dropdown`、入力フィールド、CVR Interactable など、UnityEvent を持つコンポーネントからスクリプトのメソッドを呼び出すように設定できます。メソッドは `public` とし、`[ExternallyVisible]` 属性を付けます。引数はなし、または `int`、`float`、`string`、`bool`、`UnityEngine.Object` のいずれか 1 つです。アニメーションイベントから直接呼び出すことはできません（[呼び出し元](#where-the-call-can-come-from)を参照）。

## 設定手順 [#setting-it-up]

1. 引数なし、または対応する型のパラメーターを 1 つ取る `public` メソッドを記述し、`[ExternallyVisible]` を付けます。
2. `Button` などのイベントを持つコンポーネントを選択し、対象イベント（On Click）の下にある + を押します。
3. スクリプトの付いた GameObject をオブジェクト欄にドラッグし、関数の一覧からスクリプトとメソッドを選択します。パラメーターのあるメソッドでは、Dynamic の項目を選ぶとコンポーネントの値（スライダーの値、トグルの状態、テキスト）を受け取れます。固定値を入力する場合は Static の項目を選びます。
4. ビルドします。ビルド時に CCK が各呼び出しをスクリプトに接続し直し、Unity の Console に呼び出しごとに 1 行の `[RewireUnityEvents]` ログを記録します。

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## 必須属性 `[ExternallyVisible]` [#externallyvisible-is-required]

ゲームはメソッドを名前で呼び出します。この方法で検索できるのは `[ExternallyVisible]` の付いたメソッドだけです。属性を付けなくても Inspector にはメソッドが表示され、ビルドも成功しますが、実行時に呼び出しても何も起きず、エラーも出ません。非公開メソッドにも属性は使えますが、Unity の関数一覧には公開メソッドしか表示されないので、`public` にします。

この方法で呼び出すメソッドには、それぞれ異なる名前を付けます。モジュールが認識するのは同じ名前のメソッドのうち、クラスで最初に宣言された 1 つだけです。他のオーバーロードは呼び出されず、オーバーロードされた名前を動的な値で呼び出すように設定すると、ビルドに失敗することがあります。

ゲームが自動で呼び出すメソッドに属性は不要です。`Update` や `OnPlayerJoined` などの Unity イベントやゲームイベント、`Networking.OnReceiveMessage` を購読するメソッド、スクリプト同士の呼び出しも対象外です。

## 引数の型 [#argument-types]

| パラメーターの型 | Inspector で設定する固定値 | イベントから渡される動的な値 |
| --- | --- | --- |
| なし | 対応 | 対象外 |
| `int` | 対応 | 対応。例は `Dropdown.onValueChanged` |
| `float` | 対応 | 対応。例は `Slider.onValueChanged` |
| `string` | 対応（空文字列を除く） | 対応（空文字列を除く） |
| `bool` | 対応 | 対応。例は `Toggle.onValueChanged` |
| `UnityEngine.Object` または `GameObject`、`Transform`、`Material` などの派生クラス | 対応（None を除く） | 対応（None を除く） |
| その他（`ScrollRect.onValueChanged` から渡される `Vector2` など） | Unity の関数一覧に表示されません | 非対応 |

実行時に呼び出しが失敗するケースが 3 つあり、いずれもゲームログにエラーが記録され、メソッドは呼び出されません。固定値に空文字列を指定した場合や、入力フィールドの文字を消して空文字列が渡された場合は `ArgumentNullException` が発生します。オブジェクトの引数が None の場合は `NullReferenceException` が発生します。動的な値が非対応の型の場合はビルド時に引数が除去されるため、ゲームが引数なしでメソッドを呼ぼうとし、実行前に `IndexOutOfRangeException` が発生します。このようなイベントでは引数なしのメソッドを使い、コンポーネントから直接値を読み取ります。

独自のメソッドを呼び出すほか、UnityEvent ではスクリプトの `enabled` チェックボックスを切り替えて有効化や無効化ができます。ゲーム内で機能しない継承元のメソッド `SendMessage`、`SendMessageUpwards`、`BroadcastMessage`、`CancelInvoke`、`StopCoroutine`、`StopAllCoroutines` の呼び出しは、ビルド時に無効化されます。

## 呼び出し元 [#where-the-call-can-come-from]

| 呼び出し元 | 接続方法 |
| --- | --- |
| ワールドとプロップの UI コンポーネント（`Button`、`Toggle`、`Slider`、`Scrollbar`、`Dropdown`、入力フィールド） | 上記の手順で Inspector のイベントを設定します。アバターでは使用できません。ゲームがアバターの読み込み時にすべての UI オブジェクトを除去するためです。 |
| ワールドとプロップの CVR Interactable | Method Call を実行するアクションを追加し、そのイベントにメソッドを割り当てます。 |
| ワールドとプロップのアニメーションイベント | 直接呼び出すことはできません。コンテンツの読み込み時にゲームは限られた CVR コンポーネントの関数以外を呼び出すアニメーションイベントをすべて除去するため、独自メソッドを指定したイベントは届きません。CVR Interactable のカスタムトリガーを経由します。アニメーションイベントの関数名を `CustomTrigger` にし、`Animator` と同じ GameObject に CVR Interactable を追加します。On Custom Trigger アクションの Method Call でメソッドを呼び出すように設定します。 |
| コンテンツ内のその他のコンポーネント | 該当するコンテンツの種類でゲームが保持するコンポーネントの UnityEvent を利用できます。[許可対象のコンポーネント](/cck/allowed-components)で、コンテンツの種類ごとに保持されるコンポーネントとイベント呼び出しを確認できます。 |

## メソッドを実行するクライアント [#which-client-runs-the-method]

UnityEvent は発火したクライアントで実行され、他のクライアントには送信されません。UI のクリックでは、クリックしたプレイヤーのクライアントだけでメソッドが実行されます。全員に結果を反映するには、ネットワークメッセージを送信して各クライアントで反応する処理を実装します。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` にすると送信側のクライアント上の複製にもメッセージが届くため、クリックしたプレイヤーも同じ処理を通じてベルの音を聞けます。メッセージの容量と送信頻度の制限は[ネットワーク通信](networking.md)を参照してください。

逆にスクリプトに `UnityEvent` フィールドを用意し、コードからイベントを発火させる方法は [UnityEvent フィールド](serialization.md#unityevent-fields)で説明しています。現行の CCK では、そのリスナーは実行されません。

## 呼び出しても何も起きない場合はどう対処しますか？ [#when-the-call-does-nothing]

ビルド後に Unity の Console を、クリック後にゲームログを確認します。ビルド時には付け替えた呼び出しごとに、`[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` や `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger` のようなログが 1 行出ます。

| 確認できる症状 | 原因と対処 |
| --- | --- |
| 対象の呼び出しに `[RewireUnityEvents]` のログがない | イベントの呼び出し先がこのコンテンツのスクリプトになっていないか、呼び出し先が失われています。イベントのオブジェクト欄を確認します。 |
| ログは出ているが、ゲームログには何もない | メソッドに `[ExternallyVisible]` がないか、設定後に名前が変更されています（Unity では呼び出し先が Missing と表示されます）。属性を追加するか、メソッドを選択し直します。 |
| `-> no-op (disabled)` | `SendMessage` など、無効化された継承元のメソッドがイベントに設定されています。 |
| パラメーター付きのメソッドで `(event-defined, fallback) -> TriggerScriptEvent` | イベントが渡す値の型に対応していません。ゲームログに `IndexOutOfRangeException` が出るはずです。 |
| `Unhandled argument mode` の警告 | CCK が付け替えに対応していない引数モードで呼び出そうとしています。対応する型で設定し直します。 |
| ゲームログに `ArgumentNullException` または `NullReferenceException` が出る | 空文字列、または None のオブジェクトが渡されています。 |
| `... threw ..., dispatching to the wasm module to handle.` | メソッドは実行されましたが、内部の呼び出しが拒否されました（[スクリプトからアクセスできるもの](permissions.md)を参照）。 |
| クリックしたプレイヤーには反映されるが、他のプレイヤーには反映されない | UI イベントの仕様どおりの動作です。上記の例のようにネットワークメッセージを送信します。 |

メソッドの最初の行に識別用のタグを付けた `Debug.Log` を追加すると、メソッドが実行されたかどうかをゲームログで確認できます。

## 関連ページ [#related]

[イベント](events.md)にはゲームが名前で呼び出すイベントの一覧があり、[WASM スクリプトの作成](authoring.md)ではスクリプトクラスの規則を、[コンパイルエラーとデバッグ](errors-and-debugging.md)ではゲームログの保存先を確認できます。
