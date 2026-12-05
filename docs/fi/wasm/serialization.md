---
title: Serialisointi
description: "Mitkä WasmBehaviour-kentät saavat Inspectorissa asetetut arvonsa ajon aikana ja miten voit ottaa kenttiä mukaan tai jättää niitä pois attribuuteilla."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serialisointi välittää Unityn Inspectorissa `WasmBehaviour`-komponentille asettamasi arvot skriptille. Koonti tallentaa kenttien alkuarvot serialisoimalla tilan. Kun käyttäytymiskomponentista luodaan instanssi, tila deserialisoidaan WASM-vierasmoduulissa. Tuettuja tyyppejä käyttävät julkiset kentät serialisoidaan oletusarvoisesti. Lisää `[WasmSerialized]`, jos haluat mukaan yksityisiä kenttiä tai omia luokkia. Jätä julkinen kenttä pois attribuutilla `[NonWasmSerialized]`.

## Oletustoiminta

Ilman attribuuttia kenttä serialisoidaan vain, jos kaksi ehtoa täyttyy. Kentän on oltava `WasmBehaviour`-aliluokan tai serialisoitavista luokista koostuvan ketjun julkinen instanssikenttä. Lisäksi kentän tyypin on kuuluttava alla oleviin ryhmiin. Luettelo perustuu attribuutin `WasmSerializedAttribute` dokumentaatiokommenttiin.

| Ryhmä | Tyypit |
| --- | --- |
| C#:n perustyypit | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objektit | `UnityEngine.Object`-aliluokat (`GameObject`, `Component`, `ScriptableObject` ja resurssit) |
| Säiliötyypit | `T[]`, `IList<T>`, `IDictionary<K,V>`, kun `T`, `K` ja `V` ovat itse serialisoitavia |

Unityn tietuerakenteet (`Vector3`, `Quaternion`, `Color`, `Bounds` ja muut) käsitellään Unity-tyyppeinä, jos niillä on sidonta WASM-rajapinnassa. Tavallisimmilla tietuerakenteilla on tarvittavat sidonnat.

## Attribuutit

Molemmat attribuutit kuuluvat nimiavaruuteen `WasmScripting`. Niiden täydet nimet ovat `WasmScripting.WasmSerializedAttribute` ja `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` kentässä

Lisää attribuutti kenttään, kun haluat serialisoida kentän, joka ei ole julkinen.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` luokassa

Jos haluat serialisoida oman luokkasi kentät, lisää attribuutti itse luokkaan. Ilman attribuuttia serialisoija käsittelee viitteen mutta ohittaa luokan kentät.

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

### `[NonWasmSerialized]` julkisessa kentässä

Jätä tällä attribuutilla tilapäinen käyttöliittymän tai virheenkorjauksen tila serialisoinnin ulkopuolelle.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialisoinnin ajankohta

1. Koonnin aikana `WasmBuildProcessor.BuildScripts` kutsuu metodia `WasmSerializer.SerializeBehaviour(component, eventContext)` jokaiselle skenen `WasmBehaviour`-komponentille. Metodi tallentaa Inspectorissa asetetun tilan `WasmSerializedObject`-objektiksi, joka koostuu `references[]`-taulukosta ja binäärilohkosta. Objekti tallennetaan korvaavan komponentin kenttään `WasmRuntimeBehaviour.serializationData`.
2. Kun virtuaalikone alustetaan ajon aikana, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` antaa jokaiselle käyttäytymiskomponentille WASM-kahvan. `MarshalSerializedObject(vmData)` kopioi serialisoidun binäärilohkon vierasmoduulin muistiin ja palauttaa osoittimen. `_deserializeInstance(handle, ptr)` pyytää vierasmoduulia palauttamaan kenttien tilan siitä.

Tietojen mukana kulkee myös `references[]`, joka on Unityn objektiviitteitä sisältävä taulukko. Sen ansiosta GameObject- ja Component-kentät viittaavat ajon aikana edelleen samoihin objekteihin, joihin ne viittasivat koonnissa.

## Mitä serialisointi ei säilytä

| Tieto | Syy |
| --- | --- |
| Kentät, joiden tyyppi ei ole tuettujen luettelossa ja joilla ei ole attribuuttia `[WasmSerialized]` | Arvo on aina null deserialisoinnin jälkeen. |
| Metodien paikalliset muuttujat | Ne ovat olemassa vain ajon aikana. |
| Staattiset kentät | Ne kuuluvat vierasmoduulin globaaliin tilaan, joka on yhteinen käyttäytymiskomponenteille ja säilyy virtuaalikoneen uudelleenkäynnistykseen asti. |
| Delegaatit, funktio-osoittimet ja raa'at natiiviosoittimet | Niitä ei siirretä ajonaikaiseen moduuliin. |

## UnityEvents

Kun lisäät Unityn Inspectorissa pysyvän kutsun esimerkiksi tapahtumaan `Button.onClick`, koonti ohjaa kutsun kohteeseen `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Alkuperäinen serialisoitu tila (`m_Arguments`/`m_Mode`) säilyy. Vain kutsun kohde vaihtuu. Katso tarkemmin [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Rajapinta

Serialisoija tunnistaa serialisointiin osallistuvat tyypit merkintärajapinnasta `IWasmSerialized` (sekä `WasmScripting.IWasmSerialized` että `IWasmSerialized`). `WasmBehaviour` toteuttaa sen implisiittisesti.

## Käytännön ohjeet

| Tieto | Mitä tehdä |
| --- | --- |
| Inspectorissa näytettävä tieto | Käytä julkista kenttää. Arvo säilyy ja sitä on helppo muokata. |
| Yksityinen apukenttä, jonka arvon pitää säilyä pelikertojen välillä | Käytä attribuuttia `[WasmSerialized]`. |
| Välimuisti tai käyttöliittymän tila, jonka luot uudelleen metodissa `Start` tai `OnEnable` | Merkitse julkinen kenttä attribuutilla `[NonWasmSerialized]` tai jätä kenttä yksityiseksi ilman attribuuttia `[WasmSerialized]`. |
| Omat tietotyypit | Merkitse luokka attribuutilla `[WasmSerialized]`. Kenttiin pätevät tavalliset julkisuutta ja attribuutteja koskevat säännöt. |

## Katso myös

[WASM-skriptin kirjoittaminen](authoring.md) kertoo, missä vaiheessa käytät näitä attribuutteja. [Ajonaikainen elinkaari](runtime-lifecycle.md) käy läpi, miten kutsuun `_deserializeInstance` päädytään. Jos sinun pitää muuttaa tilaa tallennuksen tai palautuksen yhteydessä, katso [Tapahtumat-sivulta](events.md), miten `OnBeforeSerialize` ja `OnAfterDeserialize` toimivat.
