---
title: UdonChat i CVR WASM
description: "Kontrolleren og hendelsesbehandleren i UdonChat portert til ChilloutVR WASM med direkte metodekall og eksplisitt nettverk fremfor kall via tekststrenger."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

Grunnfunksjonen i UdonChat kan porteres direkte til CVR WASM. Den leser teksten fra et `InputField`, sender en chatmelding til alle og viser den i en logg. WASM-skript kan kalle hverandres metoder direkte, så porteringen erstatter pakkens UdonStringEvent-hendelsesbuss (`EventReceiver.SendEvent(name, payload)`) med en referanse og et metodekall. Tastaturet i verdenen er utelatt fra porteringen, siden CVR har innebygd tekstinndata og de 13 skriptene for å følge med på tastetrykk blir overflødige.

## Skript i porteringen [#what-ports-and-what-doesnt]

| Skript fra UdonChat | Status i porteringen |
| --- | --- |
| `ChatController` | Portert (`ChatController.cs`) |
| `ChatEventHandler` | Portert (`ChatEventHandler.cs`), kalles direkte uten hendelsesbuss |
| `UdonLogger` og `LoggerButtons` | Portert som `UdonChatLog.cs`, med en enklere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Fjernet, direkte kall erstatter hendelsesbussen |
| `InWorldKeyboardManager` og 12 tastaturskript | Utelatt, bruk det innebygde tastaturet |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Utelatt, brukes bare til koblinger i tastaturets brukergrensesnitt |

## Metodekall, nettverk og filtrering [#port-strategy]

### Direkte metodekall i stedet for navneoppslag i EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp har ingen generell støtte for funksjonspekere eller delegater til kall mellom skriptkomponenter. UdonChat velger derfor metode ut fra et navn i en tekststreng.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM holder skriptet en referanse og kaller metoden direkte.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Nettverksmeldinger [#networking]

Skriptet sender til alle med et eksplisitt kall til `Networking.SendMessage` med `loopback: true`, slik at avsenderen også mottar sin egen melding og viser den i loggen. Meldingsinnholdet er `[byte tag, string text]`. `BufferWriter.Write(string)` legger til et nullflagg og et lengdefelt foran teksten, som `BufferReader.Read(out string)` leser tilbake. Avsendernavnet kommer fra `sender`-argumentet i callbacken ved mottak, uavhengig av meldingsinnholdet. Dermed kan ingen skrive i en annens navn. Mottakerne avkorter også teksten til `maxMessageLength`.

### Filter for sperrede ord [#bad-word-filter]

Ordfilteret er beholdt. Det erstatter vanlige leet-tegn med bokstaver (`1→i`, `3→e` og lignende), gjør teksten om til små bokstaver og søker etter hvert sperrede ord med `IndexOf(..., OrdinalIgnoreCase)`. Alt skjer lokalt hos avsenderen før meldingen sendes til alle.

## Oppsett og koblinger [#wiring]

1. Opprett en Canvas med et `InputField` i verdenskoordinater for tekstinndata, et `Text`-felt for loggen og en `Button` som sendeknapp.
2. Legg til `ChatController` ved siden av `InputField`. Koble `input` til `InputField` og `receiver` til `ChatEventHandler` (se nedenfor), og fyll ut tabellen `badWords` i Inspector.
3. Koble sendeknappens OnClick til `ChatController.OnSendClicked`.
4. Legg `ChatEventHandler` på et GameObject med samme forelder og koble feltet `logger` til en `UdonChatLog`.
5. Koble `UdonChatLog` til loggen ved å sette `output` til loggens `Text`-felt.

## Testing [#test-it]

Chatten er et verdensskript. Last opp verdenen og bli med i den fra to klienter. Skriv en melding på den ene og trykk på sendeknappen. Meldingen skal vises i loggen på begge klientene med avsenderens brukernavn. Prøv et ord fra `badWords` og sjekk at det aldri kommer frem til den andre klienten.

## Kildekode [#source]

Porteringen består av [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) og [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
