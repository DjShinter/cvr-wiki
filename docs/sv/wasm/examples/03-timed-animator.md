---
title: "03: Tidsstyrd rörelse"
description: En transformkomponent som pendlar längs en valbar axel och som du kan styra vid körtid med publika metoder.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Skriptet flyttar en `Transform` fram och tillbaka kring startpositionen med en sinuskurva. Du kan använda det till svävande gripbara objekt, gungande plattformar och andra rörelser i viloläge. Amplitud, frekvens och axel anges i publika fält. Metoderna `Play`, `Stop`, `SetAmplitude` och `SetFrequency` är märkta med `[ExternallyVisible]` så att du kan koppla dem till knappar eller utlösare, eller anropa dem från andra skript. Du får ändra positionen om målet finns i ditt eget innehåll (åtkomstomfång `Self`).

## Förbered scenen

Lägg skriptet `TimedAnimator` på ett GameObject och en `CCKWasmProjectDescriptor` på innehållsroten. Lämna fältet `Target` tomt om skriptet ska använda sin egen transformkomponent. Annars anger du en Transform på ett barnobjekt till innehållsroten.

## Kod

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

Fältet `cachedAxis` sparar resultatet från `axis.normalized` så att skriptet slipper ett `sqrt`-anrop varje bildruta. `axis` är fortfarande ett publikt fält som du kan justera i Inspector. Ändringen börjar gälla nästa gång `Play()` anropas.

Källfilen är `examples/03_TimedAnimator.cs`.

## Behörighetsmodell

| Anrop | Ägare | Åtkomstomfång |
| --- | --- | --- |
| `Transform.localPosition` (läsning) | Alla | `Self` eller externt innehåll |
| `Transform.localPosition` (skrivning) | Alla | Endast `Self` |
| `Time.time` | Alla | Alla |

`Mathf.Sin` och `Vector3.normalized` är vanlig C#-kod som körs i modulen utan värdanrop. Om du drar en transformkomponent från annat innehåll, till exempel en annan prop eller en spelare, till `Target` kastas `WasmAccessDeniedException` vid första tilldelningen. [Behörigheter](../permissions.md) förklarar varför skrivning kräver åtkomstomfånget `Self`.

## Varför spara `originLocalPosition`?

Utan fältet skulle objektet pendla kring `(0,0,0)` i lokala koordinater. Spara startpositionen vid första anropet till `Start` så pendlar det kring den plats där du lade objektet i redigeraren. `[WasmSerialized]` ser till att det privata fältet ingår i det serialiserade tillståndet. [Serialisering](../serialization.md) beskriver varför privata fält behöver attributet.

## Saker att prova

Sätt `axis` till `new Vector3(1f, 0f, 1f)` för att flytta objektet diagonalt. Du kan också ersätta tilldelningen till `target.localPosition` med en rotation genom `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Lägg till `[Range(0.1f, 5f)]` på `frequencyHz` så får du ett reglage i Inspector. Attributet påverkar bara redigeraren. Koppla `SetAmplitude(float)` till ett reglage i gränssnittet för att justera rörelsen medan skriptet körs.
