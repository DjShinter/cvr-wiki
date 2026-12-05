---
title: Portering av UdonChat
description: En portering av hovedkontrolleren og hendelsesbehandleren i UdonChat til CVR WASM, med direkte metodekall og eksplisitte nettverksmeldinger i stedet for navneoppslag med EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Grunnfunksjonene i UdonChat kan du overføre direkte til CVR WASM. Skriptet leser et `InputField`, sender en chatmelding til alle og viser den i en logg. WASM-skript kan kalle hverandres metoder direkte, så en referanse og et metodekall erstatter pakkens UdonStringEvent-hendelsesbuss (`EventReceiver.SendEvent(name, payload)`). CVR har innebygd tekstinndata, så du slipper å portere de 13 skriptene som håndterer tastaturet i verdenen.

## Hva kan porteres?

| Skript fra UdonChat | Status |
| --- | --- |
| `ChatController` | Portert (`ChatController.cs`) |
| `ChatEventHandler` | Portert (`ChatEventHandler.cs`), med direkte kall uten hendelsesbuss |
| `UdonLogger` + `LoggerButtons` | Portert som `UdonChatLog.cs`, med en enklere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Fjernet. Direkte kall erstatter hendelsesbussen |
| `InWorldKeyboardManager` + 12 tastaturskript | Utelatt. Bruk det innebygde tastaturet |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Utelatt. De brukes bare til oppkobling av tastaturets brukergrensesnitt |

## Slik fungerer porteringen

### Fra navneoppslag i EventReceiver til direkte kall

UdonSharp har ingen generell støtte for funksjonspekere eller delegater mellom skriptkomponenter. UdonChat bruker derfor navn som tekststrenger for å velge hva som skal kalles.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM beholder du en referanse og kaller metoden direkte.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Nettverk

Skriptet sender meldingen til alle med et eksplisitt kall til `Networking.SendMessage` med `loopback: true`. Dermed mottar også avsenderen sin egen melding og viser den i loggen. Meldingen inneholder `[byte tag, string text]`. `BufferWriter.Write(string)` legger til et flagg for nullverdi og lengden før selve teksten, og `BufferReader.Read(out string)` leser dem tilbake. Avsendernavnet hentes fra argumentet `sender` i tilbakekallet ved mottak. Navnet kommer dermed fra nettverkslaget, så ingen kan sende en melding i en annens navn. Mottakeren avkorter også teksten til `maxMessageLength`.

### Ordfilter

Filteret er beholdt. Det normaliserer vanlige tegnbytter i leetspeak (`1→i`, `3→e` og lignende), gjør om teksten til små bokstaver og søker etter hvert blokkerte ord med `IndexOf(..., OrdinalIgnoreCase)`. Alt skjer lokalt hos avsenderen før meldingen sendes til alle.

## Slik kobler du opp skriptet

1. Lag et Canvas i verdenskoordinater med et `InputField` for å skrive, et `Text` for loggen og en `Button` for å sende.
2. Legg til `ChatController` ved siden av `InputField`. Koble `input` til `InputField`, `receiver` til `ChatEventHandler` (se nedenfor) og fyll ut tabellen `badWords` i Inspector.
3. Koble sendeknappens OnClick til `ChatController.OnSendClicked`.
4. Legg `ChatEventHandler` på et GameObject på samme nivå i hierarkiet og koble feltet `logger` til en `UdonChatLog`.
5. På `UdonChatLog` kobler du `output` til loggens `Text`.

## Kildekode

Porteringen består av [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) og [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
