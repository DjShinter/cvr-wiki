---
title: "03: Jaksollinen animaatio"
description: Liikuta Transform-komponenttia edestakaisin valitulla akselilla ja ohjaa liikettä ajon aikana julkisilla metodeilla.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Tämä skripti liikuttaa `Transform`-komponenttia siniaallon mukaan lähtöaseman molemmin puolin. Voit käyttää sitä leijuviin tartuttaviin esineisiin, ylös ja alas liikkuviin tasoihin ja muuhun jatkuvaan liikkeeseen. Amplitudi, taajuus ja akseli ovat julkisia kenttiä. Metodit `Play`, `Stop`, `SetAmplitude` ja `SetFrequency` on merkitty attribuutilla `[ExternallyVisible]`, joten voit kytkeä ne käyttöliittymän painikkeisiin tai laukaisimiin tai kutsua niitä muista skripteistä. Sijaintia voi muuttaa vain omassa sisällössä (käyttöalue `Self`).

## Skenen valmistelu

Liitä `TimedAnimator`-skripti yhteen GameObjectiin ja lisää `CCKWasmProjectDescriptor` sisältöjuureen. Jätä `Target`-kenttä tyhjäksi, jos haluat liikuttaa skriptin omaa Transform-komponenttia, tai kytke siihen sisältöjuuren alla olevan lapsiobjektin Transform.

## Koodi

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

Kenttään `cachedAxis` tallennetaan normalisoitu akseli. Näin `sqrt`-laskua ei tarvitse toistaa joka ruudulla lausekkeessa `axis.normalized`. `axis` on julkinen kenttä, joten voit säätää sitä Inspectorissa, mutta muutos tulee voimaan vasta seuraavalla `Play()`-kutsulla.

Lähdetiedosto on `examples/03_TimedAnimator.cs`.

## Käyttöoikeusmalli

| Kutsu | Omistaja | Käyttöalue |
| --- | --- | --- |
| `Transform.localPosition` (luku) | Kuka tahansa | `Self` tai ulkopuolinen sisältö |
| `Transform.localPosition` (kirjoitus) | Kuka tahansa | Vain `Self` |
| `Time.time` | Kuka tahansa | Mikä tahansa |

`Mathf.Sin` ja `Vector3.normalized` suoritetaan vierasmoduulin C#-koodissa ilman isäntäkutsua. Jos vedät toiseen sisältöön kuuluvan Transform-komponentin (esimerkiksi toisesta esineestä tai pelaajasta) `Target`-kenttään, ensimmäinen kirjoitus aiheuttaa poikkeuksen `WasmAccessDeniedException`. [Käyttöoikeudet](../permissions.md) kertoo, miksi kirjoittaminen vaatii käyttöalueen `Self`.

## Miksi `originLocalPosition` tallennetaan

Kenttä säilyttää editorissa valitsemasi lähtöaseman. Ilman sitä liike tapahtuisi paikallisen koordinaatiston pisteen `(0,0,0)` ympärillä. Lähtöasema luetaan ensimmäisellä `Start`-kutsulla, ja `[WasmSerialized]` säilyttää yksityisen kentän serialisoidussa tilassa. Katso sivulta [Serialisointi](../serialization.md), miksi yksityiset kentät tarvitsevat attribuutin.

## Kokeile itse

Jos haluat liikkua vinottain, aseta kentän `axis` arvoksi `new Vector3(1f, 0f, 1f)`. Jos haluat kiertää objektia, korvaa kirjoitus ominaisuuteen `target.localPosition` lausekkeella `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Lisää attribuutti `[Range(0.1f, 5f)]` kenttään `frequencyHz`, niin saat Inspectoriin liukusäätimen. Attribuutti vaikuttaa vain editorissa. Kytke `SetAmplitude(float)` käyttöliittymän liukusäätimeen, jos haluat säätää liikettä ajon aikana.
