---
title: UdonChat port
description: Porting UdonChat's core controller / event handler to CVR WASM, replacing the string-dispatch EventReceiver with direct method calls over the explicit networking API.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
---

TL;DR: UdonChat's core mechanic (read an `InputField`, broadcast a chat message, render into a log) translates directly. The package's UdonStringEvent bus (`EventReceiver.SendEvent(name, payload)`) goes away: WASM lets scripts call each other's methods directly, so we replace the bus with a reference + method call. The in-world keyboard subsystem is not ported: CVR has native text input and porting 13 key-tracking scripts adds no value.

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

UdonSharp has no generic function-pointer / delegate surface for cross-behaviour calls, so UdonChat dispatches on string names:

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM you just hold a reference and call the method:

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Networking

Broadcast is an explicit `Networking.SendMessage` with `loopback: true` so the sender also receives its own message and renders it in the log. The message carries `[byte tag, string text]`; `BufferWriter.Write(string)` adds the null flag and length prefix and `BufferReader.Read(out string)` reads them back. The author name comes from the `sender` argument of the receive callback, not from the payload, so nobody can post under someone else's name. Receivers also cut the text to `maxMessageLength`.

### Bad-word filter

Kept. Normalizes common leet substitutions (`1→i`, `3→e`, etc.), lowercases, and checks each blocked word with `IndexOf(..., OrdinalIgnoreCase)`. Runs locally on the sender before broadcast.

## Wiring

1. Canvas with a world-space `InputField` for typing, a `Text` for the log, and a send `Button`.
2. Add `ChatController` next to the `InputField`. Wire `input` to the `InputField`, `receiver` to the `ChatEventHandler` (see below), and `badWords` to an inspector array.
3. Send button's OnClick → `ChatController.OnSendClicked`.
4. `ChatEventHandler` on a sibling GameObject, wire its `logger` field to a `UdonChatLog`.
5. `UdonChatLog` wires its `output` to the log `Text`.

## Source

The port is [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) and [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
