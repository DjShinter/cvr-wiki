---
title: "03: Zeitgesteuerte Animation"
description: Ein Transform schwingt entlang einer einstellbaren Achse. Öffentliche Methoden steuern die Bewegung zur Laufzeit.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Dieses Skript bewegt ein `Transform` entlang einer Achse vor und zurück. Die Position folgt einer Sinuskurve um den Ausgangspunkt. Damit kannst du Pickups schweben oder Plattformen auf und ab wippen lassen. Amplitude, Frequenz und Achse sind öffentliche Felder. Die Methoden `Play`, `Stop`, `SetAmplitude` und `SetFrequency` tragen `[ExternallyVisible]`. Du kannst sie mit UI-Buttons oder Triggern verbinden oder aus anderen Skripten aufrufen. Die Position kannst du nur ändern, wenn das Ziel zum eigenen Inhalt gehört (Geltungsbereich `Self`).

## Szene einrichten

Hänge `TimedAnimator` an ein GameObject und füge dem Wurzelobjekt des Inhalts einen `CCKWasmProjectDescriptor` hinzu. Lass das Feld `Target` leer, wenn du das Transform des Skriptobjekts bewegen willst. Du kannst auch das Transform eines Kindobjekts des Wurzelobjekts zuweisen.

## Code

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

Das Feld `cachedAxis` spart die Berechnung von `sqrt` in `axis.normalized` bei jedem Frame. `axis` bleibt öffentlich, damit du die Achse im Inspector einstellen kannst. Die Änderung greift beim nächsten `Play()`.

Quelldatei `examples/03_TimedAnimator.cs`.

## Berechtigungsmodell

| Aufruf | Besitzer | Geltungsbereich |
| --- | --- | --- |
| `Transform.localPosition` (lesen) | Beliebig | `Self` oder fremder Inhalt |
| `Transform.localPosition` (schreiben) | Beliebig | Nur `Self` |
| `Time.time` | Beliebig | Beliebig |

`Mathf.Sin` und `Vector3.normalized` laufen als C#-Code im Gast und brauchen keinen Hostaufruf. Wenn du das Transform eines fremden Inhalts (etwa eines anderen Props oder eines Spielers) in `Target` ziehst, löst schon die erste Zuweisung `WasmAccessDeniedException` aus. Unter [Berechtigungen](../permissions.md) erfährst du, warum du zum Schreiben den Geltungsbereich `Self` brauchst.

## Warum das Skript `originLocalPosition` speichert

Ohne dieses Feld würde das Objekt im lokalen Koordinatensystem um `(0,0,0)` schwingen. Das erste `Start` hält die Ausgangsposition fest, die du im Editor eingestellt hast. `[WasmSerialized]` nimmt das private Feld in den serialisierten Zustand auf. Unter [Serialisierung](../serialization.md) steht, warum private Felder das Attribut brauchen.

## Zum Ausprobieren

Setze `axis` auf `new Vector3(1f, 0f, 1f)`, um das Objekt diagonal zu bewegen. Für eine Drehung kannst du die Zuweisung an `target.localPosition` durch `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` ersetzen. Mit `[Range(0.1f, 5f)]` an `frequencyHz` bekommst du einen Slider im Inspector. Das Attribut wirkt nur im Editor. Wenn du `SetAmplitude(float)` mit einem UI-Slider verbindest, kannst du die Bewegung im laufenden Spiel einstellen.
