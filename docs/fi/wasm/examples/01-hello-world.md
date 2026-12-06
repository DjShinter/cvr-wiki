---
title: "01. Hei maailma"
description: "Pieni WASM-skripti, joka kirjaa käynnistyksen ja lopetuksen lokiin metodeissa Start ja OnDestroy ja laskee ruudut Update-metodissa."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Varmista työkaluketjun toiminta kokoamalla tämä esimerkki ennen varsinaisen skriptin kirjoittamista. Skripti perii luokan `WasmBehaviour`, kirjoittaa lokiin metodilla `Debug.Log`, lukee arvon `Time.time` ja serialisoi yhden yksityisen `int`-kentän. Kaikki nämä toiminnot ovat käytettävissä sekä maailmojen että propien skripteissä.

## Skenen valmistelu [#scene-setup]

Lisää sisällön juuriobjektiin `CCKWasmProjectDescriptor`-komponentti ja juuriobjektin alle yksi GameObject. Liitä `HelloWorld`-skripti GameObjectiin tai lisää se projektikuvaajan `includedScripts`-luetteloon.

## Koodi [#code]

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

Esimerkin koodi on tiedostossa `examples/01_HelloWorld.cs`.

## Konsolin lokimerkinnät [#what-to-look-for]

Sisällön latauduttua konsolissa näkyy ensin `HelloWorld: script started.` ja sen jälkeen lokirivi aina `logEveryNFrames`-kentän määräämin ruutuvälein. Oletusarvolla 60 rivi tulee noin kerran sekunnissa, kun ruudunpäivitysnopeus on 60 ruutua sekunnissa. Poista toistuvat merkinnät käytöstä asettamalla kentän arvoksi `0` tai sitä pienempi luku. Kun instanssi vapautetaan esimerkiksi pelaajan teleportatessa muualle tai maailman poistuessa muistista, konsoliin tulee rivi `HelloWorld: script stopped.`

## Skriptin toiminta [#walkthrough]

Määritys `public int logEveryNFrames = 60;` luo julkisen kentän, joka serialisoidaan oletuksena ja jonka arvoa voi muuttaa Unityn Inspectorissa.

Määrityksessä `[WasmSerialized] private int frames;` kenttä on yksityinen, joten se serialisoidaan vain attribuutin ansiosta. Koonti tallentaa kentän arvon moduuliin, ja kun sisältö ladataan uudelleen, laskuri aloittaa tästä arvosta.

Pelin käsin kirjoitettu `Debug.Log`-sidonta (`DebugLinks`) lisää merkinnän CVR:n lokiin. Sidottu `Time.time`-ominaisuus on vain luettavissa, ja se palauttaa skenen lataamisesta kuluneen ajan sekunteina.

## Käyttöoikeusmalli [#permission-model]

`Debug.Log` toimii ilman käyttöoikeustarkistusta, ja `Time.time`-ominaisuuden tarkistus hyväksyy kaikki omistajat ja kohteet. Siksi `HelloWorld` toimii sekä maailmoissa että propeissa. Avatarien skriptituen nykytilanne kuvataan sivulla [Avatarin WASM-esimerkit](avatar/index.md).

## Esimerkin muokkaaminen [#things-to-try]

Kun skripti toimii, muuta `logEveryNFrames`-kentän arvoa Inspectorissa, kokoa sisältö uudelleen ja tarkista, että skripti käyttää uutta arvoa. Lisää halutessasi metodit `void OnEnable() => Debug.Log("Enabled");` ja `void OnDisable() => Debug.Log("Disabled");`, jotka kirjaavat lokiin, milloin komponentti otetaan käyttöön tai poistetaan käytöstä. Jos kenttään `logEveryNFrames` lisätään tämän jälkeen attribuutti `[NonWasmSerialized]`, Inspectorissa tehdyt muutokset eivät enää välity ajoympäristöön.

Muut skriptissä käytettävissä olevat Unity-tapahtumat luetellaan sivulla [Tapahtumat](../events.md). Attribuuttien säännöt kuvataan sivulla [Serialisointi](../serialization.md).
