---
title: "03: Jaksollinen animaatio"
description: Transform liikkuu edestakaisin valitulla akselilla, ja liikettä voi ohjata ajon aikana julkisilla metodeilla.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Skripti liikuttaa `Transform`-komponenttia siniaallon mukaan lähtösijainnin ympärillä. Sillä voi toteuttaa esimerkiksi leijuvia tartuttavia esineitä, ylös ja alas liikkuvia tasoja ja muuta vastaavaa jatkuvaa liikettä. Amplitudi, taajuus ja akseli ovat Inspectorin kenttiä. Metodit `Play`, `Stop`, `SetAmplitude` ja `SetFrequency` on merkitty attribuutilla `[ExternallyVisible]`, joten niitä voi kutsua käyttöliittymän painikkeista, `CVR Interactable` -komponentista tai muista skripteistä. Skripti toimii maailmoissa ja propeissa.

## Skenen valmistelu [#scene-setup]

1. Lisää `TimedAnimator`-komponentti maailman tai propin GameObjectiin.
2. Jätä `Target` tyhjäksi, jos liikutettava kohde on sama GameObject, tai vedä kenttään saman maailman tai propin toinen Transform.
3. Aseta `Axis`, `Amplitude` (metreinä) ja `Frequency Hz`. Poista valinta kohdasta `Auto Start`, jos liikkeen on tarkoitus käynnistyä painikkeesta.
4. Kytke halutessasi painikkeet metodeihin `Play` ja `Stop` niiden On Click () -luetteloissa kuten esimerkissä [02: Napsautuslaskuri](02-click-counter.md).

## Koodi [#code]

Skripti toimii maailmassa tai propissa.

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

Lataa skripti myös tiedostona [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Kentän `cachedAxis` ansiosta akselia ei tarvitse normalisoida joka ruudulla. `axis` säilyy julkisena kenttänä, jotta sen arvoa voi säätää Inspectorissa, mutta muutos tulee voimaan vasta seuraavalla `Play()`-kutsulla.

## Lähtösijainnin tallennus kenttään `originLocalPosition` [#why-store-originlocalposition]

Ilman tallennettua lähtösijaintia objekti liikkuisi edestakaisin paikallisen koordinaatiston origon `(0,0,0)` ympärillä editorissa asetetun sijainnin sijaan. Skripti säilyttää objektin sijoittelun lukemalla lähtösijainnin metodissa `Start`. Attribuutti `[WasmSerialized]` tarkoittaa vain sitä, että kentän koontihetken arvo tallentuu. Skripti aloittaa alusta jokaisella latauskerralla (säännöt kuvataan sivulla [Serialisointi](../serialization.md)).

## Käyttökohteet [#where-it-works]

Transformin tietoja voi lukea mistä tahansa objektista, mutta ominaisuutta `localPosition` voi muuttaa vain skriptin omaan sisältöön kuuluvissa objekteissa. Maailman skriptissä näitä ovat maailman skenen objektit, propin skriptissä propin alla olevat objektit. Jos kenttään `Target` vedetään toiseen sisältöön kuuluva Transform, esimerkiksi toisen pelaajan propista tai avatarista, ensimmäinen kirjoitus aiheuttaa poikkeuksen. Virhe näkyy pelin lokissa ja kertoo, ettei kohde kuulu skriptin omaan sisältöön. `Mathf.Sin` ja vektorilaskenta suoritetaan skriptissä ja toimivat kaikkialla. `Time.time` toimii maailmoissa ja propeissa. Avatarissa `Time.time` ja Transform-kutsut aiheuttavat poikkeuksen pelin nykyisessä buildissa ([Avatarin WASM-esimerkit](avatar/index.md)).

Jokainen peliasiakas suorittaa skriptin omaa kopiotaan, joten liike ei synkronoidu pelaajien välillä. Siniaalto alkaa kullakin peliasiakkaalla sisällön latautuessa, joten pelaajat voivat nähdä objektin siniaallon eri kohdissa. Maailmoissa tästä ei yleensä ole haittaa. Jos sillä on merkitystä, ohjaa siniaallon vaihetta [verkkorajapinnan](../networking.md) kautta lähetettävällä yhteisellä arvolla.

## Testaus [#test-it]

Valitse CCK:n koontityökalussa Build & Test ja seuraa objektin liikettä. Jos painikkeet on kytketty, palauta objekti lähtösijaintiin painamalla Stop ja käynnistä liike uudelleen painamalla Play.

## Esimerkin muokkaaminen [#things-to-try]

Aseta kentän `axis` arvoksi `new Vector3(1f, 0f, 1f)`, jolloin objekti liikkuu vinottain, tai vaihda kirjoitus ominaisuuteen `target.localPosition` kiertoa muuttavaan lausekkeeseen `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Lisää kenttään `frequencyHz` attribuutti `[Range(0.1f, 5f)]`, jolloin Inspectorissa näkyy liukusäädin (attribuutti vaikuttaa vain editorissa. Myös `[Header]` ja `[Tooltip]` toimivat, mutta `[Min]` ja `[TextArea]` aiheuttavat koontivirheen CCK:n nykyisessä moduulissa). Kytke `SetAmplitude(float)` käyttöliittymän liukusäätimeen, niin liikettä voi säätää ajon aikana.
