---
title: WASM-Schnellstart
description: 'Erstellung, Build und Ausführung eines ersten WASM-Skripts für CVR, das "Hello, world!" ins Log schreibt.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Für das erste WASM-Skript in CVR wird zunächst das CCK-WASM-Paket installiert und am Wurzelobjekt des Inhalts ein `CCKWasmProjectDescriptor` hinzugefügt. Anschließend wird ein `WasmBehaviour` erstellt, das „Hello, world!“ ins Log schreibt. Darauf folgen Build und Upload des Inhalts. Mit Vorkenntnissen in der Unity-Skripterstellung dauert der gesamte Ablauf weniger als fünf Minuten.

## Voraussetzungen [#what-you-need]

Vorausgesetzt werden eine zum CVR CCK passende Unity-Version und ein Unity-Projekt, in das das Paket `CVR.CCK.Wasm` importiert wurde. Der erste Build benötigt außerdem eine Internetverbindung, da die Build-Pipeline die Vorschauversion des .NET 10 SDK, das WASI SDK 25 und das CCK-WASM-Modul 0.0.86 nach `ChilloutVR/CVRBuildTools/` im Ordner für lokale Anwendungsdaten herunterlädt.

## Verfügbarkeit [#status]

WASM-Skripte laufen bereits auf public-scripting, dem Branch, der der stabilen Version folgt, sowie auf public-nightly. Das für den Build benötigte WASM-CCK befindet sich noch in geschlossenen Tests, an denen nur auf Einladung teilgenommen werden kann. Langfristig soll WASM das Lua-Skripting in CVR ersetzen.

## Schritt 1: Skriptdatei [#step-1-create-the-script]

Über `Assets > Create > CVR Wasm Behavior (C#)` lässt sich in Unity die Datei `HelloWorld.cs` anlegen. Sie enthält den folgenden Vorlagencode.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Drei Bestandteile der Vorlage sind für den Build und die Serialisierung relevant.

| Vorlagencode | Funktion |
| --- | --- |
| `using WasmScripting;` | Macht `WasmBehaviour` und die Serialisierungsattribute aus diesem Namensraum im Skript verfügbar. |
| `: WasmBehaviour` | Legt die Basisklasse für WASM-Skripte fest. Diese erben dadurch indirekt von `MonoBehaviour`. |
| `partial` | Erforderlich, weil der Generator für die Serialisierung beim Build einen weiteren Teil derselben Klasse erzeugt. |

## Schritt 2: Logausgabe [#step-2-say-hello]

Der Aufruf für die Logausgabe steht in `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

Über `Debug.Log(string)` gelangt die Zeichenkette an das Logsystem von CVR, das sie im Play Mode in der Unity-Konsole und im Spiel im Spiellog ausgibt.

## Schritt 3: Skript am GameObject [#step-3-attach-to-a-gameobject]

1. Über `GameObject > 3D Object > Cube` einen Würfel als Grundform in der Szene anlegen.
2. Den Würfel auswählen.
3. Im Inspector Add Component auswählen, nach `HelloWorld` suchen und die Komponente hinzufügen.

## Schritt 4: Projektdeskriptor am Wurzelobjekt [#step-4-wire-a-content-descriptor]

Das Wurzelobjekt des Avatars, des Props oder der Welt benötigt einen `CCKWasmProjectDescriptor`. Für den ersten Test eignet sich ein Prop oder eine Welt, da im aktuellen Client jeder Aufruf mit Zugriffsprüfung in einem Avatarskript eine Ausnahme auslöst. Das betrifft fast alle Unity-Aufrufe (siehe [Berechtigungen](permissions.md#layer-2-the-script-context)). Da `Debug.Log` ohne Zugriffsprüfung auskommt, läuft dieses Beispiel auch auf einem Avatar, während ein weiterer Aufruf dort wahrscheinlich bereits scheitert.

1. Das Wurzelobjekt des Inhalts auswählen.
2. Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor auswählen.
3. Die Standardwerte beibehalten. Der Build-Prozessor findet die `WasmBehaviour`-Komponenten automatisch.

Das GameObject mit `HelloWorld` muss dem Wurzelobjekt untergeordnet sein. Falls es noch an anderer Stelle in der Hierarchie liegt, wird es unter das Wurzelobjekt verschoben.

## Schritt 5: Build und Upload [#step-5-build]

Der Build folgt dem üblichen CCK-Ablauf. Bei einem Prop wird das `CVRSpawnable` ausgewählt und Upload betätigt, bei einem Avatar oder einer Welt die entsprechende Schaltfläche zum Hochladen. Beim ersten Build dauert die einmalige Einrichtung einige Minuten. Die Unity-Konsole zeigt dabei die Fortschrittsbalken `Installing .NET SDK` und `Installing WASI SDK` an. Danach greift die Build-Pipeline auf den Cache zurück, sodass ein Build in wenigen Sekunden abgeschlossen ist.

Der Build speichert das Modul unter `Assets/WasmModule.wasm` und fügt dem Wurzelobjekt einen `WasmVMAnchor` hinzu, der auf diese Datei verweist.

## Schritt 6: Kontrolle der Logausgabe [#step-6-see-the-log]

Beim Beitritt zu einer Instanz mit dem erstellten Inhalt lädt CVR das WASM-Modul und ruft `Start` auf. Die folgende Zeile sollte im Spiellog erscheinen, bei einem Test im Play Mode in der Unity-Konsole.

```text
Hello, world!
```

## Verwandte Themen [#what-to-read-next]

Die Seite zur [WASM-Skripterstellung](authoring.md) beschreibt den vollständigen Ablauf, die Serialisierungsattribute und die Felder des Projektdeskriptors. Die Übersicht der [Ereignisse](events.md) führt weitere Ereignisse auf, auf die ein Skript reagieren kann, etwa `Update`, `OnPlayerJoined` und Triggerereignisse. Die Seite zu den [Berechtigungen](permissions.md) erklärt, warum bestimmte Aufrufe Ausnahmen auslösen und wie sich ein Skript so aufbauen lässt, dass es innerhalb der Sandbox funktioniert.

In den [Beispielen](/wasm/examples/) entsteht schrittweise ein vollständiges Rennsystem. Die Seite zur [Performance](performance.md) beschreibt, wie sich die Ausführungszeit auch bei umfangreicheren Skripten gering halten lässt.

## Fehlerbehebung [#if-something-went-wrong]

Die [Fehlerbehebung](troubleshooting.md) behandelt typische Probleme beim Einstieg. Dazu zählen ein Download, der beim ersten Build nicht abgeschlossen wird, `error CS0103` bei einem anscheinend importierten Typ, `WasmAccessDeniedException` und Skripte, die sich kompilieren lassen, aber ohne Fehlermeldung wirkungslos bleiben.
