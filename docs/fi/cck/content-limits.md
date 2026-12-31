---
title: "Sisällön rajat"
description: "Nykyisen peliversion avatarien, propien ja maailmojen latauksessa asettamat ehdottomat rajat, niiden arvot ja ylittämisen seuraukset."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Ennen avatarin, propin tai maailman ilmestymistä peli poistaa kielletyt komponentit ja tarkistaa tietyt kiinteät raja-arvot. Tältä sivulta löytyvät rajat sisältötyypeittäin, jotta sisällön voi suunnitella toimimaan myös pelissä.

Tiedot on tarkistettu julkisesta buildista 27800784 (31.12.2026). Skriptien käynnistystä koskevat rivit perustuvat skriptausta tukevaan buildiin (public-scripting, build 27800895). Eri sisältötyypeissä sallittujen komponenttien luettelo on sivulla [Sallitut komponentit](/cck/allowed-components).

## Rajojen soveltaminen [#how-limits-are-applied]

Peli tarkistaa kaikki sisällön juuriobjektin alla olevat komponentit, myös passiivisissa objekteissa, siinä järjestyksessä, jossa Unityn `GetComponentsInChildren` palauttaa ne (syvyyssuunnassa hierarkian mukaisessa järjestyksessä). Tarkistuksessa hylätty komponentti poistetaan yhdessä kaikkien saman GameObjectin komponenttien kanssa, jotka vaativat sen attribuutin `[RequireComponent]` kautta. Kun määräraja tulee vastaan, järjestyksessä ensimmäiset komponentit säilyvät ja myöhemmät poistetaan. Siksi esimerkiksi syvällä hierarkiassa tai sen loppupäässä olevan lapsiobjektin äänilähde poistuu herkemmin.

Määrärajat koskevat jokaista avatarin tai propin kopiota sen ilmestyessä maailmaan kullakin peliasiakkaalla. Kaikkien kopioihin pätevät siis samat rajat. Poistoista ei näytetä pelaajalle ilmoitusta. Poistettujen komponenttien selvittämiseksi ota käyttöön Enable Verbose Logging Experimental-asetusten osiosta Content Filter ja lue lokia sivun [Poistettujen komponenttien selvittäminen](/cck/allowed-components#finding-out-what-was-removed) ohjeen mukaan.

## Avatarit [#avatars]

| Raja | Arvo | Ylittämisen seuraus |
|-------|-------|----------------------|
| Äänilähteet | 100 avataria kohti | 101. `AudioSource` ja kaikki sen jälkeiset äänilähteet poistetaan. |
| Äänisuodattimet | 100 avataria kohti | Laskennassa huomioidaan Unityn kuusi äänisuodatinkomponenttia sekä `SteamAudioSource`. Ylimääräiset poistetaan. |
| Aktiiviset osoittimet ja laukaisimet | 256 omalla avatarilla, 64 kunkin muun pelaajan avatarilla | Avatarin vanhin rekisteröity osoitin tai laukaisin poistetaan rekisteristä uuden tieltä. Katso [Osoittimet ja laukaisimet](#pointers-and-triggers). |
| Kamerat | Target Texture on pakollinen | Kamera poistetaan, jos sillä ei ole kohdetekstuuria. Depth rajataan välille 1...99. |
| `RectTransform` | Ei sallittu | Koko GameObject lapsiobjekteineen poistetaan, koska sisältösuodatin poistaa kielletyn Transform-komponentin tuhoamalla sen GameObjectin. |
| Tasot | Pelin määräämät | Kaikki objektit siirretään omalla avatarilla tasolle 8 (PlayerLocal) ja muiden pelaajien avatareilla tasolle 10 (PlayerNetwork). |
| Tunnisteet | Nollataan | Jokaisen GameObjectin tunnisteeksi asetetaan `Untagged`. |
| Renderöijien lajittelu | Oletuslajittelutaso, lajittelujärjestys enintään 1 | `sortingLayerID` nollataan ja `sortingOrder` rajataan enintään arvoon 1. |
| Muut kuin laukaisutörmäyttimet | Omalla avatarilla lantion luun alla | Poistetaan. Säilyville törmäyttimille lisätään kinemaattinen `Rigidbody`, jos niillä ei jo ole sellaista. Sääntö ei koske oman avatarin laukaisutörmäyttimiä. |
| Hiukkasten törmäykset | Eivät koskaan osu tasoon 2 (Ignore Raycast) | Taso poistetaan kentästä `collidesWith` ja `colliderForce` rajataan enintään arvoon 1 000 000. |
| Skriptien käynnistys | 30 sekuntia | Skriptausta tukevassa buildissa avatarin Lua- ja WASM-skriptien on saatava alustuksensa valmiiksi 30 sekunnissa. Muuten avatarin lataus kyseisellä peliasiakkaalla epäonnistuu ja lokiin tulee `Async tasks of ... did not finish in 30 seconds`. Katsoja näkee punaisen hologrammin varahahmona ja avatarin käyttäjän nimikyltissä tekstin Failed to load. Omalla peliasiakkaalla avatarin tilalla näkyy käyttäjälle sama punainen varahahmo. Avatarin lataus epäonnistuu myös, jos Lua-skriptin alustus aiheuttaa poikkeuksen. WASM-alustuksen virhe kirjataan vain lokiin, ja avatar latautuu WASM-skriptit pysäytettyinä. |
| Synkronoitavat parametrit | 3200 bittiä | Bittibudjetin ylittävät parametrit jäävät paikallisiksi ilman varoitusta. Katso [AAS:n bittibudjetti](/avatars/aas-bookkeeping/). |

Vain paikallisella avatarilla sallitut komponentit (esimerkiksi [FPR Exclusion](/cck/components/fpr-exclusion) ja [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) poistetaan muille pelaajille näkyvistä kopioista.

## Propit [#props]

| Raja | Arvo | Ylittämisen seuraus |
|-------|-------|----------------------|
| Äänilähteet | 100 propia kohti | Myöhemmät `AudioSource`-komponentit poistetaan. |
| Äänisuodattimet | 100 propia kohti | Lasketaan samalla tavalla kuin avatareilla. |
| Videosoittimet | 1 propia kohti | Vain ensimmäinen [CVR Video Player](/cck/components/cvr-video-player) säilytetään. |
| Aktiiviset osoittimet ja laukaisimet | 64 propia kohti | Propin vanhin rekisteröity osoitin tai laukaisin poistetaan rekisteristä. |
| Piirtoalueet | Vain World Space | Screen Space Overlay- tai Screen Space Camera -tilassa oleva `Canvas` poistetaan GameObjecteineen ja lapsiobjekteineen. |
| Kamerat | Target Texture on pakollinen | Kamera poistetaan, jos sillä ei ole kohdetekstuuria. Depth rajataan välille 1...99. |
| Tasot | 0, 1, 2, 4, 5, 6, 7, 11 ja 12 | Muut tasot vaihdetaan tasoksi 0 (Default). |
| Tunnisteet | Nollataan | Jokaisen GameObjectin tunnisteeksi asetetaan `Untagged`. |
| Renderöijien lajittelu | Oletuslajittelutaso, lajittelujärjestys enintään 1 | Samoin kuin avatareilla. |
| Sisäkkäiset sisällön juuriobjektit | Ei sallittu | Juurena oleva [CVR Spawnable](/cck/components/cvr-spawnable) on itse prop. Propin sisältä poistetaan toinen `CVRSpawnable` tai siellä oleva `CVRAvatar`. |
| [CVR Interactable](/cck/components/cvr-interactable) | Vain propeille tarkoitetut laukaisimet | Propeille sallittujen laukaisimien luetteloon kuulumattomat laukaisimet poistetaan, kaikkien toimintojen tilaksi vaihdetaan Local Not Networked ja Spawn Object -toiminnot poistetaan. |
| Paikalliset Lua-skriptit | Vain propin maailmaan tuoneelle pelaajalle | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) poistetaan muiden pelaajien kopioista, jos Local Only on käytössä. |
| Hiukkasten törmäykset | Samoin kuin avatareilla | Taso 2 poistetaan törmäystasoista ja `colliderForce` rajataan enintään arvoon 1 000 000. |
| Skriptien käynnistys | 30 sekuntia | Sama sääntö kuin avatareilla. Tarkistus tehdään kullakin peliasiakkaalla. Jos lataus epäonnistuu propin maailmaan tuoneen pelaajan omalla peliasiakkaalla, tämän HUD-näytössä näkyy Prop Failed to Load ja syynä Async Error. Prop poistetaan kaikilta. Jos virhe tapahtuu jonkun muun peliasiakkaalla, prop jää kyseiseltä pelaajalta näkymättä eikä kukaan saa ilmoitusta. Quick Menu -valikon propiluettelossa näkyy `Prop failed to load`, kun luettelo on asetettu näyttämään kaikki tiedossa olevat propit vain maailmaan tuotujen sijaan. |
| Synkronoitavat arvot ja lapsisynkronoinnit | 160 tavua, kummassakin luettelossa enintään 160 merkintää | Synkronointiarvot lasketaan ensin ja lapsisynkronoinnit sitten. Ensimmäisestä budjettiin mahtumattomasta merkinnästä lähtien mitään ei enää synkronoida. Lokiin tulee `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (tai vastaava ilmoitus lapsisynkronoinneista). Yli 160 merkinnän luettelo hylätään kokonaan. Katso [CVR Spawnable](/cck/components/cvr-spawnable). |

Sallitut tasot ovat Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) ja CameraOnly (12).

## Maailmat [#worlds]

| Raja | Arvo | Ylittämisen seuraus |
|-------|-------|----------------------|
| Äänilähteet, äänisuodattimet ja videosoittimet | Ei määrärajaa | Maailmoille ei ole asetettu määrärajoja. |
| Aktiiviset osoittimet ja laukaisimet | 4096:n kokonaismäärästä jäljellä oleva osuus | Maailmalla ei ole omaa rajaa, vaan skenen kokonaisraja jaetaan kaikkien avatarien ja propien kanssa. |
| Varatut tasot | 9, 13, 14 ja 15 | Tasolla PlayerClone (9), kahdella varatulla CVR-tasolla (13, 14) tai tasolla UIInternal (15) olevat objektit siirretään tasolle 0. Sama koskee `Terrain`-komponentin puuprefabeja. |
| Tunnisteet | Nollataan | Jokaisen GameObjectin tunnisteeksi asetetaan `Untagged`. |
| Kamerat | Depth 1...99 | Depth rajataan ilmoitetulle välille. Kamera ilman Target Texture -kohdetekstuuria säilytetään, mutta poistetaan käytöstä. |
| `CVRWorld` | Täsmälleen yksi, pakollinen | Jos skenessä ei ole [CVR World](/cck/components/cvr-world) -komponenttia, lataus epäonnistuu ja lokiin tulee `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 maailmaa kohti, kussakin 16 joukkuetta | Yli 16 joukkuetta sisältävä ohjain poistetaan maailman latauksessa. Kun viisi ohjainta on rekisteröity, peli ohittaa loput ja kirjoittaa lokiin `Ignoring game instance controller <id>, the world already has 5`. |
| LOD bias | 2 kuvakulman ollessa 60 astetta | Asetetaan jokaisella maailman latauskerralla kaavalla `2 * tan(fov / 2) / tan(30)`, jossa arvo skaalautuu aktiivisen kameran kuvakulman mukaan. |
| Ladattavan tiedoston koko ja puretun sisällön koko | Ei sovelleta | Katsojien kokorajat koskevat vain avatareja ja propeja. |

## Kertaäänet [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) ja [Gun Controller](/cck/components/gun-controller) toistavat äänileikkeensä kertaääninä. Peli rajoittaa kussakin luokassa samanaikaisesti toistettavien kertaäänien kokonaismäärää kaikessa ladatussa sisällössä.

| Luokka | Ääniä samanaikaisesti |
|----------|----------------|
| Avatarit | 10 |
| Propit | 25 |
| Maailmat | 50 |

Kun luokka on täynnä, peli etsii samasta luokasta toista avataria, propia tai maailmaa, jolla on enemmän kertaääniä kuin uutta ääntä pyytävällä sisällöllä olisi pyydetyn äänen kanssa. Jos sellainen löytyy, peli pysäyttää eniten ääniä käyttävän sisällön vanhimman äänen ja toistaa uuden. Muussa tapauksessa uusi ääni jätetään toistamatta. Äänen nopeudesta johtuvaa viivettä odottava ääni lasketaan jo mukaan. Äänen paikka vapautuu, kun toisto päättyy tai kun ajastetusta aloitushetkestä on kulunut leikkeen kesto jaettuna äänenkorkeuden itseisarvolla (vähintään 0,1) sekä yksi sekunti, sen mukaan kumpi tapahtuu ensin. Äänen käynnistäneen hiukkasäänen tai aseen tuhoaminen pysäyttää sen.

Käytännössä yksi avatar ei voi varata kaikkia äänipaikkoja muiden ulottumattomiin. Kullakin peliasiakkaalla toistuu kuitenkin samanaikaisesti enintään 10 avatarien kertaääntä, jotka jaetaan kaikkien ladattujen avatarien kesken. Pidä kertaäänileikkeet lyhyinä ja vältä monen äänen käynnistämistä yhtä aikaa, sillä muuten osa äänistä katkeaa tai jää kokonaan kuulumatta.

## Osoittimet ja laukaisimet [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) ja laukaisinkomponentit eivät enää käytä Unityn törmäyttimiä. Peli seuraa kaikkia käytössä olevia osoittimia ja laukaisimia omassa kontaktijärjestelmässään, jolla on kiinteät määrälliset rajat.

| Raja | Arvo | Ylittämisen seuraus |
|-------|-------|----------------------|
| Kontaktit skenessä | 4096 | Kun skenen raja on täynnä, uusia käyttöön otettuja osoittimia ja laukaisimia ei rekisteröidä lainkaan. |
| Oma avatar | 256 | Kun uusi kontakti otetaan käyttöön, avatarin vanhin rekisteröity kontakti poistetaan rekisteristä. |
| Muiden pelaajien avatarit | 64 kutakin kohti | Sama vanhimman kontaktin poisto. |
| Kukin prop | 64 | Sama vanhimman kontaktin poisto. |
| Maailma | Ei omaa rajaa | Vain 4096:n kokonaisraja rajoittaa määrää. |
| Pelin pelaajille lisäämät osoittimet | Ei lasketa mukaan avatarikohtaiseen rajaan | Automaattiset Head-, Hand-, Finger-, Foot-, Torso- ja Mouth-osoittimet kuuluvat pelaajalle, joten ne eivät kuluta avatarin 256:n tai 64:n rajaa. Ne lasketaan silti mukaan 4096:n kokonaisrajaan. |
| Tyypit laukaisinta kohti | 16 | Laukaisimen sallituista tyypeistä käytetään vain ensimmäisiä 16 merkintää. Jos laukaisimella on sallittujen osoittimien luettelo, se korvaa tyypit ja rajataan samalla tavalla 16 merkintään. |
| Hiukkasosoittimet | 2 kontaktia kutakin kohti | Particle System -komponentin osoitin koskettaa laukaisimia enintään kahdella hiukkasella kerrallaan. Se ottaa enintään kaksi hiukkasta hiukkasjärjestelmän jokaisesta Enter-laukaisutapahtumasta ja sijoittaa kummankin kohdalle pallon, jonka koko on hiukkasen koko kerrottuna Trigger-moduulin Radius Scale -arvolla. Pallo pysyy aktiivisena 10 ruutua. |
| Tarkistettavat päällekkäisyydet | 512 ruutua kohti | Peli tarkistaa koko skenessä enintään 512 osoittimen ja laukaisimen päällekkäisyyttä ruudussa. Jo kosketuksissa olevat säilyttävät paikkansa. Rajan ylittäviä uusia kontakteja ei havaita kyseisessä ruudussa. |

Vain käytössä olevat kontaktit lasketaan. Rekisteristä poistettu osoitin pysyy rekisteröimättömänä, kunnes sen GameObject tai komponentti poistetaan käytöstä ja otetaan uudelleen käyttöön. Tunnisteita verrataan pienillä kirjaimilla, joten `Hand` ja `hand` vastaavat toisiaan.

## Renderöinti ja tekstuurit [#rendering-and-textures]

| Asetus | Arvo | Vaikutus |
|---------|-------|--------|
| Luupainot | 4 luuta kärkipistettä kohti | Pelin kummallakin laatutasolla (Low PC ja High PC) käytetään neljää luupainoa, joten neljännen jälkeiset painot hylätään. |
| Mipmap-suoratoisto | Oletuksena käytössä | Tekstuuribudjetti on 80 prosenttia näytönohjaimen muistista megatavuina. Jos määrä jää alle 2048 megatavun, suoratoisto poistetaan käytöstä. Pelaajat voivat poistaa sen käytöstä kokeellisissa asetuksissa. |
| Mip-tason alentaminen | Enintään 2 | Pelin laatuasetukset sallivat tekstuurin tarkkuuden alentamisen suoratoistossa korkeintaan kahdella mip-tasolla. |
| Nimikylttien renderöintijono | 3010 | Nimikylttien tekstit, tilailmaisimet ja keskustelukuplat piirretään jonossa 3010. Suuremman jononumeron materiaali piirretään niiden jälkeen ja voi peittää ne. |
| Kameran syvyys | 1...99 | Koskee kaikkien sisältötyyppien kameroita. |

Mipmap-suoratoisto vaikuttaa vain tekstuureihin, jotka on tuotu Streaming Mipmaps -asetus käytössä. Luupainot ja mip-tason alentamisen raja määräytyvät pelin laatuasetuksista eivätkä skriptistä.

## Pelaajan koon muuttaminen ja maailman rajat [#player-scaling-and-world-bounds]

| Raja | Arvo | Ylittämisen seuraus |
|-------|-------|----------------------|
| Itse asetettu avatarin pituus | 0,2 m ... 5 m | Eleillä ja valikosta tehtävät koon muutokset rajataan tälle välille. |
| Muusta lähteestä asetettu avatarin pituus | 0,01 m ... 10 000 m | OSC:n kautta ja pelin itsensä asettamat pituudet rajataan tälle välille. |
| Etäisyys maailman origosta | 50 000 m | Rajan ulkopuolelle päättyvä teleporttaus tai siirto hylätään. Rajan ulkopuolella olevaan istuimeen istuminen ei tee mitään, ja rajan ulkopuolelle päätyvä pelaaja siirretään takaisin syntymispisteeseen. |

Uudelleensyntymiskorkeus tarkistetaan erikseen sivulla [CVR World](/cck/components/cvr-world) kuvatulla tavalla.

## Katsojien asettamat rajat [#limits-viewers-set]

Osa poistoista riippuu sisältöä katsovan pelaajan asetuksista. Kunkin pelaajan sisältösuodattimen asetukset määräävät erikseen ystäville ja muille pelaajille, poistetaanko avatareista ja propeista esimerkiksi ääni, äänisuodattimet, pitkän kantaman ääni, hiukkaset, kamerat, valot, törmäyttimet, dynaamiset luut, skriptit tai mukautetut varjostimet. Komponenttien luokitus löytyy sivulta [Sallitut komponentit](/cck/allowed-components). Pitkän kantaman äänten luokka ei poista mitään, vaan merkitsee avatarien ja propien äänet lyhyen kantaman ääniksi sivulla [Sisällön suodatus](/cck/content-filtering#audio) kuvatulla tavalla.

Jokaisella pelaajalla on myös kaksi erikseen avatareille ja propeille asetettavaa kokorajaa: ladattavan tiedoston koko, oletuksena 200 Mt, ja puretun sisällön koko, oletuksena 500 Mt. Ladattavan tiedoston koko tarkoittaa itse lataustiedoston kokoa. Puretun sisällön koko on ChilloutVR:n palvelinten lähetetylle sisällölle ilmoittama luku, jota version 2026.6.0 julkaisutiedoissa kuvataan arvioiduksi muistinkäytöksi. Peli tarkistaa ensin ladattavan tiedoston koon. Sisältö, jolle ei ole ilmoitettu puretun sisällön kokoa, läpäisee aina toisen tarkistuksen. Raja-arvo 0 tarkoittaa rajoittamatonta kokoa. Pelaajan vanhassa yhden kokorajan asetuksessa (Max Avatar Size tai Max Prop Size) valitsema raja säilyy ladattavan tiedoston koon rajana. Muilla pelaajilla ladattavan tiedoston koon raja on aluksi 200 Mt ja kaikilla puretun sisällön koon raja 500 Mt.

Näistä rajoista on joitakin poikkeuksia. Omaa avataria ei koskaan tarkisteta pelaajan omia kokorajoja vasten, ei myöskään Build & Test -avatareja. Sama koskee avataria tai propia, jonka pelaaja pakottaa näkyviin omissa moderointivalinnoissaan. Maailmoille ei ole kokorajoja lainkaan.

Jos avatar ylittää jommankumman pelaajan asettaman rajan, kyseisen pelaajan peliasiakas ei lataa sitä. Pelaaja näkee avatarin [Lookaliken](/avatars/lookalikes), jos sellainen on olemassa ja sen näyttäminen kyseiselle avatarin käyttäjälle on sallittu. Muuten näkyy varahahmo. Avatarin käyttäjän nimikyltissä lukee Download size tai Decompressed size. Selvitä avatarin latauksen estänyt raja etsimällä kyseisen pelaajan lokista `Blocked download for <avatar id> - MaxDownloadSize` (tai `MaxDecompressedSize`).

Rajan ylittävää propia ei tuoda maailmaan kyseisellä peliasiakkaalla. Pelaajan Quick Menu -valikon propiluettelossa näkyy `Prop was filtered: Blocked by Download Size` (tai `Blocked by Decompressed Size`), kun luettelo on asetettu näyttämään kaikki tiedossa olevat propit vain maailmaan tuotujen sijaan. Pelaajan omiin propeihin sovelletaan hänen asettamiaan rajoja, kun omien propien suodatus on käytössä (`PlayerLocalPropFiltering`, oletuksena käytössä). Tällöin propin tuontipyyntö sisältää pelaajan propien kokorajat, ja jommankumman rajan ylittävä prop hylätään. HUD-näytössä näkyy Prop spawn refused ja "Over your max download size" tai "Over your max decompressed size". Jos pelaajan oma rajan ylittävä prop saapuu silti, se poistetaan ja HUD-näytössä näkyy Your prop was removed sekä Blocked by Download Size tai Blocked by Decompressed Size. Kun asetus on poissa käytöstä, omat propit ohittavat molemmat rajat.

Kokeellinen Advanced Safety -asetus (oletuksena poissa käytöstä ja ystävien kohdalla ohitettuna, ellei pelaaja ota sitä käyttöön myös heille) lisää avatareille ja propeille omat rajansa. Seuraavat ovat oletusarvot.

| Advanced Safety -raja | Oletus |
|-----------------------|---------|
| Transform-komponentit | 3000 |
| Hierarkian syvyys | 50 |
| Äänilähteet | 128 |
| Rigidbody-komponentit | 32 |
| Rajoitteet | 512 |
| Törmäyttimet | 256 |
| Animator-komponentit | 64 |
| Valot (Not Important -valoja lukuun ottamatta) | 2 |
| Hiukkaset | 1 000 000 |
| Hiukkasvanat | 10 000 |
| Meshit | 100 |
| Polygonit | 2 000 000 |
| Projector-komponentit | 20 |

Kun Advanced Safety on käytössä, peli rajoittaa lisäksi hiukkaspurkaukset 10 000:een, hiukkasten törmäysmuodot 256:een, mesh-hiukkasten polygonit 100 000:een, materiaalit 750:een ja jousinivelten arvot 512 000:een. Peli säilyttää ensisijaisesti aktiivisten ja hierarkiassa korkealla olevien objektien komponentit ja poistaa loput.

## Aiempien julkaisutietojen rajat [#limits-from-older-release-notes]

Osa aiemmissa julkaisuissa ilmoitetuista rajoista ei ole enää käytössä nykyisessä buildissa. Avatarien ja propien 1000 renderöijän raja (2025r181) ei enää päde. Nykyisessä peliversiossa renderöijien määrää rajoittavat vain edellä kuvatut valinnaiset Advanced Safety -rajat. Myös propien RectMask2D-sääntö (yksi propia kohti, sen alla enintään 250 renderöijää, versiosta 2022r170) on poistunut. `RectMask2D` on sallittu propeissa ja maailmoissa. Versiossa 2026r181 avatareille ilmoitettu 256 osoittimen raja koskee vain omaa avataria. Muiden pelaajien avatarien raja on 64.

## Aiheesta lisää [#related]

Sisällössä sallitut komponentit on lueteltu sivulla [Sallitut komponentit](/cck/allowed-components), pelaajan suodatusasetukset kuvataan sivulla [Sisällön suodatus](/cck/content-filtering) ja skriptien budjetit sivulla [WASMin rajat](/wasm/limits).
