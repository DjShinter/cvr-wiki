---
title: "03: Zeitgesteuerte Animation"
description: Ein Transform schwingt entlang einer einstellbaren Achse und lässt sich zur Laufzeit über öffentliche Methoden steuern.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Das Skript bewegt einen `Transform` entlang einer Achse sinusförmig um seine Ausgangsposition. Damit lassen sich etwa schwebende Pickups, auf und ab schwingende Plattformen und ähnliche Bewegungen im Ruhezustand umsetzen. Amplitude, Frequenz und Achse sind als öffentliche Felder definiert. Die Methoden `Play`, `Stop`, `SetAmplitude` und `SetFrequency` sind mit `[ExternallyVisible]` gekennzeichnet und lassen sich dadurch mit Schaltflächen oder Triggern verknüpfen oder aus anderen Skripten aufrufen. Die Position lässt sich nur ändern, wenn das Ziel zum selben Inhalt gehört wie das Skript (Geltungsbereich `Self`).

## Einrichtung der Szene [#scene-setup]

Das Skript `TimedAnimator` wird einem GameObject hinzugefügt, der `CCKWasmProjectDescriptor` dem Wurzelobjekt des Inhalts. Bleibt das Feld `Target` leer, bewegt das Skript den Transform des eigenen GameObjects. Alternativ lässt sich der Transform eines dem Wurzelobjekt untergeordneten GameObjects zuweisen.

## Code [#code]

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

Das Feld `cachedAxis` speichert die normierte Achse, sodass die Wurzelberechnung mit `sqrt` in `axis.normalized` nicht in jedem Frame anfällt. Das Feld `axis` bleibt öffentlich, damit sich die Achse im Inspector einstellen lässt. Änderungen werden erst beim nächsten Aufruf von `Play()` wirksam.

Das vollständige Beispiel steht in `examples/03_TimedAnimator.cs`.

## Berechtigungsmodell [#permission-model]

| Aufruf | Besitzer | Geltungsbereich |
| --- | --- | --- |
| `Transform.localPosition` (lesen) | Beliebig | `Self` oder fremder Inhalt |
| `Transform.localPosition` (schreiben) | Beliebig | Nur `Self` |
| `Time.time` | Beliebig | Beliebig |

`Mathf.Sin` und `Vector3.normalized` werden als C#-Code im Gast ausgeführt, sodass kein Hostaufruf nötig ist. Wird dem Feld `Target` der Transform eines fremden Inhalts zugewiesen, etwa der eines anderen Props oder eines Spielers, löst bereits der erste Schreibzugriff auf die Position eine `WasmAccessDeniedException` aus. Unter [Berechtigungen](../permissions.md) ist erläutert, warum Schreibzugriffe den Geltungsbereich `Self` voraussetzen.

## Speicherung der Ausgangsposition in `originLocalPosition` [#why-store-originlocalposition]

Ohne das Feld würde das Objekt im lokalen Koordinatensystem um `(0,0,0)` schwingen. Der erste Aufruf von `Start` speichert die im Editor festgelegte Position, damit sich das Objekt um diesen Punkt bewegt. Das private Feld wird durch `[WasmSerialized]` in den serialisierten Zustand aufgenommen. Warum dieses Attribut für private Felder nötig ist, erläutert die Seite [Serialisierung](../serialization.md).

## Varianten des Beispiels [#things-to-try]

Wird `axis` auf `new Vector3(1f, 0f, 1f)` gesetzt, bewegt sich das Objekt diagonal. Für eine Drehung lässt sich die Zuweisung an `target.localPosition` durch `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` ersetzen. Das Attribut `[Range(0.1f, 5f)]` an `frequencyHz` erzeugt einen Schieberegler im Inspector und wirkt nur im Editor. Wird `SetAmplitude(float)` mit einem Schieberegler in der Benutzeroberfläche verknüpft, lässt sich die Bewegung im laufenden Spiel einstellen.
