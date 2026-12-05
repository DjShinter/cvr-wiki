---
title: Versionsverlauf des WASM CCK
description: Vollständiger Versionsverlauf des CVR WASM CCK von der ersten Test-Preview bis 4.0.3-Preview.2-WASM, abgeglichen mit den veröffentlichten Paketen.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Hier findest du alle Builds des CVR WASM CCK, die auf dem Branch für geschlossene Tests erschienen sind. Der Verlauf reicht von `Preview.N-WASM.M` und `Release-WASM.M` über `4.0.2 Preview.N` bis zu den `4.0.3`-Builds. Der neueste Build ist `4.0.3-Preview.2-WASM`. Seit der Überarbeitung des Binders in 4.0.2 Preview.3 funktionieren ältere Builds deiner Inhalte nicht mehr richtig. Lies den Eintrag zu dieser Version, bevor du das CCK aktualisierst.

Jeder Eintrag enthält die veröffentlichten Änderungen und, sofern vorhanden, die Steam-Build-ID. Steam-Branch-Schlüssel sind ausgelassen. Branch-Namen und Build-IDs bleiben erhalten. Mit **[Bestätigt]** oder **[Nicht angekündigt]** markierte Einträge stammen aus dem Abgleich der Paketinhalte mit den Chatbeiträgen des Entwicklungsteams.

## Versionen

| Seite | Enthaltene Builds |
| --- | --- |
| [Builds von 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (neuester Build) |
| [Builds von 4.0.2](./4-0-2.md) | Preview.1 bis Preview.3-Wasm.44 |
| [Builds von 4.0.1](./4-0-1.md) | Release-WASM.35 bis Release-WASM.38 |
| [Release-Builds von 4.0.0](./4-0-0-release.md) | Release-WASM.28 bis Release-WASM.34 |
| [Preview-Builds von 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 bis Preview.27-WASM.27 |

## Auf einen Blick

| Version | Build-ID | Wichtigste Änderungen |
| --- | --- | --- |
| Preview.11.WASM.1 | keine | Erster Build. Das WASM-Modul wird automatisch heruntergeladen. Über `[ExternallyVisible]` lassen sich Methoden in WASM aufrufen. |
| Preview.11-WASM.2 | keine | Lokale Tests und Tests im Play Mode korrigiert. Neuer Menüeintrag zum Erstellen eines WasmBehaviour. |
| Preview.11-WASM.3 | keine | Methodenaufrufe zwischen Interactable und WASM funktionieren jetzt. |
| Preview.11-WASM.4 | 20022802 | Änderungen aus develop übernommen und Initialisierung von `WasmScriptingBridge` korrigiert. |
| Preview.11-WASM.5 | 20023329 | Ereignisse `OnBecameVisible/Invisible` angebunden und `GetPosition/GetRotation` auf LocalPlayer ergänzt. |
| Preview.11-WASM.6 | keine | Welt-Builds beschädigen keine Lightmap-Daten mehr. Projektdeskriptor ergänzt, Linux-Unterstützung möglicherweise vorhanden. |
| Preview.12-WASM.8 | keine | Die Komponente `CCKWasmProjectDescriptor` ist enthalten. Option für ausführlichere WASM-Build-Ausgaben. |
| Preview.12-WASM.9 | keine | Bindungen neu generiert. |
| Preview.12-WASM.10 | (NAK 20249206) | Eigenschaften mit `Get/Set` auf LocalPlayer und Korrekturen am Quellcodegenerator. |
| Preview.12-WASM.12 | keine | Portalereignisse und Bindungen für `CustomRenderTexture`, `Texture2DArray` und `Texture3D`. WasmBehaviour wird ohne Reflection initialisiert. |
| Preview.12-WASM.13 | 20599241 | Serialisierung von `List<Object>` und `List<WasmBehaviour>` korrigiert. |
| Preview.12-WASM.14 | 20599241 | **Berechtigungssystem eingeführt.** Ausnahmen aus Bindungen werden an die VM weitergeleitet. Structs lassen sich serialisieren. |
| Preview.12-WASM.15 | keine | Editor-Attribute landen nur im WASM-Modul, wenn das Präprozessorsymbol `UNITY_EDITOR_ATTRIBUTES` gesetzt ist. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` mit `Instantiate`, `AddComponent` und `GetComponent`. API für CVR-Eingaben. Der Ordner für FileStorage wird angelegt. |
| Preview.13-WASM.17 | 20940079 | Fehler bei VR-Eingaben und bei einer Datei mit Null-Pointer in FileStorage korrigiert. |
| Preview.13-WASM.18 | 21097861 | Bindungen für `GraphicsBuffer`, `GeometryUtility` und `CVRCamera`. Präprozessorsymbole für den Inhaltskontext von Skripten. |
| Preview.13-WASM.18.1 | keine | Konflikt mit der Newtonsoft.Json-Assembly behoben. |
| Preview.16-WASM.18.1 | keine | Uploads unter Unity 2022 korrigiert. |
| Preview.16-WASM.19 | keine | `Unity.Mathematics` ergänzt. Serialisierbare Typen über mehrere partielle Deklarationen. Behaviour ohne Reflection. |
| Preview.16-WASM.20 | keine | Vererbungsketten bis WasmBehaviour und Korrekturen für `Object.Instantiate` ohne Reflection. |
| Preview.16-WASM.20.1 | keine | Spielereignisse korrigiert. |
| Preview.16-WASM.20.2 | keine | Alle WasmBehaviour-Ereignisse korrigiert. |
| Preview.16-WASM.21 | keine | Serialisierung überarbeitet und Testframework ergänzt. UnityEvents werden auf WasmBehaviours serialisiert. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Username und UserId setzen die Berechtigung für die Benutzeridentität voraus. Handle-Verwaltung überarbeitet. Epoch-Unterbrechungen ersetzen Fuel. |
| Preview.27-WASM.23 | 22724834 | APIs für Layer, die von Prop-Kollisionen ausgeschlossen sind. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` für Kontextabfragen. Ausnahmen in Bindungen werden auf der Unity-Seite geloggt. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` und `Respawn` auf LocalPlayer. WorldSettings-API. Ungenutzte Berechtigungs-Stubs für FileStorage entfernt. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` und `SignalDiscontinuity` auf LocalPlayer. Methoden für die Serverzeit in Networking. |
| Preview.27-WASM.27 | 22810120 | **Inkompatible Änderung.** Eigenschaften in den CVR-APIs werden zu `Get*()`-Methoden. Bindungen für `CVR.Avatar` verfügbar. Username braucht keine Berechtigung für die Benutzeridentität mehr. |
| Release-WASM.28 | keine | **Erstes WASM CCK mit Release-Kennung.** Alle Ausnahmen werden in `ScriptException` verpackt, mit Quelldatei, Zeilennummer, Vorschau der betroffenen Zeile und Aufrufstack pro Frame. Das Laufzeitmodul wechselt von 0.0.65 auf 0.0.66. |
| Release-WASM.29 | keine | Ausnahmebehandlung in Projekten mit viel Code korrigiert. Das Laufzeitmodul wechselt von 0.0.66 auf 0.0.67. |
| Release-WASM.30 | keine | Fehler bei Unity-Mathematiktypen behoben. Das Laufzeitmodul wechselt von 0.0.67 auf 0.0.68. |
| Release-WASM.31 | 23402374 | **Erste Änderung am API-Umfang seit .28.** Bindungen für `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` und das Attribut `RequireComponent`. Die Umleitung von Unity-Ereignissen für Eigenschaften am Ziel-Behaviour wurde überarbeitet. Das Laufzeitmodul wechselt von 0.0.68 auf 0.0.71. |
| Release-WASM.32 | keine | **Die CCK-Basisversion wechselt von 4.0.0 auf 4.0.1.** Der Serializer berücksichtigt Unitys Fake-Null jetzt korrekt. Referenzen liegen in einem `.Value`-Wrapper. Der Dateiname für Preview-Builds wird mit `PreviewNumber` erzeugt. Der Eintrag für `CVRLineRendererHelper` in `[AddComponentMenu]` wurde korrigiert. Das Laufzeitmodul wechselt von 0.0.71 auf 0.0.72. |
| Release-WASM.33 | keine | **Hotfix.** Im Serializer ersetzt `continue` bei null ein `return`. Zuvor wurden Listen mit einem Null-Element an dieser Stelle abgeschnitten, wodurch gespeicherte Daten unbemerkt beschädigt wurden. Der Build-Prozessor serialisiert jedes `WasmBehaviour` einmal vorab in ein Dictionary. Vorher geschah das separat pro Ziel. Die Änderung betrifft nur den CCK-Editor. Das Laufzeitmodul bleibt bei 0.0.72. |
| Release-WASM.34 | keine | Referenzen auf `AnimationCurve` und `Gradient` bleiben beim Serialisieren von `WasmBehaviour` erhalten. Das Laufzeitmodul wechselt von 0.0.72 auf 0.0.73. |
| Release-WASM.35 | keine | Im Dateinamen steht jetzt `4.0.1`. Der Build-Prozessor behält die ursprüngliche Komponente, bis alle Verweise umgeleitet sind. Feldindex für UnityEvents korrigiert. |
| Release-WASM.36 | keine | **Inkompatible Änderung am Quellcode.** Die Member für die Spielerbewegung wechseln von `LocalPlayer` zur neuen API `LocalPlayer.CharacterController` (rund 140 Member). Laufzeitmodul 0.0.75. |
| Release-WASM.38 | keine | **Inkompatible Änderung am Quellcode.** `BufferReaderWriter` wird in `BufferReader` und `BufferWriter` aufgeteilt und erhält ein neues Übertragungsformat. Vierfaches Netzwerkbudget. Kamera-Rückrufe beim Rendern. `GetComponent(string)` entfällt. Laufzeitmodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 mit `CCK_WASM_` im Dateinamen. Bindungen für TMP_Dropdown und TMP_InputField sowie `Selectable`, `Slider` und `Toggle` aus UGUI. Die alten Hostfunktionen für `LocalPlayer` entfallen. Neue Komponente `CVRContentPlacard`. Strengere Prüfungen und Korrekturen für FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Änderungen nur im CCK. Welt-Builds brauchen Force Text nicht mehr. Beleuchtungsdaten lassen sich für binäre Szenen kopieren. |
| 4.0.2 Preview.3 | 25084587 | **Inkompatible Änderung durch den überarbeiteten Binder.** Getrennte Welt- und Prop-Linker, neue Namen für alle Hostfunktionen, UTF-8-Zeichenketten, Handles mit Versionsnummer, Rechenbudget, Schutzklassen und eine von CVR gebaute Wasmtime-Bindung. Bereits hochgeladene Inhalte musst du neu bauen. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Inkompatible Änderung für Props.** `GameObject.AddComponent` ist auf Welten beschränkt. `RenderParams` ist wieder verfügbar, ebenfalls nur für Welten. `TriggerScriptEvent` mit Objektargument korrigiert. Laufzeitmodul 0.0.86. |
| 4.0.3-Preview.2-WASM | nicht dokumentiert | CCK 4.0.3 mit unveränderten Bindungen. Einträge pro Ausdruck und Validierung fürs Gesichtstracking, Prüfung von Animator Update Mode, neue Typen für Parameter Stream, strengere Fehlerbehandlung bei WASM-Builds und ein überarbeitetes FileStorage nur im CCK. Das Laufzeitmodul bleibt bei 0.0.86. |

Alle Builds der Reihe `Preview.27-WASM.2x` erschienen auf dem Steam-Branch `feature_wasm`. Die älteren Builds stammen aus der Zeit vor der Zusammenlegung auf diesem Branch. Bei `Release-WASM.28` entfällt erstmals das Präfix `Preview.N` im Dateinamen (`CCK_4.0.0_Release-WASM.28.unitypackage`). Die Preview-Kennung fiel damit weg, während die APIs noch in Entwicklung waren. Ab Release-WASM.35 steht `4.0.1` im Dateinamen. Die Builds von 4.0.2 kehren mit `CCK_WASM_4.0.2_Preview.N.unitypackage` und später `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` zur Preview-Kennung zurück. Ab Release-WASM.34 wurden keine zugehörigen Versionshinweise mehr veröffentlicht. Die Einträge stützen sich deshalb vollständig auf die Paketinhalte. Im Archiv gibt es kein Paket für `Release-WASM.37`.

## Client-Builds ohne neues CCK

Diese Client-Builds für `feature_wasm` wurden ohne neues CCK-Paket angekündigt. In der Spalte CCK steht jeweils das Paket, das für den Build vorgesehen war.

| Veröffentlicht am | Build-ID | CCK | Änderung |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Übersichtlicheres Log beim Initialisieren der WasmVM. Experimentelles Laden von Modulen aus dem Cache unter Wine und Proton. Scheitert das Instanziieren eines WasmBehaviour, wird nur dieses Behaviour deaktiviert. Die übrige VM läuft weiter. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialisierung von Arrays, Listen, Enums und WasmBehaviours wie in Unity. WasmBehaviours müssen jetzt `partial` sein und neu kompiliert werden. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` hängt den lokalen Spieler korrekt an. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Bei jedem Aufruf von `Object.Instantiate` werden jetzt Komponenten und UnityEvents gefiltert. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Starke Verlangsamung beim Verpacken Tausender Komponenten mit dem Skriptkontextsystem behoben. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Bei Objekten, die als Methodenparameter übergeben werden, wird jetzt der Geltungsbereich geprüft. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Zur Laufzeit per Konstruktor oder `Object.Instantiate` erstellte Unity-Objekte werden zusammen mit dem Inhalt zerstört. Ein zweiter Build am selben Tag ergänzte das für `.materials` und `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Berechtigungen für Bindungen lassen sich pro Member überschreiben. `GetComponent`-Bindungen im Besitzerkontext Any korrigiert. Schreibgeschützte Bindungen für `Transform` und `Camera` sind im Geltungsbereich Any verfügbar. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Auf dem Stand des neuesten Nightly-Builds. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Auf dem Stand des neuesten Nightly-Builds, dazu eine schnellere Zuordnung von Objekten zu Indizes in der VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Auf dem Stand des neuesten Stable-Builds. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Auf dem Stand des neuesten Stable-Builds. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Mit Public Scripting synchronisiert. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Mit GS2 gebaut. Du kannst damit keinem Spieler auf einem anderen Branch beitreten. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Mit den neuesten Änderungen aus develop neu gebaut (GS2). Zeigt den Unity-Startbildschirm. |
| 2026-11-24 | nicht veröffentlicht | 4.0.2 Preview.3-Wasm.44 | Für GS2 mit `public-scripting` synchronisiert. Inhalte aus Builds vor der Binder-Änderung in 4.0.2 musst du neu bauen. |
| 2026-11-27 | nicht veröffentlicht | 4.0.2 Preview.3-Wasm.44 | Mit dem neuesten Nightly-Build synchronisiert. Vorübergehende WASM-Bindungen für Unity 2022 decken ab, was beim Update des Clients auf Unity 6 entfallen ist. |

## Hinweise

Abschnitte mit **Entwicklerbeitrag** geben die Ankündigungen aus dem CVR-Kanal für geschlossene Tests zum Zeitpunkt der Veröffentlichung wieder. Eine offizielle Datei mit dem WASM-CCK-Versionsverlauf gibt es nicht. Diese Beiträge sind die einzige fortlaufende Aufzeichnung.

Die Kennzeichnungen **[Bestätigt]**, **[Nicht angekündigt]** und **[Korrektur]** markieren Beobachtungen, die auf der Prüfung der ausgelieferten Builds und des aktuellen Spielbuilds beruhen. Weicht ein Beitrag vom ausgelieferten Build ab, ist der Build maßgeblich und der Eintrag nennt die Abweichung. Steam-Branch-Schlüssel sind absichtlich ausgelassen. Branch-Namen (`WASM`, `NAK`, `feature_wasm`) und Build-IDs bleiben erhalten.

## Siehe auch

Die [API-Konventionen](../api-conventions.md) beschreiben den Stand nach den Überarbeitungen. Unter [Architektur](../architecture.md) findest du den heutigen Aufbau der Laufzeit. Mit dem [Validator](../validator.mdx) kannst du Skripte gegen den dokumentierten Stand der API prüfen.
