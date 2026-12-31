---
title: WASM-skriptien C#-attribuutit
description: "ChilloutVR:n WASM-skriptien C#-attribuutit: skriptiin välittyvät kentät, painikkeiden kutsuttavissa olevat metodit ja koonnin estävät attribuutit."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

WASM-skriptin attribuutit määräävät, mitkä Inspectorissa asetetut kenttien arvot välittyvät skriptiin pelissä ja mitä metodeja painike tai muu UnityEvent voi kutsua. CVR lisää attribuutit `[WasmSerialized]`, `[NonWasmSerialized]` ja `[ExternallyVisible]` nimiavaruuteen `WasmScripting`. Myös monet Unityn attribuutit toimivat, mutta muutama yleisesti käytetty attribuutti aiheuttaa koontivirheen.

## Skriptiin välittyvät kentät [#which-fields-reach-your-script]

CCK tallentaa Inspectorissa asetetut arvot koonnin aikana. Kenttien arvot ovat käytettävissä jo ennen `Awake`-metodin suoritusta. Seuraavat kentät tallentuvat:

| Kenttä | Tallentuu |
| --- | --- |
| `public` | Kyllä, ellei kentällä ole attribuuttia `[NonWasmSerialized]` tai `[NonSerialized]` |
| `private`, jolla on `[WasmSerialized]` tai `[SerializeField]` | Kyllä |
| Muu `private`-kenttä | Ei, kentän alkuarvona on oletusarvo |

| Kentän tyyppi | Tallentuu |
| --- | --- |
| Luvut, `bool`, luettelotyypit ja Unityn tietuerakenteet kuten `Vector3`, `Color` tai `LayerMask` | Kyllä |
| `string` | Kyllä |
| Viitteet Unity-objekteihin, kuten komponentteihin, GameObject-objekteihin, materiaaleihin, äänileikkeisiin ja muihin resursseihin | Kyllä |
| `UnityEvent` | Kyllä |
| Omat luokat, joilla on attribuutti `[WasmSerialized]` tai `[Serializable]` ja jotka on määritelty `partial`-luokiksi ilman tyyppiparametreja | Kyllä, kenttä kerrallaan, mutta vain jos luokan jokainen instanssikenttä tallentuu näiden sääntöjen mukaan. Jos yksikin kenttä jää tallentumatta (yksityinen kenttä ilman attribuuttia `[SerializeField]` tai `[WasmSerialized]`, kenttä, jolla on `[NonSerialized]` tai `[NonWasmSerialized]`, sanakirja tai automaattinen ominaisuus), kaikki kyseistä luokkatyyppiä olevat kentät ohitetaan ilman varoitusta |
| Edellä mainittujen tyyppien taulukot ja `List<T>`-listat | Kyllä |
| Sanakirjat, kentät, joiden tyyppinä on rajapinta kuten `IList<T>`, sekä luokat, joilla ei ole kumpaakaan attribuuttia | Ei |

Attribuutin `[WasmSerialized]` dokumentaatiokommentin mukaan `IList` ja `IDictionary` tallentuvat oletusarvoisesti. Nykyinen CCK tallentaa `List<T>`-kentän, mutta ohittaa kentät, joiden tyyppinä on rajapinta kuten `IList<T>`, sekä kaikki sanakirjat. Lisätietoja on sivulla [Serialisointi](../serialization.md).

## CVR:n attribuutit [#cvr-attributes]

| Attribuutti | Kohde | Vaikutus |
| --- | --- | --- |
| `[WasmSerialized]` | Kenttä tai luokka | Tallentaa yksityisen kentän arvon. Luokassa käytettynä mahdollistaa kyseistä luokkatyyppiä olevien kenttien tallentamisen |
| `[NonWasmSerialized]` | Kenttä | Jättää julkisen kentän tallentamatta |
| `[ExternallyVisible]` | Metodi | Sallii UnityEvent-tapahtuman, esimerkiksi painikkeen `onClick`-tapahtuman, kutsua metodia nimeltä |

### `[WasmSerialized]` luokassa [#wasmserialized-on-a-class]

Kentän tyyppinä käytettävällä omalla luokalla on oltava attribuutti `[WasmSerialized]` tai `[Serializable]`, ja luokka on määriteltävä `partial`-luokaksi, koska CCK lisää tallennuskoodin itse luokkaan. Ilman `partial`-määrettä CCK aiheuttaa koonnin aikana poikkeuksen `InvalidCastException` aina, kun kentällä on arvo. Unity puolestaan alustaa kaikki Inspectorissa näkyvät `[Serializable]`-kentät. Lisää `[Serializable]`, jos arvoja on tarkoitus muokata Inspectorissa, sillä Unity näyttää siellä vain `[Serializable]`-luokat.

Luokan jokaisen instanssikentän on tallennuttava edellä kuvattujen sääntöjen mukaan. Jo yksi yksityinen apukenttä, kenttä, jolla on `[NonSerialized]` tai `[NonWasmSerialized]`, tai automaattinen ominaisuus saa CCK:n ohittamaan kaikki kyseistä luokkatyyppiä olevat kentät ilman varoitusta, vaikka Unity näyttää edelleen `[Serializable]`-luokan Inspectorissa. Säilytä aputiedot sen sijaan käyttäytymiskomponentissa. Metodit sekä `static`- ja `const`-kentät ovat sallittuja (katso [Serialisointi](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Lisää attribuutti jokaiseen UnityEvent-tapahtuman kutsumaan metodiin. Näitä ovat `Button.onClick`-, `Toggle.onValueChanged`- ja `Slider.onValueChanged`-tapahtumien sekä muiden sisällön UnityEvent-tapahtumien pysyvien kuuntelijoiden kohdemetodit. CCK kytkee kuuntelijan koonnin aikana kutsumaan metodia nimeltä riippumatta siitä, onko metodilla attribuuttia. Peli löytää nimeltä kuitenkin vain attribuutilla merkityt metodit. Ilman attribuuttia painike näyttää Inspectorissa oikein kytketyltä, mutta painallus ei tee mitään eikä aiheuta virheilmoitusta. Metodin sallitut argumenttityypit luetellaan sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md).

Attribuuttia ei tarvita Unityn viesteissä (`Start`, `Update`, `OnTriggerEnter` ja muut), CVR:n tapahtumissa (`OnPlayerJoined`, `OnInputReady` ja muut), tilattavien delegaattien kuten `Networking.OnReceiveMessage` kohdalla eikä omien käyttäytymiskomponenttien välisissä metodikutsuissa.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

CCK:n Unityssa käytettävä rajapintaversio määrittelee attribuutin paikkamerkkinä. Mikään ei lue sitä, eikä WASM-buildin rajapinnassa ole koko attribuuttia. Sitä käyttävän skriptin koonti epäonnistuu virheellä CS0246.

## Unityn attribuutit [#unity-attributes]

| Attribuutti | Vaikutus WASM-skriptissä |
| --- | --- |
| `[SerializeField]` | Näyttää yksityisen kentän Inspectorissa ja tallentaa arvon kuten `[WasmSerialized]` |
| `[Serializable]` | Näyttää oman luokan Inspectorissa ja tallentaa sen, kun luokka on `partial` (katso edellä) |
| `[NonSerialized]` | Jättää julkisen kentän tallentamatta kuten `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Eivät estä koontia ja vaikuttavat vain Unity-editorissa. Julkinen kenttä, jolla on `[HideInInspector]`, tallentuu silti sillä arvolla, jonka Unity on säilyttänyt |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Ovat käytettävissä vain Unityssa, joten koonti epäonnistuu. Sijoita ne ehdon `#if !CVR_SCRIPTING_ENVIRONMENT` sisään esimerkin mukaisesti |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Puuttuvat WASM-buildista, joten koonti epäonnistuu. Niillä merkittyjä metodeja ei muutenkaan kutsuttaisi |
| `[DefaultExecutionOrder]` | Ei estä koontia, mutta ei vaikuta pelissä. Kaikilla käyttäytymiskomponenteilla on sama suoritusjärjestysarvo, eikä saman sisällön komponenttien keskinäistä suoritusjärjestystä ole määritelty |
| `[DllImport]` | Ei estä koontia, mutta pelissä ei ole ladattavaa natiivikoodia. Metodin kutsuminen aiheuttaa poikkeuksen `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Jos yhden käyttäytymiskomponentin on suoritettava koodinsa ennen toista, kutsu toista ensimmäisestä komponentista suoritusjärjestykseen luottamisen sijaan. Yhden komponentin `Update` voi kutsua toisen komponentin metodia.

## Aiheesta lisää [#related]

[Serialisointi](../serialization.md) kertoo, mitä tallennetaan ja milloin. [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md) selittää, miksi `[ExternallyVisible]` tarvitaan, ja [Skriptien kirjoittaminen](../authoring.md) kuvaa, missä työvaiheissa attribuutteja käytetään.
