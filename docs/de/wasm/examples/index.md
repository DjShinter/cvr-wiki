---
title: Beispiele
description: Sechs aufeinander aufbauende WASM-Beispiele von der Logausgabe bis zum gemeinsamen Zustand im Netzwerk, dazu Beispiele für Avatare, Props und Welten sowie UdonSharp-Portierungen.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Die sechs eigenständigen Skripte zeigen typische Einsatzbereiche für WASM in ChilloutVR. Sie reichen von einfachen Logausgaben bis zu einem gemeinsamen Zustand im Netzwerk. Dazu kommen Beispiele für Avatare, Props und Welten sowie [UdonSharp-Portierungen](/wasm/examples/ports/) für Creator, die von VRChat kommen. Alle Beispiele sind für CCK 4.0.3-Preview.2-WASM ausgelegt.

## Beispiele verwenden

1. Füge in deinem Unity-Projekt mit dem Paket `CVR.CCK.Wasm` einen `CCKWasmProjectDescriptor` zum Wurzelobjekt der Welt oder des Props hinzu.
2. Kopiere die `.cs`-Datei des Beispiels in den Ordner `Assets/` deines Projekts.
3. Füge die Komponente einem GameObject in der Welt oder im Prop hinzu oder trage das Skript in die Liste `includedScripts` des Projektdeskriptors ein.
4. Weise die serialisierten Referenzen im Inspector zu, etwa TMP-Text, Buttons, Transforms und das Array mit den Kontrollpunkten.
5. Baue den Inhalt über das CCK. Der Build kompiliert alle eingebundenen Skripte zu einem Modul für den Inhalt und bindet es zur Laufzeit ein.

## Die Beispiele

Jedes Beispiel knüpft an das vorherige an. Wenn du mit WASM-Skripting anfängst, geh sie der Reihe nach durch.

| Nr. | Beispiel | Kontext | Zeigt |
| --- | --- | --- | --- |
| 01 | [Hallo Welt](/wasm/examples/01-hello-world/) | Welt, Prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klickzähler](/wasm/examples/02-click-counter/) | Welt | Umleitung von `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Zeitgesteuerte Animation](/wasm/examples/03-timed-animator/) | Welt, Prop | Animation eines Transforms über `Update`, Steuerung zur Laufzeit, Schreibzugriffe im Geltungsbereich `Self` |
| 04 | [Rennsystem mit Runden](/wasm/examples/04-racing-system/) | Welt | Mehrere Skripte, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, Rundenprüfung, HUD |
| 05 | [Notizblock mit Dateispeicher](/wasm/examples/05-file-storage-notepad/) | Welt | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, Betrieb mit eingeschränkten Funktionen |
| 06 | [Vernetzter Klickzähler](/wasm/examples/06-networked-counter/) | Welt | `Networking.SendMessage` und `OnReceiveMessage`, `BufferWriter` / `BufferReader`, Zuständigkeit nach niedrigster Netzwerk-ID, Synchronisierung bei Beitritt und Übergabe über `OnPlayerJoined` / `OnPlayerLeft` |

## Beispiele nach Kontext

Die kürzeren Skripte sind nach dem Inhaltstyp geordnet, in dem sie laufen. Beispiele gibt es für [Avatare](/wasm/examples/avatar/), [Props](/wasm/examples/prop/) und [Welten](/wasm/examples/world/).

## UdonSharp-Portierungen

Wenn du ein Projekt aus VRChat übernimmst, findest du in der [Übersicht der Portierungen](/wasm/examples/ports/) fünf Community-Pakete (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) und [sechs Codebeispiele aus der VRChat-Dokumentation](/wasm/examples/ports/snippets/) für CVR WASM. Dort steht auch, was sich direkt übernehmen lässt und was du anpassen musst.

## Vor dem Build

Achte darauf, dass das Paket `CVR.CCK.Wasm` importiert ist. Beim ersten Build werden die Build-Werkzeuge heruntergeladen und unter `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` zwischengespeichert. Dadurch sind spätere Builds schneller.

Avatare und Props verwenden dieselben Bindungen. Welten haben zusätzlich `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` und Unity-Typen, die nur in Welten verfügbar sind (`Graphics`, `ComputeShader`, `Input`, ...). Ruft ein Prop- oder Avatar-Modul etwas auf, das nur in Welten verfügbar ist, ersetzt ein leerer Stub den Aufruf und liefert einen Standardwert zurück. Bei Avataren löst im aktuellen Spielbuild jeder Member mit Zugriffsprüfung eine Ausnahme aus. Deshalb schlagen dort die meisten Unity-Aufrufe fehl. Näheres findest du unter [Beispiele im Avatarkontext](/wasm/examples/avatar/).

Für alle Beispiele gilt das [Berechtigungsmodell](/wasm/permissions/). Schreibzugriffe sind nur auf Ziele innerhalb deiner eigenen Inhalte möglich. Manche Aufrufe brauchen zusätzlich einen bestimmten Besitzerkontext.

## Siehe auch

Unter [Ein WASM-Skript schreiben](/wasm/authoring/) findest du den grundlegenden Ablauf. [Ereignisse](/wasm/events/) listet die Methodennamen auf, nach denen der Build sucht. Die [API-Referenz](/wasm/api/) hilft dir, die Typen der einzelnen Beispiele zu finden.
