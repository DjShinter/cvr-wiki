---
title: "Testaus- ja suorituskykytyökalut"
description: "Pelin työkalut sisällön testaamiseen ja optimointiin: Shader Performance Viewer, SPI-tukea vailla olevan sisällön vararenderöinti, MockHMD, ajonaikaiset gizmot, lokit, paikallinen testisisältö, Lookaliken esikatselu, propit ilman instanssiyhteyttä ja hyödylliset käynnistysasetukset."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR:n omilla työkaluilla sisältöä voi tarkistaa Unity-editorin lisäksi itse pelissä. Tässä kuvataan työkalujen sijaintia ja toimintaa, sisällön käsittelystä kertovia lokimerkintöjä sekä sitä, mitä muut pelaajat näkevät testauksen aikana.

Useimmat renderöintityökalut löytyvät Quick Menun Toolbox-välilehden Developer Tools -luokasta. Näitä ovat Toggle MockHMD, Force Multi-Pass ja Shader Performance Viewer -sivu.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer näyttää varjostimien kuormituksen lämpökarttana suoraan pelinäkymän päällä sekä työpöytätilassa että VR:ssä. Avaa Quick Menu, valitse Toolbox, sitten Developer Tools ja avaa Shader Performance Viewer -sivu. Työkalu otetaan käyttöön ja poistetaan käytöstä yläreunan suurella kytkimellä.

Työkalun kytkeminen päälle tai pois päältä lataa nykyisen maailman uudelleen. Kytkin lukittuu viideksi sekunniksi jokaisen painalluksen jälkeen. Kun työkalu otetaan käyttöön ensimmäisen kerran istunnon aikana, peli valmistelee kaikki varjostimet ennen maailman lataamista. Ensimmäinen uudelleenlataus voi siksi kestää huomattavasti pidempään. Valmisteluun kulunut aika näkyy lokirivillä, joka alkaa tekstillä `Shader warmup completed in`.

Työkalussa on neljä näkymää, joista vain yksi on kerrallaan käytössä. Aktiivisen näkymän painike on harmaana. Oletusnäkymä on Instructions.

| Näkymä | Mitä kukin pikseli näyttää | Lämpökartan oletusalue |
| --- | --- | --- |
| Instruction Visualizer | Pikselille suoritettujen varjostinkäskyjen kokonaismäärä kaikista pikseliin vaikuttaneista piirtokerroista. | 8192 |
| Texture Fetch Visualizer | Varjostimien kyseiselle pikselille tekemien tekstuurinäytteenottojen määrä. | 256 |
| Overdraw Visualizer | Kuinka monta kertaa pikseliin on kirjoitettu. | 128 |
| Surface Instruction Visualizer | Vain viimeksi pikseliin kirjoittaneen piirtokerran käskymäärä. Näkymästä selviää näkyvän pinnan varjostimen kuormitus ottamatta huomioon sen taakse jäävien pintojen kuormitusta. | 2048 |

Heatmap Range -liukusäädin määrittää lämpökartan ylärajan. Asteikko on eksponentiaalinen, ja alue määräytyy kaavalla `2^(16 × slider)`. Pienin asetus vastaa arvoa 16 ja suurin arvoa 65 536. Nykyinen luku näkyy liukusäätimen yläpuolella. Ylärajan ylittävät arvot näkyvät syaaneina. Näkymän valitseminen palauttaa liukusäätimen kyseisen näkymän oletusarvoon, joka näkyy taulukossa.

Käytä työkalua esimerkiksi seuraavassa järjestyksessä.

1. Lataa avatar tai maailma ja asetu paikkaan, josta sisältöä tavallisesti katsotaan.
2. Ota työkalu käyttöön ja odota maailman uudelleenlatausta.
3. Etsi raskain yksittäinen materiaali ensin Surface Instruction -näkymässä. Vaihda sitten Instructions-näkymään ja tarkista, miten päällekkäiset läpinäkyvät tehosteet kasvattavat kokonaiskuormitusta.
4. Tarkista Overdraw-näkymässä hiukkaset, hiusten tasogeometria, turkin kuorikerrokset ja päällekkäiset läpinäkyvät tasot, koska ne ovat tavallisimpia syitä siihen, että samaan pikseliin kirjoitetaan monta kertaa.
5. Poista työkalu käytöstä testin päätyttyä. Maailma latautuu jälleen uudelleen.

## Sisältö ilman single pass instanced -tukea [#content-without-single-pass-instanced-support]

Peli käyttää VR:ssä single pass instanced (SPI) -stereorenderöintiä. Ennen siihen siirtymistä koottu sisältö voi näkyä VR:ssä väärin, esimerkiksi vain toisessa silmässä. Rajapinta voi edelleen merkitä lähetetyn sisällön SPI-tukea vailla olevaksi, mutta peli ei enää varoita tällaisesta sisällöstä eikä korvaa sen varjostimia. Version 2026.6.0 julkaisutietojen mukaan ChilloutVR:n palvelimet korjaavat sisällön nykyään SPI-yhteensopivaksi (katso [Sisältösuodatus](/cck/content-filtering#shaders-without-single-pass-instanced-support)). Merkintä perustuu lähetetyn sisällön tietoihin. Peli ei tutki sen varjostimia.

| Tilanne | Toiminta |
| --- | --- |
| SPI-tukea vailla oleva maailma VR:ssä | Peli käyttää omaa monivaiherenderöintiään vararatkaisuna. VR-tilaan vaihtaminen tällaisessa maailmassa ei enää edellytä vahvistusta. |
| Työpöytätila | Yhteensopivuusratkaisuja ei käytetä. |

Developer Tools -luokan Force Multi-Pass -kytkin pakottaa renderöimään kaikki maailmat pelin omalla monivaiherenderöinnillä aivan kuten SPI-tukea vailla olevassa maailmassa. Asetus vaikuttaa vain VR:ssä, ja se kaksinkertaistaa renderöintityön. Peli pyytää vahvistuksen, kun asetus otetaan ensimmäisen kerran käyttöön. Vertaa asetuksen avulla sisällön ulkonäköä vararenderöinnin kanssa ja ilman sitä.

## MockHMD [#mockhmd]

MockHMD jäljittelee työpöytätilassa VR:n stereorenderöintiä vasemmalle ja oikealle silmälle, joten varjostimien toiminnan stereorenderöinnissä voi tarkistaa ilman VR-laseja. Valitse Developer Tools -luokasta Toggle MockHMD. Peli pyytää vahvistuksen ja VR-tilassa vielä toisen vahvistuksen, koska vaihto sulkee VR-tilan. Palaa tavalliseen työpöytätilaan valitsemalla sama toiminto uudelleen.

MockHMD:n ollessa käytössä peli kohtelee pelaajaa edelleen työpöytäpelaajana. Ohjaus ja valikot toimivat kuten työpöytätilassa. Edellisessä osiossa kuvatut SPI-tukea vailla olevan sisällön yhteensopivuusratkaisut eivät ole käytössä tässä tilassa. Tarkoitus on näyttää tarkasti, miltä sisällön omat varjostimet näyttävät stereorenderöinnissä. Samasta syystä muiden sisällöntuottajien vanha sisältö saattaa näkyä testin aikana väärin.

Pelin voi käynnistää suoraan MockHMD-tilaan käynnistysasetuksella `--xrloader=mockhmd`. CCK:ssa Unityssa näkyvää tyyppiä `CVRCameraRenderingMode` ja sen arvoa `MockHMD` ei ole WASM-skriptien käyttämässä rajapinnassa, joten sitä käyttävän skriptin koonti epäonnistuu (katso [CVR Camera](/wasm/api/cvr-camera)).

## Ajonaikaiset gizmot [#runtime-gizmos]

Ajonaikaiset gizmot näyttävät useiden CCK-komponenttien muodon ja tilan suoraan pelissä. Niillä näkyvät muun muassa laukaisualueet, osoittimien muodot, tarttumisalueet, vuorovaikutusetäisyydet, liike-emot, fysiikkaan vaikuttavat alueet ja vahinkosäteet. Gizmot ovat oletusarvoisesti pois käytöstä. Ota ne käyttöön valitsemalla Settings-valikon Experimental-välilehdeltä Runtime Gizmos. Samassa kohdassa on kytkin kullekin gizmotyypille erikseen.

| Asetus | Oletus | Vaikutus |
| --- | --- | --- |
| Enable Gizmos | pois | Pääkytkin. Mitään gizmoja ei piirretä, kun kytkin on pois päältä. |
| Render on Top | pois | Piirtää gizmot geometrian päälle, jolloin geometria ei peitä niitä. |
| Show Text | päällä | Piirtää joidenkin gizmojen tekstitunnisteet, kuten osoittimien ja laukaisimien tunnisteet. |
| Show Own Gizmos | päällä | Piirtää oman avatarin objektien gizmot. Poista asetus käytöstä, jos oman avatarin laukaisimet ja osoittimet haittaavat kohteen tarkastelua. |

Kaikki tyyppikohtaiset kytkimet ovat oletusarvoisesti päällä.

| Gizmotyypin asetus | Kohteet |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Kaikki osoittimet, mukaan lukien pelin pelaajille lisäämät osoittimet (katso [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Avatarin omat laukaisimet ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Propin omat laukaisimet ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) sekä [Object Health](/cck/components/object-health) -komponentin vahinkoluvut |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) ja [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Omia gizmoja piirtävät Lua-skriptit, katso [DebugAPI](/lua/api/debug-api) |

Osoittimien ja laukaisimien gizmot piirretään vain enintään 15 metrin etäisyydellä paikallisen pelaajan kamerasta. Laukaisimien gizmot piirretään avatarien ja propien laukaisimille. Maailman omien laukaisimien gizmoja ei piirretä.

Show Own Gizmos toimii objektin tason perusteella. Kun asetus on pois käytöstä, paikallisen pelaajan tasolle (taso 8, jolla oma avatar sijaitsee) piirrettävät gizmot ohitetaan.

### Yksittäisen objektin gizmon piilottaminen [#hiding-one-objects-gizmo]

Lisää `[NoGizmo]` mihin tahansa kohtaan GameObjectin nimessä, jotta peli ei piirrä kyseisen objektin komponenteille ajonaikaisia gizmoja. Isot ja pienet kirjaimet erotellaan, ja tarkistus tehdään vain kerran, kun komponentti otetaan ensimmäisen kerran käyttöön. Objektin nimeäminen uudelleen pelin aikana ei siis vaikuta. Merkintä koskee CVR Interactable-, CVR Pickup Object-, CVR Movement Parent-, Physics Influencer-, Force Applicator- ja CVR Damage Raycaster -komponentteja, jalkojen ja pyörien komponentteja sekä Lua-komponentteja. Osoittimien ja laukaisimien gizmot eivät riipu objektin nimestä, joten `[NoGizmo]` ei piilota niitä.

## Puuttuvasta sisällöstä kertovat lokit [#logs-that-explain-missing-content]

Experimental-välilehden kaksi muuta kytkintä lisäävät merkintöjä tiedostoon `Player.log` (katso tiedoston sijainti sivulta [Pelin lokit](/logs/)). Molemmat tuottavat vilkkaassa instanssissa paljon lokimerkintöjä, joten poista ne käytöstä testauksen päätyttyä.

| Asetus | Lokiin kirjattavat tiedot |
| --- | --- |
| Content Filter, Enable Verbose Logging | Jokainen avatarista, propista tai maailmasta poistettu komponentti ja käytöstä poistettu Unity Event -kutsu perusteluineen sekä kuhunkin latauksen yhteydessä tehtyyn tarkistukseen kulunut aika. Lokirivit on lueteltu kohdassa [Poistettujen kohteiden selvittäminen](/cck/allowed-components#finding-out-what-was-removed). |
| Synced Objects, Enable Verbose Logging | Synkronoituihin propeihin ja maailman objekteihin liittyvät rivit, jotka alkavat tekstillä `[sync]`. Näihin kuuluvat objektin omistaja ja omistajuuden ottanut pelaaja, väliin jääneet päivitykset (`missed 1 relay(s), asking for a resync`) sekä synkronointiarvon ja vastaavan Animator-parametrin arvon ero, josta kertova rivi päättyy tekstiin "so something is writing the parameter without going through the spawnable". |

Seuraavat lokirivit kirjoitetaan aina. Etsi niitä, jos avatar tai sen Lookalike ei näy.

| Lokirivi | Merkitys |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Paikallisen pelaajan suodattimet estivät avatarin lataamisen. Syyt ilmaistaan tunnisteilla, kuten `Visibility`, `Explicit`, `MaxDownloadSize` tai `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | Palvelin ilmoitti pelaajan avatarista. Rivi päättyy tekstiin `, failed job <id>`, jos palvelinkäsittely epäonnistui. |
| `Lookalike for avatar <id> could not be read: <reason>` | Ladattua Lookalike-tiedostoa ei voitu lukea (jos tiedoston lataaminen epäonnistui, lokissa näkyy sen sijaan `Unable to finish download job for lookalike/<id>`). Jos näin käy ensimmäisellä latauskerralla, paikallinen peliasiakas näyttää kyseiselle pelaajalle varahahmon. |
| `Lookalike for avatar <id> could not be created: <reason>` | Lookalike-tiedoston lukeminen onnistui, mutta tarkkuustasoa ei voitu muodostaa. Sama sääntö pätee tässäkin tapauksessa. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (tai `its rig could not be built`) | Wear Lookalike -toiminto epäonnistui. |

[Lookaliket](/avatars/lookalikes#log-lines) luettelee syyt ja [Palvelinkäsittely](/cck/content-filtering#server-processing) ne lokirivit, jotka kertovat lähetetyn sisällön käsittelyn epäonnistumisesta.

## Paikallisten buildien testaus [#testing-local-builds]

CCK:n Build & Test -painike kokoaa sisällön ja välittää sisältöpaketin käynnissä olevalle pelille linkillä `chilloutvr://test/...`. Näin sisältöä voi kokeilla lähettämättä sitä palvelimelle. Toiminto toimii avatareille ja maailmoille, ja HUD-näytössä näkyy "Loading local test avatar" tai "Loading local test world". Propien testaus ei toimi nykyisessä peliversiossa. HUD-näytössä näkyy "Loading local test prop", mutta prop ei ilmesty maailmaan eivätkä muut pelaajat saa mitään tietoa. Lähetä siis prop palvelimelle ja tuo se sitten maailmaan (tämä onnistuu myös ilman instanssiyhteyttä, katso [Propien tuonti ilman instanssiyhteyttä](#spawning-props-offline)).

Paikallisen testimaailman lataaminen katkaisee ensin yhteyden nykyiseen instanssiin. Pelaaja siirtyy yksin paikalliseen testi-instanssiin, ja instanssin tietosivulla lukee vain, ettei tietoja ole saatavilla.

### Paikalliset testiavatarit ja muut pelaajat [#local-test-avatars-and-other-players]

Jos paikallinen testiavatar ladataan verkkoinstanssissa, peli ilmoittaa palvelimelle avatarin vaihdosta paikallisena testinä lähettämättä sisältöpakettia. Muut pelaajat eivät lataa paikallista testiversiota. Heidän peliasiakkaansa näyttävät testaajan paikalla varahahmon testaajan omissa pelaajaväreissä (tai Lookaliken, jos palvelin lähettää sen). Nimikyltin alla näkyy tilana Incompatible.

Peli ei lähetä paikallista testiavataria käyttävän pelaajan Advanced Avatar Settings -tietoja, joten muut pelaajat eivät saa tämän parametriarvoja. Avatarin vaihtotiheyttä rajoitetaan. Jos sisältöä kootaan ja testataan liian nopeasti, HUD-näytössä näkyvät ilmoitukset "Switching avatar too fast" ja "Others still see your previous avatar".

Kun paikallinen testiavatar ladataan uudelleen, peli lataa sen samasta levyllä olevasta tiedostosta hakematta viimeksi palvelimelle lähetettyä avataria. Jos tiedosto on poistettu (CCK poistaa edellisen testipaketin luodessaan uuden), mitään ei ladata uudelleen ja tästä kirjoitetaan ilmoitus lokiin. Peli erottaa paikalliset testipaketit toisistaan tiedostonimen, koon ja viimeisen kirjoitusajan perusteella. Uusi samankokoinenkin testipaketti latautuu siten uutena pakettina.

### Oman Lookaliken esikatselu [#previewing-your-lookalike]

Palvelimelle lähetetyn avatarin tietosivun Lookalike-paneelissa oleva Wear Lookalike ottaa kyseisen avatarin Lookaliken käyttöön vain paikallisella peliasiakkaalla (katso [Lookaliket](/avatars/lookalikes#wearing-your-lookalike)). Muille pelaajille tämä näkyy paikallisena testinä. He näkevät varahahmon ja tilan Incompatible, eikä peli lähetä heille avatarin asetuksia. Reload Avatar päättää esikatselun lataamalla aiemmin käytössä olleen avatarin. Myös avatarin vaihtaminen päättää esikatselun.

## Propien tuonti ilman instanssiyhteyttä [#spawning-props-offline]

Palvelimelle lähetettyjä omia propeja voi tuoda maailmaan ilman instanssiyhteyttä, esimerkiksi paikallisessa testimaailmassa. Kun prop tuodaan maailmaan ilman yhteyttä, peli hakee sen tiedot rajapinnasta ja luo sen vain paikallisesti. Mitään ei synkronoida, ja paikallinen pelaaja katsotaan propin maailmaan tuoneeksi pelaajaksi, joten vain omistajalle tarkoitetut toiminnot suoritetaan myös tässä tilanteessa.

Jos propin käsittely on vielä kesken ChilloutVR:n palvelimilla, HUD-näytössä näkyy ilmoitus Prop is being processed. Prop ilmestyy maailmaan käsittelyn valmistuttua, jos pelaaja on edelleen samassa maailmassa. Jos käsittely epäonnistui tai on keskeytetty, HUD-näytössä näkyy Cannot spawn prop ja syy (katso [Palvelinkäsittely](/cck/content-filtering#server-processing)).

Tavalliset tarkistukset ovat edelleen voimassa. Maailman ja pelaajan sisältösuodattimen on sallittava propit, eikä maailma saa piilottaa niitä kyseiseltä pelaajalta. Pelaajakohtaiseen propirajaan lasketaan myös ilman instanssiyhteyttä maailmaan tuodut propit.

Ilman instanssiyhteyttä tuodut propit ja instanssiin tuodut propit eivät koskaan ole yhtä aikaa käytössä. Peli tuhoaa ilman yhteyttä tuodut propit heti instanssiyhteyden muodostuessa ja instanssissa tuodut propit yhteyden katketessa.

## Testauksen käynnistysasetukset [#launch-options-for-testing]

Lisää käynnistysasetukset Steamissa pelin Ominaisuudet-ikkunassa. [ChilloutVR Linuxissa](/linux) luettelee videon ja VR:n käynnistysasetukset.

| Käynnistysasetus | Vaikutus |
| --- | --- |
| `--xrloader=mockhmd` | Käynnistää pelin MockHMD-tilassa. |
| `--safe-mode` | Lataa pelaajan oman avatarin ja kotimaailman sijaan oletusavatarin ja oletuskotimaailman sekä poistaa OSC-palvelimen käytöstä sen asetuksista. Käytä käynnistysasetusta, jos avatar tai kotimaailma kaataa pelin. Pidä ilman käynnistysasetusta vasenta Ctrl-näppäintä, vasenta Shift-näppäintä ja S-näppäintä pohjassa, kun peli siirtyy kirjautumisen jälkeen maailmaan. Tällöin peli lataa myös oletusavatarin ja oletuskotimaailman. |
| `--profile=<name>` | Säilyttää kirjautumistiedot erillisessä profiilin nimen mukaisessa tiedostossa, joten päätilin rinnalla voi pysyä kirjautuneena testitilille. Tiedostonimissä kielletyt merkit poistetaan. |
| `--videoplayer-debug` | Ottaa VLC-videotoiston taustajärjestelmän yksityiskohtaisen lokituksen käyttöön. Tästä on apua maailman videosoittimen toimintahäiriöiden selvittämisessä. |
