---
title: "01: Hallo Welt"
description: "Ein minimales WASM-Skript, das in Start ins Log schreibt, in Update Frames zählt und in OnDestroy erneut ins Log schreibt."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Baue zuerst dieses Skript, um deine Toolchain zu prüfen, bevor du ein eigenes Skript schreibst. Es erbt von `WasmBehaviour`, schreibt mit `Debug.Log` ins Log, liest `Time.time` und serialisiert ein privates `int`-Feld. All das ist in Welt- und Prop-Skripten erlaubt.

## Szene einrichten

Du brauchst ein GameObject unter dem Wurzelobjekt deines Inhalts und einen `CCKWasmProjectDescriptor` auf dem Wurzelobjekt selbst. Hänge das Skript `HelloWorld` an das GameObject oder füge es im Deskriptor zu `includedScripts` hinzu.

## Code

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

Quelldatei `examples/01_HelloWorld.cs`.

## Was du in der Konsole siehst

Sobald der Inhalt geladen ist, zeigt die Konsole `HelloWorld: script started.` an und danach alle `logEveryNFrames` Frames eine Logzeile. Der Standardwert ist 60. Bei 60 fps entspricht das etwa einer Meldung pro Sekunde. Setze den Wert auf `0` oder kleiner, um die regelmäßigen Meldungen abzuschalten. Wenn die Instanz freigegeben wird, etwa weil du dich wegteleportierst oder die Welt entladen wird, erscheint `HelloWorld: script stopped.`

## Wie das Skript funktioniert

`public int logEveryNFrames = 60;` ist ein öffentliches Feld. Es wird daher standardmäßig serialisiert und lässt sich im Unity-Inspector bearbeiten.

`[WasmSerialized] private int frames;` ist privat und wird nur wegen des Attributs serialisiert. Beim Build wird der aktuelle Wert fest im Modul gespeichert. Wenn du den Inhalt neu lädst, beginnt der Zähler wieder bei diesem Wert.

`Debug.Log` ist eine von Hand geschriebene Bindung im Spiel (`DebugLinks`), die ins Spiellog schreibt. `Time.time` ist eine gebundene, schreibgeschützte Eigenschaft. Sie gibt an, wie viele Sekunden seit dem Laden der Szene vergangen sind.

## Berechtigungsmodell

`Debug.Log` führt keine Zugriffsprüfung durch. `Time.time` prüft den Zugriff, lässt aber jeden Besitzer und jedes Ziel zu. Deshalb funktioniert `HelloWorld` in Welten und Props. Den aktuellen Stand bei Avatar-Skripten findest du unter [Avatar-Kontext](avatar/index.md).

## Zum Ausprobieren

Wenn das Skript läuft, ändere `logEveryNFrames` im Inspector und prüfe, ob ein neuer Build den Wert übernimmt. Mit `void OnEnable() => Debug.Log("Enabled");` und `void OnDisable() => Debug.Log("Disabled");` kannst du auch beobachten, wann das Skript aktiviert und deaktiviert wird. Markierst du `logEveryNFrames` anschließend mit `[NonWasmSerialized]`, kommen Änderungen aus dem Inspector nicht mehr in der Laufzeit an.

Unter [Ereignisse](../events.md) findest du weitere Unity-Ereignisse, die du ergänzen kannst. Unter [Serialisierung](../serialization.md) stehen die Regeln für die Attribute.
