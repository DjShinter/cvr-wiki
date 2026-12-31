---
title: "01. Hei maailma"
description: "Pieni WASM-skripti, joka kirjoittaa lokiin Start-metodissa, laskee ruudut Update-metodissa ja kirjoittaa uudelleen lokiin OnDestroy-metodissa."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Kokoa ensin tämä skripti ja varmista, että kaikki toimii ennen varsinaisen skriptin kirjoittamista. Skripti kirjoittaa pelin lokiin rivin käynnistyessään, uuden rivin 60 ruudun välein ja viimeisen rivin, kun se tuhotaan. Skripti toimii maailmoissa ja propeissa.

## Skenen valmistelu [#scene-setup]

1. Luo maailmaan tai propiin tyhjä GameObject (propissa sijoita se sen objektin alle, jossa on `CVR Spawnable`).
2. Lisää siihen `HelloWorld`-komponentti.
3. Jätä `Log Every N Frames` -kentän arvoksi `60` tai muuta sitä.

## Koodi [#code]

Skripti toimii maailmassa tai propissa.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

Lataa skripti myös tiedostona [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Lokin sisältö [#what-you-should-see]

Kun sisältö latautuu, pelin lokissa näkyy `HelloWorld: script started.` ja sen jälkeen uusi rivi `logEveryNFrames`-kentän määräämin ruutuvälein, eli noin kerran sekunnissa ruudunpäivitysnopeuden ollessa 60 ruutua sekunnissa. Poista toistuva lokimerkintä käytöstä asettamalla kentän arvoksi `0` tai pienempi luku. Kun objekti tuhotaan esimerkiksi maailman poistuessa muistista tai propia poistettaessa, lokiin ilmestyy `HelloWorld: script stopped.`

## Testaus [#test-it]

Valitse CCK:n koontityökalussa maailman Build & Test, jolloin maailma latautuu paikalliseen ChilloutVR-peliasiakkaaseen. Pelin nykyisessä buildissa Build & Test ei tuo propeja maailmaan (ChilloutVR näyttää tekstin "Loading local test prop", mutta mitään ei ilmesty). Testaa skripti propissa lähettämällä prop ja tuomalla se maailmaan. Avaa sitten pelin loki sivun [Pelin lokit](/logs/) ohjeen mukaan ja etsi `HelloWorld`. WASM-lokiriveillä ei ole omaa tunnistetta, joten viestit alkavat skriptin nimellä.

Jos lokiin ei ilmesty mitään, tarkista, että käytössä on pelin skriptaushaara (public-scripting tai public-nightly). Etsi lokista sisällön latausajankohdan läheltä poikkeuksia.

## Skriptin toiminta [#walkthrough]

`public int logEveryNFrames = 60;` on julkinen kenttä. Inspectorissa asetettu arvo tallentuu koonnissa, ja skripti käynnistyy tällä arvolla.

`[WasmSerialized] private int frames;` on yksityinen kenttä, joten arvo tallentuu vain attribuutin ansiosta. Kenttä saa koontihetken arvon aina, kun sisältö latautuu. Istuntojen välillä ei säily mitään.

`Debug.Log` kirjoittaa pelin lokiin. `Time.time` on Unityn `Time.time`, eli pelin käynnistymisestä kulunut aika sekunteina. Sen arvo ei siis ole nolla sisällön latautuessa.

## Käyttökohteet [#where-it-works]

Sama skripti toimii sellaisenaan sekä maailmoissa että propeissa. Avatarissa `Debug.Log` toimii, mutta `Time.time` aiheuttaa poikkeuksen pelin nykyisessä buildissa, joten toistuvan lokirivin kirjoitus epäonnistuu. Sivulla [Avatarin WASM-esimerkit](avatar/index.md) kerrotaan syy.

## Esimerkin muokkaaminen [#things-to-try]

Muuta kentän `logEveryNFrames` arvoa Inspectorissa, kokoa sisältö uudelleen ja tarkista, että uusi arvo on käytössä. Lisää `void OnEnable() => Debug.Log("Enabled");` ja `void OnDisable() => Debug.Log("Disabled");` ja ota GameObject vuorotellen käyttöön ja pois käytöstä. Seuraa metodien suoritusta lokista. Jos kenttä `logEveryNFrames` merkitään attribuutilla `[NonWasmSerialized]`, Inspectorin arvo ei enää tallennu ja skripti käyttää koodissa määritettyä oletusarvoa.

Muut käytettävissä olevat Unity-tapahtumat luetellaan sivulla [Tapahtumat](../events.md) ja attribuuttien säännöt sivulla [Serialisointi](../serialization.md).
