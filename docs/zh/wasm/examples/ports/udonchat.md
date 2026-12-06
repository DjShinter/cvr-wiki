---
title: UdonChat 移植版
description: UdonChat 的聊天控制器和事件处理器已移植到 CVR WASM，原先由 EventReceiver 按字符串分发事件的逻辑改为直接调用方法和显式收发网络消息。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChat 的核心流程可直接移植到 CVR WASM，即从 `InputField` 读取文本、广播消息，再将收到的消息显示在聊天记录中。由于 WASM 脚本之间可以直接调用方法，移植版只需持有对象引用并调用对应的方法，省去了原版的 UdonStringEvent 事件总线（`EventReceiver.SendEvent(name, payload)`）。CVR 自带文本输入，因此无需移植世界内键盘子系统及其用于追踪按键的 13 个脚本。

## 脚本移植对照 [#what-ports-and-what-doesnt]

| 原版脚本 | 移植情况 |
| --- | --- |
| `ChatController` | 对应移植文件为 `ChatController.cs` |
| `ChatEventHandler` | 移植到 `ChatEventHandler.cs`，由脚本直接调用，无需事件总线 |
| `UdonLogger` 和 `LoggerButtons` | 整合到 `UdonChatLog.cs`，改用更简单的环形缓冲区 |
| `EventEmitter` 和 `EventReceiver`（UdonStringEvent） | 移植版采用直接调用，因此移除了事件总线 |
| `InWorldKeyboardManager` 和 12 个其他键盘脚本 | 未移植，由 CVR 自带的键盘接替 |
| `PlayerTracker`、`GenericButton*`、`KeyEventListener` | 只用于键盘界面的交互绑定，因此未移植 |

## 移植方案 [#port-strategy]

### EventReceiver 分发机制与直接调用 [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp 没有为跨脚本行为调用提供通用的函数指针或委托接口，原版 UdonChat 因此按字符串形式的事件名分发事件。

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

在 WASM 移植版中，脚本持有接收方的对象引用，可直接调用其方法。

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### 网络通信 [#networking]

广播时显式调用 `Networking.SendMessage`，并用 `loopback: true` 启用回环投递，让发送端也能收到自己发出的消息，并将其显示在聊天记录中。消息载荷采用 `[byte tag, string text]` 格式，`BufferWriter.Write(string)` 会为文本写入空值标志和长度前缀，接收端则用 `BufferReader.Read(out string)` 按相同格式读取。发送者的名字取自接收回调的 `sender` 参数，因此即使篡改载荷，也无法冒用其他玩家的名字发消息。文本超过 `maxMessageLength` 时，接收端会将其截短至该长度。

### 屏蔽词过滤 [#bad-word-filter]

移植版保留了屏蔽词过滤。广播前，发送端会在本地将文本中常见的数字替代写法还原为字母（如 `1→i`、`3→e`），再将文本转为小写，并通过 `IndexOf(..., OrdinalIgnoreCase)` 逐一检查是否含有屏蔽词。

## 配置方法 [#wiring]

1. 创建世界空间的 Canvas，在其中添加输入用的 `InputField`、显示聊天记录的 `Text` 和发送消息的 `Button`。
2. 添加 `ChatController` 并将其放在 `InputField` 旁，再将 `input` 设为该 `InputField`，将 `receiver` 设为 `ChatEventHandler`（见后续步骤），并在 Inspector 中填写 `badWords` 数组。
3. 将发送按钮的 OnClick 事件绑定到 `ChatController.OnSendClicked`。
4. 将 `ChatEventHandler` 添加到同级游戏对象上，再让其 `logger` 字段引用 `UdonChatLog`。
5. 将 `UdonChatLog` 的 `output` 绑定到聊天记录所用的 `Text`。

## 源码 [#source]

移植版源码分为三个文件，即 [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs)、[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) 和 [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs)。
