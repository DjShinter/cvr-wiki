---
title: "Testaus- ja suorituskykytyökalut"
description: "Pelin työkalut sisällön testaamiseen ja optimointiin, kuten Shader Performance Viewer, SPI-yhteensopivuusvaroitukset, MockHMD, ajonaikaiset gizmot, paikallinen testisisältö, offline-propit ja käynnistysparametrit."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR:n työkaluilla sisältöä voi tarkistaa Unity-editorin lisäksi itse pelissä. Työkalut näyttävät esimerkiksi renderöinnin kuormituksen ja komponenttien toiminta-alueet, ja paikallisen testin vaikutus näkyy eri tavalla testaajalle ja muille pelaajille.

Useimmat renderöintityökalut ovat Quick Menun Toolbox-välilehden Developer Tools -luokassa. Siellä ovat Toggle MockHMD, Force Multi-Pass ja Shader Performance Viewer -sivu.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer näyttää varjostimien kuormituksen lämpökarttana suoraan näkymässä sekä työpöytätilassa että VR:ssä. Avaa Quick Menu, valitse Toolbox ja Developer Tools ja avaa Shader Performance Viewer -sivu. Ota työkalu käyttöön tai pois käytöstä yläreunan kytkimellä.

Kytkimen käyttäminen lataa nykyisen maailman uudelleen, minkä jälkeen kytkin on lukittu viisi sekuntia. Kun työkalu otetaan käyttöön ensimmäistä kertaa istunnon aikana, peli valmistelee kaikki varjostimet ennen maailman latausta. Ensimmäinen uudelleenlataus voi siksi kestää tavallista pidempään. Valmistelun kesto näkyy lokissa rivillä, joka alkaa tekstillä `Shader warmup completed in`.

Työkalussa on neljä näkymää, joista vain yksi voi olla kerrallaan aktiivinen. Aktiivisen näkymän painike on harmaana. Oletusnäkymä on Instructions.

| Näkymä | Mitä kukin pikseli näyttää | Lämpökartan oletusalue |
| --- | --- | --- |
| Instruction Visualizer | Pikselille suoritettujen varjostinkäskyjen kokonaismäärä kaikista siihen vaikuttaneista piirtokerroista. | 8192 |
| Texture Fetch Visualizer | Varjostimien pikselille tekemien tekstuurinäytteenottojen määrä. | 256 |
| Overdraw Visualizer | Pikseliin tehtyjen kirjoitusten määrä. | 128 |
| Surface Instruction Visualizer | Vain pikseliin viimeksi kirjoittaneen piirtokerran käskymäärä. Arvo kuvaa näkyvän pinnan varjostimen kuormitusta ilman sen taakse jäävien pintojen kuormitusta. | 2048 |

Heatmap Range -liukusäädin määrää lämpökartan ylärajan eksponentiaalisesti kaavalla `2^(16 × slider)`. Pienin arvo on 16 ja suurin 65 536. Nykyinen arvo näkyy liukusäätimen yläpuolella. Ylärajan ylittävät arvot piirretään syaaneina. Näkymän valinta palauttaa liukusäätimeen taulukossa kuvatun oletusarvon.

Käytä työkalua esimerkiksi seuraavassa järjestyksessä.

1. Lataa avatar tai maailma ja asetu paikkaan, josta sisältöä tavallisesti katsotaan.
2. Ota työkalu käyttöön ja odota, että maailma latautuu uudelleen.
3. Etsi raskain yksittäinen materiaali ensin Surface Instruction -näkymässä. Vaihda sitten Instructions-näkymään ja tarkista, miten päällekkäiset läpinäkyvät tehosteet kasvattavat kokonaiskuormitusta.
4. Tarkista Overdraw-näkymässä hiukkaset, hiusten tasogeometria, turkin kuorikerrokset ja päällekkäiset läpinäkyvät tasot, sillä ne aiheuttavat usein pikselin toistuvaa piirtämistä.
5. Poista työkalu käytöstä testin jälkeen. Maailma latautuu uudelleen.

## Sisältö ilman single pass instanced -tukea [#content-without-single-pass-instanced-support]

Peli käyttää VR:ssä single pass instanced (SPI) -stereorenderöintiä. Ennen siirtymää koottu sisältö voi näkyä VR:ssä väärin, esimerkiksi vain toisessa silmässä. Rajapinta tallentaa jokaiselle julkaisulle yhteensopivuusversion (`NotSpi`, `ShouldBeSpi` tai `Unity2022`, tyypissä `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Peli varoittaa `NotSpi`-merkitystä sisällöstä ja käyttää sille yhteensopivuusratkaisuja. Varoitus perustuu julkaisun merkintään, joten peli ei tarkista sitä varten yksittäisiä varjostimia.

| Tilanne | Toiminta |
| --- | --- |
| Avatarin ja propin tietosivut | Sivu saa tiedon julkaisun `NotSpi`-merkinnästä, joten valikko voi varoittaa ennen avatarin käyttöönottoa tai propin tuontia. |
| Maailman tiedot | Maailman tiedoissa on sama merkintä. |
| Siirtyminen VR-tilaan `NotSpi`-maailmassa | ”NonSpi World Detected” -valintaikkuna ilmoittaa, että peli käyttää hitaampaa monivaiherenderöintiä eikä korvaa avatarien ja propien varjostimia tässä maailmassa. |
| `NotSpi`-maailma VR:ssä | Peli käyttää omaa monivaiherenderöintiään. |
| `NotSpi`-avatarit ja -propit SPI-maailmassa VR:ssä | Peli korvaa varjostimet mahdollisimman vastaavilla varjostimilla. Lokissa näkyy suodatusrivi `AF0010`, joka kuvataan sivulla [Pelin lokit](/logs/). |
| Työpöytätila | Yhteensopivuusratkaisuja ei käytetä. |

Animaatiossa vaihdettavat materiaalit käyvät läpi saman varjostinsuodatuksen kuin objektin alkuperäiset materiaalit, joten peli korvaa myös animaatiossa käyttöön otettavan materiaalin varjostimen.

Developer Tools -luokan Force Multi-Pass pakottaa kaikki maailmat käyttämään pelin omaa monivaiherenderöintiä kuten `NotSpi`-maailmassa. Asetus vaikuttaa vain VR:ssä ja kaksinkertaistaa renderöintityön. Peli pyytää vahvistuksen ensimmäisellä käyttökerralla. Käytä asetusta vertaillaksesi, miltä sisältö näyttää vararenderöinnillä ja ilman sitä.

## MockHMD [#mockhmd]

MockHMD jäljittelee työpöytätilassa VR:n stereorenderöintiä vasemmalle ja oikealle silmälle, joten varjostinten toiminnan voi tarkistaa ilman VR-laseja. Valitse Developer Tools -luokasta Toggle MockHMD. Peli pyytää vahvistuksen ja pyytää sen VR-tilassa uudelleen, koska vaihto sulkee VR-tilan. Palaa tavalliseen työpöytätilaan valitsemalla toiminto uudelleen.

MockHMD:n aikana peli kohtelee pelaajaa työpöytäpelaajana, joten ohjaus ja valikot toimivat kuten työpöytätilassa. Edellä kuvatut SPI-yhteensopivuusratkaisut eivät ole käytössä. Sisällön omat varjostimet näkyvät sellaisina kuin ne renderöityvät stereona, joten myös muiden tekijöiden vanha sisältö voi näkyä väärin.

Pelin voi käynnistää suoraan MockHMD-tilaan parametrilla `--xrloader=mockhmd`. WASM-skriptit voivat tunnistaa kameran renderöintitilan arvosta `CVRCameraRenderingMode.MockHMD`. Katso [CVR Camera](/wasm/api/cvr-camera).

## Ajonaikaiset gizmot [#runtime-gizmos]

Ajonaikaiset gizmot näyttävät pelissä CCK-komponenttien muodon ja tilan, kuten laukaisualueet, osoittimien muodot, tarttumisalueet, vuorovaikutusetäisyydet, liike-emot, fysiikkaan vaikuttavat alueet ja vahinkosäteet. Gizmot ovat oletusarvoisesti pois käytöstä. Ota ne käyttöön Experimental-asetuksista, joissa kullakin gizmotyypillä on myös oma kytkin.

| Asetus | Oletus | Vaikutus |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | pois | Pääkytkin. Kun se on pois käytöstä, mitään ei piirretä. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | pois | Piirtää gizmot geometrian päälle, jolloin geometria ei peitä niitä. |
| Show text (`ExperimentalGizmosShowText`) | päällä | Piirtää joidenkin gizmojen tekstitunnisteet. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | päällä | Piirtää oman avatarin objektien gizmot. Poista asetus käytöstä, jos oman avatarin laukaisimet ja osoittimet peittävät tarkasteltavan kohteen. |

Kaikki tyyppikohtaiset kytkimet ovat oletusarvoisesti käytössä.

| Gizmotyypin asetus | Kohde |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Osoittimet eli kaikki kontaktilähettimet. Katso [CVR Pointer](/cck/components/cvr-pointer). |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Avatarien laukaisimet ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Propien laukaisimet ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) ja [Object Health](/cck/components/object-health) -komponentin vahinkoluvut |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) ja [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Omia gizmoja piirtävät Lua-skriptit. Katso [DebugAPI](/lua/api/debug-api). |

Kontaktijärjestelmä piirtää osoittimien ja laukaisimien gizmot vain kontakteille, jotka ovat enintään 15 metrin päässä kamerasta. Laukaisimien gizmot piirretään sekä avatareille että propeille.

Show Own Gizmos toimii tason perusteella. Kun asetus on pois käytöstä, paikallisen pelaajan tason (taso 8, jolla oma avatar on) gizmot ohitetaan.

### Yksittäisen objektin gizmon piilottaminen [#hiding-one-objects-gizmo]

Lisää `[NoGizmo]` mihin tahansa kohtaan GameObjectin nimessä, jotta peli ei piirrä sen komponenteille ajonaikaisia gizmoja. Kirjainkoolla on väliä. Tarkistus tehdään vain, kun komponentti otetaan ensimmäisen kerran käyttöön, joten nimen muuttaminen pelin aikana ei vaikuta. Merkintä koskee komponentteja, jotka rekisteröivät oman ajonaikaisen gizmonsa, kuten CVR Interactable, CVR Pickup Object, CVR Movement Parent, Physics Influencer, Force Applicator, CVR Damage Raycaster, jalkojen ja pyörien komponentit sekä Lua-komponentit. Kontaktijärjestelmä piirtää osoittimien ja laukaisimien gizmot eikä lue objektin nimeä.

## Paikallisten koontien testaus [#testing-local-builds]

CCK:n Build & Test -painike kokoaa sisällön ja välittää sisältöpaketin käynnissä olevalle pelille linkillä `chilloutvr://test/...`. Näin avatareja, maailmoja ja propeja voi kokeilla julkaisematta niitä. HUD näyttää tekstin ”Loading local test avatar”, ”Loading local test prop” tai ”Loading local test world”.

Paikallisen testimaailman lataus katkaisee ensin yhteyden nykyiseen instanssiin. Peli siirtyy paikalliseen, yhden pelaajan testi-instanssiin, ja instanssin tietosivu ilmoittaa vain, ettei tietoja ole saatavilla.

### Paikallisten testiavatarien näkyvyys muille pelaajille [#local-test-avatars-and-other-players]

Kun paikallinen testiavatar ladataan verkossa olevaan instanssiin, peli ilmoittaa palvelimelle vaihdosta paikallisena testinä lähettämättä sisältöpakettia. Muut pelaajat eivät lataa testikoontia, vaan heidän peliasiakkaansa näyttävät avatarin, jota peli käyttää latauskelvottoman sisällön tilalla. Siinä lukee ”Content Incompatible”.

Peli ei lähetä paikallisen testiavatarin Advanced Avatar Settings -arvoja muille pelaajille. Avatarin vaihtotiheyttä rajoitetaan. Jos koonti ja testi toistuvat liian nopeasti, HUD näyttää ”Switching avatar too fast” ja ”Others still see your previous avatar”.

Kun paikallinen testiavatar ladataan uudelleen, peli käyttää samaa levyllä olevaa tiedostoa viimeksi julkaistun avatarin sijaan. Jos tiedosto puuttuu, mitään ei ladata uudelleen ja peli kirjaa syyn lokiin. CCK poistaa edellisen testipaketin luodessaan uuden.

## Propien tuonti ilman instanssiyhteyttä [#spawning-props-offline]

Julkaistuja propeja voi tuoda maailmaan ilman instanssiyhteyttä, esimerkiksi paikallisessa testimaailmassa. Peli hakee propin tiedot rajapinnasta ja luo sen vain paikallisesti. Synkronointia ei tehdä. Propin tuonut pelaaja on sen omistaja, joten vain omistajalle tarkoitetut toiminnot suoritetaan.

Tavalliset tarkistukset pätevät edelleen. Maailman on sallittava propit, sisältösuodattimen on sallittava ne eikä maailma saa piilottaa niitä kyseiseltä pelaajalta. Pelaajakohtaiseen propirajaan lasketaan myös ilman instanssiyhteyttä tuodut propit.

Paikallisia ja instanssin propeja ei yhdistetä. Peli tuhoaa paikallisesti tuodut propit, kun yhteys instanssiin muodostuu, ja instanssissa tuodut propit, kun yhteys katkeaa.

## Testauksen käynnistysparametrit [#launch-options-for-testing]

Lisää käynnistysparametrit Steamissa pelin Properties-ikkunassa. [ChilloutVR Linuxissa](/linux) luettelee video- ja VR-parametrit.

| Käynnistysparametri | Vaikutus |
| --- | --- |
| `--xrloader=mockhmd` | Käynnistää pelin MockHMD-tilassa. |
| `--safe-mode` | Lataa oman avatarin ja kotimaailman sijaan oletusavatarin ja oletuskotimaailman sekä poistaa OSC-palvelimen käytöstä. Käytä parametria, jos avatar tai kotimaailma kaataa pelin. Voit tehdä saman avatarille ja maailmalle ilman parametria pitämällä näppäimiä Left Ctrl, Left Shift ja S pohjassa, kun peli siirtyy kirjautumisen jälkeen maailmaan. |
| `--profile=<name>` | Säilyttää kirjautumistiedot profiilin nimen mukaisessa erillisessä tiedostossa, joten testitili voi pysyä kirjautuneena päätilin rinnalla. Tiedostonimissä kielletyt merkit poistetaan. |
| `--videoplayer-debug` | Ottaa VLC-toiston yksityiskohtaisen lokituksen käyttöön. Käytä parametria maailman videosoittimen toimintahäiriön selvittämiseen. |
