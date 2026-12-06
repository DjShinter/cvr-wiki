---
title: UdonChat i CVR WASM
description: Hovedkontrolleren og hendelsesbehandleren i UdonChat er portert til CVR WASM med direkte metodekall og eksplisitte nettverksmeldinger, som tar over for navneoppslagene i EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Grunnfunksjonen i UdonChat lar seg overføre direkte til CVR WASM. Skriptet leser teksten fra et `InputField`, sender chatmeldingen til alle og viser den i loggen. Siden WASM-skript kan kalle hverandres metoder direkte, erstatter porteringen pakkens UdonStringEvent-hendelsesbuss (`EventReceiver.SendEvent(name, payload)`) med en referanse og et metodekall. CVR har innebygd støtte for tekstinndata, så porteringen utelater tastaturet i verdenen og de 13 skriptene som holder oversikt over tastene.

## Skript i porteringen [#what-ports-and-what-doesnt]

| Skript fra UdonChat | Status i CVR WASM |
| --- | --- |
| `ChatController` | Portert som `ChatController.cs` |
| `ChatEventHandler` | Portert som `ChatEventHandler.cs`. Skriptet kalles direkte uten hendelsesbuss. |
| `UdonLogger` og `LoggerButtons` | Samlet i `UdonChatLog.cs`, som bruker en enklere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Fjernet fordi direkte metodekall overtar for hendelsesbussen |
| `InWorldKeyboardManager` og 12 tastaturskript | Utelatt. CVR har et innebygd tastatur. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Utelatt fordi de bare brukes til å koble opp tastaturets brukergrensesnitt |

## Metodekall, nettverk og filtrering [#port-strategy]

### Direkte metodekall som erstatning for navneoppslag i EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp mangler generell støtte for funksjonspekere og delegater til kall mellom skriptkomponenter, så UdonChat velger metode ut fra et navn sendt som en tekststreng.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM holder skriptet en referanse til den andre komponenten og bruker den til å kalle metoden direkte.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Nettverksmeldinger [#networking]

Skriptet sender meldingen til alle med et eksplisitt kall til `Networking.SendMessage` og setter `loopback: true`, slik at avsenderens klient også mottar meldingen og viser den i loggen. Meldingsinnholdet er `[byte tag, string text]`. `BufferWriter.Write(string)` legger inn et flagg som angir om strengen er null, og et lengdefelt foran teksten. `BufferReader.Read(out string)` leser begge verdiene. Mottakeren henter avsendernavnet fra `sender`-argumentet i callbacken, uavhengig av meldingsinnholdet. Dermed kan ingen sende en melding i en annens navn. Mottakeren avkorter også teksten til `maxMessageLength`.

### Filter for sperrede ord [#bad-word-filter]

Porteringen beholder ordfilteret, som kjører lokalt hos avsenderen før meldingen sendes til alle. Filteret erstatter vanlige leet-tegn med tilsvarende bokstaver (`1→i`, `3→e` og lignende), gjør teksten om til små bokstaver og søker etter hvert sperrede ord med `IndexOf(..., OrdinalIgnoreCase)`.

## Oppsett og koblinger [#wiring]

1. Opprett et GameObject med en Canvas-komponent, og legg til et `InputField` i verdenskoordinater for tekstinndata, et `Text`-felt for loggen og en `Button`-komponent som sendeknapp.
2. Legg til `ChatController` ved siden av `InputField`. Koble `input` til `InputField` og `receiver` til `ChatEventHandler` fra trinn 4, og fyll ut tabellen `badWords` i Inspector.
3. Koble sendeknappens OnClick-hendelse til `ChatController.OnSendClicked`.
4. Legg `ChatEventHandler` på et annet GameObject med samme forelder, og koble feltet `logger` til en `UdonChatLog`-komponent.
5. Koble `UdonChatLog` til loggen ved å sette `output` til loggens `Text`-felt.

## Kildekode [#source]

De tre skriptene i porteringen er [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) og [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
