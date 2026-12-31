---
title: WASM-Skripting
description: "WASM-Skripting in ChilloutVR, Möglichkeiten von Welt-, Prop- und Avatarskripten, häufige Missverständnisse sowie Anleitungen, API-Referenz und Beispiele."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

Mit WASM lassen sich Welten, Props und Avatare um C#-Skripte erweitern. Ein `WasmBehaviour` wird ähnlich wie ein `MonoBehaviour` in Unity geschrieben. Beim Erstellen des Builds kompiliert das CCK alle Skripte des Inhalts zu einem WebAssembly-Modul, das das Spiel auf jedem Client, der den Inhalt lädt, in einer Sandbox ausführt.

Die Dokumentation in diesem Bereich bezieht sich auf CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) und den Spiel-Build public-scripting vom 31. Dezember 2026 (Build 27800895).

> Status: WASM-Inhalte laufen bereits auf public-scripting, dem Branch, der der stabilen Version folgt, sowie auf public-nightly. Das für die Erstellung dieser Inhalte benötigte WASM-CCK befindet sich noch in einer geschlossenen Testphase. WASM soll das Lua-Skripting in CVR ablösen. Sowohl die API als auch die Toolchain ändern sich derzeit noch mit neuen CCK-Versionen.

## Welt-, Prop- und Avatarskripte [#world-prop-and-avatar-scripts]

| | Welt | Prop | Avatar |
| --- | --- | --- | --- |
| Maximale Dauer eines einzelnen Aufrufs | 200 ms | 50 ms | 50 ms |
| Objekte innerhalb des eigenen Inhalts verändern | Ja | Ja | Nein, im aktuellen Spiel-Build wird eine Ausnahme ausgelöst |
| Andere Objekte, Spieler und Props auslesen | Ja | Ja | Nur über CVR-Getter ohne Zugriffsprüfung |
| Objekte erstellen (`Instantiate`, `new GameObject`, `new Material`, Unity-`AddComponent`) | Ja | Nein | Nein |
| Eigene Skriptklassen mit `AddComponent<T>()` hinzufügen | Nein, im aktuellen Spiel-Build wird eine Ausnahme ausgelöst | Nein, löst eine Ausnahme aus | Nein |
| Globale Einstellungen (Rendering, Physik, Zeit, Qualität), `Input`, Compute-Shader | Ja | Nein | Nein |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nein | Nein |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Ja | Ja | Nur die meisten Getter und `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` auf jedem Client | `Self` auf dem Client des Spielers, der das Prop gespawnt hat, sonst `Other` | `None` |

Aufrufe, die nur in Welten verfügbar sind, lassen sich auch für Props und Avatare kompilieren und laden, bleiben dort jedoch wirkungslos und liefern einen Standardwert. Für Avatarskripte gelten engere Grenzen, da im aktuellen Spiel-Build jeder Zugriff auf ein API-Element mit Zugriffsprüfung eine Ausnahme auslöst. Das betrifft nahezu sämtliche API-Elemente von Unity, selbst `transform.position` und `Time.deltaTime`. Die Seiten [Skriptausführung](architecture.md) und [Zugriffsrechte von Skripten](permissions.md) erläutern die Regeln.

Die [Anleitung für Prop-Skripte](/wasm/prop-scripting/) beschreibt zum Einstieg, welche Aufrufe in Props verfügbar sind, wie das Zielen und Ausführen von Raycasts aus Spielersicht funktioniert, wie sich Mausklicks abfragen lassen und welche Aufrufe ohne Fehlermeldung wirkungslos bleiben.

## Verfügbarkeit der API [#before-you-write-code]

Die Unity-API ist nur teilweise verfügbar, wobei sich die Einschränkungen auf zwei Arten bemerkbar machen. Fehlt ein API-Element im CCK-Modul, schlägt der Build fehl, meist mit `CS1061`, `CS0117`, `CS0103` oder `CS0246`. Lässt sich ein Aufruf kompilieren, aber für den jeweiligen Inhaltstyp nicht ausführen, etwa ein Aufruf in einem Prop, der nur in Welten verfügbar ist, bleibt er ohne Fehlermeldung wirkungslos. Er gibt `0`, `false`, einen Nullvektor, `null` oder eine Objektreferenz zurück, die ungleich `null` ist, deren erste Verwendung jedoch fehlschlägt. In keinem dieser Fälle erscheint ein Fehler im Log. Vor der Verwendung eines API-Elements sollte deshalb die zugehörige Seite in der [Typreferenz](/wasm/api/types/) oder der [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) geprüft werden. Die Tabelle klärt häufige Irrtümer bei der Skripterstellung durch Creator und KI-Assistenten.

| Frage | Antwort für den aktuellen Spiel-Build |
| --- | --- |
| Lassen sich Maus- oder Tastatureingaben in einem Prop abfragen? | `UnityEngine.Input` ist nur in Welten verfügbar. In Props lassen sich Eingaben über `CVR.CVRInput` abfragen. Im Desktop-Modus entspricht die linke Maustaste `InteractRight` und die rechte `GripRight`. Einzelheiten unter [CVR-Eingabe](/wasm/api/cvr-input/). |
| Werden `OnMouseDown` und die übrigen `OnMouse*`-Ereignisse ausgelöst? | Diese Ereignisse werden bei keinem Inhaltstyp ausgelöst. Einzelheiten unter [Ereignisse](/wasm/events/#mouse-events). |
| Sind Raycasts in Props möglich? | Ja. Für Props sind sämtliche `Physics`-Abfragen gebunden, einschließlich der Überladungen mit `Ray` und der Unterstützung für `QueryTriggerInteraction`. Nur das Setzen von `Physics.gravity` ist Welten vorbehalten. |
| Welcher Ausgangspunkt dient zum Zielen mit einem Prop? | `Camera.main` (nur lesbar) oder ersatzweise `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Welche Clients führen den Code zur Eingabeverarbeitung aus? | Jeder Client, der das Skript ausführt, also bei einer Welt alle Clients und bei einem Prop diejenigen, deren Inhaltsfilter Scripts es zulässt. In einem Prop sollten Eingaben nur verarbeitet werden, wenn `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` gilt. Diese Bedingung ist nur für den Spieler erfüllt, der das Prop gespawnt hat. In einer Welt liefert `GetOwnerContext()` auf jedem Client `Any`. Daher sollte jeder Client die Eingaben seines lokalen Spielers verarbeiten und den anderen Clients die benötigten Daten senden. |
| Lassen sich in einem Prop Objekte erstellen oder Komponenten hinzufügen? | Unity-Objekte lassen sich nicht erstellen. `Instantiate`, `AddComponent` für Unity-Komponenten, `new GameObject()`, `new Material(...)`, `new Mesh()` und die Texturkonstruktoren bleiben in Props wirkungslos. Die benötigten Objekte werden vorab in das Prop eingebaut und bei Bedarf aktiviert oder deaktiviert. Kleine Wertobjekte wie `new MaterialPropertyBlock()` und `new Keyframe(...)` lassen sich erstellen, ebenso `new PhysicMaterial()` und die Überladung von `new Texture2D(...)` mit acht Argumenten. Auch das Hinzufügen einer eigenen Skriptklasse mit `AddComponent<T>()` löst im aktuellen Spiel-Build eine Ausnahme aus, da es nur im Testmodus des CCK im Editor funktioniert. Das Skript wird daher bereits in Unity am Objekt angebracht, bei Bedarf deaktiviert und später über `enabled` aktiviert. |
| Welche API-Elemente stehen Avatarskripten zur Verfügung? | Ausschließlich API-Elemente ohne Zugriffsprüfung, darunter die CVR-Getter (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` und die Getter von `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` und `Debug.Log*`. Alle übrigen Aufrufe lösen eine Ausnahme aus, darunter `transform.position`, `SetActive`, `Time.deltaTime` und `Player.GetUsername()`. Logik für sichtbare Effekte oder Netzwerkkommunikation gehört in ein am Avatar befestigtes Prop. Einzelheiten unter [Avatarskripte](/wasm/permissions/#avatar-scripts) und [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/). |
| Lässt sich `WasmAccessDeniedException` abfangen? | Nein. Jeder Fehler aus dem Spiel erreicht das Skript als `WasmScripting.WasmRemoteException` mit der Fehlermeldung des Spiels. Das Skript sollte `Exception` abfangen und die Meldung auslesen. Einzelheiten unter [Ausnahmen im Skript](/wasm/architecture/#when-your-script-throws). |
| Speichert `[WasmSerialized]` einen Wert über mehrere Sitzungen hinweg? | Nein. Das Attribut übernimmt lediglich einen Wert aus dem Editor in den Build. Änderungen durch das Skript zur Laufzeit werden nicht gespeichert. Eine Welt kann Daten mit `FileStorage` speichern. Einzelheiten unter [Serialisierung](/wasm/serialization/). |
| Ist `Rigidbody.velocity` verfügbar? | Ja, in Welten und Props unter dem Namen aus Unity 2022. Zu verwenden sind `velocity`, `drag` und `angularDrag`. Die Namen aus Unity 6 (`linearVelocity`, `linearDamping` und `angularDamping`) fehlen im CCK-Modul, sodass ihre Verwendung zu `CS1061` führt. Das Spiel leitet die Aufrufe unter den alten Namen an die entsprechenden API-Elemente von Unity 6 weiter. Auf dieselbe Weise funktionieren `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` und rund 60 weitere API-Elemente. Wie bei jedem Setter sind Schreibzugriffe auf Ziele im eigenen Inhalt beschränkt. Einzelheiten unter [Nicht verfügbare APIs](/wasm/api/not-exposed/#unity-2022-names). |
| Lässt sich ein CVR Wheel Hub Controller per Skript steuern? | Eine direkte Ansteuerung ist mangels WASM-Bindungen für die Fahrzeugkomponenten des CCK nicht möglich. Die Eingaben lassen sich über einen Animator setzen und die Geschwindigkeit über einen CVR Parameter Stream auslesen. Alternativ lässt sich `WheelCollider` direkt ansteuern. Einzelheiten unter [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kann ein Prop bei einer `AudioSource` die Eigenschaften `priority` oder `spatialize` setzen? | Nein. Beide Setter sind nur in Welten verfügbar und bleiben in Props wirkungslos. Die Eigenschaften lassen sich jedoch lesen. `SetSpatializerFloat` bleibt bei jedem Inhaltstyp wirkungslos und liefert `false`. Der Klang eines Props lässt sich über `spatialBlend`, `spread`, `minDistance` und `maxDistance` beeinflussen. Einzelheiten unter [Nicht verfügbare APIs](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Lassen sich in Welten Dateien speichern? | Mit `FileStorage` lassen sich Dateien speichern, sobald der Spieler die Berechtigung `FileStorageApiAllowed` erteilt hat. Zum Anlegen neuer Dateien ist im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles` erforderlich. Im Testmodus des Editors fällt das Problem nicht auf, da dort eine neuere Fassung des Dateispeichers läuft. Einzelheiten unter [Dateispeicher](/wasm/file-storage/#differences-in-the-current-game-build). |
| Erhalten später beitretende Spieler bereits versandte Netzwerknachrichten? | Bereits versandte Nachrichten werden nicht nachgeliefert. Der aktuelle Zustand sollte daher in `Start` beim zuständigen Client abgefragt werden. Einzelheiten unter [Netzwerk](/wasm/networking/). |

## Zugriff auf die Markdown-Fassungen [#reading-these-pages-as-plain-text]

Die Markdown-Fassung jeder Seite ist unter der jeweiligen Adresse mit der Endung `.md` abrufbar, etwa unter https://cvr.wiki/wasm/events.md oder https://cvr.wiki/wasm/prop-scripting.md. Eine Anfrage an die reguläre Adresse mit dem Header `Accept: text/markdown` liefert dieselbe Fassung. Unter https://cvr.wiki/llms.txt sind alle Seiten verzeichnet. Die Dateien unter https://cvr.wiki/wasm/llms-full.txt und https://cvr.wiki/wasm/api/llms-full.txt enthalten jeweils einen vollständigen Bereich der Dokumentation. Diese Fassungen sind hilfreich, wenn ein Werkzeug die dargestellte Seite nur zusammenfasst oder Codeblöcke auslässt.

## Aufbau des WASM-Bereichs [#how-this-section-is-organized]

### Einstieg [#start-here]

Der [Schnellstart](/wasm/quickstart/) führt in wenigen Minuten zu einem lauffähigen „Hello, world!“-Skript. Hinweise zur [KI-gestützten Skripterstellung](/wasm/ai-assisted-authoring/) und der [Prompt-Generator](/wasm/prompt-builder/) unterstützen die Arbeit mit KI-Werkzeugen.

### Grundlagen [#concepts]

| Seite | Inhalt |
| --- | --- |
| [API-Konventionen](/wasm/api-conventions/) | Get- und Set-Methoden, zu importierende Namensräume, als Kopien zurückgegebene Listen und umbenannte API-Elemente |
| [Skriptausführung](/wasm/architecture/) | Ein Modul pro Inhalt, Objektreferenzen, Zeitbudget und Ausnahmen |
| [Lebenszyklus eines Skripts](/wasm/runtime-lifecycle/) | Ladereihenfolge, Frame-Ereignisse, ausführende Clients sowie Entfernen und erneutes Laden |
| [Skripterstellung](/wasm/authoring/) | Regeln für Skriptklassen, Zusammenarbeit von Skripten und Präprozessorsymbole |
| [Ereignisse](/wasm/events/) | Alle Ereignisse mit Signatur, Zeitpunkt und den Clients, auf denen sie ausgelöst werden |
| [Zugriffsrechte von Skripten](/wasm/permissions/) | Eigene Inhalte, Aufruf ausschließlich für den Besitzer, verweigerte Aufrufe und Einschränkungen für Avatare |
| [Weltberechtigungen](/wasm/world-permissions/) | Berechtigungsabfrage für die Freigabe von Benutzer-IDs, Dateispeicher und Webanfragen |
| [Serialisierung](/wasm/serialization/) | Übernahme von Inspector-Werten in Skriptfelder, unterstützte Typen und UnityEvent-Felder |
| [Grenzwerte](/wasm/limits/) | Zeitbudget, Schutzprüfungen und Speicherkontingente |
| [Skriptaufrufe über Unity-Ereignisse](/wasm/unity-events-rewiring/) | Methodenaufrufe über Schaltflächen, Toggles, Schieberegler und CVR Interactables |

Bei Problemen mit Skripten helfen die [Fehlerbehebung](/wasm/troubleshooting/), die Hinweise zu [Compilerfehlern und Debugging](/wasm/errors-and-debugging/) und der [Validator](/wasm/validator/). Für den Umstieg von VRChat dient die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) als Einstieg.

### Build [#build]

Die Seite [Build erstellen](/wasm/build-pipeline/) beschreibt den Ablauf bei Build & Test oder Build & Upload, die beim ersten Build installierten Werkzeuge, das Auswerten von Build-Fehlern und die Einstellungen des Projektdeskriptors.

### Ein- und Ausgabe [#io]

Die Seite [Netzwerk](/wasm/networking/) behandelt `SendType`, das Bündeln von Nachrichten, Übertragungsbudgets und Diagnoseabfragen. Die Seite [Dateispeicher](/wasm/file-storage/) erläutert die weltbezogene Dateispeicherung und die zugehörigen Speicherkontingente.

### Performance [#performance]

Die Seite [Performance](/wasm/performance/) erläutert den Aufwand für Aufrufe in das Spiel sowie Möglichkeiten, Werte zwischenzuspeichern, Arbeitsschritte zu bündeln und Speicherallokationen zu reduzieren.

### API-Referenz [#api-reference]

Die [API-Übersicht](/wasm/api/) dient als Einstieg in die Referenz.

| Seite | Inhalt |
| --- | --- |
| [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) | Alle gebundenen Unity-Typen mit Kennzeichnung der Typen, die nur in Welten verfügbar sind |
| [CVR-API](/wasm/api/cvr-bindings/) | Alle CVR-API-Aufrufe mit Angabe der unterstützten Inhaltstypen und Zugriffsregeln |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Bewegung und Physik des lokalen Spielers |
| [Umfang der UnityEngine-API](/wasm/api/unity-surface/) | Gebundene Unity-API-Elemente und Kennzeichnung derjenigen, die nur in Welten verfügbar sind |
| [Nicht verfügbare APIs](/wasm/api/not-exposed/) | In der Sandbox fehlende Funktionen und verfügbare Alternativen |

### Beispiele [#examples]

Die [Beispielübersicht](/wasm/examples/) enthält Kurzbeispiele nach Inhaltstyp für [Avatare](/wasm/examples/avatar/), [Props](/wasm/examples/prop/) und [Welten](/wasm/examples/world/) sowie [UdonSharp-Portierungen](/wasm/examples/ports/). Skripte anderer Creator sind unter [Beispiele aus der Community](/wasm/community-examples/) gesammelt.
