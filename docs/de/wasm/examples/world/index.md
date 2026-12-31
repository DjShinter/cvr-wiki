---
title: Beispiele im Weltkontext
description: "Möglichkeiten von WASM-Skripten in Welten über den Prop-Kontext hinaus, verbleibende Grenzen und eine Übersicht aller Spielbeispiele."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Weltskripte haben den größten Funktionsumfang. Zusätzlich zu allen Möglichkeiten von Props stehen ihnen `FileStorage` (mit Zustimmung des Spielers), `WorldPermissions`, `WorldSettings`, die Objekterstellung zur Laufzeit und die ausschließlich in Welten verfügbaren Unity-Typen zur Verfügung. Sie dürfen jedes Objekt innerhalb der eigenen Weltszene verändern. Für die meisten Spiele eignen sich Welten, da sie gespeicherten Fortschritt und einen gemeinsamen Spielzustand für alle Spieler benötigen.

## Möglichkeiten von Weltskripten [#what-world-scripts-can-do]

Weltskripte unterstützen alle Funktionen von Prop-Skripten. Dazu gehören bereits die Bewegung des lokalen Spielers und die Anpassung seiner Bewegungsparameter über `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` und weitere Methoden), der Respawn mit `LocalPlayer.Respawn()` sowie das Verschieben und Drehen von Portalen mit `Portal.SetPosition` und `SetRotation`. Die folgenden Funktionen sind ausschließlich in Welten verfügbar.

Zur Speicherung von Daten pro Spieler und Welt dient `FileStorage`. Dazu muss der Spieler `FileStorageApiAllowed` erlauben, im aktuellen Spiel-Build vor dem Anlegen einer neuen Datei auch `FileStorageReadRawFiles`. Mit `WorldPermissions.Request(...)` wird die Zustimmung des Spielers zum Zugriff auf seine Benutzeridentität, den Dateispeicher oder zu HTTPS-Anfragen eingeholt. `OnWorldPermissionsChanged` meldet die gewählten Berechtigungen. `WorldSettings.SetPropVisibility` und `WorldSettings.SetPlayerVisibility` funktionieren. In der CCK-Version von `WorldSettings` stehen `SetPropUsability`, `SetPenVisibility` und `SetPenUsability` nur innerhalb eines Kommentars. Sie existieren deshalb weder in Unity noch im Skriptmodul, sodass Skripte mit diesen Aufrufen nicht kompilieren. `World.GetCurrentWorld()` existiert, löst im aktuellen Spiel-Build jedoch eine Ausnahme aus (im Spiellog erscheint `NotImplementedException`). Dasselbe gilt für `Name` und `ContentId`.

Weltskripte können jedes Objekt in der Weltszene lesen und verändern, mit `Instantiate`, `AddComponent`, `new GameObject()` und `new Material(...)` Objekte erstellen sowie `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` und `RenderParams` verwenden.

Auch die Eingaben des Spielers lassen sich durch ein Weltskript ändern. Innerhalb einer Methode namens `OnInputReady()` ersetzen die mit `CVRInput.Set*` gesetzten Werte die Spielereingaben für diesen Frame. Außerhalb von `OnInputReady` sowie in Props und Avataren bleiben die Schreibzugriffe wirkungslos.

## Grenzen von Weltskripten [#what-world-scripts-still-cannot-do]

Weltskripte dürfen Props und Avatare auch dann nicht verändern, wenn sie sich in der Welt befinden. Da sie fremde Inhalte sind, löst ein Schreibzugriff eine Ausnahme mit dem Hinweis aus, dass das Ziel kein eigener Inhalt ist. Eine Ausnahme bildet das Entfernen eines Props. `prop.Destroy()` löscht ein vom lokalen Spieler gespawntes Prop und blendet fremde Props nur auf diesem Client aus, wie die Option Hide im Menü. Da Weltskripte auf jedem Client ausgeführt werden, lässt sich ein Prop durch einen Aufruf auf allen Clients für alle Spieler entfernen ([CVR-API](/wasm/api/cvr-bindings/#prop)). Die Bewegung anderer Spieler lässt sich ebenfalls nicht direkt ändern. Jeder Client kann nur seinen eigenen lokalen Spieler bewegen. Dazu wird eine Nachricht an den Client des betreffenden Spielers gesendet, der die Bewegung lokal ausführt.

Weltskripte können weder Portale erstellen noch Props spawnen. Der Zugriff auf Dateisystem und Netzwerk ist auf `FileStorage` und `Networking` beschränkt. Zu den Weltberechtigungen gehört HTTPS Requests, doch das aktuelle CCK-Modul enthält keine API für entsprechende Anfragen aus Skripten. `[DefaultExecutionOrder]` lässt sich kompilieren, bleibt im aktuellen CCK jedoch wirkungslos und bestimmt weder die Reihenfolge eigener Skripte noch die anderer Abläufe. Ist eine bestimmte Reihenfolge erforderlich, lässt sich ein Skript aus einem anderen aufrufen.

## Bewährte Ansätze für Weltskripte [#patterns-that-work]

Berechtigungen werden einmal in `Start` angefordert. Das Skript reagiert in `OnWorldPermissionsChanged` auf die gespeicherten Entscheidungen beim Laden der Welt und auf jede spätere Übernahme geänderter Berechtigungen durch den Spieler.

Für den gemeinsamen Zustand, etwa Punktestand, Zug oder Spielphase, sollte ein einzelner Spieler zuständig sein. Da `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler zurückgibt, wählt jeder Client aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID. Alle Clients ermitteln so denselben Spieler (die Hilfsfunktion steht unter [Netzwerk](/wasm/networking#authority-patterns)). Bei jeder eingehenden Nachricht wird geprüft, ob der Absender der erwartete zuständige Spieler ist. Nachrichten werden mit `BufferWriter` geschrieben und mit `BufferReader` gelesen. Ein Tag aus einem Byte und wenige Werte ergeben ein kompakteres und besser vorhersehbares Format als JSON.

Da `FileStorage.WriteFile` die gesamte Datei neu schreibt, wird nur bei relevanten Ereignissen oder in festen Zeitabständen gespeichert. Speichervorgänge in jedem Frame sind zu vermeiden. Auch der Text im HUD wird nur bei Zustandsänderungen aktualisiert. Beim Spielende werden Änderungen am Spieler mit `LocalPlayer.CharacterController.Reset()` oder `ResetOverrideGravity()` zurückgesetzt.

## Häufige Fehler [#common-mistakes]

Der Arbeitsaufwand innerhalb eines einzelnen Ereignisses muss begrenzt bleiben. Das Durchsuchen langer Spielerlisten oder das Erstellen großer temporärer Objekte in jedem Frame ist daher zu vermeiden. Jeder Aufruf eines Weltskripts erhält ein Zeitbudget zwischen 10 und 200 ms. Wird es überschritten, bricht das Spiel den Aufruf ab und meldet einen Fehler im Spiellog. [Grenzwerte](/wasm/limits/) nennt die einzelnen Werte, [Performance](/wasm/performance/) beschreibt Maßnahmen zur Einhaltung des Budgets.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` und `OnGUI` werden nie aufgerufen. Unitys `[RuntimeInitializeOnLoadMethod]` und das Attribut `[WasmRuntimeInitializeOnLoadMethod]` des CCK stehen Skripten nicht zur Verfügung und lassen sich nicht kompilieren. Initialisierungscode gehört daher in `Awake` oder `Start`.

`Time.time` zählt die Sekunden seit dem Spielstart und eignet sich daher weder als sitzungsübergreifende Zeitbasis noch zum Vergleich zwischen Clients. Die tatsächliche UTC-Zeit steht Skripten über `DateTimeOffset.UtcNow` zur Verfügung.

## Funktionstest von Weltskripten [#testing-world-scripts]

Build & Test im CCK-Builder lädt die Welt auf dem eigenen Client. Damit lassen sich Einzelspielerlogik, Spielstände und Berechtigungsanfragen testen. Zum Testen von Netzwerkfunktionen wird die Welt hochgeladen und dieselbe Instanz mit einem zweiten Client betreten (durch einen anderen Spieler oder mit einem zweiten Account). Um gespeicherte Dateien und Berechtigungsentscheidungen einer Welt zurückzusetzen, wird ihr Ordner unter `%LOCALAPPDATA%\ChilloutVR\WorldData\` wie unter [05: Notizblock mit Dateispeicher](../05-file-storage-notepad.md) beschrieben gelöscht. Build & Test verwendet eine eigene Welt-ID und damit einen anderen Ordner als die hochgeladene Welt.

## Spielbeispiele [#examples-in-this-section]

| Beispiel | Inhalt |
|---------|---------------|
| [Clicker-Spiel](/wasm/examples/world/clicker/) | Spiel mit einer Schaltfläche, bei dem ein steigender Zählerstand ab bestimmten Schwellenwerten neue Inhalte freischaltet. |
| [Idle-Spiel](/wasm/examples/world/idle/) | Zeitabhängige Ressourcenerzeugung einschließlich Offline-Fortschritt. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Verzweigter Dialogbaum mit schrittweise eingeblendetem Text. |
| [Rundenbasiertes Spiel](/wasm/examples/world/turn-based/) | Spiel auf einem Raster für zwei Spieler, bei dem der zuständige Spieler jeden Zug prüft. |
| [Rollenspiel](/wasm/examples/world/rpg/) | Charakterwerte, Stufenaufstiege sowie Speichern und Laden von Spielständen im Einzelspielermodus. |
| [Mehrspieler-Rollenspiel](/wasm/examples/world/networked-rpg/) | Mehrspielervariante, in der ein zuständiger Spieler den Gruppenzustand verwaltet. |

## Verwandte Themen [#related]

[Berechtigungen](/wasm/permissions/) beschreibt das Zugriffsmodell und [Weltberechtigungen](/wasm/world-permissions/) die Berechtigungsentscheidungen des Spielers. Informationen zu Spielständen stehen unter [Dateispeicher](/wasm/file-storage/), zum Austausch von Nachrichten zwischen Clients unter [Netzwerk](/wasm/networking/).
