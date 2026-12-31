---
title: UdonChat 移植版
description: "将 UdonChat 的控制器和事件处理器移植到 ChilloutVR WASM，以直接方法调用和显式网络通信代替按字符串分发。"
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

UdonChat 的核心功能可直接移植到 CVR WASM，即读取 `InputField`、广播聊天消息，再将消息呈现在聊天记录中。WASM 脚本之间可以直接调用方法，因此移植版使用对象引用和方法调用，取代原版的 UdonStringEvent 事件总线（`EventReceiver.SendEvent(name, payload)`）。CVR 自带文本输入功能，无需移植世界内键盘及其 13 个按键追踪脚本。

## 脚本移植对照 [#what-ports-and-what-doesnt]

| UdonChat 脚本 | 移植情况 |
| --- | --- |
| `ChatController` | 已移植（`ChatController.cs`） |
| `ChatEventHandler` | 已移植（`ChatEventHandler.cs`），直接调用，无需事件总线 |
| `UdonLogger` 和 `LoggerButtons` | 合并移植为 `UdonChatLog.cs`，使用更简单的环形缓冲区 |
| `EventEmitter` / `EventReceiver`（UdonStringEvent） | 已移除，以直接调用替代事件总线 |
| `InWorldKeyboardManager` 和 12 个键盘脚本 | 未移植，使用游戏自带的键盘 |
| `PlayerTracker`、`GenericButton*`、`KeyEventListener` | 未移植，仅用于原版键盘的界面交互 |

## 移植方案 [#port-strategy]

### EventReceiver 字符串分发机制与直接调用 [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp 未提供用于跨脚本行为调用的通用函数指针或委托接口，因此 UdonChat 根据字符串名称分发事件。

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

在 WASM 中，持有对象引用即可直接调用方法。

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### 网络通信 [#networking]

广播时显式调用 `Networking.SendMessage`，通过 `loopback: true` 使发送端也收到该消息，并将其显示在聊天记录中。消息载荷的格式为 `[byte tag, string text]`。`BufferWriter.Write(string)` 会添加空值标志和长度前缀，`BufferReader.Read(out string)` 则按相同格式读取。发送者的名字取自接收回调的 `sender` 参数，因此玩家无法通过伪造载荷冒用他人的名字发言。接收端还会将消息截短至 `maxMessageLength`。

### 屏蔽词过滤 [#bad-word-filter]

移植版保留屏蔽词过滤功能。发送端会在广播前将常见的数字替代写法还原为字母（如 `1→i`、`3→e` 等），将文本转换为小写，再调用 `IndexOf(..., OrdinalIgnoreCase)` 逐一检查屏蔽词。这些操作均在发送端本地执行。

## 配置方法 [#wiring]

1. 创建 Canvas，添加世界空间的文本输入组件 `InputField`、用于显示聊天记录的 `Text` 和发送消息的 `Button`。
2. 添加 `ChatController`，将其放在 `InputField` 旁，将 `input` 绑定到 `InputField`，将 `receiver` 绑定到 `ChatEventHandler`（见后续步骤），并在 Inspector 中填写 `badWords` 数组。
3. 将发送按钮的 OnClick 绑定到 `ChatController.OnSendClicked`。
4. 将 `ChatEventHandler` 添加到同级游戏对象上，并将其 `logger` 字段绑定到 `UdonChatLog`。
5. 将 `UdonChatLog` 的 `output` 绑定到显示聊天记录的 `Text`。

## 测试方法 [#test-it]

聊天功能使用世界脚本。上传世界，并使用两个客户端加入。在其中一个客户端输入消息并按下发送按钮，两个客户端的聊天记录都会显示该消息及发送者的用户名。尝试输入 `badWords` 中的词，确认消息不会传到另一个客户端。

## 源码 [#source]

移植版源码见 [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs)、[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) 和 [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs)。
