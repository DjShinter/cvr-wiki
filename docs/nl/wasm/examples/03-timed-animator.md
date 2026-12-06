---
title: "03: Tijdgestuurde animatie"
description: Een Transform die langs een instelbare as heen en weer beweegt en tijdens het uitvoeren via openbare methoden aan te sturen is.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Dit script laat een `Transform` volgens een sinus heen en weer bewegen rond de beginpositie, een beweging die past bij zwevende pickupobjecten en deinende platforms. De amplitude, frequentie en bewegingsas zijn instelbaar via openbare velden. De methoden `Play`, `Stop`, `SetAmplitude` en `SetFrequency` hebben het attribuut `[ExternallyVisible]`, zodat UI-knoppen, triggers en andere scripts ze kunnen aanroepen. Het script kan de positie alleen wijzigen als het doelobject tot dezelfde content behoort als het script (scope `Self`).

## Scèneconfiguratie [#scene-setup]

Koppel het script `TimedAnimator` aan een GameObject en voeg een `CCKWasmProjectDescriptor` toe aan het hoofdobject van de content. Wijs in het veld `Target` een Transform onder dat hoofdobject aan of laat het veld leeg om standaard de Transform van het GameObject met het script te gebruiken.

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

Het veld `cachedAxis` bewaart de genormaliseerde as en bespaart zo de berekening van `sqrt` die `axis.normalized` anders elk frame zou uitvoeren. `axis` blijft openbaar en is daardoor in de Inspector aan te passen, maar een wijziging gaat pas in bij de volgende aanroep van `Play()`.

Bronbestand `examples/03_TimedAnimator.cs`.

## Rechtenmodel [#permission-model]

| Aanroep | Eigenaar | Scope |
| --- | --- | --- |
| `Transform.localPosition` (lezen) | Elke eigenaar | `Self` of externe content |
| `Transform.localPosition` (schrijven) | Elke eigenaar | Alleen `Self` |
| `Time.time` | Elke eigenaar | Elke scope |

`Mathf.Sin` en `Vector3.normalized` worden als gewone C#-code in de gastmodule uitgevoerd en roepen de host niet aan. Als `Target` naar een Transform in andere content verwijst, bijvoorbeeld die van een andere prop of een speler, leidt de eerste toewijzing aan de positie tot een `WasmAccessDeniedException`. [Rechten](../permissions.md) legt uit waarom schrijfbewerkingen de scope `Self` vereisen.

## De beginpositie in `originLocalPosition` [#why-store-originlocalposition]

Zonder dit veld zou het object in het lokale coördinatenstelsel rond `(0,0,0)` bewegen in plaats van rond de positie die het in de editor heeft gekregen. Het script legt de beginpositie bij de eerste aanroep van `Start` vast, zodat die het middelpunt van de beweging blijft. Dankzij `[WasmSerialized]` maakt het privéveld deel uit van de geserialiseerde toestand. [Serialisatie](../serialization.md) legt uit waarom privévelden dit attribuut nodig hebben.

## Mogelijke varianten [#things-to-try]

Stel `axis` in op `new Vector3(1f, 0f, 1f)` voor een diagonale beweging of vervang de toewijzing aan `target.localPosition` door `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` om het object te laten draaien. Voeg `[Range(0.1f, 5f)]` toe aan `frequencyHz` om in de Inspector een schuifregelaar te tonen. Het attribuut heeft alleen effect in de editor. Koppel `SetAmplitude(float)` aan een schuifregelaar in de UI om de beweging tijdens het spelen bij te stellen.
