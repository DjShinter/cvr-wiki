---
title: WASM-Schnellstart
description: 'Erstellung, Build und Ausführung eines ersten WASM-Skripts für ChilloutVR, das "Hello, world!" ins Spiellog schreibt.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

In dieser Anleitung wird ein `WasmBehaviour` erstellt, an einem Objekt in einer Welt hinzugefügt und über Build & Test ausgeführt, um eine Meldung im Spiellog auszugeben. Mit Erfahrung in der Skripterstellung für Unity dauert der Ablauf wenige Minuten zuzüglich des einmaligen Downloads der benötigten Werkzeuge.

## Voraussetzungen [#what-you-need]

Erforderlich ist ChilloutVR auf dem Beta-Branch public-scripting (public-nightly eignet sich ebenfalls). Auf dem Standardbranch entfernt das Spiel WASM-Skripte aus allen geladenen Welten, Props und Avataren, sodass sie nie ausgeführt werden. In Unity wird ein Projekt mit dem ChilloutVR CCK und dessen Paket für WASM-Skripting benötigt. Unterstützt werden die Editorversionen 2021.3.19f1 bis 2022.3.61f1 unter Windows oder Linux, wobei Windows als Build-Ziel eingestellt sein muss. Das CCK weist andere Editorversionen mit der Meldung "Unity version '...' is not supported." zurück. Unter Linux muss Windows Build Support wie auf der Seite [Linux](/linux) beschrieben hinzugefügt werden. Das WASM-CCK befindet sich noch in geschlossenen Tests, und seine API ändert sich weiterhin zwischen den Versionen.

Beim ersten Build werden die Compilerwerkzeuge heruntergeladen. Dafür sind eine Internetverbindung und einige Minuten erforderlich. Weitere Builds dauern nur wenige Sekunden.

## Schritt 1: Skript erstellen [#step-1-create-the-script]

Im Project-Fenster lässt sich über Create > CVR Wasm Behavior (C#) eine Datei mit dem Namen `HelloWorld` erstellen. Die Datei wird geöffnet und `Start` um eine Logausgabe ergänzt:

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Drei Bestandteile der Vorlage sind wichtig. `using WasmScripting;` macht `WasmBehaviour` und die Attribute verfügbar. `: WasmBehaviour` ersetzt `MonoBehaviour`, da WASM-Skripte diese Klasse nicht verwenden können. `partial` ist erforderlich, weil der Build den zweiten Teil der Klasse erzeugt. Das Präfix `[HelloWorld]` erleichtert die Suche nach der Meldung, da das Log nicht angibt, von welchem Skript eine Zeile stammt.

## Schritt 2: Skript zum Inhalt hinzufügen [#step-2-put-it-in-your-content]

Für den ersten Test eignet sich eine Welt. Im aktuellen Spiel-Build werden über Build & Test keine Props gespawnt (ChilloutVR zeigt "Loading local test prop" an, aber es erscheint kein Prop). Avatarskripte lösen zudem bei fast jedem Aufruf eine Ausnahme aus (siehe [Avatarskripte](permissions.md#avatar-scripts)). Zum Testen eines Prop-Skripts muss das Prop hochgeladen und gespawnt werden.

1. Ein Objekt in der Weltszene auswählen. Ein leeres Objekt genügt.
2. Im Inspector Add Component auswählen, nach `HelloWorld` suchen und die Komponente hinzufügen.

Weitere Einstellungen sind nicht erforderlich. Das CCK erkennt das Skript beim Build.

## Schritt 3: Build und Test [#step-3-build-and-test]

1. Das CCK Control Panel öffnen und die Welt auswählen.
2. Den Build-Modus auf Local Test umstellen und Build & Test auswählen.
3. Beim ersten Build warten, während der Fortschrittsbalken "Installing .NET SDK", "Installing WASI SDK" und "Installing CCK Wasm Module" anzeigt. Anschließend wird "Compiling Wasm" ausgeführt, und ChilloutVR startet mit dem erstellten Inhalt.

Schlägt der Build fehl, geben die roten Zeilen in der Unity-Konsole die Ursache an. Die Seite [Build erstellen](build-pipeline.md#where-build-errors-appear) erläutert die Auswertung dieser Meldungen.

## Schritt 4: Logmeldung suchen [#step-4-find-your-message]

ChilloutVR verlässt gegebenenfalls die aktuelle Instanz und lädt die Welt unter Anzeige von "Loading local test world" in eine lokale Testinstanz ohne weitere Spieler. Ein manueller Beitritt ist nicht erforderlich. Sobald die Welt geladen ist, führt das Skript `Start` aus. Im Spiellog lässt sich nun nach `[HelloWorld]` suchen:

```text
[HelloWorld] Hello, world!
```

Unter Windows befindet sich die Datei `Player.log` in `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Unter Proton liegt sie im entsprechenden Ordner des Proton-Präfixes des Spiels unter `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. Im Spiel lässt sich der Ordner über Settings > Support > Open Logs Folder öffnen. Da das Spiel bei jedem Start ein neues Log anlegt, sollte die Meldung vor dem nächsten Start gesucht werden. Weitere Hinweise zur Auswertung enthält die Seite [Compilerfehler und Debugging](errors-and-debugging.md).

## Weiterführende Themen [#what-to-read-next]

Die Seite zur [Erstellung eines WASM-Skripts](authoring.md) beschreibt die Regeln für Skriptklassen und die Zusammenarbeit von Skripten. Die [Ereignisse](events.md) umfassen alle Ereignisse, auf die ein Skript reagieren kann, darunter `Update`, `OnPlayerJoined` und Trigger-Ereignisse. Die Seite [Zugriffsrechte von Skripten](permissions.md) erklärt, warum bestimmte Aufrufe Ausnahmen auslösen. Der [Lebenszyklus eines Skripts](runtime-lifecycle.md) beschreibt den Zeitpunkt der Ausführung und die beteiligten Clients.

Die [Beispiele](/wasm/examples/) führen vom ersten Skript bis zu einem vollständigen Rennsystem. Die [Fehlerbehebung](troubleshooting.md) behandelt typische Einstiegsprobleme wie einen scheinbar hängen gebliebenen ersten Build, einen Typ, der sich in Unity kompilieren lässt, beim Build jedoch einen Fehler verursacht, oder ein Skript, das trotz erfolgreicher Kompilierung ohne Wirkung bleibt.
