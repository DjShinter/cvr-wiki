---
title: UdonChat の CVR WASM 移植例
description: UdonChat の主要なコントローラーとイベントハンドラーを CVR WASM に移植した例です。文字列で処理を振り分ける EventReceiver を、メソッドの直接呼び出しと明示的なネットワーク通信に置き換えます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "55636cfb8507"
---

UdonChat の基本機能である `InputField` からの入力の読み取り、チャットメッセージの配信、ログへの表示は、CVR WASM にそのまま移植できます。WASM ではスクリプト同士がメソッドを直接呼び出せるため、パッケージの UdonStringEvent イベントバス（`EventReceiver.SendEvent(name, payload)`）は、参照を介したメソッド呼び出しに置き換えます。CVR には標準のテキスト入力機能があるので、キー入力を追跡する 13 本のスクリプトからなるワールド内キーボードは移植する必要がありません。

## 移植状況 [#what-ports-and-what-doesnt]

| UdonChat のスクリプト | 移植状況 |
| --- | --- |
| `ChatController` | 移植済み（`ChatController.cs`） |
| `ChatEventHandler` | 移植済み（`ChatEventHandler.cs`）。イベントバスを介さず直接呼び出し |
| `UdonLogger` と `LoggerButtons` | より簡単なリングバッファーを使う `UdonChatLog.cs` として移植 |
| `EventEmitter` / `EventReceiver`（UdonStringEvent） | メソッドの直接呼び出しに置き換えたため削除 |
| `InWorldKeyboardManager` とキーボード用スクリプト 12 本 | 移植なし。標準のキーボードを使用 |
| `PlayerTracker`、`GenericButton*`、`KeyEventListener` | キーボードに特化した UI 処理のため移植なし |

## 移植版の実装 [#port-strategy]

### EventReceiver からメソッドの直接呼び出しへの移行 [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp ではビヘイビアーをまたいだ呼び出しに使える汎用の関数ポインターやデリゲートの API がないため、UdonChat は文字列で指定された名前に応じて処理を振り分けます。

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM では呼び出し先の参照を保持し、そこからメソッドを呼び出します。

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### ネットワーク通信 [#networking]

配信は `Networking.SendMessage` で明示的に行い、`loopback: true` を指定します。送信したクライアントも自分のメッセージを受け取ってログに表示します。メッセージの形式は `[byte tag, string text]` です。`BufferWriter.Write(string)` は null を示すフラグと長さの情報を文字列の前に付け、`BufferReader.Read(out string)` はそれらも読み取ります。投稿者名はペイロードからではなく、受信コールバックの `sender` 引数から取得するため、他人の名前で投稿することはできません。受信側でも本文を `maxMessageLength` 以下に切り詰めます。

### 禁止語フィルター [#bad-word-filter]

禁止語フィルターも引き継いでいます。送信側のクライアントで配信前に、よく使われるリート表記の置換文字（`1→i`、`3→e` など）を元の英字に戻し、本文を小文字に変換したうえで、`IndexOf(..., OrdinalIgnoreCase)` で禁止語を一語ずつチェックします。

## コンポーネントとイベントの設定 [#wiring]

1. ワールド空間の Canvas を作成し、その上に入力用の `InputField`、ログ表示用の `Text`、送信用の `Button` を配置します。
2. `InputField` の隣に `ChatController` を追加します。`input` に `InputField`、`receiver` に `ChatEventHandler`（手順 4）を割り当て、`badWords` の配列を Inspector で設定します。
3. 送信用ボタンの OnClick で `ChatController.OnSendClicked` を呼び出すように設定します。
4. 同じ親の下にある別のゲームオブジェクトに `ChatEventHandler` を追加し、`logger` フィールドに `UdonChatLog` を割り当てます。
5. `UdonChatLog` の `output` にログ表示用の `Text` を割り当てます。

## 動作確認 [#test-it]

チャットはワールドスクリプトです。ワールドをアップロードし、2 つのクライアントから同じインスタンスに参加します。一方でメッセージを入力して送信ボタンを押すと、両方のクライアントのログに送信者のユーザー名とともに表示されます。`badWords` に登録した語も入力し、相手側のクライアントに届かないことを確認します。

## ソースコード [#source]

移植版のソースコードは [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs)、[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs)、[`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs) の 3 ファイルです。
