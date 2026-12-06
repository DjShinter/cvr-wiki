---
title: "Tapahtumat"
description: "Unityn MonoBehaviour-tapahtumista ja CVR:n pelitapahtumista välitettävät Lua-takaisinkutsut."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Määritä tapahtuman käsittelyä varten tapahtuman niminen globaali funktio, jota peli kutsuu tapahtuman lauetessa. Pelitapahtumat koskevat pelaajia, avatareja, yhteyttä instanssiin, propeja ja VR-tilan vaihtoa. Toisen ryhmän muodostavat Unityn tapahtumat, jotka `CVRLuaClientBehaviour` välittää vain, kun komponentti on sekä aktiivinen että käytössä.

Tapahtumafunktioiden on oltava globaaleja, eikä toinen skripti voi kutsua niitä `CallGlobalFunction`-metodilla.

## Pelitapahtumat [#game]

### Pelaajatapahtumat [#player-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumentti [Pelaaja](player-api#player)) | Toinen pelaaja liittyy instanssiin. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumentti [Pelaaja](player-api#player)) | Toinen pelaaja poistuu instanssista. |

### Avatarien lataus ja poistaminen [#avatar-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Paikallisen pelaajan avatar on latautunut. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Paikallisen pelaajan ladattu avatar poistetaan pelistä. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Toisen pelaajan avatar on latautunut. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Toisen pelaajan ladattu avatar poistetaan pelistä. |

:::note[Tulossa public-nightly-haaraan]
Buildista 27128313 (2026-12-03) alkaen toisen pelaajan avatar pysyy epäaktiivisena niin kauan kuin peli odottaa avatarin käyttäjän ensimmäistä asentoa ja avatarin asetuksia. `OnRemotePlayerAvatarLoaded` laukeaa vasta odotuksen päätyttyä. Jos peli saa odotuksen aikana synkronoitavat parametrit kokonaisuudessaan, se vertaa saapunutta joukkoa avatarin parametrirakenteeseen ennen tapahtuman laukeamista ja ottaa parametrit käyttöön vain, jos joukko vastaa rakennetta. Tapahtumasta ei siis voi päätellä, ovatko parametrit synkronoituneet.
:::

### Instanssin yhteystapahtumat [#instances-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnInstanceConnected()` | Peliasiakas muodostaa yhteyden verkkoinstanssiin. |
| `OnInstanceDisconnected()` | Paikallinen pelaaja katkaisee yhteyden verkkoinstanssiin. |
| `OnInstanceConnectionLost()` | Yhteys verkkoinstanssiin katkeaa. |
| `OnInstanceConnectionRecovered()` | Katkennut yhteys instanssiin palautuu. |

### Propien tapahtumat [#spawnable-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumentit [Prop](spawnable-api#spawnable), [Pelaaja](player-api#player)) | Pelaaja tuo propin maailmaan. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumentit [Prop](spawnable-api#spawnable), [Pelaaja](player-api#player)) | Prop poistetaan maailmasta. |

### VR-tilan vaihdon tapahtumat [#vr-mode-switch-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Peli kutsuu funktiota XR-lataajien alustusta edeltävässä ruudussa, jolloin vaihto voi vielä epäonnistua. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Peli kutsuu funktiota XR-lataajien alustusta seuraavassa ruudussa, kun vaihto on onnistunut. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Peli kutsuu funktiota vaihdon epäonnistumista seuraavassa ruudussa. |

## Unityn tapahtumat [#unity]

Useimmat Unityn MonoBehaviour-tapahtumat välitetään Lua-skriptille. Määritä käsiteltäville tapahtumille seuraavissa taulukoissa annettujen nimien mukaiset funktiot.

### Yleiset tapahtumat [#general-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `Awake()` | Käytössä olevan skripti-instanssin latauksen aikana. |
| `Start()` | Samassa ruudussa, jossa skripti otetaan käyttöön, ennen ensimmäistä `Update`-kutsua. |
| `Update()` | Joka ruudussa, kun skripti on käytössä. |
| `FixedUpdate()` | Fysiikan laskentaa varten. |
| `LateUpdate()` | Joka ruudussa, kun skripti on käytössä. |
| `OnEnable()` | Kun objekti siirtyy tilaan, jossa se on sekä aktiivinen että käytössä. |
| `OnDisable()` | Kun skripti poistetaan käytöstä. |
| `OnDestroy()` | Kun skripti tuhotaan. |

:::note
ChilloutVR määrittää arvon `UnityEngine.Time.fixedDeltaTime` tavoitetaajuuden perusteella. OpenXR-tilassa tavoite on VR-lasien virkistystaajuus ja muulloin pelin tavoitekuvataajuus. Peli rajaa taajuuden vähintään 30 Hz:iin ja enintään 144 Hz:iin, joten fysiikan päivitystaajuus riippuu pelaajan kokoonpanosta.
:::

### Päivitysvaiheiden lopussa kutsuttavat tapahtumafunktiot [#special-execution-order-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPostFixedUpdate()` | Vastaa funktiota `FixedUpdate()`, mutta suoritetaan vasta Unityn kaikkien muiden `FixedUpdate()`-tapahtumien jälkeen. |
| `OnPostUpdate()` | Vastaa funktiota `Update()`, mutta suoritetaan vasta Unityn kaikkien muiden `Update()`-tapahtumien jälkeen. |
| `OnPostLateUpdate()` | Vastaa funktiota `LateUpdate()`, mutta suoritetaan vasta Unityn kaikkien muiden `LateUpdate()`-tapahtumien jälkeen. |

### Törmäystapahtumat [#collision-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnCollisionEnter(collision)` | Objektin törmäytin tai Rigidbody-objekti tulee kosketuksiin toisen törmäyttimen tai Rigidbody-objektin kanssa. |
| `OnCollisionStay(collision)` | Kerran ruudussa kutakin sellaista törmäytintä tai Rigidbody-objektia kohden, joka on kosketuksissa toiseen törmäyttimeen tai Rigidbody-objektiin. |
| `OnCollisionExit(collision)` | Objektin törmäyttimen tai Rigidbody-objektin kosketus toiseen törmäyttimeen tai Rigidbody-objektiin päättyy. |
| `OnCollisionEnter2D(collision)` | Toisen objektin törmäytin osuu tämän objektin törmäyttimeen (vain 2D-fysiikassa). |
| `OnCollisionStay2D(collision)` | Jokaisessa ruudussa, jossa toisen objektin törmäytin on kosketuksissa tämän objektin törmäyttimeen (vain 2D-fysiikassa). |
| `OnCollisionExit2D(collision)` | Toisen objektin törmäytin lakkaa koskettamasta tämän objektin törmäytintä (vain 2D-fysiikassa). |
| `OnControllerColliderHit(hit)` | Objektin `CharacterController` osuu liikkeen aikana törmäyttimeen. |

### Laukaisutapahtumat [#trigger-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnTriggerEnter(other)` | GameObject törmää toiseen GameObjectiin. |
| `OnTriggerStay(other)` | Kerran fysiikka-askeleessa kutakin laukaisutörmäytintä koskettavaa muuta törmäytintä kohden. |
| `OnTriggerExit(other)` | Toinen törmäytin lakkaa koskettamasta laukaisutörmäytintä. |
| `OnTriggerEnter2D(collision)` | Toinen objekti saapuu tähän objektiin liitetyn laukaisutörmäyttimen alueelle (vain 2D-fysiikassa). |
| `OnTriggerStay2D(collision)` | Jokaisessa ruudussa, jossa toinen objekti on tähän objektiin liitetyn laukaisutörmäyttimen alueella (vain 2D-fysiikassa). |
| `OnTriggerExit2D(collision)` | Toinen objekti poistuu tähän objektiin liitetyn laukaisutörmäyttimen alueelta (vain 2D-fysiikassa). |

### Hiiritapahtumat [#mouse-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnMouseDown()` | Käyttäjä painaa hiiren painiketta, kun osoitin on törmäyttimen kohdalla. |
| `OnMouseDrag()` | Käyttäjä on painanut hiiren painiketta törmäyttimen kohdalla ja pitää sen edelleen painettuna. |
| `OnMouseEnter()` | Hiiren osoitin siirtyy törmäyttimen kohdalle. |
| `OnMouseExit()` | Hiiren osoitin siirtyy pois törmäyttimen kohdalta. |
| `OnMouseOver()` | Jokaisessa ruudussa, jossa hiiren osoitin on törmäyttimen kohdalla. |
| `OnMouseUp()` | Käyttäjä vapauttaa hiiren painikkeen. |
| `OnMouseUpAsButton()` | Käyttäjä vapauttaa hiiren painikkeen saman törmäyttimen kohdalla, jossa painallus alkoi. |

### Sovelluksen tapahtumat [#application-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnApplicationQuit()` | Ennen sovelluksen sulkeutumista. |
| `OnApplicationPause(pause)` | Sovelluksen toiminta keskeytyy, kun kohdistus siirtyy pois sovelluksesta, tai jatkuu, kun kohdistus palaa. |
| `OnApplicationFocus(focus)` | Pelisovellus saa tai menettää kohdistuksen. |

### Animator-tapahtumat [#animator-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnAnimatorMove()` | `Animator` käsittelee animaation liikettä. |
| `OnAnimatorIK(layerIndex)` | Kun animaatiolle määritetään käänteinen kinematiikka (IK). |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Animator siirtyy tilaan, jonka CCK:n `StateMachineCallbackSender` viittaa tähän skriptiin. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Animator poistuu kyseisestä tilasta. |

`StateMachineCallbackSender` etsii vastaanottavan skriptin polusta, jonka lähtökohtana on Animator-komponentti. Toisten pelaajien avatareissa ja heidän maailmaan tuomissaan propeissa lähettäjä välittää takaisinkutsun vain, jos `localOnly`-asetus on pois käytöstä.

### Hiukkastapahtumat [#particle-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnParticleCollision(other)` | Hiukkanen osuu törmäyttimeen. |
| `OnParticleSystemStopped()` | Kaikkien hiukkasjärjestelmän hiukkasten elinaika on päättynyt, eikä järjestelmä enää luo uusia. |
| `OnParticleTrigger()` | Vähintään yksi Particle System -komponentin hiukkanen täyttää Trigger-moduulin ehdot. |
| `OnParticleUpdateJobScheduled()` | Particle System -komponentin sisäinen päivitystehtävä on ajoitettu suoritettavaksi. |

### Transform-tapahtumat [#transform-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnTransformParentChanged()` | Transform-komponentin välitön tai kauempana hierarkiassa oleva ylätason objekti vaihtuu. |
| `OnTransformChildrenChanged()` | Transform-komponentin lapsiobjektien luettelo muuttuu. |
| `OnBeforeTransformParentChanged()` | Ennen Transform-komponentin ylätason objektin vaihtumista. |

### Renderöintitapahtumat [#rendering-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnBecameVisible()` | Renderöijä tulee näkyviin jonkin kameran kuvassa. |
| `OnBecameInvisible()` | Renderöijä ei enää näy minkään kameran kuvassa. |
| `OnWillRenderObject()` | Kullekin kameralle, jonka kuvassa objekti näkyy, jos objekti ei ole käyttöliittymäelementti. |
| `OnRenderObject()` | Sen jälkeen, kun kamera on renderöinyt skenen. |
| `OnPreCull()` | Ennen kuin kamera karsii skenestä kohteet, jotka eivät näy sen kuvassa. |
| `OnPreRender()` | Ennen kuin kamera aloittaa skenen renderöinnin. |
| `OnPostRender()` | Kameran saatua skenen renderöinnin valmiiksi. |
| `OnRenderImage(source, destination)` | Kun kamera on saanut renderöinnin valmiiksi. Funktiossa voi muokata kameran lopullista kuvaa. |
| `OnDrawRuntimeGizmos()` | Kun peli piirtää ajonaikaiset gizmot. [DebugAPI](./debug-api)-rajapinnan piirtokutsut toimivat vain tässä funktiossa. |

### Canvas-tapahtumat [#canvas-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnCanvasGroupChanged()` | CanvasGroup-komponentti muuttuu. |
| `OnRectTransformRemoved()` | RectTransform-komponentti poistetaan. |
| `OnRectTransformDimensionsChange()` | RectTransform-komponentin mitat muuttuvat. |

### Niveltapahtumat [#joint-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnJointBreak(breakForce)` | Samaan GameObjectiin liitetty nivel rikkoutuu. |
| `OnJointBreak2D(joint)` | Samaan GameObjectiin liitetty `Joint2D`-komponentti rikkoutuu. |
