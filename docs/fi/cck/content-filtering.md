---
title: "Sisällön suodatus"
description: "ChilloutVR:n sisältöjen lataus: avatarien, propien ja maailmojen suodatusasetukset, kokorajat, estot, Lookaliket, palvelinkäsittely ja varjostinsuodatus."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Jokainen avatar, prop ja maailma kulkee pelin sisältösuodattimen läpi skeneen latautuessaan. Peli poistaa kielletyt komponentit sekä ne, jotka katsoja on poistanut käytöstä asetuksissaan, korvaa tarvittaessa varjostimia ja kopioi materiaaleja ladattua kopiota varten. Suodatuksen tunteminen auttaa ymmärtämään, miksi editorissa toimiva ominaisuus katoaa pelissä, ja tekemään sisältöä, joka näkyy muille pelaajille tarkoitetulla tavalla.

## Sisällön latauksen vaiheet [#what-happens-when-content-loads]

1. Jos sisällön käsittely ChilloutVR:n palvelimilla on vielä kesken, peli odottaa ensin sen valmistumista (katso [Palvelinkäsittely](#server-processing)).
2. Ennen avatarin lataamista verkosta peli tarkistaa, saako avatar ylipäätään näkyä katsojalle. Tarkistuksessa huomioidaan pelaajan omat moderointivalinnat, sisältötunnisteet, Show Avatars for -asetus sekä ladattavan tiedoston ja puretun sisällön kokorajat. Jos avatar ei saa näkyä, peli ei lataa sitä verkosta. Katsoja näkee sen käyttäjän Lookaliken tai varahahmon, ja eston syy näkyy avatarin käyttäjän nimikyltissä (katso [Estetty sisältö, Lookaliket ja nimikyltin tila](#blocked-content-lookalikes-and-the-nameplate-status)). Oma avatar ladataan aina verkosta, eikä siihen sovelleta omia kokorajoja. Latauksen aikana siihen sovelletaan kuitenkin aikuisille tarkoitetun sisällön asetusta sekä sisältötunnisteiden suodatusta, jos Filter Own Avatar on käytössä (katso [Aikuisille tarkoitettu sisältö ja sisältötunnisteet](#mature-content-and-content-tags)). Jos ne estävät oman avatarin, sen tilalle tulee punaisena hologrammina näkyvä varahahmo.
3. Sisältöpakettia ladatessaan peli lukee, onko lähetys merkitty SPI-tukea vailla olevaksi. Merkintä ei enää muuta avatareja tai propeja. Maailmassa se määrää ainoastaan, käytetäänkö VR-tilassa usean renderöintikierroksen vararatkaisua (katso [Varjostimet ilman single pass instanced -tukea](#shaders-without-single-pass-instanced-support)). Peli ei enää tee [vanhan sisällön korjauksia](#legacy-content-fixes) vanhoihin sisältöpaketteihin.
4. Peli poistaa kerran kustakin sisältöpaketista kaikki komponenttityypit, joita kyseisessä sisältötyypissä ei sallita (luettelot sivulla [Sallitut komponentit](/cck/allowed-components)), poistaa kielletyt Unity Event -kutsut käytöstä, palauttaa jokaisen GameObjectin tunnisteeksi `Untagged` ja korjaa tasot.
5. Peli valmistelee jokaisen luodun kopion katsojalle. Se soveltaa katsojan suodatusasetuksia, tarkistaa kopiokohtaiset lukumäärärajat, siirtää avatarit pelaajatasoille ja kopioi tarvittaessa materiaalit. Kun paljon sisältöä latautuu kerralla, peli jakaa työn usealle ruudulle, joten sisällön ilmestyminen voi kestää hetken.
6. Jos kopion valmistelu epäonnistuu, peli poistaa avatarin ja katsojat näkevät sen tilalla punaisen hologrammin muotoisen varahahmon. Avatarin käyttäjän nimikyltissä lukee Failed to load. Jos vain yhden komponentin käsittely epäonnistuu, peli poistaa sen ja jatkaa muun sisällön käsittelyä.

Maailmat käyvät vaiheet 4 ja 5 läpi samalla kertaa skenen latautuessa ja myöhemmin uudelleen jokaisen luotavan prefabin kohdalla. Katsojan suodatusasetukset eivät koske maailmoja, joten alla olevat asetukset eivät poista maailmoista mitään.

## Suodatusasetukset [#filter-settings]

Jokainen pelaaja määrittää suodattimet Settings-valikon Content Filters -välilehdellä, jossa avatareille ja propeille on omat luettelonsa. Osa avatarien törmäysasetuksista sijaitsee Interactions-välilehdellä. Suodattimissa on kolme vaihtoehtoa.

| Valinta | Merkitys |
|--------|---------|
| Hide (törmäysasetuksissa Disable) | Poistetaan kaikkien pelaajien sisällöstä. |
| Friends | Poistetaan, ellei avatar ole kaverin käytössä tai prop kaverin maailmaan tuoma. Oma avatar ja omat propit rinnastetaan kaverin sisältöön. |
| Show (törmäysasetuksissa Everyone) | Säilytetään aina. |

Taulukossa näkyvät kunkin asetuksen vaikutus ja oletusarvo. Tyhjä propin oletusarvo tarkoittaa, ettei vastaavaa asetusta ole propeille.

| Valikon asetus | Poistettava sisältö tai toiminto | Avatarin oletus | Propin oletus |
|--------------|-----------|----------------|--------------|
| Loud Audio | Kaikki `AudioSource`-komponentit, kaikki [CVR Particle Sound](/cck/components/cvr-particle-sound) -komponentit ja kaikki äänisuodattimet äänenvoimakkuudesta riippumatta | Show | Show |
| Audio Filters | Unityn äänisuodattimet (chorus, distortion, echo, high pass, low pass ja reverb) sekä `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Avatarin tai propin `AudioSource`- ja [CVR Particle Sound](/cck/components/cvr-particle-sound) -komponentit merkitään lyhyen kantaman äänilähteiksi. Mitään ei poisteta (katso [Ääni](#audio)). | Show | Show |
| Particle Systems | `ParticleSystem`, sen renderöijä ja voimakentät | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`. Lisäksi hiukkasjärjestelmien Lights-moduuli poistetaan käytöstä. | Show | Show |
| Collider/Trigger (propeilla kohdassa Prop Animator Triggers Interaction) | Box Collider, Capsule Collider, Sphere Collider ja Mesh Collider sekä avatareilla Wheel Collider | Show | Show |
| Enable Colliders (avatareilla Interactions-välilehdellä, propeilla Prop Physics Intercollision) | Avatareilta kaikki törmäyttimet oman avatarin laukaisutörmäyttimiä lukuun ottamatta. Propeilta kiinteät törmäyttimet. Laukaisutörmäyttimet ja Wheel Collider -komponentit säilyvät, mutta ne eivät enää törmää paikalliseen pelaajaan. | Everyone | Everyone |
| Enable Selfcollision (Interactions-välilehden kytkin) | Oman avatarin kiinteät törmäyttimet, kun asetus on pois käytöstä | On | |
| Enable Particle Collision (avatareilla Interactions-välilehdellä, propeilla Prop Physics Intercollision) | Hiukkasten törmäykset paikallisen pelaajan tason kanssa | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone sekä Magica Clothin Bone Cloth ja Bone Spring | Show | Show |
| Cloth Dynamics | Magica Clothin Mesh Cloth | Show | Show |
| Dynamics Colliders | Dynamic Bonen ja Magica Clothin törmäyttimet | Show | Show |
| Enable Movement Parent (Interactions-välilehti, yhteinen asetus avatareille ja propeille) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Unityn ja Magican tuulialueet | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Varjostimet korvataan poistamatta komponentteja (katso jäljempänä). | Show | Show |
| Scripts | Lua-skriptit eivät käynnisty. Skriptaushaarassa myös WASM-skriptit poistetaan. | Friends | Friends |

Osa valikon työkaluvihjeistä kuvaa asetusten vaikutusta epätarkasti. Loud Audio poistaa kaikki äänilähteet niiden voimakkuudesta riippumatta, ja Long Range Audio lyhentää äänen kantamaa poistamatta äänilähdettä.

Skriptaushaarassa (public-scripting) Scripts-suodatin poistaa WASM-skriptit avatareista ja propeista kokonaan sellaiselta katsojalta, jonka asetus piilottaa ne. Oletusasetuksilla skriptit jäävät siis toimimaan avatarin käyttäjällä tai propin maailmaan tuoneella pelaajalla sekä heidän kavereillaan. Maailmoihin ei koskaan sovelleta näitä suodatusasetuksia, joten maailmaskriptit toimivat kaikilla.

Quick Menu -valikon pelaajaluettelossa Avatar Visibility tarjoaa vaihtoehdot Force Hide, Force Lookalike, Use Content Filter (oletus) ja Force Show. Prop Visibility -asetuksen vaihtoehdot ovat Force Hide, Use Content Filter ja Force Show. Jos pelaaja pakottaa avatarin näkyviin omissa moderointivalinnoissaan (Force Show joko pelaajalle tai kyseiselle avatarille), kamerat, valot, dynaamiset luut, dynaaminen mesh, dynamiikan törmäyttimet ja skriptit säilyvät suodatusasetuksista riippumatta. Äänen, hiukkasten, törmäyttimien ja varjostimien suodatus pysyy käytössä. Propin Force Show ei suojaa mitään näistä suodatukselta.

Filter Own Avatar (oletuksena käytössä) soveltaa suodattimia omaan avatariin samoin kuin kaverin avatariin. Kun asetus on pois käytöstä, peli käsittelee omaa avataria kuin sille olisi valittu Force Show. Huomioi tämä testauksessa, sillä oman avatarin näkyvät ominaisuudet riippuvat omista Friends-asetuksista.

Oletushaarassa `public` Lua- ja WASM-skriptit puuttuvat sallittujen komponenttien luettelosta kokonaan, joten peli poistaa ne kaikista avatareista, propeista ja maailmoista. Ne toimivat vain skriptaushaarassa (public-scripting).

Avatarin suodatuksen läpäiseviin törmäyttimiin lisätään kinemaattinen `Rigidbody` ilman painovoimaa, jos niillä ei vielä ole sellaista. Oman avatarin lonkkaluun alla olevat kiinteät törmäyttimet poistetaan aina, jotta ne eivät työnnä paikallista pelaajaa. Avatarien ja propien hiukkaset eivät koskaan törmää tasoon 2 (`Ignore Raycast`), ja törmäyttimen voima rajataan enintään arvoon `1000000`.

Show Lookalikes for (Nobody, Friends tai Everyone, oletuksena Everyone, tallennetaan nimellä `ContentFilterLookalikes`) ei poista mitään. Asetus määrää, keiden pelaajien Lookalike näkyy piilotetun avatarin tilalla. Muiden pelaajien kohdalla näkyy varahahmo (katso [Lookaliket](/avatars/lookalikes)).

### Kokorajat [#size-limits]

Pelaaja määrittää lisäksi kaksi kokorajaa avatareille ja kaksi propeille. Ladattavan tiedoston kokoraja on oletuksena `200` Mt (`ContentFilterMaxDownloadSize`, propeilla `ContentFilterPropsMaxDownloadSize`) ja puretun sisällön kokoraja `500` Mt (`ContentFilterMaxDecompressedSize` ja `ContentFilterPropsMaxDecompressedSize`). Yksi megatavu vastaa tässä 1 048 576 tavua. Ladattavan sisällön koko tarkoittaa tiedostokokoa. Puretun sisällön koko on ChilloutVR:n palvelimien lähetykselle ilmoittama arvo, jota version 2026.6.0 julkaisutiedoissa kuvataan arvioiduksi muistinkulutukseksi. Peli tarkistaa ensin tiedostokoon. Raja-arvo `0` tarkoittaa rajatonta kokoa, ja lähetys, jonka purettua kokoa ei ole ilmoitettu, läpäisee aina kyseisen tarkistuksen. Jos pelaaja oli valinnut rajan vanhassa, vain yhden kokorajan sisältäneessä asetuksessa, se säilyy ladattavan tiedoston kokorajana.

Kokorajoja ei tarkisteta koskaan oman avatarin, Build & Test -avatarin, omilla moderointivalinnoilla näkyviin pakotetun avatarin tai propin eikä maailman kohdalla. Omiin propeihin sovelletaan omia kokorajoja, kun omien propien suodatus (`PlayerLocalPropFiltering`, oletuksena käytössä) on päällä. Peli estää rajan ylittävän propin tuomisen maailmaan ja näyttää ilmoituksen Prop spawn refused, "Over your max download size" tai "Over your max decompressed size". Jos rajan ylittävä prop silti saapuu, peli poistaa sen ja näyttää ilmoituksen Your prop was removed.

## Suodatuksessa sovellettavat rajat [#limits-applied-while-filtering]

Peli laskee tiettyjen komponenttien määrät jokaisesta ladatusta kopiosta ja poistaa sallitun määrän ylittävät komponentit. Avatareissa ja propeissa saa olla 100 äänilähdettä ja 100 äänisuodatinta, ja kussakin propissa yksi videosoitin. Muut lukumäärärajat sekä pelaajan käyttöön otettavissa olevat kokeelliset Advanced Safety -rajat on kuvattu sivulla [Sisällön rajat](/cck/content-limits).

## Ääni [#audio]

Kopion valmistelun aikana jokainen `AudioSource` ohjataan avatarien, propien tai maailmojen äänimikseriryhmään ja saa alkuarvon prioriteetilleen. Maailmoilla arvo on 64, avatareilla 128 ja propeilla 192. Peli asettaa prioriteetin kerran latauksen yhteydessä ja jättää sen sen jälkeen ennalleen.

Avatarien ja propien äänilähteissä Spatialize on aina käytössä Spatial Blend -arvosta riippumatta, ja ääni kulkee pelin äänen tilallistajan kautta. Peli asettaa tilallistajassa kantamarajaksi avatarien äänilähteille 40 m, propien äänilähteille 80 m ja lyhyen kantaman äänilähteille 15 m. Äänilähde on lyhyen kantaman lähde, kun katsojan Long Range Audio -asetus piilottaa pitkän kantaman äänet kyseiseltä avatarilta tai propilta. Itse äänilähde säilyy. Maailmojen äänilähteet säilyttävät sisällöntuottajan määrittämän Spatialize-asetuksen. [CVR Particle Sound](/cck/components/cvr-particle-sound) -komponentin ääniin sovelletaan samoja sääntöjä sen mukaan, kuuluvatko ne avatariin, propiin vai maailmaan.

## Estetty sisältö, Lookaliket ja nimikyltin tila [#blocked-content-lookalikes-and-the-nameplate-status]

Kun avatarin lataaminen katsojalle epäonnistuu tai estetään, peli ei enää näytä vanhaa vara-avataria, johon eston syy oli kirjoitettu. Katsoja näkee avatarin käyttäjän [Lookaliken](/avatars/lookalikes) tai varahahmon, pelin oman sijaismallin, joka on sävytetty avatarin käyttäjän pelaajaväreillä. Syy näkyy tilarivinä avatarin käyttäjän nimikyltissä. Jos käytössä on Generic-avatar, humanoidimallinen Lookalike tai varahahmo korvataan pelin yleisellä sijaismallilla.

Lookalike näytetään vain, jos kaikki eston syyt kuuluvat seuraaviin. Yhteensopimaton sisältö, Build & Test -avatar tai Lookaliken esikatselu, jompikumpi kokoraja, Show Avatars for -asetus, Flashing Effects-, Screen Effects- tai Jumpscare-tunnisteet, palvelinkäsittely tai Force Lookalike. Jos sisällöntuottaja on merkinnyt, ettei Lookalike sisällä mitään avatarin tunnisteiden kuvaamaa sisältöä, myös aikuisille tarkoitettu sisältö sekä Explicit-, Suggestive-, Violence-, Gore- ja Horror-tunnisteet sallivat Lookaliken näyttämisen. Force Lookalike -valintaa lukuun ottamatta katsojan Show Lookalikes for -asetuksen on sallittava Lookaliket kyseiselle avatarin käyttäjälle. Avatarin näkyvyyden pakottaminen pois näyttää aina varahahmon. Myös katsoja, jonka avatarin kopion lataaminen epäonnistui, näkee varahahmon punaisena hologrammina.

Vanhan vara-avatarin tekstejä vastaavat seuraavat nimikyltin tilat.

| Vanha vara-avatarin teksti | Nimikyltin tila |
|---------------------------------|------------------|
| Not Logged In | Not logged in, omassa nimikyltissä kirjautumishuoneessa |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, joka kattaa myös epäonnistuneen palvelinkäsittelyn ja tilanteen, jossa avatarin käyttäjän oma peliasiakas ei saanut ladattua avataria |
| Content Incompatible | Incompatible, joka kattaa myös Build & Test -avatarit ja nykyisin Lookaliken esikatselut |
| Blocked by Max Size | Download size tai Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, myös pakotetusti piilotetun avatarin tila |
| Avatar Blocked by Visibility | Visibility, Show Avatars for -asetuksen perusteella |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tunnisteiden nimet) | Tunnisteen nimi, jonka perässä on ` +`, kun estoon on muitakin syitä |

Uudet tilat kertovat latauksen etenemisestä ja pelaajan omista moderointivalinnoista. Niitä ovat Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike ja Shown. Sivulla [Lookaliket](/avatars/lookalikes#the-nameplate-status) on kaikkien tilojen luettelo selityksineen.

Kun oman avatarin lataaminen epäonnistuu, pelaajan omana avatarina näkyy punainen hologrammi varahahmosta. Lookalikea ja varahahmoa ei suodateta eikä valmistella avatarin tapaan. Ne renderöidään samoilla pelaajatasoilla, omalla pelaajalla tasolla `PlayerLocal` (8) ja muilla pelaajilla tasolla `PlayerNetwork` (10).

Propeilla ei ole varamallia. Estettyä propia ei tuoda maailmaan. Jos kyseessä on oma prop, HUD-näytöllä näkyy Your prop was removed sekä syy ("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size" tai tunnisteiden nimet). Omat propit ohittavat näkyvyyssuodattimen, eikä järjestelmän maailmaan tuomaa propia koskaan estetä.

## Aikuisille tarkoitettu sisältö ja sisältötunnisteet [#mature-content-and-content-tags]

Tunnisteet tulevat lähetyksen yhteydessä määritetyistä sisällön metatiedoista. Tunnisteita ovat `Gore`, `Horror`, `Jumpscare`, `Explicit` (alastomuus), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` ja `LongRangeAudio`. Peli tarkistaa ne seuraavassa järjestyksessä.

1. Jos pelaaja on valinnut omissa moderointivalinnoissaan Force Lookalike joko toiselle pelaajalle tai tämän avatarille, näkyviin tulee ennen muita tarkistuksia Lookalike tai sen puuttuessa varahahmo. Nimikyltin tila on Lookalike. Jos avatarilla on tunniste `Explicit` tai `Gore` eikä pelaaja ole sallinut aikuisille tarkoitettua sisältöä, avatar estetään aikuisille tarkoitettuna sisältönä (tila Mature). Omaan avatariin ei koskaan sovelleta pakotettua näyttövalintaa.
2. Pakotetusti piilotettu avatar tai prop estetään. Avatarin tila on Self Moderation, ja propista tulee ilmoitus Prop Blocked by Self Moderation.
3. Tunnisteella `Explicit` tai `Gore` merkitty sisältö on tarkoitettu aikuisille. Jos pelaaja ei ole sallinut aikuisille tarkoitettua sisältöä (tilillä on oltava avattu käyttöoikeus ja sen on oltava käytössä), sisältö estetään ja tilaksi tulee Mature (propeilla Prop Blocked for Mature Content). Omilla moderointivalinnoilla pakotettu näyttäminen ei ohita tätä tarkistusta.
4. Tästä eteenpäin pakotetusti näkyviin valittu sisältö näytetään.
5. Kukin tunnisteista `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` ja `Jumpscare` estää sisällön, jos vastaava Avatar Tag Blocking- tai Prop Tag Blocking -kohdan asetus piilottaa sen kyseiseltä avatarin käyttäjältä tai propin maailmaan tuoneelta pelaajalta. Asetusten Explicit ja Gore, Death, Cruelty oletusarvo on Hide, muiden Show.
6. Show Avatars for- tai Show Props for -asetusta sovelletaan (tila Visibility). Oma avatar ja omat propit ohittavat tämän tarkistuksen.
7. Tarkistukset läpäisseiden avatarien ja propien kokoa verrataan ensin ladattavan tiedoston kokorajaan ja sitten puretun sisällön kokorajaan. Pakotetusti näkyviin valittu sisältö ja oma avatar ohittavat kokotarkistuksen.

Vaiheet 5 ja 6 voivat molemmat estää sisällön, jolloin nimikyltin tilassa lukee ensin Visibility ja sen perässä ` +`. Avatareilla Lookaliken näyttäminen on silti mahdollista seuraavissa tilanteissa: Force Lookalike, Visibility, kokorajat sekä Flashing Effects-, Screen Effects- ja Jumpscare-tunnisteet. Force Lookalike -valintaa lukuun ottamatta tämä edellyttää myös, että katsojan Show Lookalikes for -asetus sallii Lookaliket kyseiselle avatarin käyttäjälle. Aikuisille tarkoitetun sisällön ja muiden tunnisteiden kohdalla Lookalike näytetään vain, jos sisällöntuottaja on merkinnyt, ettei Lookalike sisällä mitään avatarin tunnisteiden kuvaamaa sisältöä. Pakotetusti piilotetun avatarin tilalla näkyy aina varahahmo. Katso tarkemmat tiedot sivulta [Lookaliket](/avatars/lookalikes#content-tags-and-filters).

`LoudAudio`- ja `LongRangeAudio`-tunnisteet eivät koskaan estä kokonaista avataria tai propia. Yllä olevan taulukon äänisuodattimet vaikuttavat komponentteihin niiden tunnisteista riippumatta.

Avatarin [Advanced Tagging](/cck/components/cvr-avatar) -ominaisuudella voi merkitä yksittäisiä GameObjecteja. Merkinnät vaikuttavat vain, kun Enable Advanced Tagging (`enableAdvancedTagging`) on käytössä. Muussa tapauksessa kaikki jäljempänä kuvatut tarkistukset ohittavat täytetynkin luettelon. Kopion valmistelussa peli tuhoaa jokaisessa katsojan suodattamia tunnisteita sisältävässä merkinnässä määritetyn kohteen ja aktivoi sen `fallbackGameObject`-objektin. Myös tunnisteella `Explicit` tai `Gore` merkityt kohteet poistetaan, jos katsoja ei ole sallinut aikuisille tarkoitettua sisältöä. Jos tilillä ei ole avattua käyttöoikeutta, ne poistetaan jo sisältöpaketin latautuessa.

## Palvelinkäsittely [#server-processing]

ChilloutVR:n palvelimet käsittelevät lähetetyt avatarit, propit ja maailmat. Jos rajapinta ilmoittaa lähetyksen olevan vielä käsittelyssä, peli odottaa käsittelytehtävän valmistumista ilman aikarajaa ennen tiedoston lataamista. Version 2026.6.0 julkaisutietojen mukaan palvelinkäsittely korjaa sisällön toimimaan nykyisessä Unity-versiossa ja muokkaa SPI-tukea vailla olevia varjostimia niin, että ne renderöityvät VR:ssä. Build & Test -sisältöpaketti ladataan omalta levyltä, eikä sitä käsitellä palvelimilla.

| Sisältö | Käsittelyn aikana | Käsittely epäonnistui | Käsittely keskeytetty |
|---------|-----------------------|-------------------|-------------------|
| Maailma | Latausilmaisimessa lukee Server Processing World. | HUD-ilmoitus World unavailable, "Processing it failed, job <id>". Latausilmaisimessa lukee Processing Failed. | HUD-ilmoitus World unavailable, "Processing is paused for maintenance". Latausilmaisimessa lukee Processing Paused. |
| Oma avatar | Pelaajan avatarina näkyy varahahmo ja omassa nimikyltissä lukee Processing. | HUD-ilmoitus Avatar unavailable, "Processing it failed, job <id>". Pelaajan avatarina näkyy punainen hologrammi varahahmosta. | HUD-ilmoitus Avatar unavailable, "Processing is paused for maintenance". Pelaajan avatarina näkyy punainen hologrammi varahahmosta. |
| Toisen pelaajan avatar | Pelaajan nimikyltissä lukee Processing, ja tämän avatarin tilalla näkyy Lookalike tai varahahmo. | Failed to load, varahahmo punaisena hologrammina | Processing paused, varahahmo |
| Prop instanssissa | Prop pysyy kaikilla lataustilassa, kunnes käsittely on valmis, ja latautuu sen jälkeen. | Propin maailmaan tuonut pelaaja näkee ilmoituksen Your prop was removed, "Processing it failed, job <id>", ja prop poistetaan. | Prop ei lataudu. |
| Offline-tilassa maailmaan tuotu prop | HUD-ilmoitus Prop is being processed, "It spawns once it's ready". Prop ilmestyy vain, jos pelaaja on vielä samassa maailmassa. | HUD-ilmoitus Cannot spawn prop, "Processing it failed, job <id>". | HUD-ilmoitus Cannot spawn prop, "Processing is paused for maintenance". |

Estetystä propin tuomisesta maailmaan voi tulla myös ilmoitus Prop spawn refused, jonka yhteydessä lukee "Prop is being processed", "Processing it failed" tai "Processing is paused for maintenance". Maailman epäonnistuneesta käsittelystä lokiin kirjautuu `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, keskeytetystä käsittelystä `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` ja propin epäonnistuneesta käsittelystä `Prop <prop id> (<instance id>) failed processing, job <id>`. Ilmoita käsittelytehtävän tunniste, kun raportoit epäonnistuneesta lähetyksestä.

## Mukautettujen varjostimien suodatus [#custom-shader-filtering]

Kun Custom Shaders -asetus piilottaa avatarin tai propin varjostimet, jokainen kopion materiaali saa oman instanssin, jonka varjostin haetaan uudelleen nimellä metodilla `Shader.Find`. Jos samanniminen varjostin löytyy, materiaali käyttää sitä. Muussa tapauksessa materiaalille otetaan käyttöön Unityn `Standard`-varjostin. Käsittelyyn kuuluvat myös materiaalit, joita käytetään vain animaatioiden materiaalivaihdoissa, joten materiaalin vaihtaminen animaatiolla ei palauta alkuperäistä varjostinta. Valikkojen avatarin esikatselussa sovelletaan vain hiukkasten ja mukautettujen varjostimien suodattimia.

Koska `Standard` säilyttää omien ominaisuuksiensa kanssa samannimiset ominaisuudet, materiaali näyttää korvaamisen jälkeen edelleen suunnilleen oikealta, jos sen päätekstuuri on tallennettu ominaisuuteen `_MainTex` ja väri ominaisuuteen `_Color`.

## Varjostimet ilman single pass instanced -tukea [#shaders-without-single-pass-instanced-support]

ChilloutVR käyttää VR:ssä single pass instanced (SPI) -stereorenderöintiä. Vanhaa rinnakkaisiin kuvapuoliskoihin perustuvaa stereorenderöintiä varten kirjoitetut varjostimet voivat näkyä vain toisessa silmässä. Rajapinta voi yhä merkitä lähetyksen SPI-tukea vailla olevaksi, mutta tietosivuilla ei enää varoiteta siitä, eikä peli korvaa SPI-tukea vailla olevien avatarien ja propien varjostimia missään maailmassa. Version 2026.6.0 julkaisutietojen mukaan ChilloutVR:n palvelimet muokkaavat nykyisin SPI-tukea vailla olevaa sisältöä renderöitymään SPI-tilassa.

Jos peli käsittelee maailmaa edelleen SPI-tukea vailla olevana, VR:ssä käytetään usean renderöintikierroksen vararatkaisua. Kumpikin silmä renderöidään omalla kamerallaan, ja globaali varjostimen avainsana `CVR_NON_SPI_HACK` on käytössä. Lokiin tulee `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Siirtyminen VR-tilaan tällaisessa maailmassa ei enää edellytä pelaajan vahvistusta. Työpöytätilaan tämä ei vaikuta, joten testaa vanha sisältö VR:ssä.

## Vanhan sisällön korjaukset [#legacy-content-fixes]

Nykyinen peliversio ei enää korjaa vanhoja sisältöpaketteja latauksen aikana. Jos `MeshCollider`-komponentin meshiä ei voi lukea, peli jättää sen ennalleen. SPI-tukea vailla olevaksi merkitty sisältö säilyttää varjostimensa. Unity 2019:llä koottujen maailmojen maastossa kasvavan ruohon varjostinta ei enää vaihdeta takaisin sisältöpaketin tuulessa huojuvan ruohon varjostimeen. Ennen Unity 6:ta kootun sisällön TextMeshPro-teksteille ei enää aseteta `keepGammaVertexColors`-arvoa. Version 2026.6.0 julkaisutietojen mukaan ChilloutVR:n palvelimet korjaavat lähetykset nykyiselle Unity-versiolle (katso [Palvelinkäsittely](#server-processing)). Ennen Unity 6:ta kootuissa maailmoissa TextMeshPro-materiaalien varjostimet haetaan edelleen uudelleen nimen perusteella.

Unityn on pystyttävä lukemaan mesh, jotta se voi luoda siitä Mesh Collider -törmäyttimen, kun Cooking Options poikkeaa oletusasetuksista tai skaalaus ei ole sama kaikilla akseleilla. Ota tällaisissa mesheissä Read/Write käyttöön, sillä peli ei enää luo niistä luettavaa kopiota.

## Materiaalien instansointi [#material-instancing]

Avatarit ja propit eivät aina saa omaa kopiota jokaisesta materiaalista. Kun Minimal Instancing on käytössä (Settings, Experimental, Content Filter, oletuksena käytössä), ladattu kopio saa oman instanssin vain renderöintitekstuuria käyttävästä materiaalista. Kaikki materiaalit kopioidaan, jos sisällössä on Lua- tai WASM-skripti, mukautettujen varjostimien suodatin korvaa sen varjostimet tai pelaaja poistaa asetuksen käytöstä. Muutoin saman avatarin tai propin kaikki ladatut kopiot käyttävät sisältöpaketin jaettuja materiaaleja.

Myös kopioitujen materiaalien renderöintitekstuureista, kameroiden kohdetekstuureista ja videosoittimien lähtötekstuureista tehdään omat kopiot. Reaaliaikaiset Custom Render Texture -tekstuurit päivittää peli Unityn sijaan. Jos yksikin materiaali kopioidaan, myös Animator-ohjain kopioidaan, jotta materiaaleja vaihtavat animaatiot viittaavat kopioihin. Maailmoille ei koskaan luoda kopiokohtaisia materiaaleja.

Käytännössä kaikki jaettuun materiaaliin tehtävät muutokset vaikuttavat instanssin jokaiseen kopioon. [CVR Material Driver](/cck/components/cvr-material-driver) kirjoittaa jaettuun materiaaliin. Jos tarkoituksena on muuttaa vain yksittäisen avatarin ulkoasua, animoi materiaalin ominaisuuksia renderöijässä. Unity soveltaa niitä renderöijäkohtaisesti muuttamatta materiaaliresurssia.

## Muut suodatuksessa aina tehtävät muutokset [#other-things-the-filter-always-does]

| Sisältö | Muutos |
|----|--------|
| Kaikki sisältö | Jokaisen GameObjectin tunnisteeksi tulee `Untagged`. Peli poistaa käytöstä UnityEvent-kutsut, joista puuttuu kohde, joiden tyyppiä tai metodia ei sallita kyseisessä sisältötyypissä tai joiden kohdeobjekti on sisällön ulkopuolella. |
| Avatarit ja propit | Renderöijien lajittelutasoksi asetetaan `0` ja lajittelujärjestykseksi enintään `1`. `Camera` poistetaan, jos sillä ei ole kohdetekstuuria, ja kameran syvyys rajataan välille `1` ja `99`. Kaikissa äänilähteissä otetaan Spatialize käyttöön (katso [Ääni](#audio)). |
| Maailmat | `Camera` poistetaan käytöstä, jos sillä ei ole kohdetekstuuria. Varatuilla tasoilla olevat objektit siirretään tasolle `Default` (katso [Tasot](/cck/layers)). |
| Propit | Objekteille, jotka ovat propeilta kielletyillä tasoilla, asetetaan tasoksi `Default` (katso [Tasot](/cck/layers)). |
| Avatarit | Jokainen objekti siirretään paikallisen tai muun pelaajan tasolle. |

## Sisällön toimivuus suodatuksen jälkeen [#making-your-content-survive-the-filter]

| Sisällön ominaisuus | Toimenpide |
|------------|---------|
| Ääni | Käytä alle 100 äänilähdettä ja suunnittele äänet toimimaan tilallistajan kantamarajoissa (katso [Ääni](#audio)). Spatial Blend -asetuksella ei saa ääntä kuulumaan kaikkialle. Varaudu toimimaan ilman äänisuodattimia, sillä useimmat pelaajat sallivat ne vain kavereille. |
| Kamerat ja projektorit | Määritä jokaiselle kameralle kohderenderöintitekstuuri ja varmista, että sisältö näyttää oikealta myös silloin, kun kamerat suodatetaan pois. |
| Mukautetut varjostimet | Pidä `_MainTex` ja `_Color` määritettyinä, jotta materiaali näyttää järkevältä myös käytettäessä `Standard`-varjostinta, ja käytä SPI-tuettuja varjostimia. |
| Vanhat julkaisut | Lähetä sisältö uudelleen nykyisellä CCK-versiolla. Peli ei enää itse korjaa vanhaa sisältöä lataamisen aikana. |
| Mesh-törmäyttimet | Ota Read/Write käyttöön mesheissä, joita käyttää Mesh Collider, jonka Cooking Options poikkeaa oletusasetuksista tai jonka skaalaus ei ole sama kaikilla akseleilla. |
| Tunnisteilla merkityt osat | Merkitse avatarin sisältö totuudenmukaisesti ja lisää Advanced Tagging -merkintöihin `fallbackGameObject`, jotta suodatetut osat korvataan. |
| Törmäyttimet, kangassimulaatio, valot | Suunnittele nämä valinnaisiksi ominaisuuksiksi. Katsoja voi poistaa minkä tahansa niistä käytöstä. |
| Skriptit | Tee sisällöstä käyttökelpoista myös silloin, kun sen skriptit eivät toimi. Oletuksena Lua-skriptit käynnistyvät ja skriptaushaaran WASM-skriptit ovat olemassa vain avatarin käyttäjällä tai propin maailmaan tuoneella pelaajalla sekä heidän kavereillaan. public-haara poistaa Lua- ja WASM-skriptit kokonaan. |
| Tiedostokoko | Pidä avatarien ja propien ladattava tiedosto alle 200 Mt:n ja purettu sisältö alle 500 Mt:n kokoisena, sillä nämä ovat jokaisen pelaajan oletusrajat. Pienennä sisältöä vielä lisää, jos sen on tarkoitus näkyä myös rajoja laskeneille pelaajille. |
| Ulkoasu avatarin ollessa piilossa | Tarkista avatarin [Lookalike](/avatars/lookalikes), jonka pelaajat näkevät suodattaessaan tai piilottaessaan avatarin tai silloin, kun avatar ei ole vielä latautunut. |
| GameObjectien tunnisteet | Vältä riippuvuutta tunnisteista, sillä kaikkien arvoksi palautetaan `Untagged`. |
| UnityEvent-kutsut | Kutsu vain sallittuja, oman sisällön sisällä olevia kohteita. |
| Jaetut materiaalit | Varaudu siihen, että materiaalimuutokset näkyvät jokaisessa kopiossa, ellei materiaalista luoda omaa instanssia (katso edellä). |

## Tekstuuriin renderöivät kamerat [#cameras-that-render-to-a-texture]

Kun kamera on kerran renderöinyt tekstuuriin `targetTexture`, peli kytkee sen toiminnan GameObjectin aktiivisuustilaan. Kun GameObject poistetaan käytöstä, myös kamera poistetaan käytöstä, jos se oli käytössä. Kun GameObject aktivoidaan uudelleen, myös kamera otetaan käyttöön, vaikka skripti tai animaatio olisi sillä välin poistanut kameran käytöstä. Jos poistat tällaisen kamerakomponentin käytöstä GameObjectin ollessa passiivinen, varaudu siihen, että kamera otetaan taas käyttöön GameObjectia aktivoitaessa.

## Aiheesta lisää [#related]

[Sallitut komponentit](/cck/allowed-components) kertoo, mitkä komponentit kussakin sisältötyypissä säilyvät ja miten poistuneet komponentit saa selville. [Sisällön rajat](/cck/content-limits) kuvaa sisältökohtaiset rajat, [Tasot](/cck/layers) tasojen säännöt ja [Lookaliket](/avatars/lookalikes) sen, mitä pelaajat näkevät piilotetun avatarin tilalla. [CCK-komponenttien](/cck/components/) omilla sivuilla kerrotaan, mihin suodatusluokkaan kukin komponentti kuuluu.
