---
title: Port ng UdonChat
description: Port ng pangunahing controller at event handler ng UdonChat sa CVR WASM. Mga direktang tawag sa method at tahasang pagpapadala sa network ang pumapalit sa pag-dispatch ng EventReceiver batay sa string.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Pareho ang pangunahing daloy ng UdonChat sa CVR WASM. Binabasa nito ang text mula sa `InputField`, saka nito ibino-broadcast ang mensahe sa chat at ipinapakita iyon sa log. Dahil maaaring direktang tawagin ng isang WASM script ang method ng iba, pinapalitan ng port ang UdonStringEvent bus ng package (`EventReceiver.SendEvent(name, payload)`) ng reference at tawag sa method. Hindi kasama sa port ang keyboard sa loob ng world dahil may built-in nang text input ang CVR, kaya wala nang maidaragdag ang 13 script na sumusubaybay sa mga key.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Script mula sa UdonChat | Status sa port |
| --- | --- |
| `ChatController` | Kasama bilang `ChatController.cs` |
| `ChatEventHandler` | Kasama bilang `ChatEventHandler.cs`. Direktang tinatawag ang handler at wala itong event bus. |
| `UdonLogger` + `LoggerButtons` | Pinagsama sa `UdonChatLog.cs`, na gumagamit ng mas simpleng ring buffer. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Inalis dahil mga direktang tawag na ang pumapalit sa event bus. |
| `InWorldKeyboardManager` + 12 script ng keyboard | Hindi isinama dahil built-in na keyboard ang ginagamit. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Hindi isinama dahil para sa pagkakabit ng UI ng keyboard ang mga ito. |

## Paraan ng pag-port [#port-strategy]

### Mga direktang tawag na pumapalit sa pag-dispatch ng EventReceiver batay sa string [#from-eventreceiver-string-dispatch-to-direct-calls]

Sa UdonSharp, walang pangkalahatang API para sa mga function pointer o delegate na magagamit sa pagtawag sa ibang behaviour, kaya string na pangalan ang pinagbabatayan ng UdonChat sa pag-dispatch ng event.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

Sa WASM, sapat na ang isang reference upang direktang matawag ang method.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Networking [#networking]

Ginagamit sa pag-broadcast ang `Networking.SendMessage` na may `loopback: true`, kaya natatanggap din sa client ng nagpadala ang mensahe at naipapakita ito sa log. Ang format ng mensahe ay `[byte tag, string text]`. Idinadagdag ng `BufferWriter.Write(string)` ang flag na nagsasaad kung null ang string at ang prefix na nagtatakda ng haba, at parehong binabasa ng `BufferReader.Read(out string)` ang mga ito. Mula sa argument na `sender` ng callback sa pagtanggap kinukuha ang pangalan ng nagpadala. Dahil walang kinukuhang pangalan sa payload, hindi maaaring mag-post ang isang manlalaro sa pangalan ng iba. Nililimitahan din ng mga tumatanggap na client ang haba ng text sa `maxMessageLength`.

### Filter ng mga ipinagbabawal na salita [#bad-word-filter]

Kasama sa port ang filter ng mga salita, na tumatakbo sa client ng nagpadala bago i-broadcast ang mensahe. Pinapalitan nito ng katumbas na letra ang mga karaniwang pamalit sa leet (`1→i`, `3→e`, at iba pa), ginagawang maliliit na titik ang text at hinahanap ang bawat ipinagbabawal na salita gamit ang `IndexOf(..., OrdinalIgnoreCase)`.

## Pag-set up ng scene [#wiring]

1. Gumawa ng Canvas na may `InputField` sa world space para sa pag-type, `Text` para sa log at `Button` para sa pagpapadala.
2. Idagdag ang `ChatController` sa tabi ng `InputField`, saka itakda ang `input` sa `InputField` at ang `receiver` sa `ChatEventHandler` (tingnan ang hakbang 4). Sa Inspector, punan ang array na `badWords`.
3. Sa OnClick ng button sa pagpapadala, itakdang tawagin ang `ChatController.OnSendClicked`.
4. Ilagay ang `ChatEventHandler` sa isang GameObject na may parehong parent at itakda ang field na `logger` sa isang `UdonChatLog`.
5. Sa `UdonChatLog`, itakda ang `output` sa `Text` ng log.

## Pinagmulan [#source]

Binubuo ang port ng [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) at [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
