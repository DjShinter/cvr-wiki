---
title: "01: Hei maailma"
description: "Pieni WASM-skripti, joka kirjoittaa lokiin metodeissa Start ja OnDestroy ja laskee ruutuja metodissa Update."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Kokoa tämä skripti ensin, jotta näet, toimiiko työkaluketjusi. Skripti perii luokan `WasmBehaviour`, kirjoittaa lokiin metodilla `Debug.Log`, lukee arvon `Time.time` ja serialisoi yhden yksityisen `int`-kentän. Näihin toimintoihin riittävät sekä maailman että esineen skriptin käyttöoikeudet.

## Skenen valmistelu

Tarvitset yhden GameObjectin sisältöjuuren alle ja `CCKWasmProjectDescriptor`-komponentin itse sisältöjuureen. Liitä `HelloWorld`-skripti GameObjectiin tai lisää se projektikuvaajan `includedScripts`-luetteloon.

## Koodi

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

Lähdetiedosto on `examples/01_HelloWorld.cs`.

## Mitä konsolissa näkyy

Kun sisältö latautuu, konsoliin tulee rivi `HelloWorld: script started.` ja sen jälkeen uusi lokirivi aina `logEveryNFrames` ruudun välein. Oletusarvo 60 vastaa noin yhtä riviä sekunnissa, kun ruudunpäivitysnopeus on 60 kuvaa sekunnissa. Jos haluat poistaa toistuvat lokirivit käytöstä, aseta arvoksi `0` tai sitä pienempi luku. Kun instanssi vapautetaan, esimerkiksi kun teleporttaat pois tai maailman lataus puretaan, näet rivin `HelloWorld: script stopped.`

## Miten koodi toimii

`public int logEveryNFrames = 60;` on julkinen kenttä, joten se serialisoidaan oletuksena ja voit muuttaa sen arvoa Unityn Inspectorissa.

`[WasmSerialized] private int frames;` on yksityinen kenttä, joten sen serialisointiin tarvitaan attribuutti. Koonti tallentaa kentän arvon moduuliin, ja kun lataat sisällön uudelleen, laskuri alkaa siitä arvosta.

`Debug.Log` on pelin käsin kirjoitettu sidonta (`DebugLinks`), joka kirjoittaa CVR:n lokiin. `Time.time` on sidottu ominaisuus, jota voi vain lukea. Se palauttaa skenen lataamisesta kuluneen ajan sekunteina.

## Käyttöoikeusmalli

`Debug.Log` toimii ilman käyttöoikeustarkistusta, ja `Time.time` hyväksyy kaikki omistajat ja kohteet. Siksi `HelloWorld` toimii sekä maailmoissa että esineissä. Avatarien skriptien tämänhetkinen tilanne kuvataan sivulla [Avatarin konteksti](avatar/index.md).

## Kokeile itse

Kun skripti toimii, muuta `logEveryNFrames`-kentän arvoa Inspectorissa ja tarkista, että muutos näkyy seuraavassa koonnissa. Voit myös lisätä metodit `void OnEnable() => Debug.Log("Enabled");` ja `void OnDisable() => Debug.Log("Disabled");`, niin näet, milloin komponentti otetaan käyttöön tai poistetaan käytöstä. Jos merkitset sitten kentän `logEveryNFrames` attribuutilla `[NonWasmSerialized]`, Inspectorissa tekemäsi muutokset eivät enää välity ajoympäristöön.

[Tapahtumat](../events.md) luettelee muut Unity-tapahtumat, joita voit lisätä. [Serialisointi](../serialization.md) kertoo, miten attribuutit toimivat.
