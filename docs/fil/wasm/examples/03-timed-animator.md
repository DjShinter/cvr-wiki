---
title: "03: Animasyon ayon sa oras"
description: Transform na gumagalaw nang pabalik-balik sa axis na maaaring itakda, na may mga public na method para kontrolin ang galaw sa runtime.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Pinapagalaw ng script ang isang `Transform` ayon sa sine wave sa paligid ng panimulang posisyon nito. Magagamit ito para sa mga lumulutang na pickup, mga platform na umaangat at bumababa, at iba pang katulad na galaw habang idle. Mga field sa Inspector ang amplitude, frequency at axis. Ang `Play`, `Stop`, `SetAmplitude` at `SetFrequency` ay mga method na may `[ExternallyVisible]` na puwedeng tawagin mula sa mga button sa UI, isang `CVR Interactable` o ibang script. Gumagana ito sa world o prop.

## Pag-set up ng scene [#scene-setup]

1. Idagdag ang component na `TimedAnimator` sa isang GameObject sa world o prop.
2. Iwanang blangko ang `Target` para pagalawin ang mismong GameObject, o i-drag dito ang ibang transform na bahagi ng parehong world o prop.
3. Itakda ang `Axis`, `Amplitude` (metro) at `Frequency Hz`, at alisin ang check sa `Auto Start` kung button ang dapat magpasimula sa galaw.
4. Kung nais, ikonekta ang mga button sa `Play` at `Stop` sa kani-kanilang listahang On Click (), gaya sa [02: Counter para sa mga pag-click](02-click-counter.md).

## Code ng script [#code]

Tumatakbo ang script na ito sa world o prop.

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

Puwede ring i-download ang script bilang [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Dahil sa field na `cachedAxis`, hindi na kailangang i-normalize ang axis sa bawat frame. Public pa rin ang field na `axis` upang mai-adjust ito sa Inspector, pero sa susunod na `Play()` pa magkakabisa ang pagbabago.

## Pag-iimbak ng `originLocalPosition` [#why-store-originlocalposition]

Kung walang nakaimbak na panimulang posisyon, sa paligid ng `(0,0,0)` sa local space gagalaw nang pabalik-balik ang animator, sa halip na sa paligid ng posisyong itinakda para sa object sa editor. Sa pagkuha ng panimulang posisyon sa `Start`, napapanatili ang puwestong iyon. Ang ibig sabihin lamang ng `[WasmSerialized]` ay nase-save ang value ng field noong i-build ang content. Nagsisimula pa rin sa simula ang script sa bawat pag-load (nasa [Serialization](../serialization.md) ang mga tuntunin).

## Mga sinusuportahang uri ng content [#where-it-works]

Puwedeng basahin ang transform ng anumang object, pero sa mga object lamang na nasa sariling content puwedeng magsulat sa `localPosition`. Para sa script ng world, ito ang mga object sa scene ng world, at para sa script ng prop, ito ang mga object sa ilalim ng prop. Kapag nag-drag ng transform mula sa ibang content sa `Target`, gaya ng prop ng ibang manlalaro o isang avatar, maglalabas ng exception sa unang pagsusulat na nagsasabing hindi bahagi ng sariling content ang target, at lilitaw ang error sa log ng laro. Ang `Mathf.Sin` at mga kalkulasyon ng vector ay tumatakbo sa loob mismo ng script at gumagana sa lahat ng uri ng content, at gumagana ang `Time.time` sa mga world at prop. Sa avatar, naglalabas ng exception ang `Time.time` at mga tawag sa transform sa kasalukuyang build ng laro ([Mga Halimbawa para sa Context ng Avatar](avatar/index.md)).

May sariling kopya ng script na pinapatakbo ang bawat client, kaya hindi naka-sync ang galaw sa pagitan ng mga manlalaro. Nagsisimula ang sine wave sa bawat client kapag nag-load ang content doon, kaya posibleng makita ng dalawang manlalaro ang object sa magkaibang punto ng wave. Sa world, karaniwan ay ayos lang ito. Kung mahalaga ang pagsabay ng galaw, ibatay ang phase sa shared na value na ipinapadala gamit ang [Networking](../networking.md).

## Pagsubok sa script [#test-it]

Gamitin ang Build & Test sa builder ng CCK at tingnan ang paggalaw ng object. Kung may mga nakakonektang button, pindutin ang Stop upang ibalik ang object sa panimulang posisyon at ang Play upang magsimula ulit ang galaw.

## Mga karagdagang pagsubok [#things-to-try]

Itakda ang `axis` sa `new Vector3(1f, 0f, 1f)` para gumalaw nang pahilis, o palitan ang pagsusulat sa `target.localPosition` ng rotation gamit ang `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Kapag nilagyan ng `[Range(0.1f, 5f)]` ang `frequencyHz`, magkakaroon ng slider sa Inspector (sa editor lamang ito may epekto. Gumagana rin ang `[Header]` at `[Tooltip]`, pero nagiging sanhi ng pagkabigo ng build ang `[Min]` at `[TextArea]` sa kasalukuyang module ng CCK). Puwede ring i-bind ang `SetAmplitude(float)` sa slider sa UI upang mai-adjust ang galaw habang tumatakbo ang script.
