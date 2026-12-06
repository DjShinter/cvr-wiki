---
title: "03: Jaksollinen animaatio"
description: Skripti liikuttaa objektia edestakaisin valitulla akselilla, ja liikettä voi ohjata ajon aikana julkisilla metodeilla.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Skripti liikuttaa objektia muuttamalla sen `Transform`-komponentin sijaintia siniaallon mukaan lähtöpisteen molemmin puolin. Näin voi toteuttaa esimerkiksi leijuvia tartuttavia esineitä, ylös ja alas liikkuvia tasoja ja muuta vastaavaa liikettä, joka jatkuu itsestään. Liikkeen amplitudi, taajuus ja akseli määritellään julkisissa kentissä. Metodit `Play`, `Stop`, `SetAmplitude` ja `SetFrequency` on merkitty attribuutilla `[ExternallyVisible]`, joten ne voi kytkeä käyttöliittymän painikkeisiin tai laukaisimiin, ja niitä voi kutsua myös muista skripteistä. Sijaintia voi muuttaa vain, jos kohde kuuluu skriptin omaan sisältöön (käyttöalue `Self`).

## Skenen valmistelu [#scene-setup]

Liitä `TimedAnimator`-skripti yhteen GameObjectiin ja lisää sisällön juuriobjektiin `CCKWasmProjectDescriptor`. Jätä `Target`-kenttä tyhjäksi, jolloin skripti käyttää saman GameObjectin Transform-komponenttia, tai aseta kohteeksi sisällön juuriobjektin alla olevan lapsiobjektin Transform-komponentti.

## Koodi [#code]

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

Skripti tallentaa normalisoidun akselin kenttään `cachedAxis`, jotta neliöjuurilaskua `sqrt` ei tarvitse toistaa lausekkeessa `axis.normalized` joka ruudulla. Kenttä `axis` on julkinen, joten sen arvoa voi säätää Inspectorissa, mutta muutos tulee voimaan vasta seuraavalla `Play()`-kutsulla.

Esimerkin koodi on tiedostossa `examples/03_TimedAnimator.cs`.

## Käyttöoikeusmalli [#permission-model]

| Kutsu | Omistaja | Käyttöalue |
| --- | --- | --- |
| `Transform.localPosition` (luku) | Kuka tahansa | `Self` tai ulkopuolinen sisältö |
| `Transform.localPosition` (kirjoitus) | Kuka tahansa | Vain `Self` |
| `Time.time` | Kuka tahansa | Mikä tahansa |

`Mathf.Sin` ja `Vector3.normalized` ovat tavallista vierasmoduulissa suoritettavaa C#-koodia, joten niistä ei synny isäntäkutsua. Jos `Target`-kenttään vedetään skriptin oman sisällön ulkopuolinen Transform-komponentti, esimerkiksi toisesta propista tai pelaajasta, jo ensimmäinen yritys asettaa sijainti aiheuttaa poikkeuksen `WasmAccessDeniedException`. Sivulla [Käyttöoikeudet](../permissions.md) selitetään, miksi sijainnin asettaminen vaatii käyttöalueen `Self`.

## Lähtöpisteen tallennus kenttään `originLocalPosition` [#why-store-originlocalposition]

Ilman tallennettua lähtöpistettä objekti liikkuisi paikallisen koordinaatiston origon `(0,0,0)` ympärillä. Skripti säilyttää editorissa asetetun sijainnin lukemalla sen ensimmäisellä `Start`-kutsulla. Attribuutti `[WasmSerialized]` pitää yksityisen kentän mukana serialisoidussa tilassa. Sivulla [Serialisointi](../serialization.md) selitetään, miksi yksityinen kenttä tarvitsee attribuutin.

## Lisäkokeilut [#things-to-try]

Aseta kentän `axis` arvoksi `new Vector3(1f, 0f, 1f)`, jolloin objekti liikkuu vinottain. Kokeile myös objektin kiertämistä korvaamalla sijoitus ominaisuuteen `target.localPosition` lausekkeella `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Lisää attribuutti `[Range(0.1f, 5f)]` kenttään `frequencyHz`, jotta kentän arvon voi asettaa Inspectorissa liukusäätimellä. Attribuutti vaikuttaa vain editorissa. Säädä liikettä ajon aikana kytkemällä `SetAmplitude(float)` käyttöliittymän liukusäätimeen.
