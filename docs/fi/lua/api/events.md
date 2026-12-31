---
title: "Tapahtumat"
description: "ChilloutVR:n Lua-skriptissä kutsumat funktiot: Unityn ja pelin tapahtumat, suoritusajankohdat, aikarajat ja tapahtumafunktioiden virheiden seuraukset."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "0a7d68525a41"
---

Määritä tapahtuman käsittelyä varten tapahtuman niminen globaali funktio, jota peli kutsuu tapahtuman lauetessa. Tapahtumia on kahdenlaisia. Unityn tapahtumat, kuten `Start`, `Update` sekä törmäys- ja laukaisutapahtumien takaisinkutsut, tulevat suoraan `CVR Lua ClientBehaviour` -komponentilta. Pelitapahtumat puolestaan koskevat pelaajia, avatareja, propeja, yhteyttä instanssiin ja VR-tilan vaihtoa.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Tapahtumafunktioiden tunnistaminen [#how-the-game-finds-your-functions]

Peli tarkistaa skriptin globaalit funktiot kerran heti skriptin ylimmän tason koodin suorituksen jälkeen. Vain sillä hetkellä olemassa olevia tapahtumafunktioita kutsutaan, joten määritä funktiot tiedoston ylimmällä tasolla. Jos tapahtumafunktio määritetään vasta myöhemmin esimerkiksi funktion `Start` sisällä, peli ei koskaan kutsu sitä. Tapahtumafunktioiden on oltava globaaleja. Määrittelyllä `local function Update()` luotua funktiota ei kutsuta.

Useimmat tapahtumafunktiot suoritetaan vain, kun komponentti on aktiivinen ja käytössä. Funktiot `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` ja `OnApplicationQuit` noudattavat sen sijaan Unityn tavallisia sääntöjä. Aluksi epäaktiivisessa GameObjectissa oleva skripti ei suorita edes ylimmän tason koodiaan ennen objektin ensimmäistä aktivointia.

Monet Unityn tapahtumat välittävät Unity-objekteja, kuten `Collider`-objektin tapahtumassa `OnTriggerEnter` tai `Collision`-objektin tapahtumassa `OnCollisionEnter`. Lataa näiden tyyppien moduuli, yleensä kutsulla `UnityEngine = require("UnityEngine")` skriptin alussa, jotta objektit välittyvät tapahtumafunktiolle.

Pelitapahtumia alkaa saapua, kun komponentin `Start` suoritetaan. Instanssissa jo silloin olevat pelaajat eivät laukaise tapahtumaa `OnPlayerJoined`. Jos skripti tarvitsee kaikki pelaajat, lue `PlayerAPI.RemotePlayers` funktiossa `Start`.

Toinen skripti ei voi kutsua tapahtumafunktioita metodilla `CallGlobalFunction`. Kutsuyritys pysäyttää kohdeskriptin virheeseen, kuten sivulla [Lua-skriptin komponentti](./lua-behaviour#methods) kuvataan.

Myös maailmassa tai propissa oleva CVR Interactable voi kutsua skriptin funktioita. Lisää Lua Function Call -toiminto, vedä `CVR Lua ClientBehaviour` -komponentin sisältävä GameObject Lua Behaviour -kenttään ja kirjoita funktion nimi Global Function Name -kenttään. Peli kutsuu kyseistä globaalia funktiota ilman argumentteja. Kutsulla on sama yhden sekunnin aikaraja kuin tapahtumakutsulla. Jos nimettyä funktiota ei ole määritetty, mitään ei tapahdu. Jos nimi kuuluu skriptissä määritetylle tapahtumafunktiolle, skripti pysähtyy virheeseen `... is a Game Event function, and can't be manually called!`. Sivulla [CVR Interactable](/cck/components/cvr-interactable) luetellaan toiminnon käynnistämiseen sopivat laukaisimet.

## Käynnistysjärjestys [#startup-order]

1. Skriptin ylimmän tason koodi suoritetaan juuri ennen skriptin ensimmäistä tapahtumaa (tavallisesti `Awake`, kun objekti aktivoituu). Sijoita `require`-kutsut, vakiot ja funktiomäärittelyt tänne.
2. Ensin suoritetaan `Awake`, sitten `OnEnable` ja lopuksi `Start`.
3. `Update`, `LateUpdate` ja `FixedUpdate` suoritetaan jokaisella ruudulla tai fysiikka-askeleella komponentin ollessa käytössä. Muut tapahtumafunktiot suoritetaan tapahtumien lauetessa.
4. `OnDisable` ja `OnDestroy` suoritetaan, kun objekti poistetaan käytöstä tai sisältö poistetaan muistista.

## Aikarajat [#time-limits]

| Koodi | Aikaraja |
| --- | --- |
| Skriptin ylimmän tason koodi | 5 sekuntia |
| Yksittäinen tapahtumakutsu, esimerkiksi yksi `Update` | 1 sekunti |
| Yksittäinen `CallGlobalFunction`-kutsu | 1 sekunti |

Aikarajan ylittävä koodi pysäytetään virheeseen `Method <name> took too long to execute.` (ylimmän tason koodissa `RunScript`). Tällöin pätevät seuraavassa osiossa kuvatut säännöt. Aikaraja riittää hyvin tavallisille skripteille, ja se ylittyy vain päättymättömässä silmukassa tai hyvin laajassa työssä yhden ruudun aikana. Jaa suuret työt usealle ruudulle.

## Virhetilanteet [#when-something-goes-wrong]

Lua-virhe tapahtumafunktiossa pysäyttää skriptin pysyvästi. Tähän kuuluvat käyttöoikeuden vuoksi hylätty kutsu, arvon `nil` kutsuminen funktiona, `error(...)`, epäonnistunut `assert` ja aikarajan ylitys. Peli kirjaa lokiin tekstin `Script Runtime Exception (Deferred): `, jota seuraavat virheviesti ja rivinumero, poistaa komponentin käytöstä eikä enää kutsu skriptin funktioita. Skripti ei voi siepata virheitä, koska funktiot `pcall` ja `xpcall` eivät ole käytettävissä. Skripti pysyy pysähtyneenä, kunnes sisältö ladataan uudelleen. Tuo prop uudelleen maailmaan, lataa avatar uudestaan tai liity maailmaan uudelleen.

Ylimmän tason koodin virhe kirjataan muodossa `Script Runtime Exception: ...` tai jäsentämiseen kelpaamattoman koodin tapauksessa muodossa `Syntax Error: ...`. Syntaksivirheen jälkeen mitään skriptin koodia ei suoriteta. Ajonaikaisen virheen jälkeen ylimmän tason koodin suoritus pysähtyy virheriville. Sen yläpuolella määritetyt funktiot toimivat edelleen tapahtumafunktioina, mutta sen alapuolisia määrittelyjä ei ole olemassa.

Pelaajille ei näytetä viestiä skriptin pysähtyessä. Virhe löytyy tiedostosta `Player.log` riviltä, joka alkaa merkinnällä `[Lua]`, sekä pelin päävalikon Lua-konsolista. Tarkista jompikumpi, jos skripti ei näytä tekevän mitään.

## Pelitapahtumat [#game]

### Pelaajatapahtumat [#player-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argumentti: [Pelaaja](player-api#player)) | Toinen pelaaja liittyy instanssiin. |
| `OnPlayerLeft(remotePlayer)` (argumentti: [Pelaaja](player-api#player)) | Toinen pelaaja poistuu instanssista. |

### Avatarien tapahtumat [#avatar-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumentit: [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Paikallisen pelaajan avatar latautuu. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumentit: [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Paikallisen pelaajan ladattu avatar poistetaan pelistä. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumentit: [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Toisen pelaajan avatar latautuu. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumentit: [Avatar](avatar-api#avatar), [Pelaaja](player-api#player)) | Toisen pelaajan ladattu avatar poistetaan pelistä. |

Nämä neljä tapahtumaa laukeavat vain varsinaisille avatareille. Pelaajan avatarin tilalla latauksen aikana tai avatarin eston tai latausvirheen vuoksi näkyvä [Lookalike](/avatars/lookalikes) tai varahahmo ei laukaise niitä. Jos avatar ei lataudu peliasiakkaalla lainkaan, kyseisellä peliasiakkaalla ei laukea lataustapahtumaa. Ennen versiota 2026.6.0 myös estetyn tai latautumatta jääneen avatarin sijaismalli laukaisi nämä tapahtumat. Etäisyyden tai näytettävien avatarien määrärajan vuoksi piilotettu toisen pelaajan avatar katsotaan ladatuksi, kunnes se on ollut piilossa oletusarvoisesti 60 sekuntia. Tämän jälkeen peli poistaa avatarin muistista ja `OnRemotePlayerAvatarClear` laukeaa. Kun avatar tulee jälleen näkyviin ja latautuu, `OnRemotePlayerAvatarLoaded` laukeaa uudestaan.

Toisen pelaajan avatar pysyy epäaktiivisena, kunnes peli on saanut sen käyttäjän ensimmäisen asennon ja avatarin asetukset. `OnRemotePlayerAvatarLoaded` laukeaa vasta odotuksen päätyttyä. Jos odotuksen aikana saapuu täydellinen synkronoitujen parametrien joukko, peli vertaa sitä avatarin parametrirakenteeseen ennen tapahtuman laukeamista ja ottaa parametrit käyttöön vain, jos joukko vastaa rakennetta. Tapahtumasta ei siis voi päätellä, ovatko parametrit synkronoituneet.

### Instanssin yhteystapahtumat [#instances-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnInstanceConnected()` | Peliasiakas muodostaa yhteyden verkkoinstanssiin. |
| `OnInstanceDisconnected()` | Paikallinen pelaaja katkaisee yhteyden verkkoinstanssiin. |
| `OnInstanceConnectionLost()` | Yhteys verkkoinstanssiin katkeaa. |
| `OnInstanceConnectionRecovered()` | Yhteys instanssiin palautuu. |

### Propien tapahtumat [#spawnable-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumentit: [Prop](spawnable-api#spawnable), [Pelaaja](player-api#player)) | Prop tuodaan maailmaan. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumentit: [Prop](spawnable-api#spawnable), [Pelaaja](player-api#player)) | Prop poistetaan. |

### VR-tilan vaihtotapahtumat [#vr-mode-switch-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Kutsutaan siirtymistä työpöytätilan ja VR-tilan välillä edeltävällä ruudulla. Vaihto voi vielä epäonnistua. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Kutsutaan onnistunutta vaihtoa seuraavalla ruudulla. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Kutsutaan epäonnistunutta vaihtoa seuraavalla ruudulla. |

## Unity [#unity]

Peli välittää Unityn `MonoBehaviour`-viestit skriptille samoilla nimillä.

### Yleiset tapahtumat [#general-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `Awake()` | Kutsutaan kerran skripti-instanssin latautuessa. |
| `Start()` | Kutsutaan kerran ennen ensimmäistä `Update`-kutsua. |
| `Update()` | Kutsutaan jokaisella ruudulla. |
| `FixedUpdate()` | Kutsutaan jokaisella fysiikka-askeleella. |
| `LateUpdate()` | Kutsutaan jokaisella ruudulla kaikkien `Update`-kutsujen jälkeen. |
| `OnEnable()` | Kutsutaan, kun komponentti tulee käyttöön ja on aktiivinen. |
| `OnDisable()` | Kutsutaan, kun komponentti poistetaan käytöstä. |
| `OnDestroy()` | Kutsutaan, kun komponentti tuhotaan esimerkiksi sisällön muistista poistamisen yhteydessä. |

:::note
ChilloutVR määrittää fysiikan päivitystaajuuden VR-tilassa VR-lasien virkistystaajuuden ja työpöytätilassa tavoitekuvataajuuden perusteella välille 30 Hz ja 144 Hz. Peli pienentää taajuutta ruutujen hidastuessa. Siksi `FixedUpdate` suoritetaan eri pelaajille eri taajuuksilla. Kerro arvot `UnityEngine.Time.fixedDeltaTime`-arvolla kiinteän askelpituuden olettamisen sijaan.
:::

### Erillisen suoritusjärjestyksen tapahtumat [#special-execution-order-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnPostFixedUpdate()` | Kuten `FixedUpdate()`, mutta suoritetaan ruudun kaikkien muiden `FixedUpdate()`-kutsujen jälkeen. |
| `OnPostUpdate()` | Kuten `Update()`, mutta suoritetaan ruudun kaikkien muiden `Update()`-kutsujen jälkeen. |
| `OnPostLateUpdate()` | Kuten `LateUpdate()`, mutta suoritetaan ruudun kaikkien muiden `LateUpdate()`-kutsujen jälkeen. |

### Törmäystapahtumat [#collision-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnCollisionEnter(collision)` | Tämän objektin törmäytin tai Rigidbody-objekti osuu toiseen sellaiseen. |
| `OnCollisionStay(collision)` | Kutsutaan jokaisella fysiikka-askeleella kosketuksen jatkuessa. |
| `OnCollisionExit(collision)` | Objektien kosketus päättyy. |
| `OnCollisionEnter2D(collision)` | Funktion `OnCollisionEnter` 2D-versio. |
| `OnCollisionStay2D(collision)` | Funktion `OnCollisionStay` 2D-versio. |
| `OnCollisionExit2D(collision)` | Funktion `OnCollisionExit` 2D-versio. |
| `OnControllerColliderHit(hit)` | Ei käytettävissä Luassa nykyisessä pelin buildissa. Peli ei pysty välittämään osumatietoa Luaan, joten funktion määrittäminen pysäyttää skriptin, kun saman objektin `CharacterController` osuu ensimmäisen kerran törmäyttimeen. |

### Laukaisutapahtumat [#trigger-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnTriggerEnter(other)` | Törmäytin saapuu laukaisualueelle. |
| `OnTriggerStay(other)` | Kutsutaan jokaisella fysiikka-askeleella jokaiselle laukaisualueen sisällä olevalle törmäyttimelle. |
| `OnTriggerExit(other)` | Törmäytin poistuu laukaisualueelta. |
| `OnTriggerEnter2D(collision)` | Funktion `OnTriggerEnter` 2D-versio. |
| `OnTriggerStay2D(collision)` | Funktion `OnTriggerStay` 2D-versio. |
| `OnTriggerExit2D(collision)` | Funktion `OnTriggerExit` 2D-versio. |

### Hiiritapahtumat [#mouse-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnMouseDown()` | Hiiren painiketta painetaan osoittimen ollessa törmäyttimen kohdalla. |
| `OnMouseDrag()` | Hiiren painiketta pidetään painettuna törmäyttimen kohdalla aloitetun painalluksen jälkeen. |
| `OnMouseEnter()` | Hiiren osoitin siirtyy törmäyttimen kohdalle. |
| `OnMouseExit()` | Hiiren osoitin poistuu törmäyttimen kohdalta. |
| `OnMouseOver()` | Kutsutaan jokaisella ruudulla hiiren osoittimen ollessa törmäyttimen kohdalla. |
| `OnMouseUp()` | Hiiren painike vapautetaan. |
| `OnMouseUpAsButton()` | Hiiren painike vapautetaan saman törmäyttimen kohdalla, jossa painallus alkoi. |

### Sovellustapahtumat [#application-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnApplicationQuit()` | Kutsutaan ennen pelin sulkeutumista. |
| `OnApplicationPause(pause)` | Peli keskeytyy tai jatkaa toimintaansa. |
| `OnApplicationFocus(focus)` | Peli-ikkuna saa tai menettää kohdistuksen. |

### Animator-tapahtumat [#animator-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnAnimatorMove()` | Kutsutaan `Animator`-komponentin liikepäivityksen yhteydessä. |
| `OnAnimatorIK(layerIndex)` | Kutsutaan, kun `Animator` valmistelee IK:n. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Siirrytään Animator-tilaan, jossa on tähän skriptiin osoittava CCK:n `StateMachineCallbackSender`. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Kyseisestä tilasta poistutaan. |

`StateMachineCallbackSender` löytää vastaanottavan skriptin Animator-komponenttiin suhteutetun polun perusteella. Muiden pelaajien avatareissa ja muiden maailmaan tuomissa propeissa se välittää takaisinkutsun vain, jos sen `localOnly`-valinta on pois käytöstä.

### Hiukkastapahtumat [#particle-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnParticleCollision(other)` | Hiukkanen osuu törmäyttimeen. |
| `OnParticleSystemStopped()` | Hiukkasjärjestelmän kaikki hiukkaset ovat saavuttaneet elinaikansa lopun eikä uusia synny. |
| `OnParticleTrigger()` | Hiukkaset täyttävät laukaisumoduulin ehdot. |
| `OnParticleUpdateJobScheduled()` | Hiukkasjärjestelmän päivitystehtävä on ajastettu. |

### Transform-tapahtumat [#transform-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnTransformParentChanged()` | Transform-komponentin suora tai epäsuora emo-objekti vaihtuu. |
| `OnTransformChildrenChanged()` | Lapsiobjektien luettelo muuttuu. |
| `OnBeforeTransformParentChanged()` | Kutsutaan ennen emo-objektin vaihtumista. |

### Renderöintitapahtumat [#rendering-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnBecameVisible()` | Renderöijä tulee jonkin kameran näkyviin. |
| `OnBecameInvisible()` | Renderöijä ei enää näy yhdellekään kameralle. |
| `OnWillRenderObject()` | Kutsutaan jokaiselle objektin renderöivälle kameralle. |
| `OnRenderObject()` | Kutsutaan kameran renderöityä skenen. |
| `OnPreCull()` | Kutsutaan ennen kameran suorittamaa skenen karsintaa. |
| `OnPreRender()` | Kutsutaan ennen kuin kamera renderöi skenen. |
| `OnPostRender()` | Kutsutaan sen jälkeen, kun kamera on saanut renderöinnin valmiiksi. |
| `OnRenderImage(source, destination)` | Kutsutaan kameran renderöinnin päätyttyä. Argumentteina ovat kameran lähde- ja kohderenderöintitekstuurit. |
| `OnDrawRuntimeGizmos()` | Kutsutaan pelin piirtäessä ajonaikaisia gizmoja. [DebugAPI](./debug-api)-rajapinnan piirtokutsut toimivat vain tässä funktiossa. |

### Canvas-tapahtumat [#canvas-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnCanvasGroupChanged()` | `CanvasGroup` muuttuu. |
| `OnRectTransformRemoved()` | `RectTransform` poistetaan. |
| `OnRectTransformDimensionsChange()` | `RectTransform`-komponentin koko muuttuu. |

### Niveltapahtumat [#joint-events]

| Tapahtuma | Kuvaus |
| --- | --- |
| `OnJointBreak(breakForce)` | Samassa GameObjectissa oleva nivel katkeaa. |
| `OnJointBreak2D(joint)` | Samassa GameObjectissa oleva `Joint2D` katkeaa. |
