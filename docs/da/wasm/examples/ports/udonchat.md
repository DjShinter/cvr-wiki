---
title: UdonChat til CVR WASM
description: "UdonChats controller og hændelsesmetode porteret til ChilloutVR WASM med direkte metodekald og eksplicit netværk frem for kald via strenge."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "199b1896ca82"
---

UdonChats grundfunktion kan overføres direkte til CVR WASM. Scriptet læser teksten fra et `InputField`, sender en chatbesked til alle og viser den i loggen. Da WASM-scripts kan kalde hinandens metoder direkte, erstatter porteringen pakkens UdonStringEvent-hændelsesbus (`EventReceiver.SendEvent(name, payload)`) med en reference og et metodekald. CVR har indbygget tekstinput, så porteringen udelader verdenens eget tastatursystem. De 13 scripts til registrering af tastetryk ville være overflødige.

## Scriptoversigt for porteringen [#what-ports-and-what-doesnt]

| Script i UdonChat | Status i porteringen |
| --- | --- |
| `ChatController` | Porteret (`ChatController.cs`) |
| `ChatEventHandler` | Porteret (`ChatEventHandler.cs`), med direkte kald og uden hændelsesbus |
| `UdonLogger` + `LoggerButtons` | Porteret som `UdonChatLog.cs` med en enklere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Fjernet, fordi direkte kald erstatter hændelsesbussen |
| `InWorldKeyboardManager` + 12 tastaturscripts | Udeladt til fordel for det indbyggede tastatur |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Udeladt, fordi de kun bruges til tastaturets brugerflade |

## Implementering i CVR WASM [#port-strategy]

### Direkte metodekald som erstatning for navneopslag i EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

UdonSharp har ingen generel mekanisme til at kalde andre scriptkomponenter via funktionspointere eller delegater, så UdonChat bruger navne i form af strenge til at vælge metoden.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM kan scriptet holde en reference og kalde metoden direkte.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netværk [#networking]

Scriptet sender beskeden til alle med et eksplicit kald til `Networking.SendMessage` med `loopback: true`, så afsenderens klient også modtager beskeden og viser den i loggen. Beskedformatet er `[byte tag, string text]`. `BufferWriter.Write(string)` skriver et flag for null og strengens længde før teksten, og `BufferReader.Read(out string)` læser dem igen. Afsenderens navn hentes fra modtagelsescallbackens argument `sender` frem for fra nyttedataene, så ingen kan skrive under en anden spillers navn. Modtagerne begrænser desuden tekstens længde til `maxMessageLength`.

### Filter for blokerede ord [#bad-word-filter]

Porteringen bevarer filteret. Det normaliserer almindelige leetspeak-erstatninger (`1→i`, `3→e` osv.), konverterer teksten til små bogstaver og søger efter hvert blokeret ord med `IndexOf(..., OrdinalIgnoreCase)`. Hele kontrollen foregår lokalt hos afsenderen, før beskeden sendes til alle.

## Tilknytning i scenen [#wiring]

1. Opret et Canvas med et `InputField` i verdensrummet til indtastning, en `Text`-komponent til loggen og en `Button` til afsendelse.
2. Tilføj `ChatController` ved siden af `InputField`. Tilknyt `input` til `InputField`, `receiver` til `ChatEventHandler` (se nedenfor), og angiv `badWords` som et array i Inspector.
3. Sæt OnClick på sendeknappen til at kalde `ChatController.OnSendClicked`.
4. Placér `ChatEventHandler` på et GameObject med samme overordnede objekt, og tilknyt feltet `logger` til en `UdonChatLog`.
5. Tilknyt `UdonChatLog`-komponentens felt `output` til loggens `Text`-komponent.

## Afprøvning [#test-it]

Chatten er et verdensscript. Upload verdenen, og tilslut to klienter. Skriv en besked på den ene, og tryk på sendeknappen. Beskeden vises i loggen på begge klienter med afsenderens brugernavn. Prøv et ord fra `badWords`, og kontrollér, at det aldrig når frem til den anden klient.

## Kildekode [#source]

Porteringen findes i [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) og [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
