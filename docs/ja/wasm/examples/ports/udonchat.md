---
title: UdonChat の CVR WASM 移植例
description: UdonChat の主要なコントローラーとイベントハンドラーの移植例です。文字列で処理を振り分ける EventReceiver の役割を、メソッドの直接呼び出しと明示的なネットワーク通信で実現します。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

`InputField` から文字列を読み取り、チャットメッセージとして配信してログに表示する一連の処理は、そのまま CVR WASM に移植できます。WASM ではスクリプト同士がメソッドを直接呼び出せるため、移植版では UdonStringEvent のイベントバス（`EventReceiver.SendEvent(name, payload)`）を参照経由のメソッド呼び出しに置き換えています。ワールド内キーボードは 13 本のスクリプトでキー入力を追跡しますが、CVR に標準のテキスト入力機能があるため、移植する必要はありません。

## 移植状況 [#what-ports-and-what-doesnt]

| UdonChat のスクリプト | 移植状況 |
| --- | --- |
| `ChatController` | 移植済み（`ChatController.cs`） |
| `ChatEventHandler` | 移植済み（`ChatEventHandler.cs`）。イベントバスを介さず直接呼び出し |
| `UdonLogger` と `LoggerButtons` | よりシンプルなリングバッファーを使う `UdonChatLog.cs` として移植 |
| `EventEmitter` ／ `EventReceiver`（UdonStringEvent） | イベントバスを直接呼び出しに置き換えたため削除 |
| `InWorldKeyboardManager` とキーボード用スクリプト１２本 | 移植なし。標準のキーボードを使用 |
| `PlayerTracker`、`GenericButton*`、`KeyEventListener` | キーボード専用の UI 処理のため移植なし |

## 移植版の実装 [#port-strategy]

### EventReceiver からメソッドの直接呼び出しへの移行 [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp にはビヘイビアー間の呼び出しに使える汎用の関数ポインターやデリゲートの API がないため、UdonChat は文字列で渡された名前に応じて処理を振り分けます。

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM 版では呼び出し先の参照を保持しておき、その参照からメソッドを直接呼び出します。

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### ネットワーク通信 [#networking]

配信時は `loopback: true` を指定して `Networking.SendMessage` を呼び出します。これにより送信側のクライアントにもメッセージが届き、ログに表示されます。メッセージの形式は `[byte tag, string text]` で、1 バイトのタグの後に本文が続きます。文字列を書き込む `BufferWriter.Write(string)` は、文字列データの前に null を示すフラグと長さを付けます。受信側の `BufferReader.Read(out string)` はそれらも読み取ります。投稿者名はペイロードに含めず、受信コールバックの `sender` 引数から取得するため、ほかのプレイヤーの名前では投稿できません。受信側でも本文を `maxMessageLength` 以下に切り詰めます。

### 禁止語フィルター [#bad-word-filter]

移植版にも禁止語フィルターがあります。送信側のクライアントでは、配信前に数字などで代用された文字を元の英字に戻し（`1→i`、`3→e` など）、本文を小文字に変換してから、`IndexOf(..., OrdinalIgnoreCase)` で禁止語が含まれていないか一語ずつ調べます。

## コンポーネントとイベントの設定 [#wiring]

1. ワールド空間に Canvas を作成し、入力用の `InputField`、ログ表示用の `Text`、送信用の `Button` を配置します。
2. `InputField` の近くに `ChatController` を追加し、`input` に `InputField`、`receiver` に手順 4 の `ChatEventHandler` を割り当てます。`badWords` の配列は Inspector で設定します。
3. 送信用ボタンの OnClick で `ChatController.OnSendClicked` を呼び出すように設定します。
4. 同じ親の下にある別のゲームオブジェクトに `ChatEventHandler` を追加し、`logger` フィールドに `UdonChatLog` を割り当てます。
5. `UdonChatLog` の `output` には、ログの表示先となる `Text` を割り当てます。

## ソースコード [#source]

移植版のソースは [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs)、[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs)、[`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs) の 3 ファイルです。
