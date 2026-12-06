---
title: Unity-tapahtumien uudelleenkytkentä
description: CCK kytkee Unityn pysyvät tapahtumakuuntelijat koonnissa uudelleen, jotta käyttöliittymän painikkeet, kytkimet ja liukusäätimet voivat kutsua WASM-käyttäytymiskomponenttien metodeja.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Kun painike kytketään Inspectorissa skriptiin, Unityn `UnityEvent` tallentaa kytkennän pysyvänä kutsuna, johon serialisoidaan viite tiettyyn `Object`-tyyppiseen objektiin sekä kutsuttavan metodin nimi. Pysyviä kutsuja käyttävät esimerkiksi `Button.onClick`, `Slider.onValueChanged` ja CCK:n laukaisimet. Koska CCK korvaa koonnissa kaikki `WasmBehaviour`-komponentit, se päivittää myös niihin kohdistuvat pysyvät kutsut. Uusi kohde on korvaava `WasmRuntimeBehaviour`, jonka ennalta määritellyistä välitysmetodeista CCK valitsee kutsuun sopivan. Välitysmetodi kutsuu alkuperäistä metodia WASM-moduulissa nimen perusteella.

## Uudelleenkytkentätaulukko [#the-rewrite-map]

Koontikäsittelijä valitsee korvaavat metodit `WasmBuildProcessor.RewireMap`-sanakirjan perusteella.

| Alkuperäisen argumentin tyyppi (`m_Mode`) | Kirjoitusmetodi | Laukaisumetodi | Serialisoitu argumenttikenttä |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Kutsutilan ilmaiseva `m_Mode`-kenttä saa arvonsa Unityn `PersistentListenerMode`-luettelotyypistä.

| Arvo | Nimi | Toiminta |
| --- | --- | --- |
| 0 | EventDefined | Käyttää tapahtuman geneeristä argumenttityyppiä. Kutsu korvataan tyyppiä vastaavalla kirjoitus- ja laukaisumetodin parilla tai argumentin puuttuessa argumentittomalla `TriggerScriptEvent`-kutsulla. |
| 1 | Void | Ei argumenttia. Korvataan yhdellä `TriggerScriptEvent("MethodName")`-kutsulla. |
| 2 | Object | Korvataan kutsuilla `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Argumentin tallennus ja metodikutsu [#the-two-call-pattern]

Jos serialisoidussa kutsussa on argumentti, koontikäsittelijä jakaa kutsun kahdeksi peräkkäiseksi metodikutsuksi.

1. Kirjoitusmetodi `set__InternalEventXxxArg(value)` ottaa vastaan kiinteän tai tapahtuman antaman argumentin ja tallentaa sen ajonaikaiseen käyttäytymiskomponenttiin.
2. Laukaisumetodi `TriggerScriptEventXxx("MethodName")` välittää kutsun vierasmoduuliin, joka lukee tallennetun argumentin ja antaa sen kohdemetodille kutsun yhteydessä.

Kirjoitusmetodin kutsutila ilmaisee alkuperäisen argumentin tyypin yhdellä arvoista 2, 3, 4, 5 ja 6. Laukaisumetodin kutsutila on aina `5` (String), sillä sen argumentiksi serialisoidaan kohdemetodin nimi merkkijonona.

## Kiinteät ja tapahtuman antamat argumentit [#hardcoded-vs-event-defined-arguments]

Jos Inspectorissa annetaan kokonaislukuargumentin arvoksi esimerkiksi `42`, arvo tallentuu suoraan serialisoituun pysyvään kutsuun. Kiinteällä argumentilla `isHardcoded = true`, ja kirjoitusmetodi saa juuri sen arvon, joka kutsuun on tallennettu.

Tapahtuman antama argumentti määräytyy vasta, kun tapahtuma laukeaa. Esimerkiksi `Slider.onValueChanged(float)` välittää liukusäätimen senhetkisen arvon. Tällöin `isHardcoded = false`, joten koontikäsittelijä nollaa kirjoitusmetodin argumenttikentän ja ajoympäristö asettaa siihen tapahtuman antaman arvon.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Koontikäsittelijä asettaa kentän arvoksi jokaisessa uudelleenkytketyssä kutsussa `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, joka on isännän ajonaikaisen käyttäytymiskomponentin täydellinen tyyppinimi. Tämän nimen perusteella Unity löytää metodin ajon aikana reflektiolla, vaikka alkuperäistä MonoScript-resurssia ei enää ole.

## `[ExternallyVisible]`-attribuutin käyttövaatimus [#externallyvisible-is-required]

Attribuutti `WasmScripting.ExternallyVisibleAttribute` merkitsee metodin kutsuttavaksi WASM-moduulin ulkopuolelta. Versiosta Preview.11-WASM lähtien isäntä on voinut kutsua nimeltä vain `WasmScripting.ExternallyVisibleAttribute`-attribuutilla merkittyjä metodeja. Kutsun välittää `TriggerScriptEvent(methodName)`.

Kun metodi kytketään UnityEventin pysyvään kuuntelijaan, metodin on oltava `public` ja sillä on oltava attribuutti `[ExternallyVisible]`. Vaatimus koskee esimerkiksi tapahtumiin Button.onClick, Toggle.onValueChanged ja Slider.onValueChanged sekä animaatiotapahtumiin ja CVRInteractable-komponenttiin kytkettyjä metodeja.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Attribuuttia edellyttävät metodit [#what-needs-the-attribute]

Lisää attribuutti kaikkiin UnityEventin pysyvien kuuntelijoiden kohdemetodeihin, myös silloin, kun kutsussa ei ole argumenttia (`UnityEngine.UI.Button.onClick`). Merkitse attribuutilla myös kaikki muut metodit, joita isäntä kutsuu nimeltä, kuten `CVRInteractable`-komponentin kutsumat metodit, `TriggerScriptEvent`-metodin kautta välitettävien `CVRPointer`-tapahtumien käsittelijät ja animaatiotapahtumien takaisinkutsut.

### Ilman attribuuttia toimivat kutsut [#what-doesnt]

Unityn elinkaarimetodit (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` sekä `OnTrigger*`- ja `OnCollision*`-metodit) eivät tarvitse attribuuttia, sillä `WasmBuildProcessor.ScanForUnityEvents` löytää ne vertaamalla metodien nimiä luettelotyypin nimiin. Samalla periaatteella `ScanForGameEvents` löytää pelitapahtumien käsittelijät (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`).

Koontikäsittelijä tunnistaa myös metodin `OnInstanceOwnerChange`, mutta pelin nykyisessä buildissa `Networking.GetInstanceOwner()` ei palauta todellista pelaajaa. Älä siis perusta ohjausvastuuta instanssin omistajuuteen. Valitse tilasta vastaava pelaaja [verkkoliikenneohjeessa kuvatulla tavalla](networking.md#authority-patterns).

Delegaatilla tehty tapahtumatilaus (esimerkiksi `Networking.OnReceiveMessage += HandleMessage`) toimii ilman attribuuttia, koska isäntä kutsuu metodia delegaatin osoittimen kautta, jolloin kutsunvälittäjän ei tarvitse etsiä metodia nimeltä. Attribuuttia ei tarvita myöskään saman virtuaalikoneen käyttäytymiskomponenttien välisiin suoriin kutsuihin (`other.RunMethod()`), sillä ne ovat tavallisia C#-kutsuja, jotka pysyvät vierasmoduulin sisällä.

### Miksi painike ei kutsu metodia, vaikka kytkentä näkyy Inspectorissa? [#failure-mode]

Jos UnityEventin kohdemetodista puuttuu attribuutti, siitä ei tule virheilmoitusta editorissa eikä koonnissa. Koontikäsittelijä korvaa kuuntelijan silti kutsulla `TriggerScriptEvent("YourMethod")`, mutta CCK:n työkaluketjun luoma vierasmoduulin kutsunvälittäjä ei tunnista metodin nimeä. Siksi kytkentä näyttää Inspectorissa olevan kunnossa, vaikka painikkeen painaminen ei ajon aikana suorita metodia eikä aiheuta virheilmoitusta.

## Tuetut allekirjoitukset [#supported-signatures]

Vain metodit, jotka ottavat enintään yhden argumentin, voidaan kytkeä uudelleen.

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

Rajoitus tulee Unitysta, jossa pysyvän kutsun kohteeksi voi valita vain metodin, joka ottaa enintään yhden argumentin. Jos kohdemetodi tarvitsee useita argumentteja, kokoa tarvittavat tiedot yhdeksi argumentiksi ja välitä se tapahtumankäsittelijälle, joka kutsuu kohdemetodia.

## Uudelleenkytkentä koonnissa [#integration-in-the-build-flow]

Metodissa `WasmBuildProcessor.BuildScripts` tapahtumien uudelleenkytkentä on kolmivaiheisen käsittelyn viimeinen vaihe.

1. Koontikäsittelijä korvaa `WasmBehaviour`-komponentin `WasmRuntimeBehaviour`-komponentilla ja tallentaa tiedon siitä, mikä uusi instanssitunniste vastaa vanhaa.
2. `RemapWasmBehaviourReferences(...)` vaihtaa serialisoitujen objektiviitteiden kohteeksi uuden ajonaikaisen käyttäytymiskomponentin, jos viite osoitti vanhaan komponenttiin.
3. `RewireUnityEvents(...)` käy rekursiivisesti läpi jokaisen Component-tyyppisen objektin `SerializedProperty`-merkinnät ja etsii `PersistentCall`-tyyppiset kutsut, joiden kohteena on korvatun komponentin instanssitunniste. Metodi kirjoittaa löytämänsä kutsut uudelleen uudelleenkytkentätaulukon mukaan.

## Uudelleenkytkennän lokimerkinnät [#debug-logging]

Jokaisesta uudelleenkytkennästä jää koontilokiin merkintä. Tässä on esimerkki kahdesta peräkkäisestä kutsusta.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Jos pysyvä kutsu näyttää jääneen kytkemättä uudelleen, etsi kutsua vastaavat lokirivit Unityn Console-ikkunasta CCK-koonnin jälkeen.

## Kuuntelijoiden ja argumenttien rajoitukset [#what-to-avoid]

Dynaamiset `UnityEvent.AddListener(lambda)`-kuuntelijat eivät kuulu pysyviin kutsuihin, sillä ne ovat olemassa vain C#:n ajoympäristössä eikä WASM:n ajonaikaisessa käyttäytymiskomponentissa ole niille vastinetta. Määritä siksi pysyvät kutsut Inspectorissa tai toteuta tapahtumien välitys vierasmoduulissa. Käyttöliittymästä kutsuttavaa metodia ei voi kytkeä uudelleen, jos se ottaa useita argumentteja tai sen argumenttityyppiä ei voi serialisoida. Esimerkiksi itse määritelty tietuerakenne jää uudelleenkytkennän ulkopuolelle, koska taulukko kattaa vain viisi Unityn serialisoitavaa perustyyppiä sekä tyypin `Object`.

## Lähdekoodin tyypit [#source]

| Tyyppi | Tehtävä |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` ja sanakirja `RewireMap`, joka yhdistää kunkin kutsutilan sen kirjoitus- ja laukaisumetodin pariin. |
| `WasmRuntimeBehaviour` | Kirjoitusmetodit `_InternalEventXxxArg` ja välitysmetodit `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`, joihin uudelleenkytketyt kutsut osoittavat. |
| `WasmScripting.ExternallyVisibleAttribute` | Attribuutti, jonka perusteella vierasmoduulin kutsunvälittäjä tunnistaa kutsuttavat metodit. |

## Aiheesta lisää [#related]

[Tapahtumat-sivulla](events.md) luetellaan Unityn tapahtumat ja pelitapahtumat, joiden käsittelijät koontikäsittelijä etsii erillään pysyvien kutsujen uudelleenkytkennästä. [Ajonaikaisen elinkaaren ohjeessa](runtime-lifecycle.md) kuvataan `scripting_call_trigger_script_event*`-viennit, jotka vastaanottavat uudelleenkytketyt kutsut. Käyttäytymiskomponenttien metodien suositellut allekirjoitukset löytyvät [WASM-skriptin kirjoitusohjeesta](authoring.md).
