---
title: "01: Hallo Welt"
description: "Ein minimales WASM-Skript, das in Update die Frames zählt und sowohl in Start als auch in OnDestroy ins Log schreibt."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Mit einem Build dieses Skripts lässt sich die Toolchain prüfen, bevor ein eigenes Skript entsteht. Das Beispiel erbt von `WasmBehaviour`, schreibt mit `Debug.Log` ins Log, liest `Time.time` und serialisiert ein privates `int`-Feld. Diese Vorgänge sind in Welt- und Prop-Skripten immer zulässig.

## Einrichtung der Szene [#scene-setup]

Für das Beispiel werden ein GameObject unterhalb des Wurzelobjekts des Inhalts und ein `CCKWasmProjectDescriptor` am Wurzelobjekt selbst benötigt. Das Skript `HelloWorld` lässt sich entweder am GameObject hinzufügen oder im Deskriptor unter `includedScripts` eintragen.

## Code [#code]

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

Das vollständige Beispiel steht in `examples/01_HelloWorld.cs`.

## Erwartete Konsolenausgabe [#what-to-look-for]

Sobald der Inhalt geladen ist, erscheint in der Konsole `HelloWorld: script started.`, gefolgt von einer Logzeile alle `logEveryNFrames` Frames. Mit dem Standardwert 60 entspricht das bei 60 fps etwa einer Meldung pro Sekunde. Bei `0` oder einem negativen Wert entfallen die regelmäßigen Meldungen. Wird die Instanz freigegeben, etwa weil der Spieler sich an einen anderen Ort teleportiert oder die Welt entladen wird, erscheint `HelloWorld: script stopped.`

## Funktionsweise des Skripts [#walkthrough]

Die Deklaration `public int logEveryNFrames = 60;` legt ein öffentliches Feld an, das standardmäßig serialisiert wird und sich im Inspector von Unity bearbeiten lässt.

Das private Feld in der Deklaration `[WasmSerialized] private int frames;` wird nur aufgrund des Attributs serialisiert. Beim Build wird sein Wert fest im Modul gespeichert, sodass der Zähler beim erneuten Laden des Inhalts wieder bei diesem Wert beginnt.

`Debug.Log` ist eine von Hanne von Hand implementierte Bindung im Spiel (`DebugLinks`) ins Spiellog. Die gebundene, schreibgeschützte Eigenschaft `Time.time` liefert die seit dem Laden der Szene verstrichene Zeit in Sekunden.

## Berechtigungsmodell [#permission-model]

Bei `Debug.Log` entfällt die Zugriffsprüfung, während sie bei `Time.time` jeden Besitzer und jedes Ziel zulässt. Deshalb lässt sich `HelloWorld` in Welten und Props ausführen. Für Avatar-Skripte gelten derzeit andere Voraussetzungen, die unter [Avatar-Kontext](avatar/index.md) beschrieben sind.

## Varianten des Beispiels [#things-to-try]

Sobald das Skript erstmals erfolgreich ausgeführt wurde, lässt sich `logEveryNFrames` im Inspector ändern und mit einem neuen Build prüfen, ob der geänderte Wert übernommen wird. Mit den zusätzlichen Methoden `void OnEnable() => Debug.Log("Enabled");` und `void OnDisable() => Debug.Log("Disabled");` lässt sich im Log nachvollziehen, wann das Skript aktiviert oder deaktiviert wird. Wird `logEveryNFrames` anschließend mit `[NonWasmSerialized]` gekennzeichnet, bleiben Änderungen im Inspector zur Laufzeit ohne Wirkung.

Weitere Unity-Ereignisse, die sich ergänzen lassen, sind unter [Ereignisse](../events.md) aufgeführt. Die Regeln für die Attribute stehen unter [Serialisierung](../serialization.md).
