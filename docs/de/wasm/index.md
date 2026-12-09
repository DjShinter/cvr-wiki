---
title: WASM-Skripting
description: C#-Skripte als WebAssembly in der Wasmtime-Sandbox von ChilloutVR, mit Verweisen auf Architektur, Skripterstellung, Berechtigungen, API-Referenz und Beispiele.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

ChilloutVR führt C#-Skripte als WebAssembly-Module in einer Sandbox der eingebetteten Wasmtime-Laufzeitumgebung aus. Das CCK kompiliert die Skripte mit der NativeAOT-Toolchain aus der Vorschauversion von .NET 10 und dem WASI SDK 25. Der Client lädt pro Wurzelobjekt des Inhalts ein Modul, also eines je Welt, Prop oder Avatar. Weltskripten steht die gesamte API zur Verfügung, während die API für Props und Avatare keine Objekterstellung, keine globalen Einstellungen und keine Weltdienste umfasst.

Die Dokumentation in diesem Bereich bezieht sich auf CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) und den Spiel-Build public-scripting vom 8. Dezember 2026 (Build 27217775). Dieser Build entspricht der stabilen Version 2026.4.0 mit Skripting.

> WASM-Inhalte laufen bereits auf public-scripting, dem Branch, der der stabilen Version folgt, sowie auf public-nightly. Das für die Erstellung dieser Inhalte benötigte WASM-CCK befindet sich noch in einer geschlossenen Testphase. WASM soll das Lua-Skripting in CVR ablösen. Sowohl der API-Umfang als auch die Toolchain ändern sich derzeit noch mit neuen CCK-Versionen.

## Welt-, Prop- und Avatarskripte [#world-prop-and-avatar-scripts]

| | Welt | Prop | Avatar |
| --- | --- | --- | --- |
| Host-Linker | Welt-Linker | Prop-Linker | Prop-Linker |
| Rechenbudget pro Aufruf | 10 bis 200 ms | 2 bis 50 ms | 2 bis 50 ms |
| Objekterstellung über `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` und die meisten Überladungen von `new Texture2D` | Ja | Nein | Nein |
| Globale Rendering-, Physik-, Zeit- und Qualitätseinstellungen | Ja | Nein | Nein |
| `Input`, Compute-Shader, `Graphics` (bis auf eine Überladung von `DrawMeshInstanced`) | Ja | Nein | Nein |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nein | Nein |
| APIs Player, Prop, Portal, Networking und LocalPlayer | Ja | Ja | Nur API-Elemente ohne Zugriffsprüfung (Getter und `Networking`) |
| Unity-API-Elemente mit Zugriffsprüfung (fast alle, darunter `transform.position`) | Ja | Ja, sofern der Zugriff auf das Ziel zulässig ist | Nein, beim Zugriff wird eine Ausnahme ausgelöst |
| Besitzerkontext | `Any` | `Self` beim Spieler, der das Prop gespawnt hat, sonst `Other` | `None` in diesem Build |

Skripte mit Aufrufen, die nur in Welten verfügbar sind, lassen sich auch für Props und Avatare kompilieren und laden. Die betreffenden Aufrufe bleiben dort jedoch wirkungslos. Für Avatare gelten engere Grenzen, weil im aktuellen Spiel-Build jeder Zugriff auf ein API-Element mit Zugriffsprüfung eine Ausnahme auslöst. Das betrifft bis auf `Debug.Log*`, `Object.ToString` und `Object.GetHashCode` sämtliche Elemente der Unity-API. In Avatarskripten sind rund 137 gebundene API-Elemente nutzbar, überwiegend Getter der CVR-API. Die Einzelheiten sind unter [Architektur](architecture.md) und [Berechtigungen](permissions.md) beschrieben.

Die [Anleitung für Prop-Skripte](/wasm/prop-scripting/) beschreibt zum Einstieg, welche Aufrufe in Props verfügbar sind, wie sich Mausklicks abfragen lassen und wie das Zielen und Ausführen von Raycasts aus Spielersicht funktioniert. Außerdem führt die Anleitung die Aufrufe auf, die ohne Fehlermeldung wirkungslos bleiben.

## Verfügbarkeit der API [#before-you-write-code]

Aufrufe von Elementen der Unity-API, die keine Bindung haben oder nur in Welten verfügbar sind, verursachen beim Build keinen Fehler. Solche Aufrufe liefern ohne Fehler im Log `0`, `false`, einen Nullvektor oder ein Handle, das ungleich `null` ist, dessen erste Verwendung aber fehlschlägt. Vor der Verwendung eines API-Elements sollte deshalb die Verfügbarkeit in der [Typreferenz](/wasm/api/types/) oder der [Bindungsübersicht](/wasm/api/bindings-surface/) geprüft werden. Maßgeblich ist außerdem die Dokumentation des jeweiligen Inhaltstyps, da das Verhalten von dem in Unity abweichen kann. Die Tabelle klärt häufige Irrtümer bei der Skripterstellung durch Creator und KI-Assistenten.

| Frage | Antwort für den aktuellen Spiel-Build |
| --- | --- |
| Lassen sich Maus- oder Tastatureingaben in einem Prop abfragen? | `UnityEngine.Input` ist Welten vorbehalten. In Props lassen sich die Eingaben über `CVR.CVRInput` abfragen. Im Desktop-Modus entspricht die linke Maustaste `InteractRight` und die rechte `GripRight`. Einzelheiten unter [CVR-Eingabe](/wasm/api/cvr-input/). |
| Werden `OnMouseDown` und die übrigen `OnMouse*`-Ereignisse ausgelöst? | Diese Ereignisse werden bei keinem Inhaltstyp ausgelöst. Einzelheiten unter [Ereignisse](/wasm/events/). |
| Sind Raycasts in Props möglich? | Für Props sind sämtliche `Physics`-Abfragen gebunden, einschließlich der Überladungen mit `Ray` und der Unterstützung für `QueryTriggerInteraction`. Nur das Setzen von `Physics.gravity` ist Welten vorbehalten. |
| Welcher Ausgangspunkt dient zum Zielen mit einem Prop? | Als Ausgangspunkt dient `Camera.main` (nur lesbar) oder ersatzweise der von `LocalPlayer.PlayerObject.GetViewPoint()` gelieferte Blickpunkt. |
| Welche Clients führen den Code für die Eingabeverarbeitung aus? | Das Skript läuft auf jedem Client. Eingaben sollten nur verarbeitet werden, wenn `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` gilt. Diese Bedingung ist nur auf dem Client des Spielers erfüllt, der das Prop gespawnt hat. |
| Lassen sich in einem Prop Objekte erstellen oder Komponenten hinzufügen? | `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` und die Texturkonstruktoren sind in Props bis auf eine Überladung wirkungslose Stubs. Die benötigten Objekte und Komponenten werden deshalb vorab in das Prop eingebaut und bei Bedarf aktiviert oder deaktiviert. Kleine Wertobjekte wie `new MaterialPropertyBlock()` und `new Keyframe(...)` lassen sich weiterhin erstellen. Über die Kompatibilitätsimporte für Unity 2022 bindet das Spiel auch `new PhysicMaterial()` und die Überladung von `new Texture2D(...)` mit acht Argumenten für Props. |
| Welche API-Elemente stehen Avatarskripten zur Verfügung? | Verfügbar sind ausschließlich API-Elemente ohne Zugriffsprüfung. Dazu zählen die CVR-Getter (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` und die Getter von `CharacterController`) sowie `Networking`, `WasmUtils.GetOwnerContext` und `Debug.Log*`. Bei allen übrigen Elementen, darunter `transform.position` und `SetActive`, löst der aktuelle Spiel-Build eine `WasmAccessDeniedException` aus. Da `GetOwnerContext()` den Wert `None` liefert und Nachrichten aus der Kopie des Avatars auf dem Client des Avatarträgers keine anderen Clients erreichen, gehört Logik, die sichtbare Effekte erzeugt oder über das Netzwerk kommuniziert, in ein am Avatar befestigtes Prop. Ein Beispiel ist [Zubehör umschalten](/wasm/examples/avatar/accessory-toggle/). |
| Ist `Rigidbody.velocity` verfügbar? | Ja, in Welten und Props. Das Spiel registriert die Kompatibilitätsimporte für Unity 2022 in beiden Linkern. Dadurch werden Aufrufe über die vom CCK-Modul bereitgestellten Namen aus Unity 2022 an die entsprechenden API-Elemente von Unity 6 weitergeleitet. Über `velocity` lässt sich `linearVelocity` lesen und schreiben. `drag` und `angularDrag` entsprechen `linearDamping` und `angularDamping`. Auf dieselbe Weise sind `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` und rund 60 weitere API-Elemente verfügbar. Wie bei jedem Setter sind Schreibzugriffe auf Objekte im eigenen Inhalt beschränkt. Das gilt auch für `GetInstanceID`. In Avatarskripten lösen diese Aufrufe wie alle anderen Aufrufe mit Zugriffsprüfung eine Ausnahme aus. Einzelheiten unter [Nicht verfügbare APIs](/wasm/api/not-exposed/#unity-2022-names). |
| Lässt sich ein CVR Wheel Hub Controller per Skript steuern? | Eine direkte Ansteuerung ist mangels WASM-Bindungen für die Fahrzeugkomponenten des CCK nicht möglich. Die Eingaben lassen sich über einen Animator setzen und die Geschwindigkeit lässt sich über einen CVR Parameter Stream auslesen. Alternativ lässt sich `WheelCollider` direkt ansteuern. Einzelheiten unter [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Lassen sich in Welten Dateien speichern? | Mit `FileStorage` lassen sich Dateien speichern, sobald der Benutzer die Berechtigung `FileStorageApiAllowed` erteilt hat. Zum Anlegen neuer Dateien ist im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles` erforderlich. Im Testmodus des Editors fällt das Problem nicht auf, weil dort eine neuere Version des Dateispeichers läuft. Einzelheiten unter [Dateispeicher](/wasm/file-storage/#differences-in-the-current-game-build). |
| Erhalten Spieler nach dem Beitritt bereits versandte Netzwerknachrichten? | Bereits versandte Nachrichten werden nicht nachgeliefert. Der aktuelle Zustand sollte daher in `Start` beim Besitzer abgefragt werden. Einzelheiten unter [Netzwerk](/wasm/networking/). |

## Zugriff auf die Markdown-Fassungen [#reading-these-pages-as-plain-text]

Die Markdown-Fassung jeder Seite ist unter der jeweiligen Adresse mit der Endung `.md` abrufbar, etwa unter https://cvr.wiki/wasm/events.md oder https://cvr.wiki/wasm/prop-scripting.md. Eine Anfrage an die reguläre Adresse mit dem Header `Accept: text/markdown` liefert dieselbe Fassung. Unter https://cvr.wiki/llms.txt sind alle Seiten verzeichnet. Die Dateien unter https://cvr.wiki/wasm/llms-full.txt und https://cvr.wiki/wasm/api/llms-full.txt enthalten jeweils einen vollständigen Bereich der Dokumentation. Diese Fassungen sind hilfreich, wenn ein Werkzeug die dargestellte Seite nur zusammenfasst oder Codeblöcke auslässt.

## Aufbau des WASM-Bereichs [#how-this-section-is-organized]

### Einstieg [#start-here]

Der [Schnellstart](/wasm/quickstart/) führt in fünf Minuten zu einem lauffähigen „Hello, world!“-Skript. Hinweise zur [KI-gestützten Skripterstellung](/wasm/ai-assisted-authoring/) und der [Prompt-Builder](/wasm/prompt-builder/) unterstützen die Arbeit mit KI-Werkzeugen.

### Grundlagen [#concepts]

| Seite | Inhalt |
| --- | --- |
| [API-Konventionen](/wasm/api-conventions/) | Methodenbasierte API, Namensräume und Benennungsregeln |
| [Architektur](/wasm/architecture/) | Einbindung von Wasmtime, Welt- und Prop-Linker sowie je ein Store pro Wurzelobjekt |
| [Laufzeitzyklus](/wasm/runtime-lifecycle/) | Laden und Instanziieren, Zustellung von Ereignissen und Aufräumen |
| [Skripterstellung](/wasm/authoring/) | Ableitung von `WasmBehaviour`, Erkennung von Ereignissen und Einsatz von `CCKWasmProjectDescriptor` |
| [Ereignisse](/wasm/events/) | Ereignisse aus Unity, der Physik und dem Spiel |
| [Berechtigungen](/wasm/permissions/) | Trennung nach Linkern sowie Prüfung von Besitzer und Geltungsbereich |
| [Weltberechtigungen](/wasm/world-permissions/) | Vom Benutzer freigegebene Funktionen für Identität, Dateispeicher und HTTP-Domains |
| [Serialisierung](/wasm/serialization/) | Die Attribute `[WasmSerialized]` und `[NonWasmSerialized]` sowie Standardwerte |
| [Grenzwerte](/wasm/limits/) | Grenzen für Rechenzeit, Schutzklassen und Speicherkontingente |
| [Umleitung von Unity-Ereignissen](/wasm/unity-events-rewiring/) | Weiterleitung von `Button.onClick` an das Skript |

Bei Problemen mit Skripten helfen die [Fehlerbehebung](/wasm/troubleshooting/), die Hinweise zu [Compilerfehlern und Debugging](/wasm/errors-and-debugging/) und der [Validator](/wasm/validator/). Für den Umstieg von VRChat ist die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) der Einstieg.

### Build [#build]

Die Dokumentation der [Build-Pipeline](/wasm/build-pipeline/) beschreibt die generierte Projektdatei `WasmModule.csproj`, den Schritt `dotnet publish` und die Installation der Build-Werkzeuge bei Bedarf.

### Ein- und Ausgabe [#io]

Die Seite [Netzwerk](/wasm/networking/) behandelt `SendType`, das Bündeln von Nachrichten, die Übertragungsbudgets und Diagnoseabfragen. Die Seite [Dateispeicher](/wasm/file-storage/) erläutert, wie Weltskripte Dateien über Schlüssel ansprechen und welches Speicherkontingent für die jeweilige Welt gilt.

### Performance [#performance]

Die Seite [Performance](/wasm/performance/) erläutert den Aufwand für Aufrufe zwischen Gast und Host sowie Möglichkeiten, Werte zwischenzuspeichern, Arbeitsschritte zu bündeln und weniger Speicher zu reservieren.

### API-Referenz [#api-reference]

Die [API-Übersicht](/wasm/api/) dient als Einstieg in die Referenz.

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](/wasm/api/bindings-surface/) | Vollständige Liste der gebundenen Unity-Typen mit Kennzeichnung der Typen, die nur in Welten verfügbar sind |
| [CVR-Hostfunktionen](/wasm/api/cvr-bindings/) | Funktionen des Importmoduls `CVR`, darunter `Player_fn_GetUserId_1` |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Funktionen für Bewegung und Physik des lokalen Spielers |
| [Umfang der UnityEngine-API](/wasm/api/unity-surface/) | Erzeugung und Aufteilung der Unity-Bindungen sowie ihre Absicherung |
| [Nicht verfügbare APIs](/wasm/api/not-exposed/) | In der Sandbox fehlende Funktionen und verfügbare Alternativen |

### Beispiele [#examples]

Die [Beispielübersicht](/wasm/examples/) bündelt Kontextpakete für [Avatare](/wasm/examples/avatar/), [Props](/wasm/examples/prop/) und [Welten](/wasm/examples/world/) sowie [UdonSharp-Portierungen](/wasm/examples/ports/). Skripte anderer Creator sind unter [Beispiele aus der Community](/wasm/community-examples/) gesammelt.

## Quellen [#reference-sources]

Die Host-Laufzeitumgebung des Spiels verteilt sich auf zwei Namensräume. `WasmScripting` in `Assembly-CSharp.dll` enthält die VM, die Bindungen und die Schutzklassen. In `ABI_RC.Systems.WasmScripting` sind die Anbindung an den Ladevorgang für Inhalte und die Berechtigungsseite implementiert. Die generierten Unity-Bindungen liegen unter `WasmScripting.Bindings.*`.

Im CCK wird der Code für Editor und Build in `Assembly-CSharp-Editor.dll` kompiliert (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Das CCK-Gegenstück zur Laufzeitumgebung sowie die Attribute, Enums, Stubs und Bindungen werden in `Assembly-CSharp.dll` kompiliert, vor allem in die Namensräume `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` und `CVR`.

Wasmtime ist im CCK unter `Assets/CVR.CCK.Wasm/Wasmtime/` enthalten. Zum Lieferumfang gehören `CVR.Wasmtime.dll` und native Laufzeitumgebungen für `win-x64` und `android-aarch64`.
