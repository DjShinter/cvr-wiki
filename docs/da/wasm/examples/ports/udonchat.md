---
title: Portering af UdonChat
description: UdonChats controller og hændelseshåndtering overført til CVR WASM med direkte metodekald og netværksbeskeder i stedet for strengbaserede opslag i EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

UdonChats grundfunktion kan overføres direkte til CVR WASM. Scriptet læser et `InputField`, sender chatbeskeden til alle og viser den i en log. WASM-scripts kan kalde hinandens metoder direkte, så porteringen erstatter pakkens UdonStringEvent-hændelsesbus (`EventReceiver.SendEvent(name, payload)`) med en reference og et metodekald. ChilloutVR har indbygget tekstinput, så porteringen udelader tastaturet i verdenen og de 13 scripts, der holder styr på tastetrykkene.

## Hvad er overført?

| Script fra UdonChat | Status |
| --- | --- |
| `ChatController` | Overført (`ChatController.cs`) |
| `ChatEventHandler` | Overført (`ChatEventHandler.cs`) med direkte kald uden hændelsesbus |
| `UdonLogger` + `LoggerButtons` | Overført som `UdonChatLog.cs` med en enklere ringbuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Udeladt. Direkte kald erstatter hændelsesbussen. |
| `InWorldKeyboardManager` + 12 tastaturscripts | Udeladt. Brug det indbyggede tastatur. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Udeladt. De bruges kun til tastaturets brugerflade. |

## Sådan er porteringen lavet

### Fra navneopslag i EventReceiver til direkte kald

UdonSharp har ingen generel understøttelse af funktionspointere eller delegater til kald mellem scriptkomponenter. Derfor bruger UdonChat strenge med hændelsesnavne til at afgøre, hvad der skal køres.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

I WASM gemmer du en reference og kalder metoden direkte.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netværk

Scriptet sender beskeden til alle med `Networking.SendMessage` og `loopback: true`, så afsenderen også modtager sin egen besked og viser den i loggen. Formatet er `[byte tag, string text]`, altså en mærkebyte efterfulgt af teksten som en streng. `BufferWriter.Write(string)` skriver et nullflag og længden foran teksten, og `BufferReader.Read(out string)` læser dem igen. Afsenderens navn kommer fra argumentet `sender` i tilbagekaldet ved modtagelse. Dermed kan ingen skrive under en andens navn ved at ændre datapakken. Modtagerne afkorter desuden teksten til `maxMessageLength`.

### Ordfilter

Porteringen bevarer filteret. Det omsætter almindelige leetspeak-erstatninger som `1→i` og `3→e` til bogstaver, gør teksten til små bogstaver og søger efter hvert blokeret ord med `IndexOf(..., OrdinalIgnoreCase)`. Det hele sker lokalt hos afsenderen, før beskeden sendes.

## Opsætning

1. Opret et Canvas med et `InputField` i verdensrummet til tekstinput, et `Text` til loggen og en `Button` til at sende beskeden.
2. Tilføj `ChatController` ved siden af `InputField`. Knyt `input` til `InputField` og `receiver` til `ChatEventHandler` (se nedenfor). Udfyld arrayet `badWords` i Inspector.
3. Knyt sendeknappens OnClick til `ChatController.OnSendClicked`.
4. Tilføj `ChatEventHandler` til et GameObject med samme overordnede objekt, og knyt feltet `logger` til en `UdonChatLog`.
5. Knyt feltet på `UdonChatLog` med navnet `output` til loggens `Text`.

## Kildekode

Porteringen består af [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) og [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
