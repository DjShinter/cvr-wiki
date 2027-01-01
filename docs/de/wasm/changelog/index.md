---
title: Versionsverlauf des WASM CCK
description: Vollständiger Versionsverlauf des CVR WASM CCK von der ersten Testversion bis 4.0.3-Preview.2-WASM, abgeglichen mit den veröffentlichten Paketen.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Hier sind alle auf dem Branch für geschlossene Tests veröffentlichten Builds des CVR WASM CCK erfasst, von den Reihen `Preview.N-WASM.M` und `Release-WASM.M` bis zu `4.0.2 Preview.N` und `4.0.3` (neuester Build: `4.0.3-Preview.2-WASM`). Mit dem Umbau des Binders in 4.0.2 Preview.3 verlieren zuvor erstellte Inhalte ihre Kompatibilität. Vor einem Update empfiehlt sich daher ein Blick in den entsprechenden Eintrag.

Jeder Eintrag enthält die veröffentlichten Versionshinweise des Entwicklungsteams und, soweit vorhanden, die Steam-Build-ID. Steam-Branch-Schlüssel sind unkenntlich gemacht, Branch-Namen und Build-IDs bleiben erhalten. Die mit **[Bestätigt]** oder **[Nicht angekündigt]** gekennzeichneten Einträge beruhen auf einem Abgleich der Paketinhalte mit den Chatbeiträgen des Entwicklungsteams.

## Versionen [#versions]

| Seite | Enthaltene Builds |
| --- | --- |
| [Builds von 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (neuester Build) |
| [Builds von 4.0.2](./4-0-2.md) | Preview.1 bis Preview.3-Wasm.44 |
| [Builds von 4.0.1](./4-0-1.md) | Release-WASM.35 bis Release-WASM.38 |
| [Release-Builds von 4.0.0](./4-0-0-release.md) | Release-WASM.28 bis Release-WASM.34 |
| [Preview-Builds von 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 bis Preview.27-WASM.27 |

## Überblick [#at-a-glance]

| Version | Build-ID | Wichtigste Änderungen |
| --- | --- | --- |
| Preview.11.WASM.1 | keine | Erste Veröffentlichung. Automatischer Download des WASM-Moduls und Aufruf von WASM-Methoden über `[ExternallyVisible]`. |
| Preview.11-WASM.2 | keine | Korrekturen für lokale Tests und Tests im Play Mode. Menüeintrag zum Erstellen eines WasmBehaviour. |
| Preview.11-WASM.3 | keine | Methodenaufrufe zwischen Interactable und WASM funktionieren in beiden Richtungen. |
| Preview.11-WASM.4 | 20022802 | Änderungen aus develop übernommen und Initialisierung von `WasmScriptingBridge` korrigiert. |
| Preview.11-WASM.5 | 20023329 | Unterstützung der Ereignisse `OnBecameVisible/Invisible` sowie der Methoden `GetPosition/GetRotation` in LocalPlayer. |
| Preview.11-WASM.6 | keine | Welt-Builds beschädigen die Lightmap-Daten nicht mehr. Ein Projektdeskriptor und mögliche Linux-Unterstützung kommen hinzu. |
| Preview.12-WASM.8 | keine | Die Komponente `CCKWasmProjectDescriptor` ist enthalten. Ausführliche Build-Logs für WASM lassen sich aktivieren. |
| Preview.12-WASM.9 | keine | Verknüpfungen im Binder neu generiert. |
| Preview.12-WASM.10 | (NAK 20249206) | `Get/Set`-Eigenschaften in LocalPlayer und Korrekturen am Quellcodegenerator. |
| Preview.12-WASM.12 | keine | Portalereignisse und Bindungen für `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. Initialisierung von WasmBehaviour ohne Reflection. |
| Preview.12-WASM.13 | 20599241 | Serialisierung von `List<Object>` und `List<WasmBehaviour>` korrigiert. |
| Preview.12-WASM.14 | 20599241 | **Einführung des Berechtigungssystems.** Ausnahmen bei API-Aufrufen werden an die VM weitergeleitet. Serialisierung von Structs. |
| Preview.12-WASM.15 | keine | Editor-Attribute gelangen nur dann in das WASM-Modul, wenn das Präprozessorsymbol `UNITY_EDITOR_ATTRIBUTES` gesetzt ist. |
| Preview.13-WASM.16 | 20913710 | Unterstützung von `Instantiate`/`AddComponent`/`GetComponent` für `WasmBehaviour`. CVR-Eingabe-API und Verzeichniserstellung über FileStorage. |
| Preview.13-WASM.17 | 20940079 | Korrekturen an VR-Eingaben und an der Behandlung eines Null-Zeigers für Dateien in FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindungen für `GraphicsBuffer`, `GeometryUtility` und `CVRCamera`. Präprozessorsymbole für den Inhaltstyp. |
| Preview.13-WASM.18.1 | keine | Assembly-Konflikt mit Newtonsoft.Json behoben. |
| Preview.16-WASM.18.1 | keine | Uploads unter Unity 2022 korrigiert. |
| Preview.16-WASM.19 | keine | `Unity.Mathematics` hinzugefügt. Serialisierbare Typen mit mehreren Partial-Deklarationen. Behaviours ohne Reflection. |
| Preview.16-WASM.20 | keine | Unterstützung von Vererbungsketten bis zu WasmBehaviour und Korrekturen an `Object.Instantiate` ohne Reflection. |
| Preview.16-WASM.20.1 | keine | Korrektur der Spielereignisse. |
| Preview.16-WASM.20.2 | keine | Korrektur aller WasmBehaviour-Ereignisse. |
| Preview.16-WASM.21 | keine | Überarbeitete Serialisierung und Testframework. Serialisierung von UnityEvents in WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions`-API.** Zugriff auf Username und UserId nur mit Berechtigung für die Benutzeridentität. Überarbeitete Handle-Verwaltung. Epochenunterbrechung ersetzt das Fuel-Verfahren. |
| Preview.27-WASM.23 | 22724834 | API zum Ausschließen von Kollisionslayern bei Props. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils`-API für Kontextabfragen. Unity protokolliert Ausnahmen bei API-Aufrufen. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` und `Respawn` in LocalPlayer. WorldSettings-API. Funktionslose Berechtigungs-Stubs von FileStorage entfernt. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` und `SignalDiscontinuity` in LocalPlayer. Methoden zur Serverzeit in Networking. |
| Preview.27-WASM.27 | 22810120 | **Inkompatible Änderung:** Eigenschaften in den CVR-APIs werden zu `Get*()`-Methoden. Bindungen für `CVR.Avatar` stehen zur Verfügung. Username lässt sich ohne Berechtigung für die Benutzeridentität abfragen. |
| Release-WASM.28 | keine | **Erstes WASM CCK mit Release-Kennung.** Alle Ausnahmen werden in `ScriptException` gekapselt, mit Quelldatei und Zeilennummer, Vorschau der betroffenen Zeile und Stacktrace pro Aufrufrahmen. Laufzeitmodul von 0.0.65 auf 0.0.66 aktualisiert. |
| Release-WASM.29 | keine | Fehler in der Ausnahmebehandlung bei Projekten mit umfangreichem Code behoben. Laufzeitmodul von 0.0.66 auf 0.0.67 aktualisiert. |
| Release-WASM.30 | keine | Fehler in den mathematischen Typen von Unity behoben. Laufzeitmodul von 0.0.67 auf 0.0.68 aktualisiert. |
| Release-WASM.31 | 23402374 | **Erste API-Änderung seit .28.** Bindungen für `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` und das Attribut `RequireComponent`. Einträge für Eigenschaften des Ziel-Behaviours in Unity-Ereignissen werden anders zugeordnet. Laufzeitmodul von 0.0.68 auf 0.0.71 aktualisiert. |
| Release-WASM.32 | keine | **CCK-Basisversion von 4.0.0 auf 4.0.1 aktualisiert.** Überarbeitete Serialisierung mit korrekter Behandlung von Unitys Fake-Null-Werten und Kapselung von Referenzen über `.Value`. Neuer Generator für Preview-Dateinamen (`PreviewNumber`). Beschriftung von `CVRLineRendererHelper` im Attribut `[AddComponentMenu]` korrigiert. Laufzeitmodul von 0.0.71 auf 0.0.72 aktualisiert. |
| Release-WASM.33 | keine | **Hotfix.** Bei Null-Elementen verwendet die Serialisierung jetzt `continue` statt `return`. Zuvor wurden Listen am ersten Null-Element abgeschnitten, wodurch gespeicherte Daten unbemerkt verloren gingen. Der Build-Prozessor serialisiert jedes `WasmBehaviour` einmal im Voraus in ein Dictionary. Zuvor erfolgte die Serialisierung direkt für das jeweilige Ziel. Die Änderung betrifft nur den CCK-Editor. Das Laufzeitmodul bleibt auf 0.0.72. |
| Release-WASM.34 | keine | Referenzen auf `AnimationCurve` und `Gradient` bleiben bei der Serialisierung von `WasmBehaviour` erhalten. Laufzeitmodul von 0.0.72 auf 0.0.73 aktualisiert. |
| Release-WASM.35 | keine | Dateiname enthält jetzt `4.0.1`. Der Build-Prozessor behält die ursprüngliche Komponente bis zur Neuzuordnung der Referenzen. Korrektur des Feldindex bei UnityEvents. |
| Release-WASM.36 | keine | **Inkompatible Änderung im Quellcode:** Die API-Elemente für die Bewegung in `LocalPlayer` wechseln in die neue API `LocalPlayer.CharacterController` (etwa 140 Elemente). Laufzeitmodul 0.0.75. |
| Release-WASM.38 | keine | **Inkompatible Änderung im Quellcode:** `BufferReaderWriter` wird in `BufferReader` / `BufferWriter` aufgeteilt und erhält ein neues Übertragungsformat. Vierfaches Netzwerkbudget. Callbacks für das Rendern von Kameras. `GetComponent(string)` entfernt. Laufzeitmodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 mit `CCK_WASM_` im Dateinamen. Bindungen für TMP-Dropdown und Eingabefeld sowie für UGUI `Selectable`/`Slider`/`Toggle`. Alte Hostfunktionen von `LocalPlayer` entfernt. `CVRContentPlacard`. Zusätzliche Schutzprüfungen in FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Nur das CCK betroffen. Welt-Builds setzen Force Text bei der Serialisierung nicht mehr voraus. Beleuchtungsdaten von Szenen im Binärformat werden kopiert. |
| 4.0.2 Preview.3 | 25084587 | **Inkompatible Änderung durch Umbau des Binders.** Getrennte API-Anbindungen für Welten und Props, Umbenennung aller Hostfunktionen, UTF-8-Zeichenketten, versionierte Handles, Rechenzeitbudget, Schutzprüfungen und von CVR erstellte Wasmtime-Bindung. Für früher hochgeladene Inhalte ist ein neuer Build erforderlich. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Inkompatible Änderung für Props:** `GameObject.AddComponent` steht nur noch in Welten zur Verfügung. `RenderParams` ist wieder verfügbar (nur in Welten). `TriggerScriptEvent` mit Objektargumenten korrigiert. Laufzeitmodul 0.0.86. |
| 4.0.3-Preview.2-WASM | nicht dokumentiert | CCK 4.0.3 ohne Änderungen an Bindungen. Ausdruckseinträge und Validierung für das Face-Tracking, Prüfung von Update Mode im Animator, neue Parameter-Stream-Typen, strengere Fehlerbehandlung bei WASM-Builds und Überarbeitung von FileStorage ausschließlich im CCK. Das Laufzeitmodul bleibt auf 0.0.86. |

Alle Builds der Reihe `Preview.27-WASM.2x` wurden auf dem Steam-Branch `feature_wasm` veröffentlicht. Die früheren Builds stammen aus der Zeit vor der Zusammenführung auf diesem Branch. Bei `Release-WASM.28` entfällt erstmals das Präfix `Preview.N` im Dateinamen (`CCK_4.0.0_Release-WASM.28.unitypackage`), obwohl sich die APIs zu diesem Zeitpunkt noch in der Entwicklung befanden. Ab Release-WASM.35 steht `4.0.1` im Dateinamen. Die Reihe 4.0.2 verwendet wieder die Preview-Kennung, zunächst als `CCK_WASM_4.0.2_Preview.N.unitypackage`, später als `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Ab Release-WASM.34 wurden keine Versionshinweise des Entwicklungsteams mehr veröffentlicht. Die betreffenden Einträge basieren daher ausschließlich auf den Paketinhalten. Für `Release-WASM.37` liegt kein Paket im Archiv vor.

## Client-Builds ohne neues CCK [#client-builds-without-a-cck]

Die folgenden Client-Builds auf `feature_wasm` wurden ohne neues CCK-Paket angekündigt. Die Spalte CCK nennt das für den jeweiligen Build vorgesehene Paket.

| Veröffentlichungsdatum | Build-ID | CCK | Änderung |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Übersichtlicheres Log beim Einrichten der WasmVM. Experimentelles Laden von Modulen aus dem Cache unter Wine und Proton. Schlägt die Instanziierung eines WasmBehaviour fehl, wird nur das betreffende Behaviour deaktiviert. Die VM läuft weiter. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Arrays, Listen, Enums und WasmBehaviours werden entsprechend der Unity-Serialisierung verarbeitet. WasmBehaviours müssen jetzt als `partial` deklariert und neu kompiliert werden. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Fehler beim Hinzufügen des lokalen Spielers durch `GetAllPlayers` behoben. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Bei jedem Aufruf von `Object.Instantiate` werden nun die Komponenten und UnityEvents gefiltert. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Erhebliche Verzögerungen im Skriptkontextsystem beim Erstellen von Wrappern für Tausende Komponenten behoben. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Bei Objekten, die als Methodenparameter übergeben werden, wird jetzt der Geltungsbereich geprüft. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Zur Laufzeit durch Konstruktoren oder `Object.Instantiate` erzeugte Unity-Objekte werden zusammen mit dem Inhalt zerstört. Ein zweiter Build am selben Tag erweiterte dieses Verhalten auf `.materials` und `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Berechtigungen lassen sich für einzelne API-Elemente überschreiben. Bindungen für `GetComponent` im Besitzerkontext Any korrigiert. Die schreibgeschützten Bindungen für `Transform` und `Camera` sind im Geltungsbereich Any verfügbar. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Auf den Stand des neuesten Nightly-Builds gebracht. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Auf den Stand des neuesten Nightly-Builds gebracht. Die Zuordnung von Objekten zu Indizes in der VM erfolgt schneller. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Auf den aktuellen Stand der stabilen Version gebracht. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Auf den aktuellen Stand der stabilen Version gebracht. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Mit public-scripting synchronisiert. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Mit GS2 erstellt. Der Beitritt zu Spielern auf anderen Branches ist daher nicht möglich. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Mit den neuesten Änderungen aus develop (GS2) neu erstellt. Zeigt den Unity-Startbildschirm an. |
| 2026-11-24 | nicht veröffentlicht | 4.0.2 Preview.3-Wasm.44 | Für GS2 mit `public-scripting` synchronisiert. Für Inhalte, die vor dem Umbau des Binders in 4.0.2 erstellt wurden, ist ein neuer Build erforderlich. |
| 2026-11-27 | nicht veröffentlicht | 4.0.2 Preview.3-Wasm.44 | Mit dem neuesten Nightly-Build synchronisiert. Vorübergehende WASM-Bindungen für Unity 2022 ersetzen alle beim Umstieg des Clients auf Unity 6 entfallenen Bindungen. |

## Client-Builds auf public-scripting [#public-scripting-client-builds]

Diese Client-Builds auf `public-scripting` erschienen ohne neues CCK-Paket und ohne Entwicklerbeitrag. Die Einträge beschreiben daher die Änderungen im jeweiligen Spiel-Build.

### 2027-01-01 [#2027-01-01]

In Build 27823568 bleiben die WASM-API und CCK 4.0.3-Preview.2-WASM unverändert. Siehe [Audiokorrekturen in 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895 für das CCK 4.0.3-Preview.2-WASM. Die Bindungen bleiben unverändert. Der Inhaltsfilter Scripts entfernt nun WASM-Skripte aus Avataren und Props auf Clients mit entsprechend gesetztem Filter. Die Getter für Avatarpunkte richten sich nach dem Lookalike eines anderen Spielers. Siehe [Builds von 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724 für das CCK 4.0.3-Preview.2-WASM. Die Bindung für `AudioSource.SetSpatializerFloat` entfällt. Die Setter für `priority` und `spatialize` stehen nur noch in Welten zur Verfügung. Siehe [Builds von 4.0.3](./4-0-3.md#game-build-27542724).

## Herkunft der Versionshinweise [#notes]

Die mit **Entwicklerbeitrag** gekennzeichneten Abschnitte geben die Ankündigungen im CVR-Kanal für geschlossene Tests zum Zeitpunkt der Veröffentlichung wieder. Für das WASM CCK gibt es keine offizielle Datei mit Versionshinweisen. Die Beiträge bilden daher die einzige fortlaufende Aufzeichnung.

Die Kennzeichnungen **[Bestätigt]**, **[Nicht angekündigt]** und **[Korrektur]** stehen für Erkenntnisse aus der Prüfung der veröffentlichten Builds und des aktuellen Spiel-Builds, die über die Entwicklerbeiträge hinausgehen. Bei Abweichungen zwischen Beitrag und veröffentlichtem Build ist der tatsächliche Build maßgeblich, und der Unterschied wird ausdrücklich vermerkt. Steam-Branch-Schlüssel wurden bewusst ausgelassen. Branch-Namen (`WASM`, `NAK`, `feature_wasm`) und Build-IDs bleiben erhalten.

## Verwandte Themen [#related]

Die [API-Konventionen](../api-conventions.md) erläutern den Stand der Schnittstelle nach den Überarbeitungen. Unter [Architektur](../architecture.md) ist der heutige Aufbau der Laufzeitumgebung beschrieben. Mit dem [Validator](../validator.mdx) lassen sich Skripte interaktiv gegen den aktuell erfassten API-Umfang prüfen.
