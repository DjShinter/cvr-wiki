---
title: "03: Animator na Nakabatay sa Oras"
description: Transform na umuusad at umuurong sa isang axis na puwede mong itakda, na may mga public na method para kontrolin ito sa runtime.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Pinapagalaw ng script na ito ang isang `Transform` pabalik-balik mula sa panimulang posisyon nito ayon sa sine wave. Puwede mo itong gamitin sa mga lumulutang na pickup, mga platform na umaangat at bumababa, at iba pang idle na galaw. Public na field ang amplitude, frequency at axis. Ang `Play`, `Stop`, `SetAmplitude` at `SetFrequency` ay mga method na may `[ExternallyVisible]`, kaya puwede mong i-bind ang mga ito sa mga button sa UI o sa mga trigger, o tawagin mula sa ibang script. Para mabago ang posisyon, dapat nasa loob ng sarili mong content ang target (saklaw na `Self`).

## Pag-set up ng scene

Ikabit ang script na `TimedAnimator` sa isang GameObject at ilagay ang `CCKWasmProjectDescriptor` sa root ng content. Puwede mong iwang blangko ang field na `Target` para gamitin ang sariling transform ng script, o i-assign dito ang Transform ng isang child ng root ng content mo.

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

Sa field na `cachedAxis` nakaimbak ang normalized na axis para maiwasan ang pagkukuwenta ng `sqrt` sa loob ng `axis.normalized` sa bawat frame. Public pa rin ang field na `axis` para mabago mo ito sa Inspector. Sa susunod na `Play()` pa gagamitin ang bagong value.

Nasa `examples/03_TimedAnimator.cs` ang source file.

## Mga pahintulot

| Tawag | May-ari | Saklaw |
| --- | --- | --- |
| `Transform.localPosition` (get) | Kahit sino | `Self` o ibang content |
| `Transform.localPosition` (set) | Kahit sino | `Self` lang |
| `Time.time` | Kahit sino | Anuman |

Tumatakbo ang `Mathf.Sin` at `Vector3.normalized` bilang C# sa guest at walang tawag sa host. Kung magda-drag ka ng transform mula sa ibang content (halimbawa, ibang prop o isang manlalaro) papunta sa `Target`, magti-throw ng `WasmAccessDeniedException` sa unang pag-assign ng posisyon. Nasa [Mga Pahintulot](../permissions.md) kung bakit kailangan ang saklaw na `Self` sa pagsusulat.

## Bakit sine-save ang `originLocalPosition`

Kung wala ito, sa palibot ng `(0,0,0)` sa local space gagalaw ang animator. Kinukuha ng unang `Start` ang panimulang posisyon para umusad at umurong ang object mula sa puwestong pinili mo sa editor. Pinapanatili ng `[WasmSerialized]` ang private na field sa na-serialize na state. Tingnan ang [Serialization](../serialization.md) para malaman kung bakit kailangan ito ng mga private na field.

## Mga puwedeng subukan

Itakda ang `axis` sa `new Vector3(1f, 0f, 1f)` para gumalaw nang pahilis, o palitan ang pagsusulat sa `target.localPosition` ng rotation gamit ang `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Lagyan ng `[Range(0.1f, 5f)]` ang `frequencyHz` para magkaroon ng slider sa Inspector. Attribute ito ng editor na walang epekto sa runtime. I-bind ang `SetAmplitude(float)` sa slider ng UI para mabago mo ang galaw habang tumatakbo ang script.
