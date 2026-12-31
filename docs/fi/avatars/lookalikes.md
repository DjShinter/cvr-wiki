---
title: "Lookaliket"
description: "Muille näkyvä hahmo avatarin ollessa piilossa: jokaisesta lähetetystä avatarista luotava Lookalike, varahahmo, Lookalike-asetukset ja testaus."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Lookalike on kevyt kopio lähetetystä avatarista, jonka ChilloutVR:n palvelimet luovat. Muiden pelaajien peliasiakkaat piirtävät sen avatarin tilalle, kun avatar vielä latautuu, on etäisyyden vuoksi piilossa, jää sisältösuodattimiin tai siitä ei ole versiota käytetylle alustalle. Unityssa ei tarvitse tehdä mitään Lookaliken luomiseksi, mutta avatarin käyttäjä päättää, saavatko muut pelaajat sen käyttöönsä. Lookaliken ominaisuudet ja rajoitukset on hyvä tuntea.

## Lookaliken rakenne [#what-a-lookalike-is]

CCK:n versiossa 4.0.3-Preview.2 ei ole Lookalike-komponenttia eikä sitä koskevaa asetusta. Palvelimet luovat Lookaliken lähetetystä avatarista. Kun pelaaja ottaa avatarin käyttöön, jokainen peliasiakas, jolla Lookalike voi näkyä, lataa sen muun sisällön tavoin valmiiksi avatarin tilalla näytettäväksi. Katsoja lataa Lookaliken silloinkin, kun avatar ylittää katsojan kokorajat, sillä rajat koskevat vain avataria.

Lookalikessa on enintään kolme tarkkuustasoa. Kukin taso koostuu yhdestä meshistä ja yhdestä pakatusta tekstuurista, jonka koko on enintään 8192 × 8192 pikseliä. Humanoidiavatarin mesh on sidottu avatarin luuston kopioon. Generic-avatarin mesh on staattinen malli. Tiedosto sisältää myös katselupisteen ja äänipisteen.

Peli piirtää Lookaliken aina omalla varjostimellaan. Maailman valot ja valoluotaimet valaisevat sen, mutta heijastusluotaimia ei käytetä. PC:llä tarkimmalla tasolla käytetään täyttä varjostusta, ja malli sekä heittää että vastaanottaa reaaliaikaisia varjoja. Kahdella yksinkertaisemmalla tasolla ja kaikilla Androidin tasoilla valaistus lasketaan kärkipisteittäin ilman varjoja. Muiden pelaajien Lookaliket piirretään avatarien tapaan tasolle `PlayerNetwork` (10), joten muut pelaajat näyttävissä peileissä ja kameroissa näkyvät myös Lookaliket.

## Lookaliken näkyminen muille pelaajille [#when-other-players-see-it]

Kun toisen pelaajan avatar ei näy, katsojan peliasiakas valitsee sen tilalle yhden kolmesta hahmosta: pelaajan Lookaliken, varahahmon tai yleisen sijaismallin. Varahahmo on peliin sisältyvä sijaismalli, joka sävytetään pelaajan ensisijaisella ja toissijaisella pelaajavärillä. Se liikkuu samalla tavalla kuin Lookalike.

| Tilanne katsojan peliasiakkaalla | Katsojalle näkyvä hahmo |
| --- | --- |
| Avatar odottaa latausvuoroa, latautuu tai sitä valmistellaan, tai sen kopio odottaa avatarin käyttäjän peliasiakasta | Avatarin Lookalike |
| Avatar Distance Disabling piilottaa avatarin (Disable Avatars at Distance tai Max Shown Avatar Limit), myös sen jälkeen kun Unload Hidden Avatars After on poistanut avatarin muistista | Avatarin Lookalike, kun pelaaja on katsojan näkökentässä tai Cull Avatars by View on pois käytöstä |
| Cull Avatars by View piilottaa pelaajan, joka on katsojan näkökentän ulkopuolella | Ei mitään |
| Katsojan Show Avatars for -asetus, ladattavan tiedoston tai puretun sisällön kokoraja tai Flashing Effects-, Screen Effects- tai Jumpscare-tunnisteen suodatin estää avatarin | Avatarin Lookalike |
| Katsojan alustalle ei ole käyttökelpoista versiota (esimerkiksi vain PC:lle tehty avatar Androidilla), peli ei voi käyttää lähetettyä avataria tai palvelimet käsittelevät sitä vielä | Avatarin Lookalike |
| Katsoja on valinnut Force Lookalike -asetuksen pelaajalle tai avatarille | Avatarin Lookalike |
| Lookalikea ei ole saatavilla, koska sitä ei lähetetty avatarille (esimerkiksi käyttäjä poisti sen käytöstä) tai tiedostoa ei voitu ladata tai lukea | Varahahmo |
| Katsojan Show Lookalikes for -asetus ei kata pelaajaa | Varahahmo |
| Katsoja on piilottanut avatarin pakotetusti | Varahahmo |
| Katsoja estää avatarin aikuisille tarkoitetun sisällön tai Explicit-, Suggestive-, Violence-, Gore- tai Horror-tunnisteen vuoksi, eikä käyttäjä ole merkinnyt luotua Lookalike-versiota avatarin tunnisteista vapaaksi | Varahahmo |
| Avatar on poistettu tai sen käsittely palvelimella on keskeytetty | Varahahmo |
| Pelaaja käyttää Build & Test -avataria tai esikatselee omaa Lookalikeaan | Varahahmo (Lookalike vain, jos palvelin lähettää sellaisen) |
| Katsojan avatarkopion lataus epäonnistui, palvelimen käsittely epäonnistui tai avatarin käyttäjän peliasiakas ilmoitti, ettei avataria voitu ladata | Varahahmo punaisena hologrammina |

Kun avatar vielä latautuu eikä sen tilalle piirretä Lookalikea (katsojan asetus sulkee pelaajan pois, avatarilla ei ole Lookalikea tai Lookalike itse latautuu vielä), varahahmo piirretään hologrammina.

Jos pelaajalla on Generic-avatar tai avatar, jolle oma peliasiakas ei onnistunut määrittämään IK:ta, katsojien peliasiakkaat korvaavat humanoidi-Lookaliken tai varahahmon pelin yleisellä sijaismallilla, joka skaalataan pelaajan korkeuteen (katso [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling)). Generic-avatarista luotu Lookalike näytetään sellaisenaan. Punainen virheestä kertova hologrammi säilyy aina.

Jos Lookalike tulee saataville vasta avatarin ollessa jo käytössä, katsojien peliasiakkaat vaihtavat siihen heti, kun palvelin lähettää sen. Kun katsojan näkyvyysrajaus piilottaa pelaajan, peliasiakas lykkää myös avatarin lataamista. Lookalike pysyy siten näkyvissä, kunnes pelaaja palaa riittävän lähelle.

## Lookaliken liike [#how-it-moves]

Lookaliken asento päivittyy joka ruudulla verkon kautta välittyvien IK-tietojen perusteella. Humanoidiluut, myös sormet, seuraavat katsojan peliasiakkaan pelaajalta vastaanottamaa asentoa. Lantio seuraa myös verkon kautta välittyvää asentoa, paitsi hetken ajan heti sen jälkeen, kun pelaajan oma peliasiakas vaihtaa hahmomallin. Tuolloin lantio pysyy lepoasennossa. Humanoidirigin ulkopuoliset luut (hiukset, hännät, korvat, hameet ja asusteet) pysyvät lepoasennossa.

Lookalikessa ei ole blendshapeja, joten siinä eivät näy ilmeet, viseemit, silmien räpyttely tai silmien liikkeet. Mikään avatarin toiminto ei ole siinä käytössä: vaihtovalinnat, materiaalianimaatiot, hiukkaset, valot, äänet, Dynamic Bones, Magica Cloth, rajoitteet ja skriptit puuttuvat.

Sormet kopioivat avatarin sormien asennon verkon kautta välittyvistä IK-tiedoista. Eleanimaatioiden ja sormenseurannan vaikutus avatarin sormiin näkyy Lookalikessa vain, kun katsojan peliasiakas vastaanottaa sormien tiedot. Tämä edellyttää, että pelaaja on katsojan näkökentässä ja tarpeeksi lähellä. Jos avatar on piilossa etäisyyden tai näytettävien avatarien enimmäismäärän vuoksi ja pelaaja näkyy Lookalikena, katsojan peliasiakas pyytää vain kehon tiedot, joten sormet lakkaavat seuraamasta avatarin sormia. Eleistä kerrotaan sivulla [Käsieleet](/avatars/hand-gestures).

Lookaliken koko seuraa pelaajan nykyistä silmien korkeutta, joten myös yleinen skaalaus koskee sitä. Generic-avatarista luotu Lookalike on pelaajan korkeuteen skaalattu staattinen malli. Lookaliken näkyessä pelaajan nimikyltti on sen pään yläpuolella ja pelaajan ääni ja katselupiste seuraavat sen päätä.

## Tarkkuustasot [#detail-levels]

Katsojan näkemä tarkkuustaso määräytyy sen mukaan, kuinka suuren osuuden näytön korkeudesta Lookaliken koko korkeus kattaa lähimmän näkyvyysrajauksessa huomioitavan kameran kuvassa (katso [Näkyvyysrajauksessa huomioitavat kamerat](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Tarkin taso | Noin 6 %:sta näytön korkeudesta alkaen | Noin 18 %:sta alkaen |
| Keskimmäinen taso | Noin 2 %:sta alkaen | Noin 6 %:sta alkaen |
| Yksinkertaisin taso | Tätä pienempi | Tätä pienempi |
| Lookaliket tarkimmalla tasolla samanaikaisesti | Ei rajaa | 20 |
| Täysi varjostus ja reaaliaikaiset varjot | Tarkin taso | Ei millään tasolla |
| Lookalikejen luomiseen varattu aika ruutua kohden | 2 ms | 1 ms |

Peli lataa ensin kaksi yksinkertaisempaa tasoa ja tarkimman tason vain, kun Lookalike näkyy näytöllä riittävän suurena. Peli poistaa tarkimman tason muistista noin 10 sekuntia sen viimeisen käyttökerran jälkeen. Lookaliken tarkentuminen pelaajan lähestyessä voi kestää hetken, ja täydessä instanssissa uusien Lookalikejen ilmestyminen voi kestää muutaman ruudun ajan.

## Sisältötunnisteet ja suodattimet [#content-tags-and-filters]

Katsojan peliasiakas käyttää avatarin Lookalikea vain silloin, kun jokainen syy avatarin näkymättömyyteen kuuluu seuraaviin: avatar vielä latautuu tai Avatar Distance Disabling piilottaa sen, Show Avatars for -asetus, ladattavan tiedoston tai puretun sisällön kokoraja, Flashing Effects-, Screen Effects- tai Jumpscare-tunnisteen suodatin, yhteensopimaton tai vielä käsiteltävä lähetetty avatar, Build & Test -avatar tai Lookaliken esikatselu tai Force Lookalike. Lisäksi katsojan Show Lookalikes for -asetuksen on katettava pelaaja, ellei katsoja ole pakottanut pelaajaa näkymään Lookalikena.

Aikuisille tarkoitettu sisältö (avatarissa on `Explicit`- tai `Gore`-tunniste ja katsoja on poistanut aikuisille tarkoitetun sisällön käytöstä) sekä `Explicit`-, `Suggestive`-, `Violence`-, `Gore`- ja `Horror`-tunnisteiden suodattimet piilottavat myös Lookaliken, ellei käyttäjä ole merkinnyt nykyistä Lookalike-versiota avatarin tunnisteista vapaaksi. Kun valinta on käytössä, Lookalike voi näkyä näissäkin tilanteissa. Katsoja näkee aina varahahmon, jos katsoja on piilottanut pelaajan pakotetusti tai avatarin lataus on epäonnistunut katsojan peliasiakkaalla.

Virallisella Lookalike-sivulla kerrotaan kaikkien estettyjen sisältötunnisteiden piilottavan Lookaliken. Pelin nykyisessä buildissa tämä pätee tunnisteisiin Explicit, Suggestive, Violence, Gore ja Horror, mutta Flashing Effects-, Screen Effects- tai Jumpscare-tunnisteen estänyt katsoja näkee edelleen avatarin Lookaliken. Suodatustarkistusten koko järjestys on sivulla [Sisällön suodatus](/cck/content-filtering#mature-content-and-content-tags).

## Pelaajien valinnat [#what-players-choose]

| Valinta | Sijainti | Vaikutus |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (tallennetaan nimellä `ContentFilterLookalikes`) | Nobody, Friends tai Everyone (oletus). Friends tarkoittaa, että avatarin käyttäjä on katsojan ystävä. Pois rajatut pelaajat näkyvät varahahmona tilanteissa, joissa heidän Lookalikensa muuten piirrettäisiin. Asetuksen tai ystäväluettelon muutos vaikuttaa heti kaikkiin instanssin pelaajiin. |
| Avatar Visibility | Quick Menu, pelaajan sivulla | Force Hide, Force Lookalike, Use Content Filter (oletus) tai Force Show. |
| Avatarin Self Moderation -valinta | Avatarin Self Moderation -asetus | Sisältää saman Lookalike-valinnan, joka koskee tällöin kaikkia avataria käyttäviä pelaajia. Pelaajalle tehty valinta ohittaa avatarille tehdyn valinnan. |
| Avatar Distance Disabling | Settings, Content Filters | Asetuksen piilottamat avatarit piirretään Lookalikeina. Uusissa asetuksissa toiminto on käytössä 25 m:n etäisyydellä myös ystäville (katso [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Pelaajan asetus (`GeneralPlayerHighlightCapsule`, oletuksena pois käytöstä, Androidilla aina käytössä) | Pelaajaa osoitettaessa korostetaan avatarin sijaan kapseli. Lookalikena tai varahahmona näkyvän pelaajan kohdalla kapseli korostetaan aina. |

Force Lookalike piirtää aina kyseisen pelaajan Lookaliken ja näyttää tilan Lookalike, vaikka Show Lookalikes for -asetus sulkisi pelaajan pois. Pelaajan avataria ei koskaan ladata katsojan peliasiakkaalle. Ainoa poikkeus on aikuisille tarkoitettu sisältö: jos avatarissa on `Explicit`- tai `Gore`-tunniste ja katsoja on poistanut aikuisille tarkoitetun sisällön käytöstä, tila on Mature. Lookalike näkyy silloin vain, jos sen omistaja on merkinnyt luodun Lookalike-version avatarin tunnisteista vapaaksi ja katsojan Show Lookalikes for -asetus kattaa pelaajan. Muuten katsoja näkee varahahmon. Force Hide piirtää varahahmon ja näyttää tilan Self Moderation. Force Show lisää tilan Shown, kun avatar on latautunut.

## Nimikyltin tila [#the-nameplate-status]

Syy pelaajan avatarin näkymättömyyteen ja latauksen eteneminen näkyvät lyhyenä tilarivinä nimikyltissä. Rivi näkyy vain nimikyltin ollessa näkyvissä, mikä edellyttää, että pelaaja on katsojan näkökentässä ja enintään 25 m:n päässä. Jos ladattu avatar piilotetaan etäisyyden vuoksi, pelaajalla ei näy tilaa, ellei katsoja ole pakottanut avataria näkyviin (Shown) tai sen tilalla piirrettävä Lookalike ole vielä latautumassa (Loading). Alla olevat tilatekstit ovat samassa muodossa kuin pelissä.

| Tila | Milloin |
| --- | --- |
| Queued | Avatarin lataus odottaa vuoroaan tai pelaajan palaamista riittävän lähelle. |
| Downloading N% | Avatar latautuu. |
| Loading | Avatar on ladattu ja sitä valmistellaan, tai sen tilalla piirrettävä Lookalike latautuu vielä. |
| Waiting for wearer | Kopio on valmis ja odottaa, että avatarin käyttäjän oma peliasiakas lataa avatarin ja lähettää sen asennon ja avatarin asetukset (katso [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | ChilloutVR:n palvelimet käsittelevät vielä avataria. |
| Processing paused | Käsittely palvelimella on keskeytetty huollon ajaksi. |
| Failed to load | Sisältöpakettia ei voitu ladata, avatarin valmistelu epäonnistui (esimerkiksi Lua- tai WASM-skriptin alustus ei valmistunut 30 sekunnissa), käsittely palvelimella epäonnistui tai avatarin käyttäjän peliasiakas ilmoitti, ettei avataria voitu ladata. |
| Removed | Avatar ei ole enää saatavilla. |
| Incompatible | Katsojalle ei ole käyttökelpoista versiota (väärä alusta, versio, jota ei tueta, tai kelvollinen avain puuttuu) tai pelaaja käyttää Build & Test -avataria tai esikatselee Lookalikeaan. |
| Download size, Decompressed size | Avatar ylittää katsojan ladattavan tiedoston tai puretun sisällön kokorajan. |
| Mature | Avatarissa on `Explicit`- tai `Gore`-tunniste, ja katsoja on poistanut aikuisille tarkoitetun sisällön käytöstä. |
| Lookalike | Katsoja valitsi Force Lookalike -asetuksen. |
| Self Moderation | Katsoja piilotti pelaajan tai avatarin pakotetusti. |
| Visibility | Katsojan Show Avatars for -asetus piilottaa avatarin. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Katsojan suodattama tunniste. |
| Shown | Katsoja valitsi Force Show -asetuksen ja avatar on latautunut. |
| Not logged in | Oma nimikyltti kirjautumishuoneessa. |

Kun useita syitä on voimassa, tila ilmoittaa ensimmäisen syyn järjestyksessä Self Moderation, Visibility ja sitten tunnisteet yllä olevassa järjestyksessä. Tilaan lisätään ` +`, esimerkiksi `Visibility +`.

## Oman avatarin Lookalike-asetukset [#your-lookalike-settings]

Itse lähetetyn avatarin tietosivulla on Lookalike-paneeli, jota ei ole muiden käyttäjien avatarien sivuilla. Paneelissa näkyy Lookalike lepoasennossa tarkimmalla tasolla, jonka peli ehti ladata noin 5 sekunnissa. Mallia voi kääntää vetämällä. Paneelissa on kaksi valintaa, jotka tallennetaan kyseiselle avatarille ChilloutVR:n palvelimille. Alla ovat virallisessa dokumentaatiossa käytetyt valintojen nimet.

| Valinta | Vaikutus |
| --- | --- |
| Show my Lookalike to others | Määrittää, saavatko muut pelaajat avatarin Lookaliken käyttöönsä. Kun valinta on pois käytöstä, he näkevät varahahmon aina, kun Lookalike muuten piirrettäisiin. |
| My Lookalike has none of my avatar's tags | Sallii Lookaliken näkymisen pelaajille, jotka muuten näkisivät varahahmon avatarin aikuisille tarkoitetun sisällön tai Explicit-, Suggestive-, Violence-, Gore- tai Horror-tunnisteen vuoksi. Valinta koskee yhtä luotua Lookalike-versiota. |

Tallennuksen yhteydessä näkyy jokin seuraavista ilmoituksista.

| Ilmoitus | Merkitys |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Asetukset tallennettiin. Samassa instanssissa jo olevat pelaajat saavat muutoksen vasta, kun avatarin käyttäjä vaihtaa avataria tai liittyy instanssiin uudelleen. |
| This lookalike was replaced. Check the new preview before confirming. | Uudempi Lookalike-versio korvasi tarkasteltavana olleen version. Paneelissa näkyy nyt uusi versio. |
| Could not save lookalike settings. | Tallennus epäonnistui. |
| Unable to load your lookalike settings. Try again. | Paneeli ei onnistunut hakemaan asetuksia. |

Itse pelistä ei voi pyytää uuden Lookalike-version luomista. Virallisella [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) -sivulla kerrotaan, miten palvelimet luovat Lookaliket, miten Community Hubissa pyydetään uutta versiota ja millaiset materiaalit toistuvat huonosti Lookaliken luonnissa.

## Oman Lookaliken käyttöönotto [#wearing-your-lookalike]

Paneelin Wear Lookalike -painike vaihtaa avatarin Lookalikeen vain omalla peliasiakkaalla, jolloin Lookalikea voi tarkastella peilistä ja kokeilla sen liikkeitä. Tämä edellyttää, että käytössä on lähetetty avatar, jonka lataus on päättynyt. Peli hakee asetukset uudelleen, odottaa tarkinta tasoa enintään 5 sekuntia ja vaihtaa sitten avatarin Lookalikeen, jonka humanoidirigiä pelaajan IK ohjaa (Generic-avatarin Lookalike otetaan käyttöön staattisena mallina). Peli näyttää ilmoituksen "Wearing lookalike locally".

| Ilmoitus | Merkitys |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Käytössä ei ole lähetettyä avataria, se latautuu vielä, käytössä on Build & Test -avatar tai esikatselu on jo käynnissä. |
| No owner preview is available for this avatar on this platform. | Peli ei onnistunut hakemaan Lookalike-asetuksia tai avatarista ei ole Lookalikea käytetylle alustalle. |
| The lookalike changed. Review the new bake first. | Lookalike-versio vaihtui paneelin avaamisen jälkeen. Paneelissa näkyy nyt uusi versio. |
| Could not load the owner preview. | Esikatselun käynnistyessä tapahtui virhe. |
| Failed to wear the lookalike. | Tiedostoa ei voitu ladata tai rigiä ei voitu luoda. Jälkimmäisessä tapauksessa avatar ladataan uudelleen. |

Esikatselun aikana muut pelaajat näkevät pelaajan paikallisena testinä, eli pelaajaväreillä sävytettynä varahahmona, jonka tila on Incompatible. Heille ei välitetä avatarin asetuksia. Reload Avatar lopettaa esikatselun lataamalla aiemmin käytössä olleen avatarin. Myös avatarin vaihtaminen lopettaa esikatselun.

## Oma avatar latauksen aikana [#your-own-avatar-while-it-loads]

Kun oma avatar latautuu verkosta ja sitä valmistellaan, pelaajan käytössä on pelaajaväreillä sävytetty, hologrammina piirretty varahahmo, jonka humanoidirigiä pelaajan IK ohjaa. Valittu korkeus säilyy vaihdossa. Oman nimikyltin tila näyttää tekstit Queued, Downloading N% ja Loading. Jos avataria ei voida ladata tai se estetään omalla peliasiakkaalla muusta syystä kuin kirjautumishuoneessa olemisen vuoksi, käytössä on varahahmo punaisena hologrammina. Kirjautumishuoneessa näkyy tavallinen varahahmo ja tila Not logged in. Omaa avataria ei koskaan verrata omiin kokorajoihin.

Työpöytätilassa näkymä säilyttää siirtymän vanhaan katselupisteeseen nähden lataushahmon käytön ajan ja siirtyy tasaisesti uuden avatarin katselupisteeseen, kun avatar on latautunut.

## Lookaliken luonnissa säilyvät ominaisuudet [#what-a-bake-can-show]

Lookaliken ulkonäkö määräytyy kokonaan luodusta versiosta: kullakin tasolla on yksi tekstuuri, joka piirretään pelin varjostimella. Siinä ei voi näkyä mitään sellaista, mikä pelin aikana edellyttää avatarin varjostimia, blendshapeja tai animaatioita. Myöskään hiukkaset ja skriptien piirtämä sisältö eivät näy. Generic-avatareillekin luodaan Lookaliket, jotka ovat staattisia.

Tunnisteita koskeva valinta tallennetaan Lookalike-versiokohtaisesti, joten se koskee paneelissa nähtyä versiota. Puuttuvan, tavoittamattoman tai viallisen Lookaliken sijaan näkyy varahahmo. Vaikka katsojan alustalle ei olisi versiota avatarista, katsoja näkee sen Lookaliken, jos sellainen on saatavilla.

## Osoittimet, korostus ja skriptit [#pointers-highlighting-and-scripts]

Kun pelaaja piirretään peliasiakkaalla Lookalikena tai varahahmona, kyseisellä peliasiakkaalla ei ole pelaajan avatarin törmäyttimiä, osoittimia tai kontakteja. Peli ei lisää niitä sijaismalliin. Vain pelaajakapseli säilyy, joten pelaajan kädet ja pää eivät voi aktivoida laukaisimia tai kontakteja kyseisellä peliasiakkaalla ennen avatarin näyttämistä. Oman avatarin latauksen aikana käytettävässä varahahmossa on humanoidirigi, johon peli lisää luomansa kontaktit.

Skriptit eivät näe avataria, jos pelaajan avataria ei ole ladattu kyseiselle peliasiakkaalle. WASMin `Player.GetWornAvatar()` palauttaa arvon `null`, kun avatar vielä latautuu, odottaa käyttäjäänsä, on estetty tai suodatettu, on pakotettu Lookalikeen tai on poistettu muistista oltuaan liian kauan piilossa. Jos pelaaja piirretään Lookalikena vain siksi, että avatar on piilotettu etäisyyden tai näytettävien avatarien enimmäismäärän vuoksi, metodi palauttaa edelleen avatarin, jonka juuriobjekti on passiivinen, kunnes avatar poistetaan muistista (katso [Animator-parametrit](/avatars/animator-parameters#scripting-view)). Luan avatarin lataus- ja poistotapahtumat laukeavat vain varsinaisille avatareille. Lookaliket ja varahahmot eivät laukaise niitä. Toisen pelaajan katselupiste ja äänipiste (WASMin `Player.GetViewPoint()` ja `GetVoicePoint()`) seuraavat Lookaliken päätä sen näkyessä.

## Lokirivit [#log-lines]

Seuraavat rivit tiedostossa `Player.log` (katso [Pelin lokit](/logs/)) selittävät, miksi Lookalike ei näy tai miksi sitä ei saatu käyttöön.

| Lokirivi | Merkitys |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Ladatun tiedoston salausta ei voitu purkaa tai tiedostoa ei voitu lukea (Lookaliken latauksen epäonnistuessa lokiin kirjoitetaan sen sijaan `Unable to finish download job for lookalike/<id>`). Mahdollisia syitä ovat `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` ja `Lookalike file ended early`. Jos virhe tapahtuu Lookaliken ensimmäisen latauksen aikana, lokirivin kirjoittanut peliasiakas näyttää varahahmon. Jos se tapahtuu myöhemmin tarkimman tason latauksessa, Lookalike pysyy yksinkertaisemmilla tasoilla. |
| `Lookalike for avatar <id> could not be created: <reason>` | Tiedosto luettiin, mutta tarkkuustasoa ei saatu luotua. Sama sääntö pätee tähänkin. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (tai `its rig could not be built`) | Wear Lookalike epäonnistui. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Wear Lookalike -toiminnon tarvitsemaa rigiä ei voitu luoda, esimerkiksi `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Lookalike-paneelin esikatselu epäonnistui. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Palvelin ilmoitti avatarista, jonka käsittely epäonnistui. Ilmoita käsittelytyön tunniste virheraportissa. |

## Testaus [#testing]

1. Avaa lähettämäsi avatarin tietosivu ja sen Lookalike-paneeli. Käännä esikatselun mallia ja tarkista luotu versio.
2. Paina Wear Lookalike -painiketta ja katso hahmoa peilistä liikkuessasi. Tarkista, miten Lookalike taipuu.
3. Lataa avatar uudelleen ja liity sitten instanssiin toisella peliasiakkaalla tai ystävän kanssa. Valitse toisen peliasiakkaan Quick Menussa oman pelaajan Avatar Visibility -asetukseksi Force Lookalike ja tarkista, että Lookalike näkyy ja tilana on Lookalike. Tee eleitä lähellä toista pelaajaa. Lookaliken sormet seuraavat avatarin sormia, mutta kasvot eivät liiku.
4. Jos avatarissa on sisältötunnisteita, tarkista sen näkyminen tunnisteet estävällä käyttäjätilillä ennen tunnisteita koskevan valinnan muuttamista ja sen jälkeen. Muut pelaajat saavat tallennetun muutoksen vasta, kun avatarin käyttäjä vaihtaa avataria tai liittyy instanssiin uudelleen.
5. Palauta Avatar Visibility -asetukseksi Use Content Filter.

## Aiheesta lisää [#related]

[Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling) käsittelee etäisyyteen perustuvaa piilottamista ja Generic-avatareja, [Sisällön suodatus](/cck/content-filtering) suodattimia ja niiden tarkistusjärjestystä sekä [Testaus- ja suorituskykytyökalut](/cck/testing-and-performance#local-test-avatars-and-other-players) sitä, mitä muut pelaajat näkevät testauksen aikana.
