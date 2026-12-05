---
title: UdonChat 移植版
description: 将 UdonChat 的核心控制器和事件处理器移植到 CVR WASM，用直接方法调用和显式网络通信取代按字符串分发的 EventReceiver。
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChat 的核心逻辑可以直接移植到 CVR WASM：从 `InputField` 读取文本，广播聊天消息，再把消息显示在聊天记录中。WASM 脚本可以直接调用彼此的方法，因此移植版用对象引用和方法调用替代了原软件包的 UdonStringEvent 事件总线（`EventReceiver.SendEvent(name, payload)`）。CVR 自带文本输入功能，原版用于跟踪按键的 13 个世界内键盘脚本没有移植。

## 功能移植情况

| UdonChat 脚本 | 移植情况 |
| --- | --- |
| `ChatController` | 已移植（`ChatController.cs`） |
| `ChatEventHandler` | 已移植（`ChatEventHandler.cs`），改为直接调用 |
| `UdonLogger` 和 `LoggerButtons` | 合并为 `UdonChatLog.cs`，使用更简单的环形缓冲区 |
| `EventEmitter` 和 `EventReceiver`（UdonStringEvent） | 已移除，改用直接调用 |
| `InWorldKeyboardManager` 和 12 个键盘脚本 | 未移植，使用原生键盘 |
| `PlayerTracker`、`GenericButton*`、`KeyEventListener` | 未移植，这些脚本只负责连接键盘界面 |

## 移植方案

### 将 EventReceiver 的字符串分发改为直接调用

UdonSharp 没有供脚本行为之间调用的通用函数指针或委托接口，因此 UdonChat 用字符串名称分发事件。

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

在 WASM 中，保存对象引用即可直接调用方法。

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### 网络通信

广播时显式调用 `Networking.SendMessage`，并传入 `loopback: true` 来启用回环投递，这样发送者也能收到自己的消息，并将其显示在聊天记录中。消息格式为 `[byte tag, string text]`。`BufferWriter.Write(string)` 写入空值标志和长度前缀，`BufferReader.Read(out string)` 按同一格式读回。接收回调从 `sender` 参数取发送者的名字，因此消息载荷无法用来冒充其他玩家。接收端还会把文本截断到 `maxMessageLength` 指定的长度。

### 敏感词过滤

移植版保留了敏感词过滤。广播前，发送端在本地把常见的数字替代写法还原成字母（如 `1→i`、`3→e`），将文本转为小写，再用 `IndexOf(..., OrdinalIgnoreCase)` 逐个检查屏蔽词。

## 配置方法

1. 创建一个世界空间的 Canvas，添加用于输入的 `InputField`、用于显示聊天记录的 `Text`，以及用于发送消息的 `Button`。
2. 添加 `ChatController`，放在 `InputField` 旁边。将 `input` 指向 `InputField`，将 `receiver` 指向 `ChatEventHandler`（见下文），并在 Inspector 中填写 `badWords` 数组。
3. 将发送按钮的 OnClick 接到 `ChatController.OnSendClicked`。
4. 把 `ChatEventHandler` 挂到同级 GameObject 上，并将它的 `logger` 字段指向 `UdonChatLog`。
5. 将 `UdonChatLog` 的 `output` 指向显示聊天记录的 `Text`。

## 源码

移植版包含 [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs)、[`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) 和 [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs)。
