---
title: Port ng UdonChat
description: Port ng pangunahing controller at event handler ng UdonChat sa CVR WASM, kung saan pinapalitan ng mga direktang tawag sa method at tahasang pagpapadala ng mensahe sa network ang EventReceiver na gumagamit ng string sa pag-dispatch.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "55636cfb8507"
---

Direktang maipo-port sa CVR WASM ang pangunahing daloy ng UdonChat. Binabasa nito ang `InputField`, ibino-broadcast ang mensahe sa chat at ipinapakita iyon sa log. Hindi na kailangan ang UdonStringEvent bus ng package (`EventReceiver.SendEvent(name, payload)`) dahil maaaring direktang tawagin ng mga WASM script ang mga method ng isa't isa, kaya reference at tawag sa method ang ipinalit dito sa port. Hindi isinama ang sistema ng keyboard sa loob ng world. May built-in na text input ang CVR, kaya wala nang maidaragdag ang pag-port ng 13 script na sumusubaybay sa mga key.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Script mula sa UdonChat | Status sa port |
| --- | --- |
| `ChatController` | Kasama (`ChatController.cs`) |
| `ChatEventHandler` | Kasama (`ChatEventHandler.cs`), direktang tinatawag at walang event bus |
| `UdonLogger` + `LoggerButtons` | Kasama bilang `UdonChatLog.cs`, na may mas simpleng ring buffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Inalis dahil mga direktang tawag ang pumapalit sa bus |
| `InWorldKeyboardManager` + 12 script ng keyboard | Hindi kasama, gamitin ang built-in na keyboard |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Hindi kasama dahil para lamang sa pag-uugnay ng UI ng keyboard ang mga ito |

## Paraan ng pag-port [#port-strategy]

### Mga direktang tawag na pumapalit sa pag-dispatch ng EventReceiver batay sa string [#from-eventreceiver-string-dispatch-to-direct-calls]

Walang pangkalahatang suporta ang UdonSharp sa mga function pointer o delegate para sa mga tawag sa ibang behaviour, kaya sa mga pangalang string nakabatay ang pag-dispatch ng UdonChat.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

Sa WASM, gumamit lamang ng reference at tawagin ang method.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Networking [#networking]

Tahasang ginagamit sa pag-broadcast ang `Networking.SendMessage` na may `loopback: true`, kaya natatanggap din ng nagpadala ang sariling mensahe at ipinapakita ito sa log. Nasa format na `[byte tag, string text]` ang mensahe. Idinadagdag ng `BufferWriter.Write(string)` ang flag na nagsasaad kung null ang string at ang prefix para sa haba, at binabasa ang mga ito ng `BufferReader.Read(out string)`. Sa argument na `sender` ng callback sa pagtanggap kinukuha ang pangalan ng sumulat sa halip na sa payload, kaya hindi makapagpo-post ang sinuman gamit ang pangalan ng iba. Nililimitahan din ng mga tumatanggap ang haba ng text sa `maxMessageLength`.

### Filter ng mga ipinagbabawal na salita [#bad-word-filter]

Pinanatili ang filter. Ginagawa nitong normal na letra ang mga karaniwang pamalit sa leet (`1→i`, `3→e`, at iba pa), ginagawang maliit ang lahat ng titik sa text at sinusuri ang bawat ipinagbabawal na salita gamit ang `IndexOf(..., OrdinalIgnoreCase)`. Lokal na ginagawa ang lahat sa client ng nagpadala bago mag-broadcast.

## Pag-set up ng scene [#wiring]

1. Gumawa ng Canvas na may `InputField` sa world space para sa pag-type, `Text` para sa log at `Button` para sa pagpapadala.
2. Idagdag ang `ChatController` sa tabi ng `InputField`. Iugnay ang `input` sa `InputField` at ang `receiver` sa `ChatEventHandler` (tingnan sa ibaba), at punan ang array na `badWords` sa Inspector.
3. Itakda ang OnClick ng button para sa pagpapadala na tumawag sa `ChatController.OnSendClicked`.
4. Ilagay ang `ChatEventHandler` sa GameObject na may parehong parent at i-ugnay ang field na `logger` sa isang `UdonChatLog`.
5. Iugnay ang `output` ng `UdonChatLog` sa `Text` ng log.

## Pagsubok sa script [#test-it]

World script ang chat. I-upload ang world at pumasok gamit ang dalawang client. Mag-type ng mensahe sa isa at pindutin ang button para sa pagpapadala. Lalabas ang mensahe sa log ng dalawang client kasama ang username ng nagpadala. Subukang gumamit ng salita mula sa `badWords` at tiyaking hindi ito nakakarating sa kabilang client.

## Pinagmulan [#source]

Binubuo ang port ng [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) at [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
