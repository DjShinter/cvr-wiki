---
title: UdonChat の移植
description: UdonChat の中心となるコントローラーとイベントハンドラーを CVR WASM に移植し、文字列で処理を振り分ける EventReceiver を、直接のメソッド呼び出しと明示的なネットワーク通信に置き換えます。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

`InputField` から入力を読み取り、チャットメッセージを配信してログに表示するという UdonChat の基本機能は、そのまま CVR WASM に移植できます。WASM スクリプト同士は互いのメソッドを直接呼び出せるため、移植版では UdonStringEvent のイベントバス（`EventReceiver.SendEvent(name, payload)`）を、参照を使ったメソッド呼び出しに置き換えます。CVR には標準のテキスト入力があるため、キー入力を追跡する１３本のスクリプトから成るワールド内キーボードは移植していません。

## 移植状況

| UdonChat のスクリプト | 移植状況 |
| --- | --- |
| `ChatController` | 移植済み（`ChatController.cs`） |
| `ChatEventHandler` | 移植済み（`ChatEventHandler.cs`）。イベントバスを介さず直接呼び出し |
| `UdonLogger` と `LoggerButtons` | よりシンプルなリングバッファーを使う `UdonChatLog.cs` として移植 |
| `EventEmitter` ／ `EventReceiver`（UdonStringEvent） | イベントバスを直接呼び出しに置き換えたため削除 |
| `InWorldKeyboardManager` とキーボード用スクリプト１２本 | 移植なし。標準のキーボードを使用 |
| `PlayerTracker`、`GenericButton*`、`KeyEventListener` | キーボード専用の UI 処理のため移植なし |

## 移植方法

### EventReceiver の文字列による振り分けを直接呼び出しに変更

UdonSharp には、ビヘイビアー間の呼び出しに使える汎用の関数ポインターやデリゲートの API がありません。そのため、UdonChat は名前を表す文字列で処理を振り分けます。

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM では参照を持ち、その参照を使ってメソッドを呼び出します。

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### ネットワーク通信

配信には `loopback: true` を指定した `Networking.SendMessage` を使います。送信側も自分のメッセージを受信し、ログに表示します。メッセージは `[byte tag, string text]` の形式で、１バイトのタグとテキスト文字列を運びます。`BufferWriter.Write(string)` が null を示すフラグと文字列の長さを先頭に付け、`BufferReader.Read(out string)` がそれらを読み取ります。投稿者名は受信コールバックの `sender` 引数から取得するため、ほかのプレイヤーの名前をかたって投稿できません。受信側でもテキストを `maxMessageLength` までに切り詰めます。

### 禁止語フィルター

禁止語フィルターも移植しています。よくある文字の置き換え（`1→i`、`3→e` など）を元の文字に戻し、テキストを小文字に変換してから、`IndexOf(..., OrdinalIgnoreCase)` で禁止語を一つずつ探します。この処理はすべて配信前に送信側のクライアントで行います。

## コンポーネントとイベントの設定

1. Canvas を作り、ワールド空間に配置する入力用の `InputField`、ログ表示用の `Text`、送信用の `Button` を用意してください。
2. `InputField` のそばに `ChatController` を追加してください。`input` に `InputField`、`receiver` に手順４の `ChatEventHandler` を割り当て、`badWords` の配列を Inspector で設定してください。
3. 送信ボタンの OnClick に `ChatController.OnSendClicked` を設定してください。
4. 同じ階層の別の GameObject に `ChatEventHandler` を置き、その `logger` フィールドに `UdonChatLog` を割り当ててください。
5. `UdonChatLog` の `output` にログ表示用の `Text` を割り当ててください。

## ソースコード

移植版は [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs)、[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs)、[`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs) にあります。
