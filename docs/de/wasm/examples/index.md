---
title: Beispiele
description: Sechs aufeinander aufbauende WASM-Beispiele von der Logausgabe bis zur Synchronisierung über das Netzwerk, ergänzt durch Skripte für Avatare, Props und Welten sowie UdonSharp-Portierungen.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Diese sechs vollständigen Skripte decken typische Aufgaben in CVR WASM ab, von der Logausgabe bis zur Synchronisierung eines gemeinsamen Zustands für alle Spieler einer Instanz. Hinzu kommen Kurzbeispiele für Avatare, Props und Welten sowie [UdonSharp-Portierungen](/wasm/examples/ports/) für den Umstieg von VRChat. Alle Beispiele sind auf CCK 4.0.3-Preview.2-WASM abgestimmt und wurden mit dem Spiel-Build public-scripting 27800895 abgeglichen.

## Einrichtung im Unity-Projekt [#how-to-use-an-example]

1. Das CCK mit dem Paket `CVR.CCK.Wasm` in das Unity-Projekt importieren.
2. Das Skript des Beispiels in den Projektordner `Assets/` kopieren. Alle Skripte stehen auch unter `/assets/examples/` bereit und lassen sich über den Link auf der jeweiligen Seite herunterladen.
3. Die Komponente einem GameObject in der Welt, im Prop oder im Avatar hinzufügen, wie bei der Szeneneinrichtung auf der jeweiligen Seite beschrieben.
4. Die Felder im Inspector belegen (Beschriftungen, Schaltflächen, Transforms, Arrays mit Kontrollpunkten) und gegebenenfalls die Schaltflächen mit den Skriptmethoden verbinden.
5. Den Inhalt mit dem CCK erstellen und wie im Testabschnitt der jeweiligen Seite beschrieben im Spiel prüfen.

Für diese Beispiele ist kein `CCK Wasm Project Descriptor` erforderlich. Beim Build kompiliert das CCK alle im Inhalt gefundenen `WasmBehaviour`-Komponenten zu einem Modul. Der Deskriptor wird nur dann am Wurzelobjekt des Inhalts hinzugefügt, wenn zusätzliche Skriptdateien kompiliert, Präprozessorsymbole für das Projekt festgelegt oder Enable Debugging bzw. Enable Reflection aktiviert werden sollen.

## Beispielreihe [#the-examples]

Jedes Beispiel erweitert die Konzepte des vorherigen. Für den Einstieg in das WASM-Skripting empfiehlt sich deshalb die angegebene Reihenfolge.

| Nr. | Beispiel | Inhaltstyp | Inhalt |
| --- | --- | --- | --- |
| 01 | [Hallo Welt](/wasm/examples/01-hello-world/) | Welt, Prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klickzähler](/wasm/examples/02-click-counter/) | Welt | Aufruf von Skriptmethoden über eine Schaltfläche, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Zeitgesteuerte Animation](/wasm/examples/03-timed-animator/) | Welt, Prop | Transform-Animation über `Update`, Aufruf von Methoden über Schaltflächen, Schreibzugriffe auf Objekte im eigenen Inhalt |
| 04 | [Rundenrennen](/wasm/examples/04-racing-system/) | Welt | Zusammenspiel zweier Skripte, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, Prüfung der Rennrunden, HUD |
| 05 | [Notizblock mit Dateispeicher](/wasm/examples/05-file-storage-notepad/) | Welt | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, Weiterbetrieb bei Ablehnung durch den Spieler |
| 06 | [Vernetzter Klickzähler](/wasm/examples/06-networked-counter/) | Welt | `Networking.SendMessage` und `OnReceiveMessage`, `BufferWriter` und `BufferReader`, Auswahl eines zuständigen Spielers anhand der niedrigsten Netzwerk-ID, Wechsel der Zuständigkeit in `OnPlayerJoined` und `OnPlayerLeft` |

## Kurzbeispiele nach Inhaltstyp [#context-packs]

Die kürzeren Skripte sind nach dem Inhaltstyp gruppiert, auf dem sie laufen: [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) und [Welt](/wasm/examples/world/).

## UdonSharp-Portierungen [#udonsharp-ports]

Für die Übernahme von VRChat-Projekten werden in der [Übersicht der Portierungen](/wasm/examples/ports/) fünf Community-Pakete (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) und [sechs Codebeispiele aus der VRChat-Dokumentation](/wasm/examples/ports/snippets/) vorgestellt, die auf CVR WASM übertragen wurden. Die zugehörigen Hinweise erläutern, welche Funktionen sich übernehmen lassen und welche nicht.

## Voraussetzungen und Hinweise zum Build [#before-you-build]

Beim ersten Build auf einem Rechner werden die Build-Werkzeuge nach `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` heruntergeladen, sodass dieser Build länger dauert. Bei späteren Builds werden dieselben Werkzeuge wiederverwendet.

Welche Aufrufe einem Skript offenstehen, hängt vom Inhaltstyp ab. Weltskripte bieten den größten Funktionsumfang. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, das Erstellen von Objekten (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) und Unity-Typen wie `Graphics`, `ComputeShader` und `Input` sind Welten vorbehalten. In Props und Avataren lassen sich diese Aufrufe zwar kompilieren, sie bleiben aber wirkungslos und liefern Standardwerte, wodurch Fehler unbemerkt bleiben können. Avatare unterliegen im aktuellen Spiel-Build noch weitreichenderen Einschränkungen, die in den [Beispielen im Avatarkontext](/wasm/examples/avatar/) erläutert werden.

Schreibzugriffe funktionieren nur auf Objekten im eigenen Inhalt. Ein Weltskript kann Objekte in der Szene der Welt ändern, ein Prop-Skript Objekte unterhalb des eigenen Props. Jeder Änderungsversuch an anderen Objekten löst eine entsprechende Ausnahme aus. Die Seite [Berechtigungen](/wasm/permissions/) erläutert die Regeln.

## Tests im Spiel [#testing]

Build & Test im CCK-Builder erstellt eine Welt oder einen Avatar und öffnet den Inhalt in ChilloutVR auf dem eigenen Rechner. Falls das Spiel noch nicht läuft, wird es gestartet. So lassen sich die meisten Beispiele am schnellsten prüfen. Eine Ausnahme bilden Props, die Build & Test im aktuellen Spiel-Build nicht spawnt (ChilloutVR zeigt "Loading local test prop" an, ohne dass etwas erscheint). Ein Prop muss deshalb hochgeladen und gespawnt werden. Für Beispiele mit Netzwerksynchronisierung wird ein zweiter Client in derselben Instanz benötigt (ein weiterer Spieler oder ein zweites Konto). Die Inhalte werden dazu hochgeladen und beide Clients treten derselben Instanz bei. Bei einem Prop muss der zweite Spieler mit dem ersten befreundet sein oder den Filter Scripts für Props auf Show einstellen, damit sein Client das Skript ausführt. Ausgaben von `Debug.Log` und Skriptausnahmen erscheinen im Spiellog, dessen Speicherort unter [Spiellogs](/logs/) beschrieben ist.

## Verwandte Themen [#related]

Die Seite [WASM-Skripterstellung](/wasm/authoring/) erläutert den Arbeitsablauf, [Ereignisse](/wasm/events/) führt die verfügbaren Methodennamen für Skripte auf und die [API-Übersicht](/wasm/api/) verweist auf die in den Beispielen verwendeten Typen.
