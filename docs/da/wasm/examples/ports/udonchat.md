---
title: UdonChat til CVR WASM
description: Portering af UdonChats controller og hændelseshåndtering til CVR WASM med direkte metodekald og eksplicitte netværksbeskeder som erstatning for navneopslag i EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChats grundfunktion kan overføres direkte til CVR WASM, hvor scriptet læser teksten fra et `InputField`, sender chatbeskeden til alle og viser den i loggen. Da WASM-scripts kan kalde hinandens metoder direkte, erstatter porteringen pakkens UdonStringEvent-hændelsesbus (`EventReceiver.SendEvent(name, payload)`) med en reference og et metodekald. CVR har indbygget tekstinput, så verdenens eget tastatur og de 13 scripts, der registrerer tastetryk, er overflødige i porteringen.

## Scriptoversigt for porteringen [#what-ports-and-what-doesnt]

| Script i UdonChat | Status i porteringen |
| --- | --- |
| `ChatController` | Porteret i `ChatController.cs`. |
| `ChatEventHandler` | Porteret i `ChatEventHandler.cs`, hvor metoden kaldes direkte uden hændelsesbus. |
| `UdonLogger` + `LoggerButtons` | Samlet i `UdonChatLog.cs`, som bruger en enklere ringbuffer. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Fjernet, fordi direkte kald erstatter hændelsesbussen. |
| `InWorldKeyboardManager` + 12 tastaturscripts | Udeladt til fordel for det indbyggede tastatur. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Udeladt, fordi de kun bruges i tastaturets brugerflade. |

## Implementering i CVR WASM [#port-strategy]

### Direkte metodekald som erstatning for navneopslag i EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

Da UdonSharp ikke har en generel mekanisme til at kalde andre scriptkomponenter via funktionspointere eller delegater, sender UdonChat hændelsens navn som streng og bruger navnet til at vælge den metode, der skal køre.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

WASM-scriptet har en reference til den anden komponent og kan derfor kalde metoden direkte.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netværk [#networking]

Scriptet sender beskeden til alle med et eksplicit kald til `Networking.SendMessage` og sætter `loopback: true`, så afsenderens klient også modtager beskeden og viser den i loggen. Beskedformatet er `[byte tag, string text]`. `BufferWriter.Write(string)` skriver et flag for null og strengens længde før selve teksten, og `BufferReader.Read(out string)` læser begge dele igen. Ved modtagelsen henter scriptet afsenderens navn fra callbackens argument `sender`, så ingen kan udgive sig for en anden ved at ændre nyttedataene. De modtagende klienter begrænser desuden tekstens længde til `maxMessageLength`.

### Filter for blokerede ord [#bad-word-filter]

Porteringen bevarer ordfilteret. Det erstatter almindelige leetspeak-tegn med de tilsvarende bogstaver (`1→i`, `3→e` osv.), omskriver teksten til små bogstaver og søger efter hvert blokeret ord med `IndexOf(..., OrdinalIgnoreCase)`. Hele kontrollen foregår på afsenderens klient, før den sender beskeden.

## Tilknytning i scenen [#wiring]

1. Opret et Canvas med et `InputField` i verdensrummet til indtastning, en `Text`-komponent til chatloggen og en `Button`-komponent til afsendelse.
2. Tilføj `ChatController` ved siden af `InputField`, og knyt `input` til `InputField` og `receiver` til `ChatEventHandler` (se nedenfor). Angiv de blokerede ord i arrayet `badWords` i Inspector.
3. Sæt OnClick på sendeknappen til at kalde `ChatController.OnSendClicked`.
4. Placér `ChatEventHandler` på et GameObject med samme overordnede objekt, og knyt feltet `logger` til en `UdonChatLog`-komponent.
5. Knyt feltet `output` på `UdonChatLog` til loggens `Text`-komponent.

## Kildekode [#source]

Kildekoden til porteringen er fordelt på [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) og [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
