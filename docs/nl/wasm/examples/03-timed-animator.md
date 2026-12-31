---
title: "03: Tijdgestuurde animatie"
description: Een Transform die langs een instelbare as heen en weer beweegt en tijdens het uitvoeren via openbare methoden aan te sturen is.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Dit script laat een `Transform` volgens een sinus heen en weer bewegen rond de beginpositie, bijvoorbeeld voor zwevende pickupobjecten, deinende platforms en vergelijkbare bewegingen in rust. De amplitude, frequentie en bewegingsas zijn velden in de Inspector. De methoden `Play`, `Stop`, `SetAmplitude` en `SetFrequency` hebben het attribuut `[ExternallyVisible]` en zijn aan te roepen vanuit UI-knoppen, een `CVR Interactable` of andere scripts. Het script werkt in een wereld of prop.

## Scèneconfiguratie [#scene-setup]

1. Voeg de component `TimedAnimator` toe aan een GameObject in de wereld of prop.
2. Laat `Target` leeg om dat GameObject te bewegen of sleep een andere Transform uit dezelfde wereld of prop naar het veld.
3. Stel `Axis`, `Amplitude` (meter) en `Frequency Hz` in. Schakel `Auto Start` uit als de beweging met een knop moet worden gestart.
4. Koppel eventueel knoppen via hun lijst On Click () aan `Play` en `Stop`, zoals bij [02: Klikteller](02-click-counter.md).

## Code [#code]

Dit script werkt in een wereld of prop.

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

Het script is ook te downloaden als [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Het veld `cachedAxis` bewaart de genormaliseerde bewegingsas, zodat die niet elk frame opnieuw hoeft te worden genormaliseerd. `axis` blijft een openbaar veld en is daardoor in de Inspector aan te passen. Een wijziging heeft pas effect bij de volgende aanroep van `Play()`.

## De beginpositie in `originLocalPosition` [#why-store-originlocalposition]

Zonder dit veld zou het object rond `(0,0,0)` in het lokale coördinatenstelsel bewegen in plaats van rond de positie die het in de editor heeft gekregen. Door de beginpositie in `Start` vast te leggen, blijft die positie behouden als middelpunt van de beweging. Het attribuut `[WasmSerialized]` zorgt er alleen voor dat de waarde van een veld tijdens de build wordt opgeslagen. Telkens wanneer de content wordt geladen, begint het script opnieuw ([Serialisatie](../serialization.md) beschrijft de regels).

## Beschikbaarheid [#where-it-works]

Een script kan de Transform van elk object uitlezen, maar mag `localPosition` alleen wijzigen bij objecten in de eigen content. Voor een wereldscript zijn dat de objecten in de wereldscène, voor een propscript de objecten onder de prop. Als `Target` verwijst naar een Transform in andere content, zoals een prop van een andere speler of een avatar, leidt de eerste schrijfbewerking tot een uitzondering die meldt dat het doelobject niet tot de eigen content behoort. De foutmelding verschijnt in het logbestand van het spel. `Mathf.Sin` en de vectorberekeningen worden binnen het script uitgevoerd en werken overal. `Time.time` werkt in werelden en props. Op een avatar leiden `Time.time` en de aanroepen van de Transform in de huidige build van het spel tot een uitzondering ([Voorbeelden voor avatars](avatar/index.md)).

Elke client voert een eigen kopie van het script uit, waardoor de beweging tussen spelers niet wordt gesynchroniseerd. De sinusbeweging begint voor elke speler zodra de content bij die speler is geladen. Twee spelers kunnen het object daardoor op verschillende punten van de sinus zien. In een wereld is dat doorgaans geen probleem. Als de beweging gelijk moet lopen, stuur de fase dan aan met een gedeelde waarde die via [Netwerkcommunicatie](../networking.md) wordt verzonden.

## Test [#test-it]

Gebruik Build & Test in de CCK-builder en controleer of het object beweegt. Als er knoppen zijn gekoppeld, druk dan op Stop om het object terug te zetten op de beginpositie en op Play om de beweging te hervatten.

## Mogelijke varianten [#things-to-try]

Stel `axis` in op `new Vector3(1f, 0f, 1f)` voor een diagonale beweging of vervang de toewijzing aan `target.localPosition` door een rotatie met `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Voeg `[Range(0.1f, 5f)]` toe aan `frequencyHz` om in de Inspector een schuifregelaar te tonen (dit heeft alleen effect in de editor. `[Header]` en `[Tooltip]` werken ook, maar met `[Min]` en `[TextArea]` mislukt de build in de huidige CCK-module). Koppel `SetAmplitude(float)` aan een schuifregelaar in de UI om de beweging tijdens het spelen bij te stellen.
