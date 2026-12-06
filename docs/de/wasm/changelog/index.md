---
title: Versionsverlauf des WASM CCK
description: Alle Test-Builds des CVR WASM CCK bis 4.0.3-Preview.2-WASM im Abgleich mit den ausgelieferten Paketen.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Der Versionsverlauf erfasst alle Builds des CVR WASM CCK, die auf dem Branch für geschlossene Tests erschienen sind. Er reicht von `Preview.N-WASM.M` und `Release-WASM.M` über `4.0.2 Preview.N` bis zu den `4.0.3`-Builds, zuletzt `4.0.3-Preview.2-WASM`. Mit dem Umbau des Binders in 4.0.2 Preview.3 sind bereits erstellte Inhalte inkompatibel geworden. Vor dem Aktualisieren des CCK ist daher der Eintrag zu diesem Build zu beachten.

Die Einträge geben die vom Entwicklungsteam veröffentlichten Versionshinweise wieder und nennen die Steam-Build-ID, sofern eine vorliegt. Steam-Branch-Schlüssel wurden aus den Angaben entfernt. Branch-Namen und Build-IDs sind erhalten. Die Kennzeichnungen **[Bestätigt]** und **[Nicht angekündigt]** weisen auf Befunde aus dem Abgleich der Paketdaten mit den Chatbeiträgen des Entwicklungsteams hin.

## Versionen [#versions]

| Seite | Enthaltene Builds |
| --- | --- |
| [Builds des CCK 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (neuester Build) |
| [Builds des CCK 4.0.2](./4-0-2.md) | Preview.1 bis Preview.3-Wasm.44 |
| [Builds des CCK 4.0.1](./4-0-1.md) | Release-WASM.35 bis Release-WASM.38 |
| [Release-Builds des CCK 4.0.0](./4-0-0-release.md) | Release-WASM.28 bis Release-WASM.34 |
| [Preview-Builds des CCK 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 bis Preview.27-WASM.27 |

## Übersicht der Änderungen [#at-a-glance]

| Version | Build-ID | Wichtigste Änderungen |
| --- | --- | --- |
| Preview.11.WASM.1 | keine | Der erste Build lädt das WASM-Modul automatisch herunter und ermöglicht Methodenaufrufe in WASM über `[ExternallyVisible]`. |
| Preview.11-WASM.2 | keine | Lokale Tests, korrigierte Tests im Play Mode und ein Menüeintrag zum Erstellen eines WasmBehaviour. |
| Preview.11-WASM.3 | keine | Methodenaufrufe zwischen Interactable und WASM sind jetzt funktionsfähig. |
| Preview.11-WASM.4 | 20022802 | Der Build übernimmt die Änderungen aus develop und korrigiert die Initialisierung von `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Die Ereignisse `OnBecameVisible/Invisible` sind angebunden. In LocalPlayer kommen `GetPosition/GetRotation` hinzu. |
| Preview.11-WASM.6 | keine | Der Build behebt einen Fehler, durch den Welt-Builds Lightmap-Daten beschädigten, und ergänzt einen Projektdeskriptor. Unterstützung für Linux ist möglicherweise vorhanden. |
| Preview.12-WASM.8 | keine | Der Build enthält erstmals die Komponente `CCKWasmProjectDescriptor` und eine Option für ausführliche Ausgaben beim WASM-Build. |
| Preview.12-WASM.9 | keine | Die Bindungsdateien des Binders wurden neu generiert. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer erhält Eigenschaften mit `Get/Set`. Außerdem wurden Fehler im Quellcodegenerator behoben. |
| Preview.12-WASM.12 | keine | Der Build ergänzt Portalereignisse und Bindungen für `CustomRenderTexture`, `Texture2DArray` und `Texture3D`. Ein WasmBehaviour lässt sich ohne Reflection initialisieren. |
| Preview.12-WASM.13 | 20599241 | Fehler bei der Serialisierung von `List<Object>` und `List<WasmBehaviour>` sind behoben. |
| Preview.12-WASM.14 | 20599241 | **Einführung des Berechtigungssystems.** Ausnahmen in Bindungen werden an die VM weitergeleitet, und Structs lassen sich serialisieren. |
| Preview.12-WASM.15 | keine | Das WASM-Modul enthält Editor-Attribute nur noch bei gesetztem Präprozessorsymbol `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` erhält `Instantiate`, `AddComponent` und `GetComponent`. Die API für CVR-Eingaben kommt hinzu, und der Dateispeicher legt seinen Ordner an. |
| Preview.13-WASM.17 | 20940079 | Fehler bei VR-Eingaben und beim Umgang des Dateispeichers mit einem Nullzeiger für eine Datei sind behoben. |
| Preview.13-WASM.18 | 21097861 | Der Build ergänzt Bindungen für `GraphicsBuffer`, `GeometryUtility` und `CVRCamera` sowie Präprozessorsymbole für den Inhaltskontext von Skripten. |
| Preview.13-WASM.18.1 | keine | Der Konflikt mit der Newtonsoft.Json-Assembly ist behoben. |
| Preview.16-WASM.18.1 | keine | Der Build korrigiert Fehler beim Hochladen aus Unity 2022. |
| Preview.16-WASM.19 | keine | `Unity.Mathematics` kommt hinzu. Serialisierbare Typen lassen sich über mehrere partielle Deklarationen verteilen, und das Behaviour kommt ohne Reflection aus. |
| Preview.16-WASM.20 | keine | Vererbungsketten mit WasmBehaviour als Basistyp werden unterstützt. Außerdem wurden Fehler bei der Verwendung von `Object.Instantiate` ohne Reflection behoben. |
| Preview.16-WASM.20.1 | keine | Fehler bei Spielereignissen sind behoben. |
| Preview.16-WASM.20.2 | keine | Die Korrektur erfasst alle Ereignisse von WasmBehaviours. |
| Preview.16-WASM.21 | keine | Die Serialisierung wurde überarbeitet und ein Testframework ergänzt. UnityEvents lassen sich auch an WasmBehaviours serialisieren. |
| Preview.22-WASM.22 | 22346714 | **Einführung der API `WorldPermissions`.** Username und UserId erfordern die Berechtigung zum Zugriff auf die Benutzeridentität. Die Handle-Verwaltung wurde überarbeitet und Fuel durch Epochenunterbrechungen ersetzt. |
| Preview.27-WASM.23 | 22724834 | Neue APIs für Layer, die bei Kollisionen mit Props ausgeschlossen werden. |
| Preview.27-WASM.24 | 22727107 | Die API `WasmUtils` ermöglicht Kontextabfragen. Ausnahmen in Bindungen werden auf der Unity-Seite protokolliert. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer erhält `IgnoreCollision`, `SetHeadHiddenCamera` und `Respawn`. Die WorldSettings-API kommt hinzu, während ungenutzte Berechtigungs-Stubs für den Dateispeicher entfallen. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer erhält `SetPositionAndRotation` und `SignalDiscontinuity`. Networking bietet Methoden für die Serverzeit. |
| Preview.27-WASM.27 | 22810120 | **Inkompatible Änderung.** In den CVR-APIs treten `Get*()`-Methoden an die Stelle von Eigenschaften. Die Bindungen für `CVR.Avatar` sind verfügbar, und Username lässt sich ohne Berechtigung zum Zugriff auf die Benutzeridentität abrufen. |
| Release-WASM.28 | keine | **Erstes WASM CCK mit Release-Kennung.** Alle Ausnahmen werden in `ScriptException` gekapselt. Die Ausnahme enthält Quelldatei, Zeilennummer, eine Vorschau der betroffenen Zeile und den Stacktrace pro Frame. Das Laufzeitmodul wird von 0.0.65 auf 0.0.66 aktualisiert. |
| Release-WASM.29 | keine | Der Build korrigiert die Ausnahmebehandlung in Projekten mit umfangreichem Quellcode und aktualisiert das Laufzeitmodul von 0.0.66 auf 0.0.67. |
| Release-WASM.30 | keine | Fehler in den Unity-Mathematiktypen wurden behoben. Das Laufzeitmodul wird von 0.0.67 auf 0.0.68 aktualisiert. |
| Release-WASM.31 | 23402374 | **Erste Änderung am API-Umfang seit WASM.28.** Neu gebunden sind `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` und das Attribut `RequireComponent`. Außerdem wurde die Umleitung von Unity-Ereignissen überarbeitet, die auf Eigenschaften am Ziel-Behaviour verweisen. Das Laufzeitmodul wird von 0.0.68 auf 0.0.71 aktualisiert. |
| Release-WASM.32 | keine | **Neue CCK-Basisversion 4.0.1 statt 4.0.0.** Der überarbeitete Serializer behandelt Unitys Fake-Null korrekt und kapselt Referenzen in einem `.Value`-Wrapper. Der neue Generator für Preview-Dateinamen verwendet `PreviewNumber`. Die Menübeschriftung für `CVRLineRendererHelper` in `[AddComponentMenu]` ist korrigiert. Das Laufzeitmodul wird von 0.0.71 auf 0.0.72 aktualisiert. |
| Release-WASM.33 | keine | **Hotfix.** Bei einem Nullwert setzt der Serializer die Verarbeitung mit `continue` fort, wo zuvor ein `return` die Liste am ersten Null-Element abschnitt und gespeicherte Daten unbemerkt beschädigte. Der Build-Prozessor serialisiert jedes `WasmBehaviour` einmal vorab in ein Dictionary. Damit entfällt die separate Serialisierung pro Build-Ziel. Die Änderung betrifft nur den CCK-Editor. Das Laufzeitmodul bleibt auf Version 0.0.72. |
| Release-WASM.34 | keine | Referenzen auf `AnimationCurve` und `Gradient` gehen bei der Serialisierung von `WasmBehaviour` nicht mehr verloren. Das Laufzeitmodul wird von 0.0.72 auf 0.0.73 aktualisiert. |
| Release-WASM.35 | keine | Der Dateiname enthält nun `4.0.1`. Der Build-Prozessor behält die ursprüngliche Komponente, bis alle Referenzen auf die neue Komponente verweisen. Der Feldindex für UnityEvents ist korrigiert. |
| Release-WASM.36 | keine | **Inkompatible Änderung im Quellcode.** Rund 140 API-Elemente für die Spielerbewegung wechseln von `LocalPlayer` zur neuen API `LocalPlayer.CharacterController`. Das Laufzeitmodul hat die Version 0.0.75. |
| Release-WASM.38 | keine | **Inkompatible Änderung im Quellcode.** An die Stelle von `BufferReaderWriter` treten `BufferReader` und `BufferWriter` mit einem neuen Übertragungsformat. Das Netzwerkbudget vervierfacht sich, und beim Rendern mit der Kamera sind Callbacks verfügbar. `GetComponent(string)` entfällt. Das Laufzeitmodul hat die Version 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 erhält die Dateinamenskennung `CCK_WASM_` sowie Bindungen für TMP_Dropdown und TMP_InputField und für `Selectable`, `Slider` und `Toggle` aus UGUI. Die bisherigen Hostfunktionen für `LocalPlayer` entfallen. Hinzu kommen die Komponente `CVRContentPlacard` und strengere Prüfungen für den Dateispeicher. |
| 4.0.2 Preview.2 | 25082814 | Die Änderungen betreffen nur das CCK. Für Welt-Builds ist Force Text nicht mehr erforderlich, und die Beleuchtungsdaten lassen sich auch in binären Szenen klonen. |
| 4.0.2 Preview.3 | 25084587 | **Inkompatible Änderung durch den Umbau des Binders.** Welt-Linker und Prop-Linker sind getrennt, alle Hostfunktionen wurden umbenannt, und Zeichenketten werden in UTF-8 übertragen. Hinzu kommen Handles mit Versionsnummer, ein Rechenbudget, Schutzklassen und eine von CVR erstellte Wasmtime-Bindung. Bereits hochgeladene Inhalte benötigen einen neuen Build. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Inkompatible Änderung für Props.** `GameObject.AddComponent` ist nur noch in Welten verfügbar. Auch das wieder gebundene `RenderParams` ist auf Welten beschränkt. `TriggerScriptEvent` verarbeitet Objektargumente wieder korrekt. Das Laufzeitmodul hat die Version 0.0.86. |
| 4.0.3-Preview.2-WASM | nicht dokumentiert | In CCK 4.0.3 bleiben die Bindungen unverändert. Für das Face-Tracking kommen Einträge pro Ausdruck und eine Validierung hinzu. Der Build prüft Update Mode im Animator, ergänzt Typen für Parameter Stream und behandelt Fehler bei WASM-Builds strenger. Der Dateispeicher wurde nur im CCK überarbeitet. Das Laufzeitmodul bleibt auf Version 0.0.86. |

Alle Builds der Reihe `Preview.27-WASM.2x` erschienen auf dem Steam-Branch `feature_wasm`. Die älteren Builds wurden vor der Zusammenlegung auf diesem Branch veröffentlicht. Mit `Release-WASM.28` entfällt erstmals das Präfix `Preview.N` im Dateinamen (`CCK_4.0.0_Release-WASM.28.unitypackage`), obwohl die APIs zu diesem Zeitpunkt noch in Entwicklung waren. Ab Release-WASM.35 enthält der Dateiname `4.0.1`. Für die Builds von 4.0.2 kehrt die Preview-Kennung mit `CCK_WASM_4.0.2_Preview.N.unitypackage` und später mit `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` zurück. Da das Entwicklungsteam ab Release-WASM.34 keine Versionshinweise veröffentlicht hat, beruhen diese Einträge vollständig auf den Paketinhalten. Für `Release-WASM.37` enthält das Archiv kein Paket.

## Client-Builds ohne neues CCK [#client-builds-without-a-cck]

Für die folgenden Client-Builds auf `feature_wasm` wurde kein neues CCK-Paket angekündigt. Die Spalte CCK nennt das Paket, das für den jeweiligen Build vorgesehen war.

| Veröffentlichungsdatum | Build-ID | CCK | Änderung |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Das Log zur Einrichtung der WasmVM ist übersichtlicher, und Module lassen sich unter Wine und Proton versuchsweise aus dem Cache laden. Lässt sich ein WasmBehaviour nicht instanziieren, wird nur dieses Behaviour deaktiviert. Die VM läuft weiter. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Arrays, Listen, Enums und WasmBehaviours werden wie in Unity serialisiert. WasmBehaviours müssen jetzt als `partial` deklariert und neu kompiliert werden. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Ein Fehler beim Anhängen des lokalen Spielers in `GetAllPlayers` ist behoben. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Jeder Aufruf von `Object.Instantiate` filtert jetzt die Komponenten und UnityEvents. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Ein Fehler ist behoben, durch den das Skriptkontextsystem beim Erstellen von Wrappern für Tausende Komponenten erheblich langsamer wurde. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Bei der Übergabe eines Objekts als Methodenparameter wird jetzt sein Geltungsbereich geprüft. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Erzeugt ein Konstruktor oder `Object.Instantiate` zur Laufzeit Unity-Objekte, werden diese zusammen mit dem Inhalt zerstört. Ein zweiter Build vom selben Tag dehnte dieses Verhalten auf `.materials` und `.mesh` aus. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Berechtigungen für Bindungen lassen sich für einzelne API-Elemente überschreiben. Die Bindungen für `GetComponent` im Besitzerkontext Any sind korrigiert. Auf die schreibgeschützten Bindungen für `Transform` und `Camera` lässt sich im Geltungsbereich Any zugreifen. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Der Build entspricht dem Stand des neuesten Nightly-Builds. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Der Build übernimmt den Stand des neuesten Nightly-Builds und beschleunigt die Zuordnung von Objekten zu Indizes in der VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Der Build entspricht dem aktuellen Stand der stabilen Version. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Der Build entspricht dem aktuellen Stand der stabilen Version. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Der Build wurde mit public-scripting synchronisiert. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Da der Build mit GS2 erstellt wurde, ist der Beitritt zu Spielern auf anderen Branches nicht möglich. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Der Build wurde mit den neuesten Änderungen aus develop für GS2 neu erstellt und zeigt den Unity-Startbildschirm an. |
| 2026-11-24 | nicht veröffentlicht | 4.0.2 Preview.3-Wasm.44 | Der Build wurde für GS2 mit `public-scripting` synchronisiert. Für Inhalte aus der Zeit vor dem Umbau des Binders in 4.0.2 ist ein neuer Build erforderlich. |
| 2026-11-27 | nicht veröffentlicht | 4.0.2 Preview.3-Wasm.44 | Der Build übernimmt den Stand des neuesten Nightly-Builds. Vorübergehende WASM-Bindungen für Unity 2022 ersetzen die Bindungen, die beim Umstieg des Clients auf Unity 6 entfielen. |

## Herkunft der Versionshinweise [#notes]

Die Abschnitte mit der Kennzeichnung **Entwicklerbeitrag** geben die Ankündigungen aus dem CVR-Kanal für geschlossene Tests zum Zeitpunkt der Veröffentlichung wieder. Da es keinen offiziellen Versionsverlauf als Datei gibt, bilden sie die einzige fortlaufende Aufzeichnung der Änderungen am WASM CCK.

Die Kennzeichnungen **[Bestätigt]**, **[Nicht angekündigt]** und **[Korrektur]** stehen für zusätzliche Befunde aus der Prüfung der ausgelieferten Pakete und des aktuellen Spiel-Builds. Bei Abweichungen von der Ankündigung ist das Verhalten des ausgelieferten Builds maßgeblich, und der Eintrag hält den Unterschied fest. Steam-Branch-Schlüssel wurden bewusst ausgelassen. Die Branch-Namen (`WASM`, `NAK`, `feature_wasm`) und Build-IDs sind erhalten.

## Verwandte Themen [#related]

Die [API-Konventionen](../api-conventions.md) beschreiben den Stand der Schnittstelle nach den Überarbeitungen, und unter [Architektur](../architecture.md) ist der heutige Aufbau der Laufzeitumgebung erläutert. Mit dem [Validator](../validator.mdx) lassen sich Skripte interaktiv gegen den dokumentierten Stand der API prüfen.
