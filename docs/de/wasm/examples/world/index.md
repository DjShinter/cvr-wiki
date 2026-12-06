---
title: Beispiele im Weltkontext
description: "Möglichkeiten und Grenzen von WASM-Skripten in Welten im Vergleich zu Props sowie eine Übersicht aller Spielbeispiele."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Weltskripte können sämtliche Bindungen für Props verwenden und haben darüber hinaus Zugriff auf `FileStorage` (mit Berechtigung), `WorldPermissions`, `WorldSettings`, `World` und die Unity-Typen, die nur in Welten verfügbar sind. Schreibzugriffe auf Szenenobjekte liegen im Geltungsbereich, sofern das Ziel zur geladenen Weltszene gehört. Die meisten Spiele eignen sich für eine Umsetzung in einer Welt, weil sie Daten dauerhaft speichern und einen gemeinsamen Spielzustand benötigen, den ein zuständiger Spieler verwaltet.

## Möglichkeiten von Weltskripten [#what-world-scripts-can-do]

Weltskripte können alles, was Prop-Skripte können. Darüber hinaus lässt sich mit `LocalPlayer.CharacterController` der lokale Spieler bewegen und sein Bewegungsverhalten ändern. Dafür gibt es unter anderem die Methoden `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` und `IgnoreCollision`. `LocalPlayer.Respawn()` löst den Respawn aus.

Mit `FileStorage` lassen sich Spielstände pro Welt speichern. Voraussetzung dafür ist `FileStorageApiAllowed` und zum Anlegen von Dateien im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles`. Über `WorldPermissions.Request(...)` lässt sich die Zustimmung des Spielers einholen, um auf seine Benutzeridentität oder den Dateispeicher zuzugreifen oder HTTP-Anfragen zu senden. Die Sichtbarkeit von Props und Spielern lässt sich mit `WorldSettings.SetPropVisibility` und `WorldSettings.SetPlayerVisibility` ändern. Die übrigen `WorldSettings`-Methoden in den CCK-Stubs (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) bleiben wirkungslos, weil die Hostbindungen dafür noch fehlen. Außerdem kann ein Weltskript `World.GetCurrentWorld().Name` und `ContentId` auslesen.

Weltskripte können Transforms der Weltszene im Geltungsbereich `Self` lesen und ändern, mit `Portal.SetPosition` und `SetRotation` Portale verschieben und drehen sowie `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` und `RenderParams` verwenden.

Mit `CVRInput.Set*` lassen sich in einer Methode namens `OnInputReady()` Eingabewerte setzen. Die Welt-VM kopiert die Werte unmittelbar nach dem Ereignis ins Spiel zurück. Fehlt die Methode, werden keine Werte zurückkopiert.

## Grenzen von Weltskripten [#what-world-scripts-still-cannot-do]

Da die Avatare anderer Spieler als fremde Inhalte gelten, scheitern Änderungen an ihrer Hierarchie an der Prüfung des Geltungsbereichs. Auch die Bewegung eines anderen Spielers lässt sich nur über dessen Client veranlassen, weil jeder Client ausschließlich seinen eigenen Spieler bewegen darf. Dazu erhält der betroffene Client eine Nachricht und führt die Bewegung lokal aus.

Weltskripte können weder Portale erstellen noch Props spawnen. Der Zugriff auf Dateisystem und Netzwerk ist auf `FileStorage`, `Networking` und die HTTP-Berechtigung beschränkt. Auch die Ausführungsreihenfolge gegenüber Unity- oder CVR-Systemen lässt sich nicht ändern, da `[DefaultExecutionOrder]` nur die Reihenfolge der Behaviours innerhalb einer VM festlegt.

## Bewährte Ansätze für Weltskripte [#patterns-that-work]

Berechtigungen werden einmal in `Start` angefordert und in `OnWorldPermissionsChanged` erneut geprüft.

Für den gemeinsamen Zustand, etwa Punktestand, Zug oder Spielphase, ist ein einzelner Spieler zuständig. Da `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler zurückgibt, wählt jeder Client aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID. Damit fällt die Wahl auf allen Clients gleich aus. Die passende Hilfsfunktion ist unter [Netzwerk](/wasm/networking#authority-patterns) beschrieben. Bei jeder eingehenden Nachricht wird geprüft, ob sie vom zuständigen Spieler stammt, der auf diese Weise ermittelt oder vorab festgelegt wurde. Nachrichten werden mit `BufferWriter` geschrieben und mit `BufferReader` gelesen. Ein Tag-Byte und wenige primitive Werte ergeben ein deterministisches Binärformat, das weniger Speicherplatz braucht als JSON.

Weil `FileStorage.WriteFile` bei jedem Aufruf die gesamte Datei neu schreibt, wird nur bei relevanten Ereignissen oder nach einer kurzen Pause ohne weitere Änderungen gespeichert. Auch der TMP-Text im HUD wird nur bei Zustandsänderungen aktualisiert. Änderungen am Spieler werden am Ende des Spiels mit `LocalPlayer.CharacterController.Reset()` oder `ResetOverrideGravity()` zurückgesetzt.

## Häufige Fehler [#common-mistakes]

Der Aufwand pro Frame muss begrenzt bleiben, etwa beim Durchsuchen der Spielerliste oder beim Anlegen temporärer Objekte. Jeder Aufruf vom Host in den Gast hat ein Epoch-Budget, das im aktuellen Spiel-Build für Welt-VMs 50 ms beträgt. Ist dieses Budget ausgeschöpft, löst die VM einen Trap aus. Die Seite zur [Performance](/wasm/performance/) beschreibt, wie sich das Budget einhalten lässt.

Weder `OnApplicationQuit` noch die übrigen unzulässigen Ereignisse werden zugestellt. Auch Unitys `[RuntimeInitializeOnLoadMethod]` führt den Skriptcode nicht aus. Für die Initialisierung eignen sich `Start` oder `[WasmRuntimeInitializeOnLoadMethod]` aus dem CCK.

Da `Time.time` beim Laden der Szene zurückgesetzt wird, eignet sich der Wert nicht als sitzungsübergreifende Zeitbasis. Die dafür benötigte Uhrzeit liefert `DateTimeOffset.UtcNow`.

## Spielbeispiele [#included-in-this-book]

| Beispiel | Inhalt |
|---------|---------------|
| [Clicker-Spiel](/wasm/examples/world/clicker/) | Eine Schaltfläche erhöht den Zählerstand, sodass bei festgelegten Schwellenwerten Objekte freigeschaltet werden. |
| [Idle-Spiel](/wasm/examples/world/idle/) | Zeitabhängiger Ressourcenzuwachs einschließlich Offline-Fortschritt. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Ein verzweigter Dialogbaum, dessen Texte nach und nach eingeblendet werden. |
| [Rundenbasiertes Spiel](/wasm/examples/world/turn-based/) | Spiel auf einem Raster für zwei Spieler, bei dem der zuständige Spieler jeden Zug prüft. |
| [Rollenspiel](/wasm/examples/world/rpg/) | Charakterwerte, Stufenaufstiege und das Speichern und Laden von Spielständen im Einzelspielermodus. |
| [Mehrspieler-Rollenspiel](/wasm/examples/world/networked-rpg/) | Mehrspieler-Version, in der ein zuständiger Spieler den Zustand der Gruppe verwaltet. |

## Verwandte Themen [#related]

Unter [Berechtigungen](/wasm/permissions/) ist das Zugriffsmodell beschrieben. Die Seite [Weltberechtigungen](/wasm/world-permissions/) führt die Funktionen auf, denen der Spieler zustimmen muss. Informationen zu Spielständen stehen unter [Dateispeicher](/wasm/file-storage/), Einzelheiten zum Nachrichtenaustausch zwischen Clients unter [Netzwerk](/wasm/networking/).
