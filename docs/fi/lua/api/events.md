---
title: "Tapahtumat"
description: "Lua-takaisinkutsut Unityn MonoBehaviour-tapahtumille ja CVR:n pelitapahtumille."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Kun haluat käsitellä tapahtuman, määritä sen niminen globaali funktio. Peli kutsuu sitä, kun tapahtuma ilmenee. Tapahtumia on kahta ryhmää. Pelitapahtumat koskevat pelaajia, avatareja, instanssiyhteyttä, esineitä ja VR-tilan vaihtoa. Unityn tapahtumat välitetään `CVRLuaClientBehaviour`-komponentista vain, kun komponentti on aktiivinen ja käytössä.

Tapahtumafunktioiden täytyy olla globaaleja. Toinen skripti ei voi kutsua niitä `CallGlobalFunction`-metodilla.

## Peli

### Pelaajan tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumentit [Pelaaja](player-api#player)) | Kutsutaan, kun toinen pelaaja liittyy instanssiin. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumentit [Pelaaja](player-api#player)) | Kutsutaan, kun toinen pelaaja poistuu instanssista. |

### Avatarin tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Kutsutaan, kun paikallisen pelaajan avatar latautuu. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Kutsutaan, kun paikallisen pelaajan avatar tyhjennetään. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Kutsutaan, kun toisen pelaajan avatar latautuu. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumentit [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Kutsutaan, kun toisen pelaajan avatar tyhjennetään. |

:::note[Coming in public-nightly]
Koontiversiosta 27128313 (2026-12-03) alkaen toisen pelaajan avatar pysyy passiivisena, niin kauan kuin peli odottaa pelaajan ensimmäisen asennon ja avatarin asetusten saapumista. `OnRemotePlayerAvatarLoaded` laukeaa vasta odotuksen päätyttyä. Jos pelille saapui odotuksen aikana täydellinen joukko synkronointiparametreja, peli tarkistaa ennen tapahtumaa, että joukko vastaa avatarin parametrirakennetta. Peli ottaa parametrit käyttöön vain, jos ne vastaavat rakennetta. Pelkästä tapahtumasta et siis voi päätellä, ovatko parametrit synkronoituneet.
:::

### Instanssin tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnInstanceConnected()` | Kutsutaan, kun muodostat yhteyden verkossa olevaan instanssiin. |
| `OnInstanceDisconnected()` | Kutsutaan, kun katkaiset yhteyden verkossa olevaan instanssiin. |
| `OnInstanceConnectionLost()` | Kutsutaan, kun yhteys verkossa olevaan instanssiin katkeaa. |
| `OnInstanceConnectionRecovered()` | Kutsutaan, kun yhteys instanssiin palautuu. |

### Esineen tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumentit [Maailmaan tuotava esine](spawnable-api#spawnable), [Pelaaja](player-api#player)) | Kutsutaan, kun esine tuodaan maailmaan. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumentit [Maailmaan tuotava esine](spawnable-api#spawnable), [Pelaaja](player-api#player)) | Kutsutaan, kun esine poistetaan. |

### VR-tilan vaihdon tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Kutsutaan XR-lataajien alustusta edeltävällä ruudulla. Vaihto voi vielä epäonnistua. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Kutsutaan XR-lataajien alustusta seuraavalla ruudulla. Vaihto on silloin onnistunut. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Kutsutaan vaihdon epäonnistumista seuraavalla ruudulla. |

## Unity

Useimmat Unityn MonoBehaviour-tapahtumat välitetään Lua-skriptillesi. Käsittele ne määrittämällä seuraavien nimien mukaiset funktiot.

### Yleiset tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `Awake()` | Kutsutaan, kun käytössä olevaa skripti-instanssia ladataan. |
| `Start()` | Kutsutaan samalla ruudulla, jolla skripti otetaan käyttöön, ennen ensimmäistäkään `Update`-kutsua. |
| `Update()` | Kutsutaan joka ruudulla, jos skripti on käytössä. |
| `FixedUpdate()` | Kutsutaan fysiikkalaskentaa varten. |
| `LateUpdate()` | Kutsutaan joka ruudulla, jos skripti on käytössä. |
| `OnEnable()` | Kutsutaan, kun objekti on sekä käytössä että aktiivinen. |
| `OnDisable()` | Kutsutaan, kun skripti poistetaan käytöstä. |
| `OnDestroy()` | Kutsutaan, kun skripti tuhotaan. |

:::note
ChilloutVR asettaa arvon `UnityEngine.Time.fixedDeltaTime` tavoitevirkistystaajuuden mukaan. OpenXR-tilassa käytetään VR-lasien virkistystaajuutta ja muulloin tavoitekuvataajuutta. Taajuus rajataan 30 Hz:n ja 144 Hz:n väliin, joten fysiikkapäivitysten taajuus riippuu pelaajan kokoonpanosta.
:::

### Suoritusjärjestyksen lopussa ajettavat tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPostFixedUpdate()` | Toimii kuten `FixedUpdate()`, mutta ajetaan kaikkien muiden Unityn `FixedUpdate()`-tapahtumien jälkeen. |
| `OnPostUpdate()` | Toimii kuten `Update()`, mutta ajetaan kaikkien muiden Unityn `Update()`-tapahtumien jälkeen. |
| `OnPostLateUpdate()` | Toimii kuten `LateUpdate()`, mutta ajetaan kaikkien muiden Unityn `LateUpdate()`-tapahtumien jälkeen. |

### Törmäystapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnCollisionEnter(collision)` | Kutsutaan, kun tämän objektin törmäytin tai Rigidbody koskettaa toista törmäytintä tai Rigidbody-objektia ensimmäisen kerran. |
| `OnCollisionStay(collision)` | Kutsutaan kerran ruudussa jokaista törmäytintä tai Rigidbody-objektia kohti, joka koskettaa toista törmäytintä tai Rigidbody-objektia. |
| `OnCollisionExit(collision)` | Kutsutaan, kun tämän objektin törmäyttimen tai Rigidbody-objektin kosketus toiseen törmäyttimeen tai Rigidbody-objektiin päättyy. |
| `OnCollisionEnter2D(collision)` | Kutsutaan, kun toinen törmäytin koskettaa tämän objektin törmäytintä (vain 2D-fysiikassa). |
| `OnCollisionStay2D(collision)` | Kutsutaan joka ruudulla, jolla toisen objektin törmäytin koskettaa tämän objektin törmäytintä (vain 2D-fysiikassa). |
| `OnCollisionExit2D(collision)` | Kutsutaan, kun toisen objektin törmäyttimen kosketus tämän objektin törmäyttimeen päättyy (vain 2D-fysiikassa). |
| `OnControllerColliderHit(hit)` | Kutsutaan, kun tämän objektin `CharacterController` osuu liikkuessaan törmäyttimeen. |

### Laukaisutapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnTriggerEnter(other)` | Kutsutaan, kun GameObject törmää toiseen GameObjectiin. |
| `OnTriggerStay(other)` | Kutsutaan kerran fysiikka-askeleella jokaista laukaisutörmäytintä koskettavaa toista törmäytintä kohti. |
| `OnTriggerExit(other)` | Kutsutaan, kun toisen törmäyttimen kosketus laukaisutörmäyttimeen päättyy. |
| `OnTriggerEnter2D(collision)` | Kutsutaan, kun toinen objekti saapuu tähän objektiin liitetyn laukaisutörmäyttimen alueelle (vain 2D-fysiikassa). |
| `OnTriggerStay2D(collision)` | Kutsutaan joka ruudulla, jolla toinen objekti on tähän objektiin liitetyn laukaisutörmäyttimen alueella (vain 2D-fysiikassa). |
| `OnTriggerExit2D(collision)` | Kutsutaan, kun toinen objekti poistuu tähän objektiin liitetyn laukaisutörmäyttimen alueelta (vain 2D-fysiikassa). |

### Hiiritapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnMouseDown()` | Kutsutaan, kun käyttäjä painaa hiiren painiketta osoittimen ollessa Colliderin kohdalla. |
| `OnMouseDrag()` | Kutsutaan, kun käyttäjä napsauttaa Collideria ja pitää hiiren painiketta edelleen painettuna. |
| `OnMouseEnter()` | Kutsutaan, kun hiiren osoitin siirtyy Colliderin kohdalle. |
| `OnMouseExit()` | Kutsutaan, kun hiiren osoitin poistuu Colliderin kohdalta. |
| `OnMouseOver()` | Kutsutaan joka ruudulla, jolla hiiren osoitin on Colliderin kohdalla. |
| `OnMouseUp()` | Kutsutaan, kun käyttäjä vapauttaa hiiren painikkeen. |
| `OnMouseUpAsButton()` | Kutsutaan, kun käyttäjä vapauttaa hiiren painikkeen saman Colliderin kohdalla, jonka kohdalla hän painoi sitä. |

### Sovelluksen tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnApplicationQuit()` | Kutsutaan ennen sovelluksen sulkeutumista. |
| `OnApplicationPause(pause)` | Kutsutaan, kun sovellus keskeytyy kohdistuksen siirtyessä pois tai jatkaa sen palatessa. |
| `OnApplicationFocus(focus)` | Kutsutaan, kun kohdistus siirtyy pelisovellukseen tai pois siitä. |

### Animator-tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnAnimatorMove()` | Kutsutaan, kun `Animator` käsittelee animaation liikettä. |
| `OnAnimatorIK(layerIndex)` | Kutsutaan animaation IK:n (käänteisen kinematiikan) määrittämistä varten. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Kutsutaan, kun Animator siirtyy tilaan, jossa on CCK:n `StateMachineCallbackSender`, ja lähettäjä osoittaa tähän skriptiin. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Kutsutaan, kun kyseisestä tilasta poistutaan. |

`StateMachineCallbackSender` etsii vastaanottavan skriptin Animatorista alkavan suhteellisen polun perusteella. Toisten pelaajien avatareissa tai esineissä, jotka joku muu toi maailmaan, se välittää takaisinkutsun vain, kun `localOnly`-asetus on pois käytöstä.

### Hiukkastapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnParticleCollision(other)` | Kutsutaan, kun hiukkanen osuu Collideriin. |
| `OnParticleSystemStopped()` | Kutsutaan, kun järjestelmän kaikki hiukkaset ovat kadonneet eikä uusia enää synny. |
| `OnParticleTrigger()` | Kutsutaan, kun yksi tai useampi Particle Systemin hiukkanen täyttää Trigger-moduulissa määritetyt ehdot. |
| `OnParticleUpdateJobScheduled()` | Kutsutaan, kun Particle Systemin sisäinen päivitystehtävä on ajoitettu. |

### Transform-tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnTransformParentChanged()` | Kutsutaan, kun Transformin suora tai epäsuora ylätason objekti vaihtuu. |
| `OnTransformChildrenChanged()` | Kutsutaan, kun Transformin lapsiobjektien luettelo muuttuu. |
| `OnBeforeTransformParentChanged()` | Kutsutaan ennen kuin Transformin ylätason objekti vaihtuu. |

### Renderöintitapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnBecameVisible()` | Kutsutaan, kun Renderer tulee näkyviin jossakin kamerassa. |
| `OnBecameInvisible()` | Kutsutaan, kun Renderer ei enää näy yhdessäkään kamerassa. |
| `OnWillRenderObject()` | Kutsutaan jokaiselle kameralle, jossa objekti näkyy, jos objekti ei ole käyttöliittymäelementti. |
| `OnRenderObject()` | Kutsutaan sen jälkeen, kun kamera on renderöinyt skenen. |
| `OnPreCull()` | Kutsutaan ennen kuin kamera karsii skenestä näkymättömät kohteet. |
| `OnPreRender()` | Kutsutaan ennen kuin kamera renderöi skenen. |
| `OnPostRender()` | Kutsutaan, kun kamera on saanut skenen renderöinnin valmiiksi. |
| `OnRenderImage(source, destination)` | Kutsutaan, kun kamera on saanut renderöinnin valmiiksi. Voit muokata Camera-komponentin lopullista kuvaa tässä funktiossa. |
| `OnDrawRuntimeGizmos()` | Kutsutaan, kun peli piirtää ajonaikaiset gizmot. [DebugAPI](./debug-api)-rajapinnan piirtokutsut toimivat vain tässä funktiossa. |

### Canvas-tapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnCanvasGroupChanged()` | Kutsutaan, kun CanvasGroup muuttuu. |
| `OnRectTransformRemoved()` | Kutsutaan, kun RectTransform poistetaan. |
| `OnRectTransformDimensionsChange()` | Kutsutaan, kun RectTransformin mitat muuttuvat. |

### Niveltapahtumat

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnJointBreak(breakForce)` | Kutsutaan, kun samaan GameObjectiin liitetty nivel rikkoutuu. |
| `OnJointBreak2D(joint)` | Kutsutaan, kun samaan GameObjectiin liitetty `Joint2D` rikkoutuu. |