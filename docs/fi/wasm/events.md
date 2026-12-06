---
title: Tapahtumat
description: WasmBehaviour-komponentin Unity-, fysiikka-, renderöinti- ja CVR-tapahtumat, niiden suoritusjärjestys sekä pelissä estetyt tapahtumat.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour vastaanottaa tapahtumia instanssimetodeilla, joiden nimet vastaavat `UnityEvents`- tai `GameEvents`-luettelotyypin arvoja. CCK etsii metodit koonnin aikana reflektiolla, ja skriptille välitetään vain tapahtumat, joille löytyy metodi. Kuudelle Unity-tapahtumalle on toteutettu pelkät tyngät, joten ne eivät laukea. CVR:n lisäämät jälkivaiheen tapahtumat (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`) laukeavat, kun kaikki Unityn ja CVR:n skriptit ovat suorittaneet vastaavan vaiheen loppuun.

## Tapahtumametodien tunnistus [#how-detection-works]

Koonnin aikana `WasmBuildProcessor.ScanForUnityEvents` ja `ScanForGameEvents` käyvät läpi luettelotyyppien `UnityEvents` ja `GameEvents` nimet ja etsivät kullekin nimelle vastaavan metodin.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Katkelma on `WasmBuildProcessor`-luokan metodeista `ScanForUnityEvents` ja `ScanForGameEvents`. Koonti tunnistaa sekä julkiset että yksityiset metodit pelkän nimen perusteella. Lähdekoodin TODO-merkintä koskee juuri tätä rajoitusta. Koska koonti ei tarkista parametrityyppejä, oikein nimetty metodi voi saada ajon aikana argumentteja, joiden tyypit eivät vastaa sen parametreja. Käytä alla lueteltuja allekirjoituksia sellaisinaan.

Kunkin käyttäytymiskomponentin tunnistetut tapahtumat tallennetaan bittimaskina kenttään `WasmBehaviourInfo.definedEvents`. Kenttään `WasmVMAnchor.definedGameEvents` kootaan puolestaan kaikkien sisällön juuriobjektin käyttäytymiskomponenttien `definedGameEvents`-maskien yhdiste. Virtuaalikoneen alustuksessa `WasmVM.InitializeEvents` tilaa vain yhdisteen osoittamat `WasmGameEvents`-delegaatit, ja `WasmRuntimeBehaviour` lisää `BaseEventForwarder`-komponentteja, kuten `OnAnimatorIKForwarder` ja `OnRenderImageForwarder`, vain niille Unity-tapahtumille, joiden metodit käyttäytymiskomponentti toteuttaa. Käyttämättömät tapahtumat eivät siten aiheuta työtä ajon aikana.

## Unityn elinkaaritapahtumat [#unity-lifecycle-events]

| Tapahtuma | Allekirjoitus | Huomautukset |
| --- | --- | --- |
| `Awake` | `void Awake()` | Ennen `Start`-metodia. |
| `Start` | `void Start()` | Kun serialisoitu tila on palautettu. |
| `Update` | `void Update()` | Joka ruudulla. |
| `LateUpdate` | `void LateUpdate()` | Animaatioiden jälkeen. |
| `FixedUpdate` | `void FixedUpdate()` | Fysiikka-askel. CVR:ssä `Time.fixedDeltaTime` määräytyy näytön virkistystaajuuden mukaan (30 hertsistä 144 hertsiin), joten taajuus vaihtelee, mutta aika-askel pysyy tasaisena. |
| `OnEnable` | `void OnEnable()` | Kun käyttäytymiskomponentti otetaan käyttöön. |
| `OnDisable` | `void OnDisable()` | Kun käyttäytymiskomponentti poistetaan käytöstä. |
| `OnDestroy` | `void OnDestroy()` | Ennen komponentin tuhoamista. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Ennen tilan tallennusta. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Tilan palauttamisen jälkeen. |

### Jälkivaiheen tapahtumat [#post-phase-events]

| Tapahtuma | Allekirjoitus | Kuvaus |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Suoritetaan Unityn ja skenen kaikkien `Update`-kutsujen jälkeen. |
| `PostLateUpdate` | `void PostLateUpdate()` | Suoritetaan kaikkien `LateUpdate`-kutsujen, myös paikallisen Avatar IK:n ja Network IK:n, jälkeen. Tässä kannattaa lukea pelaajan lopullinen asento. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Suoritetaan kaikkien `FixedUpdate`-kutsujen jälkeen. |

CVR:n jälkivaiheen tapahtumien avulla WASM-skripti voi toimia vaiheen kaikkien muiden kutsujen jälkeen. Rinnalle ladattuihin skeneihin liittyvä poikkeus kuvataan kohdassa [Suoritusjärjestys](#execution-order).

## Fysiikkatapahtumat [#physics-events]

| Tapahtuma | Allekirjoitus | Huomautukset |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D-laukaisin. `other` on alueelle saapuva törmäytin. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Joka ruudulla, kun törmäytin on alueella. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-versio. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Kiinteiden törmäyttimien 3D-kontakti. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D-versio. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller -komponentin törmäys. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Renderöintitapahtumat [#rendering-events]

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Hiiritapahtumat [#mouse-events]

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK tunnistaa hiiritapahtumien nimet, mutta pelin nykyinen build ei välitä niitä millekään sisältötyypille työpöytätilassa eikä VR:ssä. Unity lähettää `OnMouse*`-viestit vain komponentille, joka toteuttaa niitä vastaavat metodit. Pelin `WasmScripting.WasmRuntimeBehaviour`-luokka kokoonpanossa `Assembly-CSharp.dll` ei toteuta yhtäkään niistä, eikä tapahtumille ole välittäjää.

Käsittele napsautukset lukemalla arvot `CVRInput.InteractRight` ja `CVRInput.GripRight` ja tekemällä sädetesti pelaajan näkymästä. Sädetestin toteutus kuvataan [Propin skriptausoppaassa](prop-scripting.md#raycasting-from-a-prop). Toinen tapa on käyttää `CVRInteractable`-komponenttia tai käyttöliittymän `Button`-komponenttia, joka kutsuu `[ExternallyVisible]`-metodia. Kytkentä kuvataan sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Animaatio-, ääni- ja Transform-tapahtumat [#animation-audio-and-transform-events]

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Pelaajatapahtumat [#player-events]

Skripti saa laukaisu- ja törmäystapahtumat, kun kuka tahansa pelaaja liikkuu skriptin sisällön juuriobjektin alla olevalla laukaisualueella tai törmää siellä olevaan objektiin. Tapahtumametodin ainoa argumentti on pelaaja, joten kutsusta ei selviä, mistä laukaisualueesta tai törmäyttimestä oli kyse. Jos tieto tarvitaan, käytä Unityn `OnTriggerEnter(Collider)`-metodia laukaisualueen GameObjectissa ja rajaa käsittely siinä pelaajan törmäyttimeen.

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Propien tapahtumat [#prop-events]

Propien tapahtumat välittävät `Prop`-kahvan, ja laukaisu- tai törmäystapahtuma antaa lisäksi Unityn `Collider`- tai `Collision`-argumentin. Näin skripti pystyy erottamaan laukaisualueet toisistaan myös silloin, kun sama prop kulkee usean alueen kautta.

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portaalitapahtumat [#portal-events]

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Verkkotapahtumat [#networking-events]

| Tapahtuma | Allekirjoitus | Huomautukset |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Tapahtuma syntyy, kun pelipalvelimen tietopäivitys ilmoittaa omistajan vaihtuneen (`GSInfoHandler.OnGSInfoUpdate`). Välitys tapahtuu kutsulla `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Tapahtuma syntyy vain omistajan vaihtuessa, eikä `Networking.GetInstanceOwner()` palauta pelin nykyisessä koontiversiossa oikeaa pelaajaa. Skripti saa siis tietää omistajan vasta ensimmäisen vaihdon jälkeen. Jos haluat valita määräävän peliasiakkaan tai siirtää päätäntävallan toiselle, noudata [Verkkorajapinta](networking.md#authority-patterns)-sivun mallia, joka perustuu pienimpään verkkotunnisteeseen. |
| `OnInputReady` | `void OnInputReady()` | Tapahtuma syntyy joka syötepäivityksellä. Välitys tapahtuu kutsulla `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Ennen kutsua isäntä kopioi nykyisen `CVRInputStruct`-rakenteen vierasmoduulin muistiin. Peli lukee tapahtuman aikana `CVRInput.Set*`-kutsuilla asetetut korvaavat arvot takaisin vain maailman virtuaalikoneesta. Katso [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Tapahtuma syntyy vain maailman virtuaalikoneissa (`gameObject.scene.buildIndex == -1`). Välitys tapahtuu kutsulla `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, joka saa yhden argumentin. Muut kutsut saavat luettelon käyttäytymiskomponenteista. Vierasmoduuli välittää tapahtuman kaikille käyttäytymiskomponenteille, jotka määrittävät metodin. |

Tilaa `OnReceiveMessage` erikseen, sillä pelkkä samanniminen metodi ei riitä tapahtuman vastaanottamiseen.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

Isäntä välittää saapuvan viestin sisällön vierasmoduulin vientiin `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), minkä jälkeen sovite kutsuu esimerkissä tilattua delegaattia. Viestien käsittelystä kerrotaan tarkemmin sivulla [Verkkoliikenne](networking.md).

## Erikseen estetyt Unity-tapahtumat [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` ja `OnApplicationPause(bool)` ovat `WasmScripting.WasmBehaviour`-luokan tyhjiä tynkiä, jotka on rajattu esikääntäjän ehdolla `#if !CVR_SCRIPTING_ENVIRONMENT`. Metodit kääntyvät Unityssa, mutta peli ei kutsu niitä ajon aikana, joten niiden toteuttamisella ei ole vaikutusta. Käsittele elinkaaren vaiheet metodeilla `OnEnable`, `OnDisable` ja `OnDestroy`.

## Suoritusjärjestys [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Attribuutti ei vaikuta siihen, missä järjestyksessä skriptit suoritetaan suhteessa Unityyn tai CVR:n muihin järjestelmiin. Isäntä välittää jokaisen päivitysvaiheen ja koko virtuaalikonetta koskevan pelitapahtuman yhdellä kutsulla, johon se poimii kaikkien aktiivisten käyttäytymiskomponenttien kahvat järjestämättömästä joukosta. Saman virtuaalikoneen sisällä suoritusjärjestyksen määrää vierasmoduulin ajoympäristö, joka ei sisälly viitelähteisiin. Jos yhden komponentin toiminnon täytyy edeltää toista, kutsu toista toimintoa suoraan ensimmäisestä komponentista.

### Jälkivaiheen tapahtumat ja rinnalle ladatut skenet [#post-phase-events-and-additive-scenes]

Unity noudattaa suoritusjärjestystä skenekohtaisesti, joten rinnalle ladatuissa skeneissä kukin vaihe suoritetaan yhdessä skenessä loppuun ennen siirtymistä seuraavaan skeneen.

| Järjestys | Skene | Mitä suoritetaan |
| --- | --- | --- |
| 1 | Maailman skene (aktiivinen) | Ensin `FixedUpdate`, sitten `Update` ja lopuksi `LateUpdate` |
| 2 | Muiden pelaajien avatarien, esineiden ja portaalien skene (ladattu rinnalle) | Ensin `FixedUpdate`, sitten `Update` ja lopuksi `LateUpdate` |
| 3 | Paikallinen avatar ja `CVRFrameDriver` | `FixedUpdate` käynnistää `PostFixedUpdate`-tapahtuman kaikille tilaajille tilausjärjestyksessä, `Update` käynnistää `PostUpdate`-tapahtuman ja `LateUpdate` käynnistää `PostLateUpdate`-tapahtuman |

Lue pelaajan lopullinen asento `PostLateUpdate`-tapahtumassa, sillä vain siinä vaiheessa sekä paikallinen Avatar IK että Network IK ovat jo päivittäneet asennon. Käytä jälkivaiheen tapahtumaa myös, jos toisen skenen skriptit lukevat seuraavassa ruudussa jaettua tilaa, jota on tarkoitus päivittää.

Useimmissa skripteissä suoritusjärjestyksellä ei ole merkitystä. Jos toiminta riippuu järjestyksestä, lue tämän osion rinnalla [Unityn ohje suoritusjärjestyksestä](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Skriptin omat tapahtumat käyttöliittymän UnityEvent-kytkennöissä [#script-defined-events-reachable-from-unityevent-ui-bindings]

Mikä tahansa `WasmBehaviour`-luokan julkinen metodi voi olla Unityn `UnityEvent`-tapahtuman pysyvän kutsun kohde. Tällaisia tapahtumia ovat esimerkiksi `Button.onClick` ja `Slider.onValueChanged`. Koonti vaihtaa pysyvän kutsun kohteeksi metodin `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, joka kutsuu vientiä `scripting_call_trigger_script_event*`. Toiminta kuvataan tarkemmin sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md). Taulukossa luetellaan tuetut argumenttityypit.

| Tyyppi | Kirjoitusmetodi | Laukaisin |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Jos pysyvällä kutsulla ei ole argumenttia, koonti muuttaa sen muotoon `TriggerScriptEvent("Method")`.

## Lähteet [#source]

| Lähde | Sisältö |
| --- | --- |
| `UnityEvents` | `[Flags]`-luettelotyyppi, jonka pohjatyyppi on long. Siinä on 47 lippua, yksi bitti kutakin Unity-tapahtumaa kohti. |
| `GameEvents` | `[Flags]`-luettelotyyppi, jonka pohjatyyppi on long. Siinä on 22 lippua, yksi bitti kutakin CVR:n pelitapahtumaa kohti. |
| `ScriptEvent` | `int`-luettelotyyppi ilman lippuja. Sen arvot välitetään `scripting_call_event`-kutsulle. Unity-tapahtumien tunnisteet ovat 0:sta 49:ään ja pelitapahtumien 200:sta 221:een. |
| `WasmRuntimeBehaviour` | Unityn `MonoBehaviour`-takaisinkutsut, jotka välittävät tapahtumat virtuaalikoneelle. |
| `WasmVM` | `InitializeEvents`, tapahtumakohtaiset `Call*`-metodit sekä `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` ja `CallOnWorldPermissionsChanged`. |

Nimiavaruuden `WasmScripting.Proxies` luokat `*Forwarder` välittävät pelimoottorista yhdeksän Unity-tapahtumaa (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` liittää kunkin välittäjän vain tarvittaessa.

## Aiheesta lisää [#related]

Sivulta [Ajonaikainen elinkaari](runtime-lifecycle.md) käy ilmi, mistä virtuaalikone etsii kunkin tapahtuman viennin. Sivulla [Käyttöoikeudet](permissions.md) selitetään, miksi sidontakutsu voi aiheuttaa `WasmAccessDeniedException`-poikkeuksen missä tahansa tapahtumametodissa. Käyttöliittymäelementtien kytkentää skriptin metodeihin käsitellään sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) ja tapahtumametodien sisäisten kutsujen kustannuksia sivulla [Suorituskyky](performance.md).
