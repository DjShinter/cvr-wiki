---
title: Tapahtumat
description: WasmBehaviour-komponentin tukemat Unityn, fysiikan, renderöinnin ja CVR:n tapahtumat, välittämättä jäävät tapahtumat sekä suoritusjärjestys.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

WasmBehaviour vastaanottaa tapahtuman, kun sillä on instanssimetodi, jonka nimi vastaa `UnityEvents`- tai `GameEvents`-luettelotyypin arvoa. Koonti etsii metodit reflektiolla ja skripti saa vain tapahtumat, joille olet määrittänyt metodin. Kuudelle Unity-tapahtumalle on tyhjät tyngät, joten niitä ei välitetä skriptille. CVR:n jälkivaiheen tapahtumat (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`) suoritetaan, kun kaikki Unityn ja CVR:n skriptit ovat saaneet vastaavan vaiheen valmiiksi.

## Tapahtumien tunnistus

Kun CCK kokoaa sisällön, `WasmBuildProcessor.ScanForUnityEvents` ja `ScanForGameEvents` käyvät läpi luettelotyypit `UnityEvents` ja `GameEvents` ja etsivät jokaista nimeä vastaavan metodin.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Katkelma on luokasta `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Tunnistus perustuu pelkkään nimeen, ja lähdekoodissa tämä on merkitty TODO-kohdaksi. Koonti löytää sekä julkiset että yksityiset metodit. Parametrityyppejä ei tarkisteta, joten oikein nimetty metodi voi saada ajon aikana vääräntyyppisiä argumentteja. Käytä alla annettuja allekirjoituksia sellaisinaan.

Tunnistettujen tapahtumien bittimaski tallennetaan kunkin komponentin kenttään `WasmBehaviourInfo.definedEvents`. Kenttään `WasmVMAnchor.definedGameEvents` kootaan kaikkien sisältöjuuren käyttäytymiskomponenttien `definedGameEvents`-maskien yhdiste. Kun virtuaalikone alustetaan, `WasmVM.InitializeEvents` tilaa vain yhdisteeseen kuuluvat `WasmGameEvents`-delegaatit. `WasmRuntimeBehaviour` lisää `BaseEventForwarder`-komponentit (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) vain niille Unity-tapahtumille, jotka käyttäytymiskomponentti toteuttaa. Käyttämättömät tapahtumat eivät kuormita ajoympäristöä.

## Unityn elinkaaritapahtumat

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

### Jälkivaiheen tapahtumat

| Tapahtuma | Allekirjoitus | Kuvaus |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Suoritetaan Unityn ja skenen kaikkien `Update`-kutsujen jälkeen. |
| `PostLateUpdate` | `void PostLateUpdate()` | Suoritetaan kaikkien `LateUpdate`-kutsujen, myös paikallisen Avatar IK:n ja Network IK:n, jälkeen. Tässä kannattaa lukea pelaajan lopullinen asento. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Suoritetaan kaikkien `FixedUpdate`-kutsujen jälkeen. |

Nämä CVR:n omat tapahtumat antavat WASM-skriptin toimia vaiheen lopuksi. Kun skenejä ladataan rinnalle, huomioi [suoritusjärjestys](#execution-order).

## Fysiikkatapahtumat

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

## Renderöintitapahtumat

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

## Hiiritapahtumat

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK tunnistaa nämä nimet, mutta pelin nykyinen koontiversio ei välitä tapahtumia millekään sisältötyypille työpöytätilassa eikä VR:ssä. Unity lähettää `OnMouse*`-viestit vain ne toteuttavalle komponentille. Pelin `WasmScripting.WasmRuntimeBehaviour` kokoonpanossa `Assembly-CSharp.dll` ei toteuta niitä, eikä niille ole tapahtumien välittäjää. Voit käsitellä napsautukset lukemalla arvot `CVRInput.InteractRight` ja `CVRInput.GripRight` ja tekemällä sädetestin näkymästä ([Esineiden skriptausopas](prop-scripting.md#raycasting-from-a-prop) näyttää miten). Voit myös käyttää `CVRInteractable`-komponenttia tai käyttöliittymän `Button`-komponenttia, joka kutsuu `[ExternallyVisible]`-metodia (katso [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md)).

## Animaatio-, ääni- ja Transform-tapahtumat

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Pelaajatapahtumat

Tapahtuma syntyy, kun kuka tahansa pelaaja kulkee laukaisualueen läpi tai törmää objektiin skriptin sisältöjuuren sisällä. Tapahtuma saa vain yhden argumentin, joten siitä ei selviä, mihin laukaisimeen tai törmäyttimeen pelaaja osui. Jos tarvitset tämän tiedon, käytä Unityn `OnTriggerEnter(Collider)`-metodia kyseisen laukaisimen GameObjectissa ja suodata siinä esiin pelaajan törmäytin.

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

## Esinetapahtumat

Esinetapahtumat välittävät sekä `Prop`-kahvan että Unityn `Collider`- tai `Collision`-argumentin. Näin voit erottaa, mistä laukaisualueesta on kyse, kun esine kulkee usean alueen läpi sisällössäsi.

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

## Portaalitapahtumat

| Tapahtuma | Allekirjoitus |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Verkkotapahtumat

| Tapahtuma | Allekirjoitus | Huomautukset |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Tapahtuma syntyy, kun pelipalvelimen tietopäivitys ilmoittaa omistajan vaihtuneen (`GSInfoHandler.OnGSInfoUpdate`). Välitys tapahtuu kutsulla `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Tapahtuma syntyy vain omistajan vaihtuessa, eikä `Networking.GetInstanceOwner()` palauta pelin nykyisessä koontiversiossa oikeaa pelaajaa. Skripti saa siis tietää omistajan vasta ensimmäisen vaihdon jälkeen. Jos haluat valita määräävän peliasiakkaan tai siirtää päätäntävallan toiselle, noudata [Verkkorajapinta](networking.md#authority-patterns)-sivun mallia, joka perustuu pienimpään verkkotunnisteeseen. |
| `OnInputReady` | `void OnInputReady()` | Tapahtuma syntyy joka syötepäivityksellä. Välitys tapahtuu kutsulla `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Ennen kutsua isäntä kopioi nykyisen `CVRInputStruct`-rakenteen vierasmoduulin muistiin. Peli lukee tapahtuman aikana `CVRInput.Set*`-kutsuilla asetetut korvaavat arvot takaisin vain maailman virtuaalikoneesta. Katso [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Tapahtuma syntyy vain maailman virtuaalikoneissa (`gameObject.scene.buildIndex == -1`). Välitys tapahtuu kutsulla `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, joka saa yhden argumentin. Muut kutsut saavat luettelon käyttäytymiskomponenteista. Vierasmoduuli välittää tapahtuman kaikille käyttäytymiskomponenteille, jotka määrittävät metodin. |

Tilaa `OnReceiveMessage` itse, sillä sitä ei tunnisteta nimen perusteella.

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

Isäntä välittää saapuvan viestidatan vierasmoduulin vientiin `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), ja sovite kutsuu yllä olevaa delegaattia. Katso lisää [Verkkorajapinta](networking.md)-sivulta.

## Erikseen estetyt tapahtumat

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` ja `OnApplicationPause(bool)` ovat tyhjiä tynkiä luokassa `WasmScripting.WasmBehaviour`, ehdon `#if !CVR_SCRIPTING_ENVIRONMENT` sisällä. Ne kääntyvät Unityssä, mutta niitä ei kutsuta ajon aikana. Käytä elinkaaren vaiheiden käsittelyyn metodeja `OnEnable`, `OnDisable` ja `OnDestroy`.

## Suoritusjärjestys

### `[DefaultExecutionOrder]`

Attribuutti ei muuta skriptiesi suoritusjärjestystä suhteessa Unityyn tai muihin CVR:n järjestelmiin. Isäntä välittää kunkin päivitysvaiheen ja koko virtuaalikoneen pelitapahtuman yhdellä kutsulla, joka saa kaikkien käytössä olevien käyttäytymiskomponenttien kahvat järjestämättömästä joukosta. Saman virtuaalikoneen komponenttien järjestyksen päättää vierasmoduulin ajoympäristö, joka ei sisälly viitelähteisiin. Jos yhden komponentin pitää toimia ennen toista, anna ensimmäisen kutsua toista suoraan.

### Jälkivaiheen tapahtumat ja rinnakkain ladatut skenet

Unity noudattaa suoritusjärjestystä skenekohtaisesti. Kun skenejä ladataan toistensa rinnalle, kukin skene suorittaa koko vaiheen ennen seuraavan aloittamista.

| Järjestys | Skene | Mitä suoritetaan |
| --- | --- | --- |
| 1 | Maailman skene (aktiivinen) | Ensin `FixedUpdate`, sitten `Update` ja lopuksi `LateUpdate` |
| 2 | Muiden pelaajien avatarien, esineiden ja portaalien skene (ladattu rinnalle) | Ensin `FixedUpdate`, sitten `Update` ja lopuksi `LateUpdate` |
| 3 | Paikallinen avatar ja `CVRFrameDriver` | `FixedUpdate` käynnistää `PostFixedUpdate`-tapahtuman kaikille tilaajille tilausjärjestyksessä, `Update` käynnistää `PostUpdate`-tapahtuman ja `LateUpdate` käynnistää `PostLateUpdate`-tapahtuman |

Lue pelaajan lopullinen asento `PostLateUpdate`-tapahtumassa, sillä vasta siinä vaiheessa sekä paikallinen Avatar IK että Network IK on sovellettu. Jälkivaiheen tapahtuma on sopiva paikka myös silloin, kun kirjoitat yhteistä tilaa, jonka toinen skene lukee seuraavalla ruudulla.

Useimmissa skripteissä tätä järjestystä ei tarvitse huomioida. Jos skriptisi riippuu siitä, lue myös [Unityn ohje suoritusjärjestyksestä](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Skriptin omat tapahtumat UnityEvent-kytkennöissä

Mikä tahansa `WasmBehaviour`-luokan julkinen metodi voi olla Unityn `UnityEvent`-tapahtuman pysyvän kutsun kohde, esimerkiksi `Button.onClick` tai `Slider.onValueChanged`. Koonti ohjaa pysyvän kutsun metodiin `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, joka kutsuu `scripting_call_trigger_script_event*`-vientiä. Katso tarkempi kuvaus sivulta [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md). Tuetut argumenttityypit ovat alla.

| Tyyppi | Kirjoitusmetodi | Laukaisin |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Pysyvä kutsu ilman argumenttia muuttuu muotoon `TriggerScriptEvent("Method")`.

## Lähteet

| Lähde | Sisältö |
| --- | --- |
| `UnityEvents` | `[Flags]`-luettelotyyppi, jonka pohjatyyppi on long. Siinä on 47 lippua, yksi bitti kutakin Unity-tapahtumaa kohti. |
| `GameEvents` | `[Flags]`-luettelotyyppi, jonka pohjatyyppi on long. Siinä on 22 lippua, yksi bitti kutakin CVR:n pelitapahtumaa kohti. |
| `ScriptEvent` | `int`-luettelotyyppi ilman lippuja. Sen arvot välitetään `scripting_call_event`-kutsulle. Unity-tapahtumien tunnisteet ovat 0:sta 49:ään ja pelitapahtumien 200:sta 221:een. |
| `WasmRuntimeBehaviour` | Unityn `MonoBehaviour`-takaisinkutsut, jotka välittävät tapahtumat virtuaalikoneelle. |
| `WasmVM` | `InitializeEvents`, tapahtumakohtaiset `Call*`-metodit sekä `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` ja `CallOnWorldPermissionsChanged`. |

Nimiavaruuden `WasmScripting.Proxies` luokat `*Forwarder` välittävät pelimoottorista yhdeksän Unity-tapahtumaa (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` lisää välittäjät tarpeen mukaan.

## Katso myös

[Ajonaikainen elinkaari](runtime-lifecycle.md) kertoo, mistä virtuaalikone etsii kunkin tapahtuman viennin. [Käyttöoikeudet](permissions.md) selittää, miksi sidontakutsu voi aiheuttaa poikkeuksen `WasmAccessDeniedException` missä tahansa tapahtumametodissa. Ohje käyttöliittymäelementtien kytkemiseen skriptin metodeihin on sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md). Tapahtumametodien kutsujen kustannuksista kertoo [Suorituskyky](performance.md).
