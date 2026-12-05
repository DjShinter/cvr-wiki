---
title: Beispiele im Weltkontext
description: "Welche zusätzlichen Möglichkeiten WASM-Skripte in Welten gegenüber Props haben, wo ihre Grenzen liegen und welche Spielbeispiele es gibt."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Weltskripte haben Zugriff auf alle Bindungen, die auch Props haben. Dazu kommen `FileStorage` (mit Berechtigung), `WorldPermissions`, `WorldSettings`, `World` und die Unity-Typen, die Welten vorbehalten sind. Die Prüfung des Geltungsbereichs lässt Schreibzugriffe auf Szenenobjekte zu, solange das Ziel zur geladenen Weltszene gehört. Die meisten Spiele gehören in eine Welt, weil sie Daten dauerhaft speichern und einen gemeinsamen Spielzustand brauchen, für den ein Spieler zuständig ist.

## Was Weltskripte können

Ein Weltskript kann alles, was ein Prop-Skript kann. Über `LocalPlayer.CharacterController` kann es außerdem den lokalen Spieler bewegen und dessen Bewegungsparameter einstellen. Dafür gibt es unter anderem `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` und `IgnoreCollision`. `LocalPlayer.Respawn()` lässt den Spieler neu spawnen.

Mit `FileStorage` speicherst du Daten pro Welt. Dafür brauchst du `FileStorageApiAllowed` und im aktuellen Spielbuild zusätzlich `FileStorageReadRawFiles`, wenn du Dateien anlegen willst. Mit `WorldPermissions.Request(...)` bittest du den Spieler um Zugriff auf seine Identität, HTTP oder den Dateispeicher. `WorldSettings.SetPropVisibility` und `WorldSettings.SetPlayerVisibility` funktionieren. Für die übrigen `WorldSettings`-Methoden in den CCK-Stubs (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) gibt es noch keine Hostbindung. Ihre Aufrufe bleiben ohne Wirkung. Ein Weltskript kann außerdem `World.GetCurrentWorld().Name` und `ContentId` lesen.

Ein Weltskript kann Transforms in der Weltszene lesen und ändern (Geltungsbereich `Self`), Portale mit `Portal.SetPosition` / `SetRotation` verschieben oder drehen und `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` und `RenderParams` verwenden.

Mit `CVRInput.Set*` änderst du Eingaben in einer Methode namens `OnInputReady()`. Die Welt-VM kopiert die Werte direkt nach diesem Ereignis ins Spiel zurück. Ohne die Methode werden keine Werte zurückkopiert.

## Grenzen von Weltskripten

Ein Weltskript kann die Hierarchie des Avatars eines anderen Spielers nicht ändern. Der Avatar zählt als fremder Inhalt, daher schlägt die Prüfung des Geltungsbereichs fehl. Jeder Client kann außerdem nur seinen lokalen Spieler bewegen. Wenn du einen anderen Spieler bewegen willst, sende dessen Client eine Nachricht und lass ihn die Bewegung ausführen.

Ein Weltskript kann weder Portale erstellen noch Props spawnen. Auf Dateien und das Netzwerk greift es nur über `FileStorage`, `Networking` und die HTTP-Berechtigung zu. Die Ausführungsreihenfolge gegenüber Unity- oder CVR-Systemen kannst du ebenfalls nicht ändern. `[DefaultExecutionOrder]` bestimmt die Reihenfolge der Behaviours nur innerhalb derselben VM.

## Mit den Einschränkungen arbeiten

Fordere Berechtigungen einmal in `Start` an und prüfe sie in `OnWorldPermissionsChanged` erneut.

Bestimme für den gemeinsamen Zustand, etwa Punktestand, Zug oder Spielphase, einen zuständigen Spieler. `Networking.GetInstanceOwner()` liefert im aktuellen Spielbuild keinen echten Spieler. Lass deshalb jeden Client aus `Player.GetAllPlayers()` den Spieler mit der kleinsten Netzwerk-ID wählen. So wählen alle denselben Spieler. Unter [Netzwerk](/wasm/networking#authority-patterns) findest du die Hilfsfunktion dafür. Prüfe bei jeder eingehenden Nachricht, ob sie vom erwarteten zuständigen Spieler kommt. Das kann der so ermittelte oder ein festgelegter Spieler sein. Packe Nachrichten mit `BufferWriter` und lies sie mit `BufferReader`. Ein Tag von einem Byte und ein paar primitive Werte brauchen weniger Platz als JSON und haben ein eindeutiges Binärformat.

`FileStorage.WriteFile` schreibt die ganze Datei neu. Speichere daher bei wichtigen Ereignissen oder mit einem Timer, der erst nach einer kurzen Pause ohne weitere Änderungen auslöst. Aktualisiere auch den TMP-Text im HUD nur, wenn sich der Zustand ändert. Wenn das Spiel endet, setze deine Änderungen am Spieler mit `LocalPlayer.CharacterController.Reset()` oder `ResetOverrideGravity()` zurück.

## Häufige Fehler

Begrenze den Aufwand pro Frame. Durchsuche zum Beispiel nicht in jedem Frame die Spielerliste und lege nicht ständig temporäre Objekte an. Jeder Aufruf vom Host in den Gast hat ein Epoch-Budget (im aktuellen Spielbuild 50 ms für Welt-VMs). Ist es aufgebraucht, löst die VM einen Trap aus. Unter [Performance](/wasm/performance/) erfährst du, wie du im Budget bleibst.

`OnApplicationQuit` und die übrigen nicht erlaubten Ereignisse werden nie ausgelöst. Auch Unitys `[RuntimeInitializeOnLoadMethod]` führt deinen Code nicht aus. Verwende `Start` oder `[WasmRuntimeInitializeOnLoadMethod]` aus dem CCK.

`Time.time` setzt sich mit der Szene zurück und eignet sich daher nicht zum Messen der tatsächlichen Zeit. Verwende `DateTimeOffset.UtcNow`, wenn du Zeit über mehrere Sitzungen hinweg messen willst.

## Beispiele auf dieser Seite

| Beispiel | Was es zeigt |
|---------|---------------|
| [Clicker](/wasm/examples/world/clicker/) | Ein Button erhöht den Zähler und schaltet bei bestimmten Zählerständen Objekte frei. |
| [Idle-Spiel](/wasm/examples/world/idle/) | Ressourcen sammeln sich mit der Zeit an, auch während der Spieler offline ist. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Verzweigte Dialoge mit Text, der nach und nach sichtbar wird. |
| [Rundenbasiertes Spiel](/wasm/examples/world/turn-based/) | Zwei Spieler spielen auf einem Raster. Ein zuständiger Spieler prüft jeden Zug. |
| [Rollenspiel](/wasm/examples/world/rpg/) | Charakterwerte, Stufenaufstiege sowie Speichern und Laden im Einzelspieler-Modus. |
| [Mehrspieler-Rollenspiel](/wasm/examples/world/networked-rpg/) | Mehrspieler-Version, in der ein zuständiger Spieler den Zustand der Gruppe verwaltet. |

## Siehe auch

Unter [Berechtigungen](/wasm/permissions/) findest du das Zugriffsmodell und unter [Weltberechtigungen](/wasm/world-permissions/) die Funktionen, für die der Spieler seine Zustimmung geben muss. Unter [Dateispeicher](/wasm/file-storage/) geht es um Spielstände und unter [Netzwerk](/wasm/networking/) um Nachrichten zwischen Clients.
