---
title: Beispiele
description: Sechs aufeinander aufbauende WASM-Beispiele von der Logausgabe bis zur Synchronisierung über das Netzwerk, ergänzt durch Skripte für Avatare, Props und Welten sowie UdonSharp-Portierungen.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Die sechs eigenständigen Skripte decken typische Aufgaben in CVR WASM ab, von der Logausgabe bis zur Synchronisierung eines gemeinsamen Zustands über das Netzwerk. Hinzu kommen Skripte für Avatare, Props und Welten sowie [UdonSharp-Portierungen](/wasm/examples/ports/) für den Umstieg von VRChat. Alle Beispiele sind auf CCK 4.0.3-Preview.2-WASM abgestimmt.

## Einrichtung im Unity-Projekt [#how-to-use]

1. In einem Unity-Projekt mit dem Paket `CVR.CCK.Wasm` dem Wurzelobjekt der Welt oder des Props einen `CCKWasmProjectDescriptor` hinzufügen.
2. Die `.cs`-Datei des Beispiels in den Projektordner `Assets/` kopieren.
3. Die Komponente einem GameObject in der Welt oder im Prop hinzufügen oder das Skript in die Liste `includedScripts` des Projektdeskriptors eintragen.
4. Die serialisierten Referenzen im Inspector zuweisen, etwa TMP-Text, Schaltflächen, Transforms und das Array der Kontrollpunkte.
5. Den Inhalt über das CCK erstellen. Der Build kompiliert alle eingebundenen Skripte zu einem gemeinsamen Modul für den Inhalt und bindet dieses zur Laufzeit ein.

## Beispielreihe [#the-examples]

Jedes Beispiel baut auf dem vorherigen auf. Für den Einstieg in das WASM-Skripting empfiehlt sich daher die angegebene Reihenfolge.

| Nr. | Beispiel | Kontext | Inhalt |
| --- | --- | --- | --- |
| 01 | [Hallo Welt](/wasm/examples/01-hello-world/) | Welt, Prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klickzähler](/wasm/examples/02-click-counter/) | Welt | Umleitung des Unity-Ereignisses `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Zeitgesteuerte Animation](/wasm/examples/03-timed-animator/) | Welt, Prop | Transform-Animation in `Update`, Methoden zur Steuerung während der Laufzeit, Schreibzugriffe im Geltungsbereich `Self` |
| 04 | [Rundenrennen](/wasm/examples/04-racing-system/) | Welt | Zusammenspiel mehrerer Skripte, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, Prüfung der Rennrunden, HUD |
| 05 | [Notizblock mit Dateispeicher](/wasm/examples/05-file-storage-notepad/) | Welt | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, Weiterbetrieb mit eingeschränktem Funktionsumfang |
| 06 | [Vernetzter Klickzähler](/wasm/examples/06-networked-counter/) | Welt | `Networking.SendMessage` und `OnReceiveMessage`, `BufferWriter` / `BufferReader`, Auswahl des zuständigen Spielers anhand der niedrigsten Netzwerk-ID, Synchronisierung beim Beitritt und Wechsel der Zuständigkeit mit `OnPlayerJoined` / `OnPlayerLeft` |

## Kurzbeispiele nach Inhaltstyp [#context-packs]

Die kürzeren Beispiele sind danach gruppiert, in welchem Inhaltstyp die Skripte laufen. Es gibt eigene Sammlungen für [Avatare](/wasm/examples/avatar/), [Props](/wasm/examples/prop/) und [Welten](/wasm/examples/world/).

## UdonSharp-Portierungen [#udonsharp-ports]

Für die Übernahme von VRChat-Projekten stellt die [Übersicht der Portierungen](/wasm/examples/ports/) fünf Community-Pakete vor (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat). Dazu kommen [sechs Codebeispiele aus der VRChat-Dokumentation](/wasm/examples/ports/snippets/), die auf CVR WASM übertragen wurden. Die zugehörigen Hinweise erläutern, was sich direkt übernehmen lässt und wo Anpassungen nötig sind.

## Voraussetzungen und Hinweise zum Build [#before-you-build]

Das Paket `CVR.CCK.Wasm` muss importiert sein. Beim ersten Build lädt das CCK die Build-Werkzeuge herunter und legt sie unter `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` ab, sodass sie für spätere Builds bereits vorliegen und diese schneller laufen.

Avatare und Props nutzen dieselben Bindungen. Welten erhalten zusätzlich `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` und die Welten vorbehaltenen Unity-Typen (`Graphics`, `ComputeShader`, `Input`, ...). Ruft ein Prop- oder Avatar-Modul eine dieser APIs auf, übernimmt ein leerer Stub, der lediglich einen Standardwert zurückgibt. Bei Avataren löst im aktuellen Spiel-Build zudem jeder Aufruf mit Zugriffsprüfung eine Ausnahme aus, weshalb die meisten Unity-Aufrufe fehlschlagen. Die [Beispiele im Avatarkontext](/wasm/examples/avatar/) beschreiben diese Einschränkung im Detail.

Für alle Beispiele gilt das [Berechtigungsmodell](/wasm/permissions/). Schreibzugriffe setzen voraus, dass das Ziel innerhalb des eigenen Inhalts liegt. Manche Aufrufe erfordern außerdem einen bestimmten Besitzerkontext.

## Verwandte Themen [#related]

Die Seite [WASM-Skripterstellung](/wasm/authoring/) erläutert den grundlegenden Ablauf. Unter [Ereignisse](/wasm/events/) stehen die Methodennamen, nach denen der Build sucht. Die [API-Referenz](/wasm/api/) verweist auf die Typen, die in den Beispielen verwendet werden.
