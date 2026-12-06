---
title: WASM-skriptien C#-attribuutit
description: CVR:n attribuutit, jotka ohjaavat serialisointia ja UnityEvent-kutsuja, sekä Unityn attribuutit, jotka ajoympäristö sivuuttaa.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR lisää `WasmScripting`-nimiavaruuteen neljä attribuuttia. Attribuutit `[WasmSerialized]`, `[NonWasmSerialized]` ja `[ExternallyVisible]` määrittävät, mitä moduuliin serialisoidaan ja mitä metodeja isäntä voi kutsua nimeltä. Neljäs attribuutti, `[WasmRuntimeInitializeOnLoadMethod]`, on paikkamerkki. Unityn Inspector-attribuutit toimivat edelleen editorissa, mutta CVR:n ajoympäristö ei lue niitä. CCK 4.0.3-Preview.2-WASM ei muuttanut näiden attribuuttien toimintaa.

## CVR:n attribuutit [#cvr-attributes]

CCK:ssa attribuutit määritellään Assembly-CSharp.dll-kokoonpanon `WasmScripting`-nimiavaruudessa, ja pelin omassa `WasmScripting`-nimiavaruudessa on kutakin vastaava määrittely (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribuutti | Kohteet | Käyttötarkoitus |
| --- | --- | --- |
| `[WasmSerialized]` | kenttä, luokka | Ottaa yksityisen kentän mukaan serialisointiin. Luokkaan lisättynä sallii kyseistä luokkatyyppiä olevien kenttien serialisoinnin. |
| `[NonWasmSerialized]` | kenttä | Jättää julkisen kentän pois serialisoinnista. |
| `[ExternallyVisible]` | metodi | Sallii isännän kutsua metodia nimellä (UnityEvent-tapahtumat ja skriptitapahtumat). |
| `[WasmRuntimeInitializeOnLoadMethod]` | ei rajoitusta | Paikkamerkki. Määrittelyssä on TODO-merkintä, eikä mikään lue attribuuttia. |

### `[WasmSerialized]` [#wasmserialized]

Attribuutin määrittely on kohteessa `WasmScripting.allow`. Määrittelyn dokumentaatiokommentin mukaan serialisointi kattaa oletusarvoisesti C#:n perustyypit (`int`, `bool`, `string`, ...), Unity-objektit, taulukot sekä tyypit `IList` ja `IDictionary`. Jos kentän tyyppinä on itse määritelty luokka ilman attribuuttia `[WasmSerialized]`, serialisointi ohittaa koko kentän, jolloin Inspectorissa asetettu arvo ei päädy moduuliin.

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

Koonnin aikana serialisoinnista huolehtii `WasmScripting.Serialization.WasmSerializer`, joka kirjoittaa kunkin käyttäytymiskomponentin arvot sitä vastaavaan `WasmRuntimeBehaviour`-objektiin. Tarkempi kuvaus on sivulla [Serialisointi](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Myös tämän attribuutin määrittely on kohteessa `WasmScripting.allow`. Merkitse sillä julkinen kenttä, joka on tarkoitus jättää moduulin ulkopuolelle esimerkiksi siksi, että kentässä säilytetään virheenkorjaukseen tai vain editorissa tarvittavaa tilatietoa.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

Luokan `WasmScripting.ExternallyVisibleAttribute` määrittely rajaa attribuutin metodeihin merkinnällä `[AttributeUsage(AttributeTargets.Method)]`.

Lisää attribuutti jokaiseen metodiin, jota isäntä kutsuu nimeltä. Sitä tarvitsevat pysyvien UnityEvent-kuuntelijoiden kohdemetodit (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` ja animaatiotapahtumat) sekä kaikkien niiden skriptitapahtumien metodit, jotka isäntä laukaisee metodin nimen perusteella. Koontikäsittelijä kytkee kuuntelijan uudelleen, vaikka attribuutti puuttuisi. Ilman attribuuttia WASM-moduulin kutsunvälittäjä ei kuitenkaan löydä metodia nimeltä, joten kutsulla ei ole vaikutusta. Esimerkiksi painike näyttää Inspectorissa olevan kytketty oikein, mutta painallus ei käynnistä metodia.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Attribuuttia ei tarvita Unityn elinkaari- ja fysiikkametodeissa (`Start`, `Update`, `OnTriggerEnter`, ...) eikä CVR:n pelitapahtumien metodeissa (`OnPlayerJoined`, `OnPlayerLeft`, ...). Sitä ei myöskään tarvita, kun metodi liitetään esimerkiksi delegaattiin `Networking.OnReceiveMessage` tai kun itse kirjoitettu käyttäytymiskomponentti kutsuu toisen käyttäytymiskomponentin metodia suoraan. Lisätietoja on sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` sisältää vasta luokkamäärittelyn ja TODO-merkinnän puuttuvasta toteutuksesta. CCK ei lue attribuuttia koonnin aikana eikä peli ajon aikana, joten attribuutti ei käynnistä metodikutsua.

## Unityn attribuutit [#unity-attributes]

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

## Aiheesta lisää [#related]

Sivulla [Skriptien kirjoittaminen](../authoring.md) kuvataan, missä työvaiheessa attribuutteja käytetään, ja sivulla [Serialisointi](../serialization.md) kerrotaan, mitä tietoja serialisoidaan ja miten. Sivu [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md) selittää, miksi attribuuttia `[ExternallyVisible]` tarvitaan.
