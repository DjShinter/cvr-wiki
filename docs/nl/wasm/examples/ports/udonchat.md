---
title: UdonChat-port
description: De chatcontroller en gebeurtenisafhandeling van UdonChat, overgezet naar CVR WASM. Directe methodeaanroepen en expliciete netwerkberichten nemen het werk van EventReceiver over.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

De kern van UdonChat kun je rechtstreeks overzetten naar CVR WASM. Je leest een `InputField` uit, stuurt het chatbericht naar iedereen en toont het in het chatlog. WASM-scripts kunnen elkaars methoden direct aanroepen. Daarom gebruikt de port een referentie en een methodeaanroep waar het pakket de UdonStringEvent-bus (`EventReceiver.SendEvent(name, payload)`) gebruikt. Het toetsenbord in de wereld is weggelaten. CVR heeft ingebouwde tekstinvoer, dus de 13 scripts die toetsaanslagen bijhouden zijn overbodig.

## Wat is overgezet?

| Script uit UdonChat | Status |
| --- | --- |
| `ChatController` | Overgezet (`ChatController.cs`) |
| `ChatEventHandler` | Overgezet (`ChatEventHandler.cs`) en direct aanroepbaar zonder gebeurtenisbus |
| `UdonLogger` + `LoggerButtons` | Overgezet als `UdonChatLog.cs`, met een eenvoudigere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Weggelaten. Directe aanroepen nemen het werk van de bus over |
| `InWorldKeyboardManager` + 12 toetsenbordscripts | Weggelaten. Gebruik het ingebouwde toetsenbord |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Weggelaten. Ze dienen alleen voor de toetsenbordinterface |

## Aanpak van de port

### Van namen in EventReceiver naar directe aanroepen

UdonSharp biedt geen algemene functiepointers of delegates om een ander behaviour aan te roepen. Daarom gebruikt UdonChat namen als tekenreeksen om te bepalen wat het aanroept.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM bewaar je een referentie en roep je de methode aan.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netwerkcommunicatie

Het script stuurt het bericht naar iedereen met `Networking.SendMessage` en `loopback: true`. Zo ontvangt de afzender het eigen bericht ook en verschijnt het in het chatlog. Het bericht bevat `[byte tag, string text]`. `BufferWriter.Write(string)` voegt de null-vlag en de lengteprefix toe en `BufferReader.Read(out string)` leest beide weer uit. De naam van de afzender komt uit het argument `sender` van de ontvangstcallback. Omdat de naam buiten de payload om wordt bepaald, kan niemand onder de naam van een andere speler posten. Ontvangers korten de tekst ook in tot `maxMessageLength`.

### Woordfilter

De port behoudt het woordfilter. Het zet veelgebruikte leet-vervangingen (`1→i`, `3→e`, enzovoort) terug, zet de tekst om in kleine letters en zoekt elk geblokkeerd woord op met `IndexOf(..., OrdinalIgnoreCase)`. Dit gebeurt allemaal op de client van de afzender, voordat het bericht wordt verzonden.

## Instellen

1. Maak een Canvas met een `InputField` in wereldruimte om te typen, een `Text` voor het chatlog en een `Button` om te verzenden.
2. Voeg `ChatController` naast het `InputField` toe. Koppel `input` aan het `InputField` en `receiver` aan de `ChatEventHandler` (zie hieronder). Vul de array `badWords` in de Inspector.
3. Koppel OnClick van de verzendknop aan `ChatController.OnSendClicked`.
4. Zet `ChatEventHandler` op een GameObject met hetzelfde bovenliggende object en koppel het veld `logger` aan een `UdonChatLog`.
5. Koppel `output` van de `UdonChatLog` aan de `Text` voor het chatlog.

## Broncode

De port bestaat uit [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) en [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
