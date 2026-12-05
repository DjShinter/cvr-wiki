---
title: Käytettävissä olevat attribuutit
description: CVR:n WASM-skriptien C#-attribuutit serialisointiin ja UnityEvent-kutsuihin sekä Unityn attribuutit, jotka ajoympäristö sivuuttaa.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR lisää `WasmScripting`-nimiavaruuteen neljä omaa attribuuttia. Ne ovat `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` ja paikkamerkiksi jätetty `[WasmRuntimeInitializeOnLoadMethod]`. Kolmella ensimmäisellä päätät, mitä moduuliin serialisoidaan ja mitä metodeja isäntä voi kutsua nimellä. Unityn Inspector-attribuutit toimivat edelleen editorissa. CVR:n ajoympäristö sivuuttaa ne. Toiminta pysyi samana versiossa CCK 4.0.3-Preview.2-WASM.

## CVR:n attribuutit

CCK määrittelee attribuutit `WasmScripting`-nimiavaruudessa (Assembly-CSharp.dll). Pelin omassa `WasmScripting`-nimiavaruudessa on samat määrittelyt (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribuutti | Kohteet | Käyttötarkoitus |
| --- | --- | --- |
| `[WasmSerialized]` | kenttä, luokka | Ottaa yksityisen kentän mukaan serialisointiin. Luokkaan lisättynä sallii kyseistä luokkatyyppiä olevien kenttien serialisoinnin. |
| `[NonWasmSerialized]` | kenttä | Jättää julkisen kentän pois serialisoinnista. |
| `[ExternallyVisible]` | metodi | Sallii isännän kutsua metodia nimellä (UnityEvent-tapahtumat ja skriptitapahtumat). |
| `[WasmRuntimeInitializeOnLoadMethod]` | ei rajoitusta | Paikkamerkki. Määrittelyssä on TODO-merkintä, eikä mikään lue attribuuttia. |

### `[WasmSerialized]`

Attribuutti määritellään kohteessa `WasmScripting.allow`. Dokumentaatiokommentin mukaan C#:n perustyypit (`int`, `bool`, `string`, ...), Unity-objektit, taulukot, `IList` ja `IDictionary` serialisoidaan oletuksena. Jos kentän tyyppinä on oma luokka, jolta puuttuu `[WasmSerialized]`, koko kenttä ohitetaan. Inspectorissa asettamasi arvo jää silloin moduulin ulkopuolelle.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Serialisoija (`WasmScripting.Serialization.WasmSerializer`) kirjoittaa koonnin aikana kunkin käyttäytymiskomponentin arvot sen `WasmRuntimeBehaviour`-objektiin. Katso [Serialisointi](../serialization.md).

### `[NonWasmSerialized]`

Myös tämä attribuutti on kohteessa `WasmScripting.allow`. Lisää se julkiseen kenttään, jonka haluat jättää moduulin ulkopuolelle. Tällainen kenttä voi sisältää esimerkiksi virheenkorjaukseen tai pelkästään editorissa käytettävää tilatietoa.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Attribuutti määritellään luokassa `WasmScripting.ExternallyVisibleAttribute` muodossa `[AttributeUsage(AttributeTargets.Method)]`.

Lisää attribuutti jokaiseen metodiin, jota isäntä kutsuu nimellä. Näitä kutsuja tekevät pysyvät UnityEvent-kuuntelijat (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` ja animaatiotapahtumat) sekä kaikki skriptitapahtumat, jotka isäntä laukaisee metodin nimellä. Koonti kytkee kuuntelijan uudelleen joka tapauksessa. Jos attribuutti puuttuu, WASM-moduulin kutsunvälittäjä ei löydä metodia sen nimellä ja kutsu jää vaikutuksetta. Painike näyttää Inspectorissa olevan kytketty oikein, mutta painallus ei tee mitään.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Attribuuttia ei tarvita Unityn elinkaari- ja fysiikkametodeissa (`Start`, `Update`, `OnTriggerEnter`, ...), CVR:n pelitapahtumissa (`OnPlayerJoined`, `OnPlayerLeft`, ...), delegaattien tilauksissa, kuten `Networking.OnReceiveMessage`, eikä omien käyttäytymiskomponenttiesi välisissä suorissa kutsuissa. Katso [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` sisältää pelkän luokkamäärittelyn ja TODO-merkinnän toteutuksesta. CCK:n koonti ja peli sivuuttavat attribuutin, joten se ei koskaan laukaise kutsua.

## Unityn attribuutit

| Attribuutti | Vaikutus WASM-skriptissä |
| --- | --- |
| `[SerializeField]` | Näyttää yksityisen kentän Inspectorissa. Lisää myös `[WasmSerialized]`, jotta arvo päätyy moduuliin. Oletuksena serialisoidaan vain julkiset kentät. |
| `[Serializable]` | Mahdollistaa oman luokan muokkaamisen Inspectorissa. Käytä lisäksi attribuuttia `[WasmSerialized]`, jotta arvot serialisoidaan. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Vaikuttavat vain editorissa. Ne muuttavat Inspectorin näkymää, kun muokkaat `WasmBehaviour`-komponenttia. |
| `[ContextMenu]` | Suoritetaan vain editorissa. |
| `[DefaultExecutionOrder]` | Ei muuta virtuaalikoneen suoritusjärjestystä suhteessa Unityn tai CVR:n järjestelmiin. Isäntä lähettää kunkin `Update`-, `LateUpdate`- ja `FixedUpdate`-tapahtuman yhtenä kutsuna virtuaalikonetta kohti ja välittää siinä kaikkien aktiivisten käyttäytymiskomponenttien kahvat. Komponenttien mahdollinen keskinäinen järjestys määräytyy WASM-moduulin ajoympäristössä, jota viitelähdekoodi ei kata. Älä luota suoritusjärjestykseen. |
| `[RuntimeInitializeOnLoadMethod]` | WASM-ajoympäristö ei kutsu tällä Unityn attribuutilla merkittyjä metodeja. |
| `[DllImport]` | Ei toimi. Moduuli voi tuoda vain CVR:n linkittäjän määrittelemiä toimintoja. |
| `[Preserve]` | Ei vaikuta NativeAOT:n karsintaan. |

## Katso myös

[Skriptien kirjoittaminen](../authoring.md) näyttää, missä vaiheessa näitä attribuutteja käytetään. [Serialisointi](../serialization.md) kertoo, mitä serialisoidaan ja miten. [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md) selittää, miksi `[ExternallyVisible]` tarvitaan.
