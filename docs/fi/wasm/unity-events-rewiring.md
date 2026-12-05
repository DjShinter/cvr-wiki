---
title: Unity-tapahtumien uudelleenkytkentä
description: Näin CCK muuttaa Unityn pysyvät tapahtumakuuntelijat koonnissa, jotta painikkeet, valintakytkimet ja liukusäätimet voivat kutsua WASM-käyttäytymiskomponenttien metodeja.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Kun kytket painikkeen skriptiin Inspectorissa, Unityn `UnityEvent` tallentaa kytkennän pysyvänä kutsuna eli serialisoituna tietona, joka viittaa tiettyyn `Object`-objektiin ja metodin nimeen. Samaa mekanismia käyttävät esimerkiksi `Button.onClick`, `Slider.onValueChanged` ja CCK:n laukaisimet. CCK korvaa jokaisen `WasmBehaviour`-komponentin koonnissa ja kirjoittaa samalla uudelleen siihen kohdistuvat pysyvät kutsut. Kutsun uudeksi kohteeksi tulee korvaava `WasmRuntimeBehaviour`. Alkuperäisen metodin tilalle tulee jokin ennalta määritellyistä välitysmetodeista, jotka kutsuvat WASM-moduulin metodia nimen perusteella.

## Uudelleenkytkentätaulukko

`WasmBuildProcessor.RewireMap` määrittää, miten kutsu kirjoitetaan uudelleen.

| Alkuperäisen argumentin tyyppi (`m_Mode`) | Kirjoitusmetodi | Laukaisumetodi | Serialisoitu argumenttikenttä |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Kentän `m_Mode` arvot tulevat Unityn `PersistentListenerMode`-luettelotyypistä.

| Arvo | Nimi | Toiminta |
| --- | --- | --- |
| 0 | EventDefined | Käyttää tapahtuman geneeristä argumenttityyppiä. Kutsu korvataan tyyppiä vastaavalla kirjoitus- ja laukaisumetodin parilla tai argumentin puuttuessa argumentittomalla `TriggerScriptEvent`-kutsulla. |
| 1 | Void | Ei argumenttia. Korvataan yhdellä `TriggerScriptEvent("MethodName")`-kutsulla. |
| 2 | Object | Korvataan kutsuilla `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Kaksi peräkkäistä kutsua

Kun kutsulla on argumentti, CCK:n koontikäsittelijä korvaa yhden serialisoidun kutsun kahdella peräkkäisellä kutsulla.

1. Kirjoitusmetodi `set__InternalEventXxxArg(value)` tallentaa kiinteän tai tapahtuman antaman argumentin ajonaikaiseen käyttäytymiskomponenttiin.
2. Laukaisumetodi `TriggerScriptEventXxx("MethodName")` välittää kutsun vierasmoduuliin. Vierasmoduuli lukee tallennetun argumentin ja kutsuu metodia.

Kirjoitusmetodin kutsutila (2, 3, 4, 5 tai 6) kertoo alkuperäisen argumentin tyypin. Laukaisumetodin kutsutila on aina `5` (String), koska sen serialisoitu argumentti on metodin nimi merkkijonona.

## Kiinteät ja tapahtuman antamat argumentit

Kiinteä argumentti tallennetaan osaksi serialisoitua pysyvää kutsua. Näin käy esimerkiksi, kun kirjoitat Inspectorissa kokonaislukutapahtuman arvoksi `42`. Tällöin `isHardcoded = true`, ja kirjoitusmetodi saa tallennetun arvon.

Tapahtuman antama argumentti saadaan kutsun yhteydessä ajon aikana. Esimerkiksi `Slider.onValueChanged(float)` välittää liukusäätimen senhetkisen arvon. Tällöin `isHardcoded = false`. Koonti nollaa kirjoitusmetodin argumenttikentän, ja ajoympäristö täyttää sen.

## `m_TargetAssemblyTypeName`

Jokaisessa uudelleen kirjoitetussa kutsussa tämän kentän arvoksi tulee `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, eli isäntäpuolen ajonaikaisen käyttäytymiskomponentin tyypin täydellinen nimi. Sen avulla Unity löytää metodin ajon aikana reflektiolla, vaikka alkuperäistä MonoScript-resurssia ei enää ole.

## `[ExternallyVisible]` on pakollinen

Attribuutti `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) merkitsee metodin kutsuttavaksi WASM-moduulin ulkopuolelta. Isäntä voi silloin kutsua metodia kutsulla `TriggerScriptEvent(methodName)`. Versiosta Preview.11-WASM lähtien isäntä on voinut kutsua metodia nimellä vain tämän attribuutin kautta.

Jokaisen metodin, jonka kytket UnityEventin pysyvään kuuntelijaan, täytyy siis olla `public` ja sisältää attribuutti `[ExternallyVisible]`. Tämä koskee esimerkiksi kytkentöjä kohteisiin Button.onClick, Toggle.onValueChanged, Slider.onValueChanged ja CVRInteractable sekä animaatiotapahtumia.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Attribuuttia tarvitsevat metodit

Lisää attribuutti jokaiseen metodiin, johon UnityEventin pysyvä kuuntelija viittaa, vaikka kuuntelijalla ei olisi argumentteja (`UnityEngine.UI.Button.onClick`). Lisää se myös jokaiseen metodiin, jota isäntä kutsuu nimellä. Tällaisia kutsuja ovat esimerkiksi `CVRInteractable`-metodikutsut, `TriggerScriptEvent`-metodin kautta välitetyt `CVRPointer`-tapahtumat ja animaatiotapahtumien takaisinkutsut.

### Metodit, joille attribuuttia ei tarvita

Unityn elinkaarimetodit (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` sekä `OnTrigger*`- ja `OnCollision*`-metodit) toimivat ilman attribuuttia, koska `WasmBuildProcessor.ScanForUnityEvents` tunnistaa ne luettelotyypin nimien perusteella. `ScanForGameEvents` tunnistaa samalla tavalla pelitapahtumat (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`). Myös `OnInstanceOwnerChange` tunnistetaan, mutta nykyisessä koontiversiossa `Networking.GetInstanceOwner()` ei palauta oikeaa pelaajaa. Katso toimiva tapa jakaa ohjausvastuu [Verkkoliikenne-sivulta](networking.md#authority-patterns).

Myös delegaatilla tehdyt tilaukset (esimerkiksi `Networking.OnReceiveMessage += HandleMessage`) toimivat ilman attribuuttia. Isäntä kutsuu metodia delegaatin osoittimen kautta, joten metodia ei tarvitse etsiä nimellä. Samassa virtuaalikoneessa olevien käyttäytymiskomponenttien väliset suorat kutsut (`other.RunMethod()`) ovat tavallisia C#-kutsuja ja pysyvät vierasmoduulin sisällä.

### Kun attribuutti puuttuu

Jos UnityEventin kohdemetodista puuttuu attribuutti, editori ja koonti eivät ilmoita virhettä. Uudelleenkytkentä korvaa silti kuuntelijan kutsulla `TriggerScriptEvent("YourMethod")`. CCK:n työkaluketjun luoma vierasmoduulin kutsunvälittäjä ei löydä metodia sillä nimellä, joten kutsu ei tee ajon aikana mitään eikä ilmoita virheestä. Painikkeen kytkentä näyttää Inspectorissa olevan kunnossa, mutta painike ei käynnistä koodiasi.

## Tuetut allekirjoitukset

Uudelleenkytkentä tukee metodeja, joilla on enintään yksi argumentti.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Unityn pysyvän kutsun kohteeksi voi asettaa vain metodin, jolla on enintään yksi argumentti. Jos haluat kutsua metodia usealla argumentilla, välitä tarvittavat tiedot yhtenä argumenttina tapahtumankäsittelijälle ja tee varsinainen kutsu siinä.

## Uudelleenkytkentä koonnissa

`WasmBuildProcessor.BuildScripts` tekee uudelleenkytkennän viimeisenä kolmesta vaiheesta.

1. Korvaa `WasmBehaviour` komponentilla `WasmRuntimeBehaviour` ja tallenna vanhan ja uuden instanssitunnisteen vastaavuus.
2. `RemapWasmBehaviourReferences(...)` ohjaa vanhaan käyttäytymiskomponenttiin osoittavat serialisoidut objektiviitteet uuteen ajonaikaiseen käyttäytymiskomponenttiin.
3. `RewireUnityEvents(...)` käy rekursiivisesti läpi jokaisen Component-tyyppisen komponentin `SerializedProperty`-merkinnät, joiden tyyppi on `PersistentCall`. Se etsii kutsut, joiden kohteena on korvatun komponentin instanssitunniste, ja kirjoittaa ne uudelleen yllä olevan taulukon mukaan.

## Virheenkorjaus lokin avulla

Koontikäsittelijä kirjaa jokaisen uudelleenkytkennän lokiin esimerkiksi seuraavasti.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Jos epäilet, että pysyvä kutsu jäi kytkemättä uudelleen, etsi sitä vastaavat lokirivit Unityn konsolista CCK-koonnin jälkeen.

## Mitä kannattaa välttää

Dynaamiset `UnityEvent.AddListener(lambda)`-kuuntelijat ovat olemassa vain C#:n ajoympäristössä. WASM:n ajonaikaisessa käyttäytymiskomponentissa niille ei ole vastinetta. Määritä siis pysyvät kutsut Inspectorissa tai toteuta tapahtumien välitys itse vierasmoduulissa. Käyttöliittymään kytkettyä metodia ei voi kytkeä uudelleen, jos sillä on useita argumentteja tai jos argumentin tyyppiä ei voi serialisoida. Esimerkiksi itse määritelty tietuerakenne ei käy. Taulukko kattaa vain viisi Unityn serialisoitavaa perustyyppiä sekä tyypin `Object`.

## Lähde

| Tyyppi | Tehtävä |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` ja sanakirja `RewireMap`, joka yhdistää kunkin kutsutilan sen kirjoitus- ja laukaisumetodin pariin. |
| `WasmRuntimeBehaviour` | Kirjoitusmetodit `_InternalEventXxxArg` ja välitysmetodit `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`, joihin uudelleenkytketyt kutsut osoittavat. |
| `WasmScripting.ExternallyVisibleAttribute` | Attribuutti, jonka perusteella vierasmoduulin kutsunvälittäjä tunnistaa kutsuttavat metodit. |

## Katso myös

[Tapahtumat](events.md) luettelee Unityn tapahtumat ja pelitapahtumat, jotka koontikäsittelijä tunnistaa pysyvistä kutsuista erillisellä mekanismilla. [Ajonaikainen elinkaari](runtime-lifecycle.md) kuvaa nämä kutsut vastaanottavat `scripting_call_trigger_script_event*`-viennit. [Skriptien kirjoittaminen](authoring.md) kertoo, millaisia metodien allekirjoituksia käyttäytymiskomponenteille suositellaan.
