---
title: UdonChat-port
description: "Port van UdonChats controller en afhandelingsfunctie naar ChilloutVR WASM: directe methodeaanroepen en expliciet netwerken in plaats van aanroepen op naam."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

De kern van UdonChat is rechtstreeks over te zetten naar CVR WASM: een `InputField` uitlezen, een chatbericht naar iedereen versturen en het in een chatlog weergeven. WASM-scripts kunnen elkaars methoden rechtstreeks aanroepen. De port vervangt daarom de UdonStringEvent-bus uit het pakket (`EventReceiver.SendEvent(name, payload)`) door een referentie en een methodeaanroep. CVR heeft ingebouwde tekstinvoer, waardoor het toetsenbord in de wereld en de bijbehorende 13 scripts voor het registreren van toetsaanslagen overbodig zijn.

## Overzicht van de port [#what-ports-and-what-doesnt]

| Script uit UdonChat | Status in de port |
| --- | --- |
| `ChatController` | Overgezet (`ChatController.cs`) |
| `ChatEventHandler` | Overgezet (`ChatEventHandler.cs`), rechtstreeks aangeroepen zonder gebeurtenisbus |
| `UdonLogger` + `LoggerButtons` | Overgezet als `UdonChatLog.cs`, met een eenvoudigere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Verwijderd, rechtstreekse aanroepen vervangen de bus |
| `InWorldKeyboardManager` + 12 toetsenbordscripts | Buiten de port gelaten, gebruik het ingebouwde toetsenbord |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Buiten de port gelaten, uitsluitend bedoeld voor de toetsenbordinterface |

## Opzet van de port [#port-strategy]

### Rechtstreekse methodeaanroepen ter vervanging van EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp biedt geen algemene functiepointers of delegates voor aanroepen tussen scriptinstanties. UdonChat kiest daarom de aan te roepen methode aan de hand van een naam in een tekenreeks.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM bewaart het script een referentie en roept het de methode rechtstreeks aan.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netwerkcommunicatie [#networking]

Het script verstuurt elk bericht expliciet naar iedereen met `Networking.SendMessage` en `loopback: true`, zodat de afzender ook het eigen bericht ontvangt en in het chatlog weergeeft. Het bericht bevat `[byte tag, string text]`. `BufferWriter.Write(string)` voegt de null-vlag en de lengteprefix toe en `BufferReader.Read(out string)` leest ze weer uit. De naam van de afzender komt uit het argument `sender` van de ontvangstcallback, buiten de payload om. Daardoor kan niemand onder de naam van een andere speler berichten plaatsen. De ontvangers korten de tekst bovendien in tot `maxMessageLength`.

### Filter voor geblokkeerde woorden [#bad-word-filter]

De port behoudt het filter. Het vervangt gangbare leetspeaktekens door de bijbehorende letters (`1→i`, `3→e`, enzovoort), zet de tekst om in kleine letters en zoekt met `IndexOf(..., OrdinalIgnoreCase)` naar elk geblokkeerd woord. Dit gebeurt allemaal lokaal op de client van de afzender voordat het bericht wordt verstuurd.

## Scèneconfiguratie [#wiring]

1. Maak een Canvas in World Space met een `InputField` voor tekstinvoer, een `Text` voor het chatlog en een `Button` om berichten te versturen.
2. Voeg `ChatController` naast het `InputField` toe. Koppel `input` aan het `InputField`, `receiver` aan de `ChatEventHandler` (zie hieronder) en vul de array `badWords` in de Inspector in.
3. Koppel OnClick van de verzendknop aan `ChatController.OnSendClicked`.
4. Plaats `ChatEventHandler` op een GameObject met hetzelfde bovenliggende object en koppel het veld `logger` aan een `UdonChatLog`.
5. Koppel op de `UdonChatLog` het veld `output` aan de `Text` voor het chatlog.

## Test [#test-it]

De chat is een wereldscript. Upload de wereld en betreed deze met twee clients. Typ op de ene client een bericht en druk op de verzendknop. Het bericht verschijnt op beide clients in het chatlog met de gebruikersnaam van de afzender. Probeer een woord uit `badWords` en controleer of het bericht de andere client niet bereikt.

## Broncode [#source]

De port bestaat uit [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) en [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
