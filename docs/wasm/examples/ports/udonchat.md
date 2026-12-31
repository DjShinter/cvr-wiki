---
title: UdonChat port
description: A port of UdonChat's core controller and event handler to CVR WASM, with direct method calls and explicit networking in place of the string-dispatch EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
---

UdonChat's core mechanic, reading an `InputField`, broadcasting a chat message and rendering it into a log, translates directly to CVR WASM. The package's UdonStringEvent bus (`EventReceiver.SendEvent(name, payload)`) goes away, because WASM scripts can call each other's methods directly, so the port replaces the bus with a reference and a method call. The in-world keyboard subsystem is not ported: CVR has native text input, and porting 13 key-tracking scripts would add nothing.

## What ports and what doesn't

| Script from UdonChat | Port status |
| --- | --- |
| `ChatController` | Ported (`ChatController.cs`) |
| `ChatEventHandler` | Ported (`ChatEventHandler.cs`), directly called, no event bus |
| `UdonLogger` + `LoggerButtons` | Ported as `UdonChatLog.cs`, a simpler rotating buffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Removed: direct calls replace the bus |
| `InWorldKeyboardManager` + 12 keyboard scripts | Not ported: use the native keyboard |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Not ported: UI plumbing specific to the keyboard |

## Port strategy

### From EventReceiver string-dispatch to direct calls

UdonSharp has no generic function-pointer or delegate surface for cross-behaviour calls, so UdonChat dispatches on string names.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM you hold a reference and call the method.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Networking

The broadcast is an explicit `Networking.SendMessage` with `loopback: true`, so the sender also receives its own message and renders it in the log. The message carries `[byte tag, string text]`: `BufferWriter.Write(string)` adds the null flag and length prefix, and `BufferReader.Read(out string)` reads them back. The author name comes from the `sender` argument of the receive callback rather than from the payload, so nobody can post under someone else's name. Receivers also cut the text to `maxMessageLength`.

### Bad-word filter

The filter is kept. It normalizes common leet substitutions (`1→i`, `3→e`, etc.), lowercases the text and checks each blocked word with `IndexOf(..., OrdinalIgnoreCase)`, all locally on the sender before the broadcast.

## Wiring

1. Make a Canvas with a world-space `InputField` for typing, a `Text` for the log and a send `Button`.
2. Add `ChatController` next to the `InputField`. Wire `input` to the `InputField`, `receiver` to the `ChatEventHandler` (see below) and `badWords` to an inspector array.
3. Point the send button's OnClick at `ChatController.OnSendClicked`.
4. Put `ChatEventHandler` on a sibling GameObject and wire its `logger` field to a `UdonChatLog`.
5. Wire the `UdonChatLog`'s `output` to the log `Text`.

## Test it

The chat is a world script. Upload the world and join it with two clients. Type a message on one and press send: it appears in the log on both clients with the sender's username. Try a word from `badWords` and check that it never reaches the other client.

## Source

The port is [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) and [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
