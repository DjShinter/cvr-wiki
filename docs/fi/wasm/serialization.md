---
title: Serialisointi
description: "WasmBehaviour-kenttien arvojen siirto Inspectorista skriptille ja serialisoitavien kenttien valinta attribuuteilla."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serialisointi välittää skriptille Unityn Inspectorissa `WasmBehaviour`-komponentille asetetut alkuarvot. Koonti tallentaa arvot osaksi komponentin serialisoitua tilaa, jonka WASM-vierasmoduuli deserialisoi komponentin instanssia luotaessa. Oletuksena serialisoidaan julkiset kentät, joiden tyyppiä tuetaan. Sisällytä yksityiset kentät tai omat luokat attribuutilla `[WasmSerialized]` ja jätä julkinen kenttä serialisoinnin ulkopuolelle attribuutilla `[NonWasmSerialized]`.

## Oletuksena serialisoitavat kentät [#default-behavior]

Ilman attribuuttia serialisoidaan vain julkinen instanssikenttä, joka kuuluu `WasmBehaviour`-aliluokkaan tai johon päästään serialisoitavien luokkien ketjun kautta. Lisäksi kentän tyypin on oltava jokin alla kuvatuista. Tyypit on koottu `WasmSerializedAttribute`-attribuutin dokumentaatiokommentista.

| Ryhmä | Tyypit |
| --- | --- |
| C#:n perustyypit | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objektit | `UnityEngine.Object`-aliluokat (`GameObject`, `Component`, `ScriptableObject` ja resurssit) |
| Säiliötyypit | `T[]`, `IList<T>`, `IDictionary<K,V>`, kun `T`, `K` ja `V` ovat itse serialisoitavia |

Unityn tietuerakenteet, kuten `Vector3`, `Quaternion`, `Color` ja `Bounds`, serialisoidaan Unity-tyyppeinä, jos tyypillä on sidonta WASM-rajapinnassa. Vakiotietuerakenteille on tällaiset sidonnat.

## Attribuutit [#the-attributes]

Attribuutit määritellään `WasmScripting`-nimiavaruudessa nimillä `WasmScripting.WasmSerializedAttribute` ja `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` kentässä [#wasmserialized-on-a-field]

Merkitse kenttä tällä attribuutilla, jos kenttä pitää serialisoida, vaikka se ei ole julkinen.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` luokassa [#wasmserialized-on-a-class]

Merkitse oma luokka tällä attribuutilla, jotta sen kentät serialisoidaan. Vaatimus koskee omia, Unityn ulkopuolisia luokkia. Jos attribuutti puuttuu luokasta, serialisoija käsittelee viitteen ja ohittaa viitatun objektin kentät.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` julkisessa kentässä [#nonwasmserialized-on-a-public-field]

Merkitse tällä attribuutilla julkiset kentät, jotka sisältävät serialisoinnista pois jätettävää tilapäistä käyttöliittymä- tai virheenkorjaustietoa.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialisoinnin ajankohta [#when-serialization-happens]

1. Koonnissa `WasmBuildProcessor.BuildScripts` kutsuu metodia `WasmSerializer.SerializeBehaviour(component, eventContext)` kullekin skenen `WasmBehaviour`-komponentille. Metodi kokoaa Inspectorissa asetetun tilan `WasmSerializedObject`-objektiin, joka sisältää `references[]`-taulukon ja binäärilohkon. Koonti tallentaa objektin korvaavan komponentin `WasmRuntimeBehaviour.serializationData`-kenttään.
2. Ajonaikaisessa virtuaalikoneen alustuksessa `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` antaa kullekin käyttäytymiskomponentille WASM-kahvan. `MarshalSerializedObject(vmData)` kopioi serialisoidun binäärilohkon vierasmoduulin muistiin ja palauttaa osoittimen siihen. Kutsu `_deserializeInstance(handle, ptr)` pyytää vierasmoduulia palauttamaan kenttien tilan osoittimen avulla.

Serialisoitujen tietojen mukana siirtyy Unityn objektiviitteiden taulukko `references[]`, joten GameObject- ja Component-kentät viittaavat ajon aikana samoihin objekteihin kuin koonnissa.

## Serialisoinnissa pois jäävät tiedot [#what-does-not-survive-serialization]

| Tieto | Syy |
| --- | --- |
| Kentät, joiden tyyppi ei ole tuettujen luettelossa ja joilla ei ole attribuuttia `[WasmSerialized]` | Arvo on aina null deserialisoinnin jälkeen. |
| Metodien paikalliset muuttujat | Ne ovat olemassa vain ajon aikana. |
| Staattiset kentät | Ne kuuluvat vierasmoduulin globaaliin tilaan, joka on yhteinen käyttäytymiskomponenteille ja säilyy virtuaalikoneen uudelleenkäynnistykseen asti. |
| Delegaatit, funktio-osoittimet ja raa'at natiiviosoittimet | Niitä ei siirretä ajonaikaiseen moduuliin. |

## Unity-tapahtumien kutsut [#unityevents]

Unityn Inspectorissa esimerkiksi `Button.onClick`-tapahtumaan lisätty pysyvä kutsu ohjataan koonnissa kohteeseen `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Koonti vaihtaa vain kutsun kohteen, joten alkuperäinen serialisoitu tila (`m_Arguments` ja `m_Mode`) säilyy. Tarkempi kuvaus on sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Merkintärajapinta [#interface]

Tyypin osallistuminen serialisointiin tunnistetaan merkintärajapinnasta `IWasmSerialized`, joka tunnetaan nimillä `WasmScripting.IWasmSerialized` ja `IWasmSerialized`. Luokka `WasmBehaviour` toteuttaa rajapinnan implisiittisesti.

## Kenttien ja attribuuttien valinta [#practical-guidance]

| Tieto | Mitä tehdä |
| --- | --- |
| Inspectorissa näytettävä tieto | Käytä julkista kenttää. Arvo säilyy ja sitä on helppo muokata. |
| Yksityinen apukenttä, jonka arvon pitää säilyä pelikertojen välillä | Käytä attribuuttia `[WasmSerialized]`. |
| Välimuisti tai käyttöliittymän tila, jonka luot uudelleen metodissa `Start` tai `OnEnable` | Merkitse julkinen kenttä attribuutilla `[NonWasmSerialized]` tai jätä kenttä yksityiseksi ilman attribuuttia `[WasmSerialized]`. |
| Omat tietotyypit | Merkitse luokka attribuutilla `[WasmSerialized]`. Kenttiin pätevät tavalliset julkisuutta ja attribuutteja koskevat säännöt. |

## Aiheesta lisää [#related]

[WASM-skriptin kirjoittaminen](authoring.md) kertoo, missä työnkulun vaiheessa attribuutteja käytetään, ja [Ajonaikainen elinkaari](runtime-lifecycle.md) käy läpi, miten kutsuun `_deserializeInstance` päädytään. Tilan muokkaamiseen tallennuksen tai palautuksen yhteydessä voi käyttää sivulla [Tapahtumat](events.md) kuvattuja takaisinkutsuja `OnBeforeSerialize` ja `OnAfterDeserialize`.
