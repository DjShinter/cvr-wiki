---
title: WASM-Skripting
description: Wie ChilloutVR C#-Skripte mit Wasmtime als WebAssembly in einer Sandbox ausführt und wo du Architektur, Skripterstellung, Berechtigungen, API-Referenz und Beispiele findest.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR führt deine C#-Skripte als WebAssembly-Module in einer eingebetteten Wasmtime-Laufzeitumgebung aus. Das CCK kompiliert sie mit der NativeAOT-Toolchain aus der .NET 10 Preview und dem WASI SDK 25. Der Client lädt ein Modul pro Wurzelobjekt, also eines pro Welt, Prop oder Avatar. Welten haben Zugriff auf die vollständige API. Bei Props und Avataren fehlen die Objekterstellung, globale Einstellungen und die Weltdienste.

Dieser Abschnitt bezieht sich auf CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) und den Spielbuild public-scripting vom 2026-11-28 (Build 27001621).

> WASM-Inhalte laufen bereits auf dem Branch public-scripting, der der stabilen Version folgt, und auf public-nightly. Das WASM-CCK, mit dem du sie baust, befindet sich noch in geschlossenen Tests. WASM soll das Lua-Skripting in CVR ablösen. Der Umfang der API und die Toolchain ändern sich noch von CCK-Version zu CCK-Version.

## Welt-, Prop- und Avatarskripte

| | Welt | Prop | Avatar |
| --- | --- | --- | --- |
| Host-Linker | Welt-Linker | Prop-Linker | Prop-Linker |
| Rechenbudget pro Aufruf | 10 bis 200 ms | 2 bis 50 ms | 2 bis 50 ms |
| Objekterstellung mit `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture` | Ja | Nein | Nein |
| Globale Rendering-, Physik-, Zeit- und Qualitätseinstellungen | Ja | Nein | Nein |
| `Input`, Compute-Shader, `Graphics` | Ja | Nein | Nein |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nein | Nein |
| APIs Player, Prop, Portal, Networking und LocalPlayer | Ja | Ja | Nur Member ohne Zugriffsprüfung (die Getter und `Networking`) |
| Unity-Member mit Zugriffsprüfung (fast alle, darunter `transform.position`) | Ja | Ja, für Ziele, die die Prüfung erlaubt | Nein, sie lösen eine Ausnahme aus |
| Besitzerkontext | `Any` | `Self` beim Spieler, der das Prop gespawnt hat, sonst `Other` | `None` in diesem Build |

Ein Aufruf, der nur für Welten verfügbar ist, lässt sich auch in einem Prop oder Avatar kompilieren und laden. Dort bleibt er wirkungslos. Bei Avataren gelten noch engere Grenzen. Im aktuellen Spielbuild löst jeder Member mit Zugriffsprüfung in einem Avatarskript eine Ausnahme aus. Das betrifft alle Unity-Member außer `Debug.Log*`, `Object.ToString` und `Object.GetHashCode`. Rund 137 gebundene Member funktionieren in einem Avatar, überwiegend CVR-Getter. Einzelheiten findest du unter [Architektur](architecture.md) und [Berechtigungen](permissions.md).

Wenn du ein Prop-Skript schreibst, beginne mit der [Anleitung für Prop-Skripte](/wasm/prop-scripting/). Dort erfährst du, was ein Prop aufrufen kann, wie du aus der Sicht des Spielers zielst und Raycasts ausführst, wie du Klicks abfragst und welche Aufrufe ohne Fehlermeldung wirkungslos bleiben.

## Bevor du Code schreibst

Manche Unity-Member haben keine Bindung oder sind nur für Welten verfügbar. Auch mit solchen Aufrufen läuft der Build durch. Sie geben `0`, `false`, einen Nullvektor oder ein Handle zurück, das ungleich `null` ist, aber schon beim ersten Gebrauch scheitert. Der Aufruf selbst schreibt in keinem dieser Fälle einen Fehler ins Log. Schau für jeden Member in die [Typreferenz](/wasm/api/types/) oder in die [Bindungsübersicht](/wasm/api/bindings-surface/), bevor du dich auf ihn verlässt. Lies auch die Seite zu deinem Inhaltstyp, denn Unity kann sich hier anders verhalten als gewohnt. Die Tabelle zeigt die häufigsten Irrtümer bei Creatorn und KI-Assistenten.

| Frage | Antwort für den aktuellen Spielbuild |
| --- | --- |
| Kann ein Prop Maus oder Tastatur abfragen? | `UnityEngine.Input` steht nur Welten zur Verfügung. Lies stattdessen `CVR.CVRInput` aus. Im Desktop-Modus entspricht die linke Maustaste `InteractRight` und die rechte `GripRight`. Siehe [CVR-Eingabe](/wasm/api/cvr-input/). |
| Werden `OnMouseDown` und die anderen `OnMouse*`-Ereignisse ausgelöst? | Nein, bei keinem Inhaltstyp. Siehe [Ereignisse](/wasm/events/). |
| Kann ein Prop Raycasts ausführen? | Ja. Für Props sind alle `Physics`-Abfragen gebunden, einschließlich der `Ray`-Überladungen und `QueryTriggerInteraction`. Nur `Physics.gravity` zu setzen ist Welten vorbehalten. |
| Von wo aus zielt ein Prop? | Von `Camera.main` aus (nur lesbar) oder ersatzweise von `LocalPlayer.PlayerObject.GetViewPoint()` aus. |
| Wer führt den Eingabecode aus? | Jeder Client führt das Skript aus. Verarbeite Eingaben nur, wenn `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` gilt. Die Bedingung ist nur beim Spieler erfüllt, der das Prop gespawnt hat. |
| Kann ein Prop Objekte erstellen oder Komponenten hinzufügen? | Nein. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` und alle Texturkonstruktoren sind in einem Prop Stubs. Baue alles vorab ins Prop ein und schalte es bei Bedarf um. Kleine Wertobjekte wie `new MaterialPropertyBlock()` und `new Keyframe(...)` funktionieren. |
| Was kann ein Avatarskript aufrufen? | Nur Member ohne Zugriffsprüfung. Dazu gehören die CVR-Getter (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, die Getter von `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` und `Debug.Log*`. Alle anderen Member, darunter `transform.position` und `SetActive`, lösen im aktuellen Spielbuild eine `WasmAccessDeniedException` aus. `GetOwnerContext()` ergibt `None`, und Nachrichten aus der Avatar-Kopie des Trägers erreichen keine anderen Clients. Lege sichtbare oder vernetzte Logik deshalb in ein befestigtes Prop. Siehe [Zubehör umschalten](/wasm/examples/avatar/accessory-toggle/). |
| Funktioniert `Rigidbody.velocity`? | Nein. Im aktuellen Spielbuild fehlen die Namen aus Unity 2022, die das CCK-Modul noch anbietet (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` und etwa 110 weitere). Die Namen aus Unity 6 wie `linearVelocity` sind ebenfalls ungebunden. Die Aufrufe lassen sich kompilieren, bewirken aber nichts und liefern Standardwerte, auch in Welten. Lies die Geschwindigkeit mit `rb.GetPointVelocity(rb.worldCenterOfMass)` aus und ändere sie mit `AddForce(..., ForceMode.VelocityChange)`. Siehe [Nicht verfügbare APIs](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Kann ein Skript einen CVR Wheel Hub Controller steuern? | Auf Umwegen. Die Fahrzeugkomponenten des CCK haben keine WASM-Bindung. Steuere ihre Eingaben über einen Animator, lies die Geschwindigkeit über einen CVR Parameter Stream aus oder steuere `WheelCollider` selbst. Siehe [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kann eine Welt Dateien speichern? | Ja, über `FileStorage`, sobald der Benutzer `FileStorageApiAllowed` freigibt. Im aktuellen Spielbuild brauchst du zum Anlegen einer Datei zusätzlich `FileStorageReadRawFiles`. Der Testmodus im Editor verwendet neueren Code für den Dateispeicher, bei dem das Problem verborgen bleibt. Siehe [Dateispeicher](/wasm/file-storage/#differences-in-the-current-game-build). |
| Erhalten später beitretende Spieler frühere Netzwerknachrichten? | Nein. Frage in `Start` beim Besitzer den aktuellen Zustand ab. Siehe [Netzwerk](/wasm/networking/). |

## Diese Seiten als Klartext lesen

Für jede Seite gibt es unter derselben Adresse mit der Endung `.md` eine Markdown-Kopie, zum Beispiel https://cvr.wiki/wasm/events.md oder https://cvr.wiki/wasm/prop-scripting.md. Rufst du die normale Adresse mit `Accept: text/markdown` ab, bekommst du dieselbe Kopie. Unter https://cvr.wiki/llms.txt findest du alle Seiten. Unter https://cvr.wiki/wasm/llms-full.txt und https://cvr.wiki/wasm/api/llms-full.txt findest du jeweils einen ganzen Abschnitt in einer Datei. Das hilft, wenn ein Tool nur eine Zusammenfassung der gerenderten Seite liefert oder die Codeblöcke weglässt.

## Aufbau dieses Abschnitts

### Einstieg

Mit dem [Schnellstart](/wasm/quickstart/) bringst du in fünf Minuten ein „Hello, world!“-Skript zum Laufen. Wenn du ein KI-Tool zur Hilfe nehmen willst, lies [Skripte mit KI-Unterstützung schreiben](/wasm/ai-assisted-authoring/) und nutze den [Prompt-Builder](/wasm/prompt-builder/).

### Grundlagen

| Seite | Inhalt |
| --- | --- |
| [API-Konventionen](/wasm/api-conventions/) | Methodenbasierte API, Namensräume und Benennung. |
| [Architektur](/wasm/architecture/) | Einbindung von Wasmtime, Welt- und Prop-Linker, ein Store pro Wurzelobjekt. |
| [Laufzeitzyklus](/wasm/runtime-lifecycle/) | Laden, Instanziieren, Ereignisse zustellen und Aufräumen. |
| [Ein WASM-Skript schreiben](/wasm/authoring/) | Von `WasmBehaviour` ableiten, Ereigniserkennung, `CCKWasmProjectDescriptor`. |
| [Ereignisse](/wasm/events/) | Unity-, Physik- und Spielereignisse. |
| [Berechtigungen](/wasm/permissions/) | Aufteilung auf die Linker, Prüfung von Besitzer und Geltungsbereich. |
| [Weltberechtigungen](/wasm/world-permissions/) | Funktionen, die der Benutzer freigibt (Identität, Dateispeicher, HTTP-Domains). |
| [Serialisierung](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]`, Standardwerte. |
| [Grenzwerte](/wasm/limits/) | Rechenbudget, Schutzklassen und Speicherkontingente. |
| [Umleitung von Unity-Ereignissen](/wasm/unity-events-rewiring/) | Wie `Button.onClick` dein Skript erreicht. |

Wenn etwas schiefläuft, helfen dir [Fehlersuche](/wasm/troubleshooting/), [Compilerfehler und Debugging](/wasm/errors-and-debugging/) und der [Validator](/wasm/validator/). Wenn du von VRChat kommst, lies die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/).

### Build

Die [Build-Pipeline](/wasm/build-pipeline/) erklärt die generierte Datei `WasmModule.csproj`, den Schritt `dotnet publish` und wie die Werkzeuge bei Bedarf installiert werden.

### Ein- und Ausgabe

Unter [Netzwerk](/wasm/networking/) findest du `SendType`, das Bündeln von Nachrichten, Budgets und Diagnoseabfragen. Der [Dateispeicher](/wasm/file-storage/) erklärt die Schlüssel-Wert-Dateien pro Welt und ihre Speicherkontingente.

### Performance

Unter [Performance](/wasm/performance/) erfährst du, was Aufrufe zwischen Gast und Host kosten, wie du Werte im Cache hältst und Arbeit bündelst und wie du Speicherallokationen reduzierst.

### API-Referenz

Beginne mit der [API-Übersicht](/wasm/api/).

| Seite | Inhalt |
| --- | --- |
| [Bindungsübersicht](/wasm/api/bindings-surface/) | Alle gebundenen Unity-Typen, mit Kennzeichnung der Typen nur für Welten. |
| [CVR-Hostfunktionen](/wasm/api/cvr-bindings/) | Das Importmodul `CVR` (`Player_fn_GetUserId_1` und weitere Funktionen). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Bewegung und Physik des lokalen Spielers. |
| [Umfang der UnityEngine-API](/wasm/api/unity-surface/) | Wie die Unity-Bindungen erzeugt, aufgeteilt und abgesichert werden. |
| [Nicht verfügbare APIs](/wasm/api/not-exposed/) | Was die Sandbox nicht anbietet und was du stattdessen nutzen kannst. |

### Beispiele

In der [Beispielübersicht](/wasm/examples/) findest du Kontextpakete für [Avatare](/wasm/examples/avatar/), [Props](/wasm/examples/prop/) und [Welten](/wasm/examples/world/) sowie [UdonSharp-Portierungen](/wasm/examples/ports/). Skripte anderer Creator findest du unter [Beispiele aus der Community](/wasm/community-examples/).

## Quellen

Im Spiel liegt die Host-Laufzeitumgebung im Namensraum `WasmScripting` in `Assembly-CSharp.dll` (VM, Bindungen und Schutzklassen) sowie in `ABI_RC.Systems.WasmScripting` (Anbindung an das Laden von Inhalten und Berechtigungsseite). Die generierten Unity-Bindungen liegen unter `WasmScripting.Bindings.*`.

Im CCK landet der Code für Editor und Build in `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Das Gegenstück zur Laufzeitumgebung, die Attribute, Enums, Stubs und Bindungen landen in `Assembly-CSharp.dll`, hauptsächlich in den Namensräumen `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` und `CVR`.

Das CCK liefert Wasmtime in `Assets/CVR.CCK.Wasm/Wasmtime/` mit, als `CVR.Wasmtime.dll` zusammen mit nativen Laufzeitumgebungen für `win-x64` und `android-aarch64`.
