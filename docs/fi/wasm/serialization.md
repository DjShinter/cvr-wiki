---
title: Serialisointi
description: "WASM-skriptin kenttiin välittyvät Inspector-arvot ChilloutVR:ssä: tuetut tyypit, objekti- ja resurssiviitteet, UnityEvent-kentät ja tallentumattomat arvot."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Unityn Inspectorissa skriptille asetetut arvot tallennetaan koonnissa, ja peli palauttaa ne skriptin kenttiin sisällön latautuessa ennen metodin `Awake` suoritusta. Serialisoinnin ainoa tehtävä on siirtää editorissa asetetut arvot peliin. Skriptin ajon aikana tekemät muutokset eivät tallennu, ja jokaisella latauskerralla lähtökohtana ovat Inspectorin arvot. Jos tietojen pitää säilyä käyntien välillä, maailmaskriptin on kirjoitettava ne [tiedostotallennuksella](file-storage.md).

## Serialisoitavat kentät [#which-fields-are-included]

| Kenttä | Serialisoidaanko? |
| --- | --- |
| Tuettua tyyppiä oleva `public`-instanssikenttä | Kyllä, ellei kentällä ole attribuuttia `[NonWasmSerialized]` tai `[System.NonSerialized]`. |
| `private`-, `protected`- tai `internal`-kenttä, jolla on attribuutti `[SerializeField]` | Kyllä, ja Unity näyttää kentän Inspectorissa. |
| `private`-kenttä, jolla on attribuutti `[WasmSerialized]` | Kyllä, mutta Unity ei näytä eikä tallenna kenttää, joten peliin siirtyy vain kentän arvo editorissa koontihetkellä. |
| `static`- ja `const`-kentät | Ei. |
| Ominaisuudet, myös automaattiset ominaisuudet | Ei. |
| `public readonly`-kenttä | Koonti epäonnistuu virheeseen `CS0192`. Lisää attribuutti `[NonWasmSerialized]` tai poista määre `readonly`. |

Käytä Inspectorissa muokattavalle yksityiselle kentälle attribuuttia `[SerializeField]` aivan kuten Unityssa tavallisesti. `[WasmSerialized]` on hyödyllinen vain editorissa lasketulle arvolle, esimerkiksi metodissa `OnBeforeSerialize`.

Serialisoinnin ulkopuolelle jäävä kenttä saa pelissä kentän alustimessa tai konstruktorissa määritetyn arvon, koska peli luo skriptin operaattorilla `new` ennen tallennettujen arvojen asettamista.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Tuetut tyypit [#supported-types]

| Ryhmä | Tyypit |
| --- | --- |
| C#:n arvot | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` ja mikä tahansa `enum`-tyyppi |
| Unityn arvot | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unityn objektit | `GameObject`, kaikki komponentit omat skriptit mukaan lukien sekä resurssit, kuten `Material`, `Mesh`, `Texture2D` tai `AudioClip` |
| Käyrät | `AnimationCurve`, `Gradient` |
| Tapahtumat | `UnityEvent` kääntyy ja sen kuuntelijat säilyvät Inspectorissa, mutta niitä ei kutsuta nykyisellä CCK:lla (katso [UnityEvent-kentät](#unityevent-fields)) |
| Omat tyypit | Luokat ja tietuerakenteet, jotka on merkitty attribuutilla `[Serializable]` ja määreellä `partial` (katso jäljempänä) |
| Kokoelmat | `T[]` ja `List<T>` kaikille edellä mainituille tyypeille |

Seuraavia tyyppejä ei tueta, ja niiden kentät ohitetaan ilman varoitusta: `decimal`, `Dictionary` ja muut kokoelmatyypit, taulukoita tai listoja sisältävät taulukot ja listat (`int[][]`, `List<int[]>`), omat geneeriset luokat sekä kentät, joiden tyyppinä on rajapinta. `UnityEvent<T>` ei käänny lainkaan.

## Omat luokat ja tietuerakenteet [#your-own-classes-and-structs]

Merkitse luokka tai tietuerakenne attribuutilla `[System.Serializable]` ja määreellä `partial`. Unity tarvitsee attribuutin `[Serializable]` näyttääkseen tyypin Inspectorissa. Koonti luo tyypin `partial`-osaan arvot tallentavan koodin. Myös luokalle annettu attribuutti `[WasmSerialized]` toimii koonnissa, mutta Unity ei silloin näytä eikä tallenna kenttää. Tietuerakenteelle kyseistä attribuuttia ei voi antaa lainkaan.

Tyypin jokaisen instanssikentän on itse täytettävä edellä kuvatut ehdot. Kentän on oltava julkinen ja tuettua tyyppiä tai merkitty attribuutilla `[SerializeField]`. Yhdenkin yksityisen apukentän, attribuutilla `[NonSerialized]` tai `[NonWasmSerialized]` merkityn kentän tai automaattisen ominaisuuden vuoksi koko tyyppi jää tuen ulkopuolelle. Kaikki sen tyyppiset kentät ohitetaan ilman varoitusta. Säilytä aputiedot skriptissä tai erillisessä tyypissä, jota ei serialisoida. Metodit sekä `static`- ja `const`-kentät eivät aiheuta ongelmia.

## Viittaukset objekteihin ja resursseihin [#references-to-objects-and-assets]

Viitekenttä sisältää kahvan pelissä olevaan objektiin (katso [Skriptien suoritus](architecture.md#object-references-are-handles)). Viitteen käyttömahdollisuudet riippuvat sen kohteesta.

| Kentän viittauksen kohde | Pelissä |
| --- | --- |
| Oman sisällön objekti tai komponentti | Toimiva viite, jonka kautta objektia voi lukea ja muuttaa. |
| Toinen oman sisällön skripti | Itse skriptiobjekti kenttineen ja metodeineen. |
| Resurssi, kuten materiaali, mesh, tekstuuri tai äänileike | Viite, jonka kautta resurssia voi lukea ja muuttaa. |
| Projektin prefab-resurssi | Käyttökelvoton. Kaikki viitteen tarkistavat kutsut epäonnistuvat, myös `Instantiate`. Viittaa sen sijaan skenessä tai propissa olevaan kopioon. |
| Oma ScriptableObject | Ei tuettu. Moduulissa ei ole kopiota resurssin luokasta tai tiedoista, joten säilytä jaetut tiedot skriptissä. |

Kentät, joiden tyyppi on `AnimationCurve` tai `Gradient`, saavat toimivan viitteen pelin omaan kopioon, joten `speedCurve.Evaluate(t)` kutsuu peliä. Tallenna tulokset välimuistiin, jos arvoja lasketaan usein.

## UnityEvent-kentät [#unityevent-fields]

Kenttä `public UnityEvent` kääntyy ja näyttää Inspectorissa tavallisen tapahtumaluettelon, mutta nykyinen CCK ei kytke luetteloon lisättyjä kuuntelijoita koonnissa. Kutsu `Invoke()` ei tee mitään kuuntelijoista riippumatta, eivätkä koonti tai peli varoita siitä. Kutsu tarvittavia metodeja suoraan skriptin koodista esimerkiksi kentän kautta, joka viittaa toiseen skriptiin.

Toiseen suuntaan kutsuminen onnistuu myös argumenttien kanssa, kun käyttöliittymän painike tai CVR Interactable kutsuu skriptiä. Tätä käsitellään sivulla [Skriptien kutsuminen Unity-tapahtumista](unity-events-rewiring.md).

## Koodin suoritus serialisoinnin yhteydessä [#running-code-around-serialization]

Serialisoinnin yhteydessä voi käyttää kahta tapahtumaa. `OnBeforeSerialize` suoritetaan Unity-editorissa koonnin aikana juuri ennen arvojen lukemista. Siinä voi laskea koottavaan sisältöön tallennettavia tietoja. `OnAfterDeserialize` suoritetaan pelissä heti arvojen asettamisen jälkeen ja ennen metodia `Awake`. Poikkeus metodissa `OnAfterDeserialize` pysäyttää koko moduulin, joten pidä metodi yksinkertaisena.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Inspectorin attribuutit [#inspector-attributes]

Moduuli tuntee seuraavat Unityn attribuutit, joten niitä voi käyttää kentissä: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]`. Luokissa voi käyttää attribuutteja `[RequireComponent]` ja `[DefaultExecutionOrder]` (jälkimmäinen kääntyy, mutta sillä ei ole vaikutusta, katso [Suoritusjärjestys](events.md#execution-order)). Muut Unityn attribuutit, kuten `[TextArea]`, `[Min]`, `[ContextMenu]` ja `[FormerlySerializedAs]`, kääntyvät Unityssa, mutta WASM-koonti epäonnistuu virheeseen `CS0246`. Rajaa ne ehdolla `#if !CVR_SCRIPTING_ENVIRONMENT` editoriin, jos niitä tarvitaan siellä (katso [WASM-skriptin kirjoittaminen](authoring.md#compile-defines)).

## Tallentamatta jäävät tiedot [#what-is-not-saved]

| Tieto | Mitä tapahtuu? |
| --- | --- |
| Skriptin ajon aikana tekemät muutokset | Katoavat, kun sisältö puretaan. Tallenna maailman tiedot [tiedostotallennuksella](file-storage.md). |
| Muiden peliasiakkaiden tila | Jokainen peliasiakas, myös myöhemmin liittyvän pelaajan asiakas, aloittaa Inspectorin arvoista. Lähetä tila [verkkorajapinnan](networking.md) kautta. |
| Alkuperäisen objektin kenttäarvot, kun objekti kopioidaan metodilla `Instantiate` | Kopion skriptit saavat koonnissa tallennetut Inspectorin arvot. Aseta kopion tarvitsemat arvot kutsun `Instantiate` jälkeen. |
| `static`-kentät | Yhteisiä yhden sisällön kaikille skripteille. Ne nollataan sisällön jokaisella latauskerralla. |
| Kentät, joiden tyyppiä ei tueta | Kentän alustimessa määritetty arvo. |

## Aiheesta lisää [#related]

[WASM-skriptin kirjoittaminen](authoring.md) kuvaa attribuuttien käyttöä skriptiä kirjoitettaessa, [Skriptin elinkaari](runtime-lifecycle.md) kertoo, milloin arvot asetetaan, ja [Tapahtumat](events.md) sisältää täydellisen tapahtumaluettelon.
