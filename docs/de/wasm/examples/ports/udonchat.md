---
title: Portierung von UdonChat
description: "Portierung des zentralen Controllers und des Ereignishandlers von UdonChat auf CVR WASM mit direkten Methodenaufrufen und expliziter Netzwerkübertragung anstelle des namensbasierten Ereignisaufrufs über EventReceiver."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/UdonChat/ChatController.cs
sourceHash: "511b855dd8df"
---

Der Kern von UdonChat lässt sich direkt auf CVR WASM übertragen. Das Skript liest den Text aus einem `InputField`, sendet die Chatnachricht an alle Clients und zeigt sie im Chatlog an. Da WASM-Skripte Methoden anderer Skripte direkt aufrufen können, genügt in der Portierung eine Referenz mit anschließendem Methodenaufruf, um den UdonStringEvent-Ereignisbus des Pakets (`EventReceiver.SendEvent(name, payload)`) zu ersetzen. Die Tastatur innerhalb der Welt entfällt, weil CVR bereits eine integrierte Texteingabe bietet und die Portierung der 13 Skripte zur Tastenerfassung damit keinen zusätzlichen Nutzen hätte.

## Umfang der Portierung [#what-ports-and-what-doesnt]

| Skript aus UdonChat | Stand der Portierung |
| --- | --- |
| `ChatController` | Portiert (`ChatController.cs`) |
| `ChatEventHandler` | Als `ChatEventHandler.cs` portiert, mit direktem Aufruf ohne Ereignisbus |
| `UdonLogger` und `LoggerButtons` | Als `UdonChatLog.cs` portiert, mit einem einfacheren Ringpuffer |
| `EventEmitter` / `EventReceiver` (UdonStringEvent) | Entfallen, da direkte Aufrufe den Ereignisbus ersetzen |
| `InWorldKeyboardManager` und 12 Tastaturskripte | Nicht portiert, da die integrierte Tastatur von CVR verwendet wird |
| `PlayerTracker`, `GenericButton*`, `KeyEventListener` | Nicht portiert, da sie ausschließlich die Oberfläche der Tastatur anbinden |

## Umsetzung in WASM [#port-strategy]

### Direkte Methodenaufrufe als Ersatz für EventReceiver [#from-eventreceiver-string-dispatch-to-direct-calls]

Da UdonSharp keine allgemeinen Funktionszeiger oder Delegates für Aufrufe zwischen Behaviours anbietet, löst UdonChat das Ereignis anhand seines als Zeichenkette übergebenen Namens aus.

```csharp
// Udon original — broadcast
receiver.SendEvent("ChatMessage", message.Replace(",", "|"));

// Udon original — handler
switch (e[0])
{
    case "ChatMessage": logger.Notice(characterName + ": " + e[1]); break;
}
```

In WASM lässt sich die Methode direkt über eine Referenz auf das andere Skript aufrufen.

```csharp
// WASM port — broadcast over the network + deliver to the local handler
Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
// handler invoked on receive, author taken from the network sender
receiver.Handle(sender.GetUsername(), text);
```

### Netzwerk [#networking]

Der Versand an alle Clients erfolgt über einen expliziten Aufruf von `Networking.SendMessage` mit `loopback: true`, sodass auch der Absender die eigene Nachricht empfängt und im Chatlog anzeigt. Die Nachricht hat das Format `[byte tag, string text]`. Beim Schreiben stellt `BufferWriter.Write(string)` der Zeichenkette ein Null-Flag und die Längenangabe voran, die `BufferReader.Read(out string)` beim Lesen auswertet. Da der Name des Absenders aus dem Argument `sender` des Empfangscallbacks stammt und nicht aus den Nutzdaten, kann niemand unter fremdem Namen schreiben. Die empfangenden Clients kürzen den Text außerdem auf `maxMessageLength`.

### Wortfilter [#bad-word-filter]

Der Wortfilter bleibt erhalten und prüft den Text auf dem Client des Absenders, bevor die Nachricht an alle Clients gesendet wird. Dabei macht er gängige Leetspeak-Ersetzungen rückgängig (`1→i`, `3→e` usw.), wandelt den Text in Kleinbuchstaben um und sucht mit `IndexOf(..., OrdinalIgnoreCase)` nach jedem gesperrten Wort.

## Einrichtung der Komponenten [#wiring]

1. Ein Canvas mit einem `InputField` im Weltkoordinatensystem für die Texteingabe, einem `Text` für das Chatlog und einem `Button` zum Senden erstellen.
2. `ChatController` neben dem `InputField` hinzufügen, dem Feld `input` das `InputField` und dem Feld `receiver` den `ChatEventHandler` aus Schritt 4 zuweisen. Das Array `badWords` im Inspector befüllen.
3. Unter OnClick an der Schaltfläche zum Senden die Methode `ChatController.OnSendClicked` auswählen.
4. `ChatEventHandler` einem GameObject mit demselben übergeordneten Objekt hinzufügen und dem Feld `logger` ein `UdonChatLog` zuweisen.
5. In `UdonChatLog` dem Feld `output` den `Text` für das Chatlog zuweisen.

## Quellcode [#source]

Die Portierung besteht aus [`examples/ports/UdonChat/ChatController.cs`](/assets/examples/ports/UdonChat/ChatController.cs), [`examples/ports/UdonChat/ChatEventHandler.cs`](/assets/examples/ports/UdonChat/ChatEventHandler.cs) und [`examples/ports/UdonChat/UdonChatLog.cs`](/assets/examples/ports/UdonChat/UdonChatLog.cs).
