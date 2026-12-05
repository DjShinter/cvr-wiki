---
title: "03: Animeren op basis van tijd"
description: Een transform die op een instelbare as heen en weer beweegt en die je tijdens het uitvoeren via openbare methoden kunt aansturen.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Dit script laat een `Transform` volgens een sinus heen en weer bewegen rond de beginpositie. Zo kun je pickupobjecten laten zweven, platforms laten deinen en vergelijkbare bewegingen maken. Amplitude, frequentie en as zijn openbare velden. De methoden `Play`, `Stop`, `SetAmplitude` en `SetFrequency` hebben het attribuut `[ExternallyVisible]`. Je kunt ze aan UI-knoppen of triggers koppelen of vanuit andere scripts aanroepen. Om de positie te schrijven, moet het doelobject in je eigen content staan (scope `Self`).

## Scène instellen

Zet het script `TimedAnimator` op een GameObject en een `CCKWasmProjectDescriptor` op het hoofdobject van de content. Laat het veld `Target` leeg als je de transform van het GameObject met het script wilt gebruiken. Je kunt het veld ook koppelen aan een Transform onder het hoofdobject van je content.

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

Dankzij het veld `cachedAxis` hoeft `axis.normalized` niet elk frame een `sqrt` te berekenen. `axis` blijft een openbaar veld zodat je het in de Inspector kunt aanpassen. De wijziging gaat in bij de volgende aanroep van `Play()`.

Het bronbestand is `examples/03_TimedAnimator.cs`.

## Rechtenmodel

| Aanroep | Eigenaar | Scope |
| --- | --- | --- |
| `Transform.localPosition` (lezen) | Elke eigenaar | `Self` of externe content |
| `Transform.localPosition` (schrijven) | Elke eigenaar | Alleen `Self` |
| `Time.time` | Elke eigenaar | Elke scope |

`Mathf.Sin` en `Vector3.normalized` draaien als gewone C#-code in de gastmodule, zonder hostaanroep. Sleep je een transform van andere content (een andere prop of een speler) naar `Target`, dan levert de eerste toewijzing een `WasmAccessDeniedException` op. Bij [Rechten](../permissions.md) lees je waarom schrijven scope `Self` vereist.

## Waarom je `originLocalPosition` bewaart

Zonder dit veld zou de animatie in de lokale ruimte rond `(0,0,0)` bewegen. Leg bij de eerste `Start` de beginpositie vast om het object te laten bewegen rond de plek waar je het in de editor hebt neergezet. `[WasmSerialized]` houdt het privéveld in de geserialiseerde toestand. Bij [Serialisatie](../serialization.md) lees je waarom privévelden dat attribuut nodig hebben.

## Zelf proberen

Stel `axis` in op `new Vector3(1f, 0f, 1f)` voor een diagonale beweging. Om het object te draaien, kun je de toewijzing aan `target.localPosition` vervangen door `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Voeg `[Range(0.1f, 5f)]` toe aan `frequencyHz` voor een schuifregelaar in de Inspector. Dat editorattribuut heeft tijdens het uitvoeren geen effect. Koppel `SetAmplitude(float)` aan een schuifregelaar in de UI om de beweging tijdens het spelen bij te stellen.
