---
title: "01: Hallo Welt"
description: "Ein minimales WASM-Skript, das in Start ins Log schreibt, in Update die Frames zählt und in OnDestroy erneut ins Log schreibt."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Ein Build dieses ersten Skripts dient dazu, die Einrichtung vor der eigentlichen Skriptentwicklung zu prüfen. Es schreibt beim Start eine Zeile ins Spiellog, anschließend alle 60 Frames eine weitere und beim Zerstören eine letzte Zeile. Das Skript funktioniert in einer Welt oder einem Prop.

## Einrichtung der Szene [#scene-setup]

1. In der Welt oder im Prop ein leeres GameObject erstellen (bei einem Prop unter dem Objekt mit dem `CVR Spawnable` anlegen).
2. Die Komponente `HelloWorld` hinzufügen.
3. `Log Every N Frames` auf `60` belassen oder den Wert ändern.

## Code [#code]

Das Skript läuft in einer Welt oder einem Prop.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Das Skript steht auch unter [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs) zum Download bereit.

## Erwartete Logausgabe [#what-you-should-see]

Sobald der Inhalt geladen ist, erscheint im Spiellog `HelloWorld: script started.`, gefolgt von einer Zeile alle `logEveryNFrames` Frames, bei 60 fps also etwa einmal pro Sekunde. Bei einem Feldwert von `0` oder weniger entfallen die regelmäßigen Meldungen. Wenn das Objekt zerstört wird, etwa beim Entladen der Welt oder beim Löschen des Props, erscheint im Log `HelloWorld: script stopped.`

## Test des Skripts [#test-it]

Mit Build & Test im Builder des CCK lässt sich eine Welt in ChilloutVR auf dem eigenen Client laden. Im aktuellen Spiel-Build spawnt Build & Test keine Props (ChilloutVR zeigt "Loading local test prop" an, ohne dass ein Prop erscheint). Zum Testen des Skripts in einem Prop muss dieses daher hochgeladen und gespawnt werden. Anschließend lässt sich das Spiellog wie unter [Spiellogs](/logs/) beschrieben öffnen und nach `HelloWorld` durchsuchen. WASM-Logzeilen haben keine eigene Kennzeichnung, weshalb die Meldungen mit dem Namen des Skripts beginnen.

Bleiben die Meldungen aus, ist zu prüfen, ob ein Branch mit Skripting-Unterstützung (public-scripting oder public-nightly) verwendet wird und ob das Log zum Zeitpunkt des Ladens des Inhalts eine Ausnahme enthält.

## Funktionsweise des Skripts [#walkthrough]

`public int logEveryNFrames = 60;` definiert ein öffentliches Feld. Der im Inspector eingestellte Wert wird deshalb beim Build gespeichert und beim Start des Skripts übernommen.

Das private Feld `[WasmSerialized] private int frames;` wird nur aufgrund des Attributs gespeichert. Bei jedem Laden des Inhalts erhält es wieder seinen Wert vom Zeitpunkt des Builds. Zwischen Sitzungen bleiben keine Daten erhalten.

`Debug.Log` schreibt ins Spiellog. `Time.time` entspricht der Eigenschaft `Time.time` von Unity und liefert die seit dem Spielstart verstrichene Zeit in Sekunden. Beim Laden des Inhalts ist dieser Wert daher ungleich null.

## Unterstützte Inhaltstypen [#where-it-works]

Das Skript läuft unverändert in Welten und Props. Auf einem Avatar funktioniert `Debug.Log`, doch `Time.time` löst im aktuellen Spiel-Build eine Ausnahme aus, sodass die regelmäßige Logausgabe fehlschlägt. Unter [Beispiele im Avatarkontext](avatar/index.md) ist der Grund dafür erläutert.

## Varianten des Beispiels [#things-to-try]

Nach einer Änderung von `logEveryNFrames` im Inspector lässt sich mit einem neuen Build prüfen, ob der neue Wert übernommen wird. Mit den zusätzlichen Methoden `void OnEnable() => Debug.Log("Enabled");` und `void OnDisable() => Debug.Log("Disabled");` lässt sich beim Aktivieren und Deaktivieren des GameObjects ihre Ausführung im Log nachvollziehen. Wird `logEveryNFrames` mit `[NonWasmSerialized]` gekennzeichnet, wird der Inspector-Wert nicht mehr gespeichert, und das Skript verwendet den Standardwert aus dem Code.

Weitere Unity-Ereignisse stehen unter [Ereignisse](../events.md), die Regeln für die Attribute unter [Serialisierung](../serialization.md).
