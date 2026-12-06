---
title: UdonChat-port
description: De CVR WASM-port van de chatcontroller en de afhandelingsfunctie van UdonChat gebruikt rechtstreekse methodeaanroepen en expliciete netwerkberichten ter vervanging van EventReceiver, dat gebeurtenissen op naam doorgeeft.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

De kern van UdonChat is rechtstreeks over te zetten naar CVR WASM. Het script leest een `InputField` uit, verstuurt het chatbericht naar alle spelers en toont het in het chatlog. Omdat WASM-scripts elkaars methoden rechtstreeks kunnen aanroepen, vervangt de port de UdonStringEvent-bus (`EventReceiver.SendEvent(name, payload)`) door een referentie naar het ontvangende script en een methodeaanroep. Het toetsenbord in de wereld is niet overgezet, omdat de ingebouwde tekstinvoer van CVR de 13 scripts voor het bijhouden van toetsaanslagen overbodig maakt.

## Scriptoverzicht van de port [#what-ports-and-what-doesnt]

| Script uit UdonChat | Status in de port |
| --- | --- |
| `ChatController` | Overgezet (`ChatController.cs`) |
| `ChatEventHandler` | Overgezet (`ChatEventHandler.cs`). De controller roept de afhandelingsfunctie rechtstreeks aan, zonder gebeurtenisbus |
| `UdonLogger` en `LoggerButtons` | Samengebracht in `UdonChatLog.cs`, dat een eenvoudigere ringbuffer gebruikt |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Vervangen door rechtstreekse methodeaanroepen |
| `InWorldKeyboardManager` en 12 toetsenbordscripts | Buiten de port gelaten. Gebruik het ingebouwde toetsenbord |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Buiten de port gelaten, omdat deze scripts uitsluitend de toetsenbordinterface ondersteunen |

## Opzet van de port [#port-strategy]

### Vervanging van EventReceiver door rechtstreekse methodeaanroepen [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp biedt geen algemene functiepointers of delegates om methoden op andere scriptinstanties aan te roepen. Daarom bepaalt UdonChat aan de hand van een naam in een tekenreeks welke aanroep het moet uitvoeren.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

De WASM-versie bewaart een referentie naar het ontvangende script en roept de methode rechtstreeks aan.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netwerkcommunicatie [#networking]

Het script stuurt het bericht expliciet naar alle spelers via `Networking.SendMessage` met `loopback: true`, zodat ook de afzender het eigen bericht ontvangt en in het chatlog kan tonen. De indeling van het bericht is `[byte tag, string text]`. Bij het schrijven van de tekst voegt `BufferWriter.Write(string)` een null-vlag en een lengteprefix toe, die `BufferReader.Read(out string)` bij het uitlezen verwerkt. Omdat de naam uit het argument `sender` van de ontvangstcallback komt en buiten de payload blijft, kan niemand een bericht onder de naam van een andere speler plaatsen. De ontvangende clients korten de tekst zo nodig in tot `maxMessageLength`.

### Filter voor geblokkeerde woorden [#bad-word-filter]

De port behoudt het woordfilter, dat op de client van de afzender gangbare leetspeaktekens door de bijbehorende letters vervangt (`1→i`, `3→e`, enzovoort) en de tekst omzet in kleine letters. Vóór verzending zoekt het filter met `IndexOf(..., OrdinalIgnoreCase)` naar elk geblokkeerd woord.

## Scèneconfiguratie [#wiring]

1. Maak een Canvas in de stand World Space met een `InputField` voor tekstinvoer, een `Text` voor het chatlog en een `Button` om het bericht te versturen.
2. Voeg `ChatController` naast het `InputField` toe en koppel `input` aan het `InputField` en `receiver` aan de `ChatEventHandler` uit stap 4. Vul in de Inspector de array `badWords` in.
3. Stel voor de verzendknop OnClick in op `ChatController.OnSendClicked`.
4. Plaats `ChatEventHandler` op een GameObject dat in de hiërarchie hetzelfde bovenliggende object heeft als de controller. Wijs in het veld `logger` een `UdonChatLog` toe.
5. Wijs bij `output` op de `UdonChatLog` de `Text` voor het chatlog toe.

## Broncode [#source]

De port is verdeeld over [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) en [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
