---
title: "03: Zeitgesteuerte Animation"
description: Ein Transform schwingt entlang einer einstellbaren Achse und lässt sich zur Laufzeit über öffentliche Methoden steuern.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Dieses Skript bewegt einen `Transform` sinusförmig um seine Ausgangsposition. Damit lassen sich schwebende Pickups, auf und ab schwingende Plattformen und ähnliche Bewegungen im Ruhezustand umsetzen. Amplitude, Frequenz und Achse lassen sich im Inspector einstellen. Die mit `[ExternallyVisible]` gekennzeichneten Methoden `Play`, `Stop`, `SetAmplitude` und `SetFrequency` lassen sich über Schaltflächen der Benutzeroberfläche, ein `CVR Interactable` oder andere Skripte aufrufen. Das Skript funktioniert in einer Welt oder einem Prop.

## Einrichtung der Szene [#scene-setup]

1. Die Komponente `TimedAnimator` einem GameObject in der Welt oder im Prop hinzufügen.
2. `Target` leer lassen, um dieses GameObject zu bewegen, oder einen anderen Transform aus derselben Welt bzw. demselben Prop zuweisen.
3. `Axis`, `Amplitude` (in Metern) und `Frequency Hz` einstellen. Falls eine Schaltfläche die Animation starten soll, `Auto Start` deaktivieren.
4. Bei Bedarf Schaltflächen in deren Listen On Click () wie unter [02: Klickzähler](02-click-counter.md) beschrieben mit `Play` und `Stop` verknüpfen.

## Code [#code]

Das Skript läuft in einer Welt oder einem Prop.

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

Das Skript steht auch unter [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs) zum Download bereit.

Das Feld `cachedAxis` speichert die normierte Achse, sodass sie nicht in jedem Frame erneut normiert werden muss. `axis` bleibt ein öffentliches Feld und lässt sich im Inspector einstellen. Änderungen werden erst beim nächsten Aufruf von `Play()` wirksam.

## Speicherung der Ausgangsposition in `originLocalPosition` [#why-store-originlocalposition]

Ohne dieses Feld würde die Animation im lokalen Koordinatensystem um `(0,0,0)` schwingen und nicht um die im Editor festgelegte Objektposition. Durch das Erfassen der Ausgangsposition in `Start` bleibt die Platzierung des Objekts erhalten. `[WasmSerialized]` bewirkt lediglich, dass der Wert des Feldes zum Zeitpunkt des Builds gespeichert wird. Das Skript beginnt weiterhin bei jedem Laden von vorn (siehe [Serialisierung](../serialization.md)).

## Unterstützte Inhaltstypen [#where-it-works]

Ein Transform lässt sich bei jedem Objekt auslesen, doch Schreibzugriffe auf `localPosition` sind nur bei Objekten des eigenen Inhalts zulässig. Für Weltskripte sind dies die Objekte in der Weltszene, für Prop-Skripte die Objekte unterhalb des Props. Wird dem Feld `Target` ein Transform aus fremdem Inhalt zugewiesen, etwa aus dem Prop eines anderen Spielers oder einem Avatar, löst bereits der erste Schreibzugriff eine Ausnahme aus, deren Meldung im Spiellog darauf hinweist, dass das Ziel nicht zum eigenen Inhalt gehört. `Mathf.Sin` und die Vektorberechnungen laufen innerhalb des Skripts und funktionieren bei allen Inhaltstypen. `Time.time` funktioniert in Welten und Props. Bei einem Avatar lösen `Time.time` und die Transform-Aufrufe im aktuellen Spiel-Build Ausnahmen aus ([Beispiele im Avatarkontext](avatar/index.md)).

Jeder Client führt seine eigene Kopie des Skripts aus, sodass die Bewegung zwischen den Spielern nicht synchronisiert wird. Die Schwingung beginnt auf jedem Client beim Laden des Inhalts. Dadurch können zwei Spieler das Objekt an unterschiedlichen Punkten der Schwingung sehen. In einer Welt spielt dies meist keine Rolle. Falls es darauf ankommt, lässt sich die Phase anhand eines gemeinsamen Werts bestimmen, der über das [Netzwerk](../networking.md) übertragen wird.

## Test des Skripts [#test-it]

Mit Build & Test im Builder des CCK lässt sich die Bewegung des Objekts beobachten. Sind Schaltflächen verknüpft, kehrt das Objekt über Stop zur Ausgangsposition zurück und setzt sich über Play erneut in Bewegung.

## Varianten des Beispiels [#things-to-try]

Wird `axis` auf `new Vector3(1f, 0f, 1f)` gesetzt, bewegt sich das Objekt diagonal. Für eine Drehung lässt sich der Schreibzugriff auf `target.localPosition` durch `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` ersetzen. Das Attribut `[Range(0.1f, 5f)]` an `frequencyHz` erzeugt einen Schieberegler im Inspector. Es wirkt nur im Editor. Auch `[Header]` und `[Tooltip]` funktionieren, während `[Min]` und `[TextArea]` im aktuellen CCK-Modul zu Build-Fehlern führen. Durch die Verknüpfung von `SetAmplitude(float)` mit einem Schieberegler in der Benutzeroberfläche lässt sich die Bewegung im laufenden Spiel einstellen.
