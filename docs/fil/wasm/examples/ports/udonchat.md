---
title: Port ng UdonChat
description: Port ng pangunahing controller at event handler ng UdonChat sa CVR WASM, gamit ang direktang pagtawag sa mga method at tahasang networking bilang kapalit ng EventReceiver na nagdi-dispatch batay sa string.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Direktang naililipat sa CVR WASM ang pangunahing ginagawa ng UdonChat. Nagbabasa ito ng `InputField`, nagbo-broadcast ng mensahe sa chat, at ipinapakita iyon sa log. Sa UdonStringEvent bus ng package, dumadaan ang tawag sa `EventReceiver.SendEvent(name, payload)`. Sa port, sapat na ang reference at direktang pagtawag sa method dahil puwedeng magtawagan ang mga WASM script. May built-in na text input sa CVR, kaya hindi na kailangang i-port ang keyboard sa loob ng world at ang 13 script para sa pagsubaybay sa mga key.

## Mga nailipat at mga hindi nailipat

| Script mula sa UdonChat | Status ng port |
| --- | --- |
| `ChatController` | Nai-port (`ChatController.cs`) |
| `ChatEventHandler` | Nai-port (`ChatEventHandler.cs`). Direkta ang tawag at walang event bus. |
| `UdonLogger` + `LoggerButtons` | Nai-port bilang `UdonChatLog.cs`, na gumagamit ng mas simpleng ring buffer. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Inalis dahil direkta na ang mga tawag. |
| `InWorldKeyboardManager` + 12 script ng keyboard | Hindi nai-port. Gamitin ang built-in na keyboard. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Hindi nai-port. Para lang sa UI ng keyboard ang mga ito. |

## Paraan ng pag-port

### Mula sa pag-dispatch ng EventReceiver gamit ang string tungo sa direktang pagtawag

Walang pangkalahatang API ang UdonSharp para sa mga function pointer o delegate na tatawag sa ibang behaviour. Kaya nagdi-dispatch ang UdonChat batay sa mga pangalang string.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

Sa WASM, magtago ka ng reference at direktang tawagin ang method.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Networking

Direktang tumatawag ang script sa `Networking.SendMessage` na may `loopback: true`, kaya natatanggap din ng nagpadala ang sarili niyang mensahe at naipapakita niya ito sa log. Ang laman ng mensahe ay `[byte tag, string text]`. Idinadagdag ng `BufferWriter.Write(string)` ang flag na nagsasabing null ang string at ang prefix na nagsasaad ng haba. Binabasa ang mga iyon ng `BufferReader.Read(out string)`. Kinukuha ang pangalan ng nagpadala mula sa argument na `sender` ng callback na tumatanggap ng mensahe. Dahil dito, walang makakapag-post gamit ang pangalan ng iba sa payload. Nililimitahan din ng mga tumatanggap ang haba ng text sa `maxMessageLength`.

### Filter ng mga bawal na salita

Kasama pa rin ang filter. Ibinabalik nito sa karaniwang letra ang mga pamalit na madalas gamitin sa leet (`1→i`, `3→e`, at iba pa), ginagawang lowercase ang text, at hinahanap ang bawat bawal na salita gamit ang `IndexOf(..., OrdinalIgnoreCase)`. Nangyayari ang lahat ng ito sa client ng nagpadala bago mag-broadcast.

## Pagkabit ng mga event

1. Gumawa ng Canvas na may `InputField` sa world space para sa pag-type, `Text` para sa log, at `Button` para sa pagpapadala.
2. Idagdag ang `ChatController` sa tabi ng `InputField`. Ituro ang `input` sa `InputField` at ang `receiver` sa `ChatEventHandler` (tingnan sa ibaba). Punan ang array na `badWords` sa Inspector.
3. Itakda ang OnClick ng send button para tawagin ang `ChatController.OnSendClicked`.
4. Ilagay ang `ChatEventHandler` sa GameObject na may parehong parent at ituro ang field na `logger` sa isang `UdonChatLog`.
5. Sa `UdonChatLog`, ituro ang `output` sa `Text` ng log.

## Source code

Ang mga file ng port ay [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) at [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
