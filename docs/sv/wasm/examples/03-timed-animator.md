---
title: "03: Tidsstyrd rörelse"
description: En Transform-komponent som pendlar längs en valbar axel och vars rörelse kan styras vid körning med publika metoder.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Skriptet förskjuter positionen för en `Transform` fram och tillbaka kring startläget enligt en sinuskurva, vilket räcker för svävande gripbara objekt, gungande plattformar och liknande rörelser i viloläge. Amplitud, frekvens och rörelseaxel anges i publika fält, medan metoderna `Play`, `Stop`, `SetAmplitude` och `SetFrequency` har attributet `[ExternallyVisible]` så att de kan kopplas till knappar i gränssnittet eller till utlösare. Metoderna kan även anropas från andra skript. Positionen får bara ändras om målet finns i samma innehåll som skriptet (åtkomstomfång `Self`).

## Scenkonfiguration [#scene-setup]

Lägg skriptet `TimedAnimator` på ett GameObject och komponenten `CCKWasmProjectDescriptor` på innehållets rotobjekt. Lämna fältet `Target` tomt om skriptet ska använda sin egen Transform-komponent, eller välj en Transform-komponent på ett barnobjekt till innehållets rotobjekt.

## Kod [#code]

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

Fältet `cachedAxis` sparar resultatet från `axis.normalized` så att det interna anropet till `sqrt` inte behöver göras varje bildruta. Fältet `axis` är fortfarande publikt och kan justeras i Inspector, men ändringen börjar gälla först nästa gång `Play()` anropas.

Källfilen till exemplet är `examples/03_TimedAnimator.cs`.

## Behörighetsmodell [#permission-model]

| Anrop | Ägare | Åtkomstomfång |
| --- | --- | --- |
| `Transform.localPosition` (läsning) | Alla | `Self` eller externt innehåll |
| `Transform.localPosition` (skrivning) | Alla | Endast `Self` |
| `Time.time` | Alla | Alla |

`Mathf.Sin` och `Vector3.normalized` körs som vanlig C#-kod i modulen utan värdanrop. Om en Transform-komponent från annat innehåll, exempelvis en annan prop eller en spelare, dras till fältet `Target` kastas `WasmAccessDeniedException` vid den första tilldelningen. [Behörigheter](../permissions.md) förklarar varför det krävs åtkomstomfånget `Self` för att skriva ett värde.

## Startpositionen i `originLocalPosition` [#why-store-originlocalposition]

Utan fältet skulle objektet pendla kring `(0,0,0)` i lokala koordinater. När startpositionen sparas vid det första anropet till `Start` får pendlingen i stället sin mittpunkt där objektet placerades i redigeraren. Attributet `[WasmSerialized]` gör att det privata fältet ingår i det serialiserade tillståndet. [Serialisering](../serialization.md) förklarar varför privata fält behöver attributet.

## Anpassningar av skriptet [#things-to-try]

Objektet rör sig diagonalt om `axis` sätts till `new Vector3(1f, 0f, 1f)`. För att få objektet att rotera kan tilldelningen till `target.localPosition` ersättas med `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Attributet `[Range(0.1f, 5f)]` på `frequencyHz` ger ett reglage i Inspector och påverkar bara redigeraren. Rörelsen kan också justeras medan skriptet körs genom att koppla `SetAmplitude(float)` till ett reglage i gränssnittet.
