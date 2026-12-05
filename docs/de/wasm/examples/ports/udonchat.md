---
title: UdonChat-Portierung
description: Die Portierung des zentralen Controllers und des Ereignishandlers von UdonChat für CVR WASM. Direkte Methodenaufrufe und explizite Netzwerknachrichten ersetzen die Weiterleitung über Ereignisnamen im EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Das Grundprinzip von UdonChat lässt sich direkt auf CVR WASM übertragen. Das Skript liest ein `InputField` aus, sendet die Chatnachricht an alle und zeigt sie im Chatlog an. WASM-Skripte können die Methoden anderer Skripte direkt aufrufen. Deshalb ersetzt die Portierung den UdonStringEvent-Ereignisbus des Pakets (`EventReceiver.SendEvent(name, payload)`) durch eine Referenz und einen Methodenaufruf. Die Tastatur in der Welt entfällt. CVR hat eine eigene Texteingabe, sodass die 13 Skripte zur Tastenerfassung überflüssig sind.

## Welche Funktionen sich übertragen lassen

| Skript aus UdonChat | Stand der Portierung |
| --- | --- |
| `ChatController` | Portiert (`ChatController.cs`) |
| `ChatEventHandler` | Portiert (`ChatEventHandler.cs`). Das Skript wird direkt aufgerufen und braucht keinen Ereignisbus. |
| `UdonLogger` und `LoggerButtons` | Als `UdonChatLog.cs` portiert, mit einem einfacheren Puffer, der die ältesten Einträge verwirft. |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Direkte Aufrufe ersetzen den Ereignisbus. |
| `InWorldKeyboardManager` und 12 Tastaturskripte | Verwende die in CVR integrierte Tastatur. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Entfallen, da sie nur die Tastatur-UI anbinden. |

## Umsetzung in WASM

### Direkte Aufrufe statt Ereignisnamen im EventReceiver

UdonSharp stellt für Aufrufe zwischen Behaviours keine allgemeinen Funktionszeiger oder Delegates bereit. UdonChat wählt daher anhand eines als Zeichenkette übergebenen Namens aus, welches Ereignis es auslöst.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM hältst du eine Referenz und rufst die Methode auf.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netzwerk

Der Aufruf `Networking.SendMessage` verwendet `loopback: true`. So empfängt auch der Absender seine eigene Nachricht und zeigt sie im Chatlog an. Die Nutzdaten haben das Format `[byte tag, string text]`. `BufferWriter.Write(string)` ergänzt das Null-Flag und stellt die Länge voran. `BufferReader.Read(out string)` liest beides wieder aus. Der Name des Absenders stammt aus dem Argument `sender` des Empfangsrückrufs. Damit kann niemand über die Nutzdaten einen fremden Namen angeben. Beim Empfang wird der Text außerdem auf `maxMessageLength` gekürzt.

### Wortfilter

Der Filter bleibt erhalten. Er macht übliche Leetspeak-Ersetzungen rückgängig (`1→i`, `3→e` usw.), wandelt den Text in Kleinbuchstaben um und sucht mit `IndexOf(..., OrdinalIgnoreCase)` nach jedem gesperrten Wort. Das passiert vor dem Senden auf dem Client des Absenders.

## Komponenten verbinden

1. Erstelle einen Canvas mit einem `InputField` im Weltkoordinatensystem, einem `Text` für das Chatlog und einem `Button` zum Senden.
2. Füge `ChatController` neben dem `InputField` hinzu. Weise `input` das `InputField` und `receiver` den `ChatEventHandler` aus Schritt 4 zu. Fülle das Array `badWords` im Inspector.
3. Wähle für OnClick am Sende-Button die Methode `ChatController.OnSendClicked`.
4. Füge `ChatEventHandler` einem GameObject auf derselben Hierarchieebene hinzu und weise dem Feld `logger` ein `UdonChatLog` zu.
5. Weise im `UdonChatLog` dem Feld `output` den `Text` für das Chatlog zu.

## Quellcode

Die Portierung besteht aus [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) und [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
