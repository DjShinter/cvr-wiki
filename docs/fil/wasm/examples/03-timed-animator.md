---
title: "03: Animasyon ayon sa oras"
description: Script na nagpapagalaw ng Transform nang pabalik-balik sa isang axis na maaaring itakda, na may mga public na method para kontrolin ang galaw sa runtime.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Pinapagalaw ng script ang isang `Transform` nang pabalik-balik ayon sa sine wave na nakasentro sa panimulang posisyon. Sapat ang ganitong galaw para sa mga lumulutang na pickup, mga platform na salit-salit na umaangat at bumababa, at iba pang kahalintulad na galaw habang idle. Mga public na field ang amplitude, frequency at axis. Ang mga method na `Play`, `Stop`, `SetAmplitude` at `SetFrequency` ay may `[ExternallyVisible]`, kaya puwedeng i-bind ang mga ito sa mga button sa UI o sa mga trigger, o tawagin mula sa ibang script. Puwede lamang baguhin ng script ang posisyon ng target kung nasa loob ito ng content ng script (saklaw na `Self`).

## Pag-set up ng scene [#scene-setup]

Ikabit ang script na `TimedAnimator` sa isang GameObject at ilagay ang `CCKWasmProjectDescriptor` sa root ng content. Iwanang blangko ang field na `Target` para gamitin ang transform ng GameObject na may script, o i-assign dito ang Transform ng isang child ng root ng content.

## Code ng script [#code]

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

Iniimbak ng field na `cachedAxis` ang normalized na axis upang hindi na kailangang kuwentahin ang `sqrt` sa `axis.normalized` sa bawat frame. Public pa rin ang field na `axis` para mabago ito sa Inspector, pero sa susunod na tawag pa sa `Play()` magkakabisa ang pagbabago.

Ang source file ay `examples/03_TimedAnimator.cs`.

## Mga pahintulot [#permission-model]

| Tawag | May-ari | Saklaw |
| --- | --- | --- |
| `Transform.localPosition` (get) | Kahit sino | `Self` o ibang content |
| `Transform.localPosition` (set) | Kahit sino | `Self` lamang |
| `Time.time` | Kahit sino | Anuman |

Sa C# mismo ng guest tumatakbo ang `Mathf.Sin` at `Vector3.normalized`, kaya walang tawag sa host. Kapag nag-drag ng transform mula sa ibang content, gaya ng ibang prop o isang manlalaro, papunta sa `Target`, maglalabas ng `WasmAccessDeniedException` sa unang pagtatakda ng posisyon. Ipinaliliwanag sa [Mga Pahintulot at Pagkontrol ng Access](../permissions.md) kung bakit kailangan ang saklaw na `Self` para makapagsulat ng value.

## Pag-iimbak ng `originLocalPosition` [#why-store-originlocalposition]

Kung walang nakaimbak na panimulang posisyon, sa paligid ng `(0,0,0)` sa local space gagalaw ang object sa halip na sa paligid ng puwestong pinaglagyan dito sa editor. Kinukuha ng unang tawag sa `Start` ang panimulang posisyon para manatiling sentro ng galaw ang puwestong iyon. Pinananatili naman ng `[WasmSerialized]` ang private na field sa na-serialize na state. Ipinaliliwanag sa [Serialization](../serialization.md) kung bakit kailangan ng mga private na field ang attribute na ito.

## Mga pagsubok sa script [#things-to-try]

Itakda ang `axis` sa `new Vector3(1f, 0f, 1f)` para gumalaw nang pahilis. Para paikutin ang object, palitan ang pagsusulat sa `target.localPosition` ng `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Lagyan ng `[Range(0.1f, 5f)]` ang `frequencyHz` para magkaroon ng slider sa Inspector. Sa editor lamang may epekto ang attribute na ito. Para mabago ang galaw habang tumatakbo ang script, i-bind ang `SetAmplitude(float)` sa isang slider sa UI.
