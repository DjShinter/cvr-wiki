---
title: UdonChat-Portierung
description: Portierung des zentralen Controllers und des Ereignishandlers von UdonChat für CVR WASM mit direkten Methodenaufrufen und expliziter Netzwerkkommunikation anstelle der namensbasierten Aufrufe über EventReceiver.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "55636cfb8507"
---

Der grundlegende Ablauf von UdonChat lässt sich direkt auf CVR WASM übertragen: Text aus einem `InputField` lesen, eine Chatnachricht an alle Clients übermitteln und im Chatlog anzeigen. Da WASM-Skripte gegenseitig direkt ihre Methoden aufrufen können, ersetzt die Portierung den UdonStringEvent-Ereignisbus des Pakets (`EventReceiver.SendEvent(name, payload)`) durch eine Referenz mit anschließendem Methodenaufruf. Das Tastatursystem innerhalb der Welt wurde nicht portiert. CVR bietet bereits eine integrierte Texteingabe, sodass die Portierung der 13 Skripte zur Tastenerfassung keinen zusätzlichen Nutzen hätte.

## Umfang der Portierung

| Skript aus UdonChat | Portierungsstatus |
| --- | --- |
| `ChatController` | Portiert (`ChatController.cs`) |
| `ChatEventHandler` | Portiert (`ChatEventHandler.cs`), direkter Aufruf ohne Ereignisbus |
| `UdonLogger` und `LoggerButtons` | Als `UdonChatLog.cs` portiert, mit einem vereinfachten Ringpuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Entfernt, da direkte Aufrufe den Ereignisbus ersetzen. |
| `InWorldKeyboardManager` und 12 Tastaturskripte | Nicht portiert. Die integrierte Tastatur wird verwendet. |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Nicht portiert, da sie ausschließlich der Anbindung der Tastaturoberfläche dienen. |

## Umsetzung in WASM

### Direkte Methodenaufrufe als Ersatz für namensbasierte Aufrufe über EventReceiver

UdonSharp stellt keine allgemeinen Funktionszeiger oder Delegaten für Aufrufe zwischen Behaviours bereit. UdonChat verwendet daher die als Zeichenketten übergebenen Namen, um Ereignisse auszulösen.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM genügt eine Referenz auf das andere Behaviour, um dessen Methode direkt aufzurufen.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netzwerk

Die Nachricht wird durch einen expliziten Aufruf von `Networking.SendMessage` mit `loopback: true` an alle Clients gesendet. Dadurch empfängt auch der Absender die eigene Nachricht und zeigt sie im Chatlog an. Das Nachrichtenformat lautet `[byte tag, string text]`. `BufferWriter.Write(string)` fügt das Null-Flag und die vorangestellte Längenangabe hinzu, die beim Lesen mit `BufferReader.Read(out string)` ausgewertet werden. Der Name des Absenders stammt unabhängig von den Nutzdaten aus dem Argument `sender` des Empfangscallbacks. So kann kein Spieler unter fremdem Namen schreiben. Die empfangenden Clients kürzen den Text außerdem auf `maxMessageLength`.

### Wortfilter

Der Wortfilter bleibt erhalten. Vor dem Versand an alle Clients macht er auf dem Client des Absenders gängige Leetspeak-Ersetzungen rückgängig (`1→i`, `3→e` usw.), wandelt den Text in Kleinbuchstaben um und sucht mit `IndexOf(..., OrdinalIgnoreCase)` nach jedem gesperrten Wort.

## Einrichtung der Komponenten

1. Ein Canvas mit einem `InputField` im Weltkoordinatensystem für die Eingabe, einem `Text` für das Chatlog und einem `Button` zum Senden erstellen.
2. Die Komponente `ChatController` neben dem `InputField` hinzufügen. Dem Feld `input` das `InputField` zuweisen, dem Feld `receiver` den `ChatEventHandler` (siehe unten) und für `badWords` das Array im Inspector befüllen.
3. Unter OnClick an der Schaltfläche zum Senden `ChatController.OnSendClicked` zuweisen.
4. `ChatEventHandler` einem GameObject mit demselben übergeordneten Objekt hinzufügen und dem Feld `logger` ein `UdonChatLog` zuweisen.
5. Im `UdonChatLog` dem Feld `output` den `Text` für das Chatlog zuweisen.

## Funktionstest

Der Chat ist ein Weltskript. Für den Test wird die Welt hochgeladen und mit zwei Clients betreten. Wird auf einem Client eine Nachricht eingegeben und gesendet, erscheint sie auf beiden Clients im Chatlog mit dem Benutzernamen des Absenders. Bei einem weiteren Test mit einem Wort aus `badWords` darf die Nachricht den anderen Client nicht erreichen.

## Quellcode

Die Portierung besteht aus [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) und [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
