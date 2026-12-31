---
title: "Skaalaus ja näkyvyysrajaus"
description: "Avatarien yleinen skaalaus nykyisessä peliversiossa (arvoväli, skaalan käyttöönotto, Generic-avatarit, vanhat skaalausanimaatiot, asetukset ja OSC) sekä muiden pelaajien avatarien näkyvyysrajaus, korvaaminen Lookalikeilla, poistaminen muistista ja verkkotiedon rajoittaminen."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "9139927e76e3"
---

Jokaisen avatarin kokoa voi muuttaa pelissä riippumatta siitä, onko sisällöntuottaja tehnyt sille skaalausvalikon. Kun katsoja ei tarvitse toisen pelaajan avataria tai kaikkia sen verkkotietoja, peli voi piilottaa avatarin, näyttää sen tilalla Lookaliken tai vähentää siitä välitettäviä tietoja. Nämä toiminnot määräävät, miten avatarin juuriobjektin skaala, Animator ja kasvot käyttäytyvät muiden pelaajien näkymissä.

## Yleinen skaalaus [#universal-scaling]

Yleisen skaalauksen ansiosta avatarin käyttäjä voi valita minkä tahansa avatarin korkeuden. Korkeudella tarkoitetaan silmänkorkeutta metreinä. Kun avatar on lähetetty ja ladattu peliin, peli käyttää sen luonnollisena silmänkorkeutena [CVR Avatar](/cck/components/cvr-avatar) -komponentin View Position -kentän Y-koordinaattia. Kaikki skaalaus suhteutetaan tähän korkeuteen.

### Arvoväli [#range]

Sallittu arvoväli riippuu pyynnön lähteestä.

| Lähde | Arvoväli | Käyttökohteet |
|--------|-------|---------|
| Pelaaja | `0.2` m:stä `5` m:iin | Päävalikon (Main Menu) Avatar Height -liukusäädin (jonka asteikko alkaa arvosta `0.25` m), sen palautuspainike, skaalausele ja pelaajasivun Copy Height -painike |
| OSC | `0.01` m:stä `10000` m:iin | `/avatar/eyeheight`, katso [OSC](/avatars/osc/) |

Maailmat eivät voi rajoittaa skaalausta nykyisessä peliversiossa. Pelissä on valmius maailman määrittämälle korkeusvälille ja asetukselle, jolla manuaalisen skaalauksen voi estää. OSC välittää nämä tiedot osoitteissa `/avatar/eyeheightmin`, `/avatar/eyeheightmax` ja `/avatar/eyeheightscalingallowed`. CCK:ssa, Luassa tai WASMissa ei kuitenkaan ole toimintoa niiden asettamiseen, joten niiden arvot ovat aina `0.2`, `5` ja `true`. Skriptit voivat lukea korkeuden, mutta eivät asettaa sitä. Luassa tähän käytetään `Avatar`-tyypin metodia `GetHeight` ja WASMissa metodeja `GetInitialHeight()` ja `GetCurrentHeight()`, jotka kuuluvat tyyppiin `CVR.Player`, esimerkiksi `LocalPlayer.PlayerObject.GetCurrentHeight()` (katso [CVR-sidonnat](/wasm/api/cvr-bindings)).

Tee VR:ssä skaalausele puristamalla molempien käsien tarttumispainikkeita (kädet nyrkkiin) ja liikuttamalla käsiä toisiaan kohti tai kauemmas toisistaan. Kun Invert Scale Gesture on pois käytöstä, käsien lähentäminen suurentaa avataria ja loitontaminen pienentää sitä. Asetuksen ohjetekstissä suunnat on ilmoitettu päinvastoin. Kun Avatar Scale Gesture -valintana on Grip + Trigger, pidä lisäksi molemmat liipaisimet painettuina. Eleen aikana peli näyttää korkeuden käsien välissä ja kohdistaa korkeuden avatarin luonnolliseen korkeuteen, kun tämä kohta ohitetaan.

### Skaalan käyttöönotto [#how-the-scale-is-applied]

Paikallisessa peliasiakkaassa peli kertoo joka ruudulla avatarin lähetyshetken juuriobjektin skaalan Y-arvon valitun korkeuden ja luonnollisen silmänkorkeuden suhteella ja asettaa tuloksen skaalaksi kaikilla kolmella akselilla. Laskennassa käytetään vain juuriobjektin skaalan Y-arvoa, joten akseleittain vaihteleva skaala yhdenmukaistuu yleisen skaalauksen ajaksi. Skaalan muuttuessa peli muuttaa pelaajahahmon törmäyttimen (vähintään `0.05`), pelialueen, kannettavan kameran, valikoiden ja ohjainten säteiden kokoa.

Korkeus välittyy muille pelaajille silmänkorkeutena. Heidän peliasiakkaansa skaalaavat avatarin kopion samalla tavalla sen silmänkorkeuden ja juuriobjektin skaalan perusteella. Lisäksi ne muuttavat pelaajakapselin korkeudeksi vähintään `0.5` m ja säteeksi `height / 6` (vähintään `0.05` m).

Tämä koskee myös Generic-avatareja. Muiden pelaajien peliasiakkaat skaalaavat Generic-avatarin juuriobjektin pelaajan silmänkorkeuden ja avatarin View Position -kentän korkeuden perusteella vain, jos kentän korkeus on yli nollan. Verkko-IK:lla ohjattava asento vaatii edelleen humanoidiavatarin. Jos peli ei pysty ottamaan avatarin IK:ta käyttöön paikallisessa peliasiakkaassa (käytännössä, jos avatarin `Animator`-komponentilla ei ole humanoidityyppistä Avatar-resurssia), peliasiakas ilmoittaa avatarin muille Generic-avatarina. Muiden pelaajien kopioon ei tällöin sovelleta verkko-IK:ta. Kun avatarin tilalla normaalisti näkyisi humanoidiavatarin Lookalike tai varahahmo, peli piirtää sen sijasta yleisen sijaismallin (katso [Lookaliket](/avatars/lookalikes)).

Seuraavat pelaajan asetukset ovat valikossa Settings > Interactions > Avatar Scaling.

| Asetus (avain) | Oletus | Merkitys |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | käytössä | Antaa avatarin oman skaalausanimaation ohjata kokoa, katso jäljempänä. |
| Persistent Height (`AvatarScalingPersistHeight`) | pois käytöstä | Säilyttää valitun korkeuden avataria vaihdettaessa ja peliä uudelleenkäynnistettäessä. Muuten jokainen avatar otetaan käyttöön luonnollisella silmänkorkeudellaan. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | pois käytöstä | Vaihtaa eleen suunnan, jolloin käsien loitontaminen suurentaa avataria. |
| Smooth Scaling (`AvatarScalingSmooth`) | pois käytöstä | Siirtyy uuteen korkeuteen vähitellen välittömän muutoksen sijaan. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Vaihtoehdot ovat Disabled, Grip ja Grip + Trigger. |

Viimeksi valittu korkeus tallentuu asetukseen `AvatarHeight` (`0`, jos arvoa ei ole tallennettu).

### Vanhat skaalausanimaatiot [#legacy-scaling-animations]

Vanhoissa avatareissa kokoa muutetaan animoimalla juuriobjektin skaalaa valikon vaihtovalinnalla tai liukusäätimellä. Peli tunnistaa tällaiset animaatiot, jotta yleinen skaalaus ei kumoaisi niitä. Kun Detect Legacy Scaling on käytössä ja juuriobjektin skaala muuttuu muuksi kuin pelin asettamaksi arvoksi yli sekunnin kuluttua viimeisestä yleisen skaalauksen muutoksesta, peli siirtyy käyttämään vanhaa skaalaustapaa. Peli lakkaa korvaamasta juuriobjektin skaalaa, antaa animaation muuttaa sitä ja päivittää tallennetun korkeuden animaation mukaiseksi. Sama korkeus välittyy muille pelaajille, joten hekin näkevät animaatiolla asetetun koon.

Kun pelaaja seuraavan kerran käyttää liukusäädintä, skaalauselettä tai OSC:tä, yleinen skaalaus ottaa skaalan taas hallintaansa ja ohittaa animaation. Jos Detect Legacy Scaling on pois käytöstä, peli hallitsee skaalaa jatkuvasti eikä juuriobjektin skaalausanimaatioilla ole vaikutusta. Tunnistus ei ole käytössä myöskään ensimmäisen sekunnin aikana avatarin latauduttua, joten peli korvaa oletustilassa asetetun juuriobjektin skaalan.

### OSC-osoitteet [#osc-endpoints]

Skaala on käytettävissä OSC:n kautta, ja vain luettavat arvot näkyvät myös OSCQueryssa. Muut OSC-toiminnot kuvataan sivulla [OSC ja OSCQuery](/avatars/osc/).

| Osoite | Suunta | Tyyppi | Merkitys |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | vastaanotto ja lähetys | liukuluku | Nykyinen silmänkorkeus metreinä. Yhden liukuluvun lähettäminen asettaa korkeuden. Peli lähettää arvon aina korkeuden muuttuessa ja avatarin vaihdon jälkeen. |
| `/avatar/eyeheightmin` | lähetys | liukuluku | Pienin pelaajan valittavissa oleva korkeus. |
| `/avatar/eyeheightmax` | lähetys | liukuluku | Suurin pelaajan valittavissa oleva korkeus. |
| `/avatar/eyeheightscalingallowed` | lähetys | totuusarvo | Onko manuaalinen skaalaus sallittu. Nykyisessä peliversiossa aina `true`, katso [Arvoväli](#range). |

### Avatarin valmistelu skaalaukseen [#what-to-do-as-a-creator]

1. Aseta [CVR Avatar](/cck/components/cvr-avatar) -komponentin View Position -kentän arvo silmien kohdalle. Tämä piste määrittää silmänkorkeuden, johon kaikki skaalaus suhteutetaan. Jos katselupiste on liian korkealla, avatar jää liian pieneksi millä tahansa valitulla korkeudella. Sama koskee Generic-avatareja, sillä muut peliasiakkaat skaalaavat Generic-avatarin vain, jos sen View Position -kentän korkeus on yli nollan.
2. Poista vaihtovalinnat ja liukusäätimet, joilla kokoa muutetaan animoimalla juuriobjektin skaalaa. Yleinen skaalaus toimii kaikilla pelaajilla, eivätkä pelaajat, joilla Detect Legacy Scaling on pois käytöstä, näe animaatiota lainkaan.
3. Animoi lapsiobjektia, jos tehosteen on tarkoitus muuttaa vain osaa avatarista. Peli korvaa ainoastaan juuriobjektin skaalan. Toimi samoin sijainnin ja kierron kanssa. Peli palauttaa juuriobjektin paikallisen sijainnin ja kierron `Animator`-komponentin päivityksen jälkeen sekä paikallisessa että muiden pelaajien peliasiakkaissa (katso [Korvauspaikat ja tasot](/avatars/override-slots-and-layers)). Siksi animaatiolla voi liikuttaa vain lapsiobjektia, esimerkiksi luustoa.

Testaa skaalausta muuttamalla Avatar Height -liukusäätimen arvoa ja tarkkailemalla avataria peilistä. Tarkista sitten toisella peliasiakkaalla, että muut pelaajat näkevät avatarin samankokoisena.

## Muiden pelaajien avatarien näkyvyysrajaus [#remote-avatar-culling]

Jokainen peliasiakas päättää kunkin muun pelaajan osalta, piirretäänkö avatar ja kuinka paljon sen verkkotietoja pyydetään.

### Huomioitavat kamerat [#cameras-that-count]

Peli tarkistaa kaikkien muiden pelaajien näkyvyyden paikallisen pelaajan näkymässä sekä kannettavan kameran ja sen polkutilan näkymässä, kun ne ovat käytössä. Niiden kuvaamat pelaajat katsotaan siis näkyviksi silloinkin, kun paikallinen pelaaja katsoo muualle. Muita kameroita, kuten peilien sekä maailmojen ja propien kameroita, ei huomioida. Jos Cull Avatars by View on käytössä ja pelaaja on näkökentän ulkopuolella (katso jäljempänä), pelaaja jää piiloon myös peilissä tai maailman kameran näytöllä.

Pelaaja on näkökentässä, jos avatarin juuriobjekti on enintään `3` m:n päässä jostakin huomioitavasta kamerasta tai suunta kamerasta juuriobjektiin poikkeaa kameran etusuunnasta alle noin 101 astetta (pistetulo on vähintään `-0.2`). Näkyvyys tarkistetaan leveän kartion perusteella kameran varsinaisen näkökartion sijaan. Kaikki jäljempänä mainitut etäisyydet mitataan lähimpään huomioitavaan kameraan.

### Näkyvyysrajauksen perusteet [#why-an-avatar-gets-culled]

Kutakin jäljempänä kuvattua perustetta vastaa katsojan asetus valikossa Settings > Content Filters > Avatar Distance Disabling. Jos kaikki kolme asetusta ovat pois käytöstä, näkyvyysrajaus ei piilota avatareja. Etäisyyteen perustuva rajaus on kuitenkin oletusarvoisesti käytössä. Uudessa tai oletusarvoihin palautetussa asetustiedostossa Disable Avatars at Distance on käytössä etäisyydellä `25` m ja myös Filter Friends on käytössä. Peli tallentaa kaikki asetukset oletusarvot mukaan lukien, joten pelaajilla, joilla oli asetustiedosto jo ennen versiota 2026.6.0, säilyvät aiemmin tallennetut arvot. Jos pelaaja ei ole koskaan muuttanut näitä asetuksia, vanhan oletuksen mukainen etäisyysraja on `10` m, rajaus on pois käytöstä ja kaverit jäävät rajauksen ulkopuolelle. Alla olevat oletusarvot vastaavat nykyistä peliversiota.

| Peruste | Asetus (avain) | Oletus | Sääntö |
|--------|---------------|---------|------|
| Etäisyys | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), etäisyys asetuksessa Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` m:stä `50` m:iin) | käytössä, `25` m | Avatar piilotetaan etäisyysrajan ylittyessä. Piilotettu avatar tulee takaisin näkyviin `0.5` m rajan sisäpuolella. |
| Näkökenttä | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | pois käytöstä | Avatar piilotetaan näkökentän ulkopuolella. |
| Enimmäismäärä | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), määrä asetuksessa Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5`:stä `50`:een) | pois käytöstä, `10` | Vain lähimmät avatarit näytetään enimmäismäärään asti. Jo näkyvät avatarit saavat etäisyysvertailussa `1.5` m:n etumatkan, jotta ne eivät vilku näkyviin ja pois rajalla. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) on oletusarvoisesti käytössä, joten etäisyys- ja määräraja koskevat kavereita samalla tavalla kuin muita pelaajia. Jos katsoja poistaa asetuksen käytöstä, kavereihin ei sovelleta kumpaakaan rajausta eivätkä he vie paikkoja näkyvien avatarien enimmäismäärästä. Vanhaa asetusta, joka näytti etäällä olevien pelaajien tilalla sijaisavatarin, ei enää ole. Piilotetun avatarin tilalla piirretään sen Lookalike.

Nimikyltit rajataan erikseen. Nimikyltti näkyy, kun pelaaja on näkökentässä enintään `25` m:n etäisyydellä.

### Näkyvyysrajauksen vaiheet [#what-happens-when-an-avatar-is-culled]

Kun avatar on piilossa etäisyys- tai määrärajan vuoksi, katsojan peliasiakas piirtää sen tilalle pelaajan [Lookaliken](/avatars/lookalikes) tai varahahmon verkko-IK:n mukaisessa asennossa, jos pelaaja on näkökentässä tai Cull Avatars by View on pois käytöstä. Jos Cull Avatars by View piilottaa pelaajan, tämän kohdalle ei piirretä mitään.

1. Ruudulla, jolla avatar rajataan pois näkyvistä, peli asettaa ydinparametrin `IsAnimatorEnabled` arvoksi `false`. Animator päivittyy vielä kerran tällä arvolla. Ohjaa parametrilla avatar sellaiseen tilaan, johon sen voi jättää pysäytetyksi (katso [Animator-parametrit](/avatars/animator-parameters)).
2. Seuraavalla ruudulla peli poistaa avatarin juuriobjektin (GameObject) käytöstä ja sen tilalle ilmestyy Lookalike. Animator säilyttää tilansa käytöstä poiston ajan.
3. Avatarin ollessa piilossa peliasiakas lakkaa päivittämästä ydinparametreja pelaajan liikkumistietojen perusteella ja vastaanottamasta pelaajan [Advanced Avatar Settings](/avatars/aas-bookkeeping) -arvoja.
4. Kun avatar tuodaan taas näkyviin, se ilmestyy ruudun lopussa, kun kyseisen ruudun verkon kautta saatu asento on päivitetty avatariin. Lookalike katoaa samalla hetkellä. Peli aktivoi juuriobjektin uudelleen, palauttaa parametrin `IsAnimatorEnabled` arvoon `true`, ottaa uusimmat Advanced Avatar Settings -arvot käyttöön, kirjoittaa kaikki ydinparametrit uudelleen ja pakottaa parametrin `CancelEmote` päälle yhden ruudun ajaksi.

Kun juuriobjekti ei ole aktiivinen, kaikki avatarin toiminnot pysähtyvät, mukaan lukien Animator, Dynamic Bones ja Magica Cloth (katso [Toissijainen liike](/avatars/dynamics)), Unityn rajoitteet, hiukkaset, äänilähteet, valot, Lua-skriptit ja Custom Render Texture -päivitykset sekä muut aktiivista GameObjectia edellyttävät toiminnot. Avatarin ulkopuoliset toiminnot jatkuvat. Pelaajan puheääni kuuluu edelleen, pelaajakapselin törmäyttimen koko muuttuu pelaajan korkeuden mukaan ja nimikyltti, juuriobjektin sijainti, avatarin tilalle piirrettävä Lookalike sekä verkkotiedot päivittyvät (katso [Verkko-IK:n päivitystarve](#network-ik-interest)).

Jos avatar pysyy etäisyys- tai määrärajan vuoksi piilossa pidempään kuin Unload Hidden Avatars After -asetuksessa määritetyn ajan (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, oletus `60`, arvolla `0` avatarit pidetään muistissa), peli poistaa sen kokonaan muistista. Kun avatar palaa sallitulle alueelle, peli lataa sen uudelleen ja muodostaa sen uudestaan. Näkökenttärajaus ei koskaan poista avataria muistista. Lookalike pysyy näkyvissä avatarin ollessa poissa muistista. Kun pelaaja palaa sallitulle alueelle, nimikyltissä näkyy latausvaiheen tila Queued, Downloading N% tai Loading, kunnes avatar on taas näkyvissä. Uudelleen ladattu avatar aloittaa alusta ja sen komponentit alustetaan uudelleen. Avatarin latausta lykätään, kun pelaaja on piilossa mistä tahansa kolmesta syystä. Instanssiin kaukana liittyvä pelaaja näkyy siis Lookalikena, kunnes hän tulee sallitulle alueelle.

Näkyviin jätetyn toisen pelaajan avatarin animaatiot jatkuvat silloinkin, kun yksikään sen renderöijistä ei näy ruudulla. Peli asettaa kaikkien avatarien `Animator`-komponentin tilaksi Always Animate, sekä paikallisessa että muiden pelaajien kopioissa, joten tilakone jatkaa toimintaansa ja luiden asentoja päivitetään edelleen. Vain pelin oma etäisyyteen, näkökenttään tai enimmäismäärään perustuva näkyvyysrajaus pysäyttää animaation poistamalla koko avatarin käytöstä.

Kun Dehumanize Remote Avatars on käytössä (samassa asetusosiossa, oletusarvoisesti pois käytöstä), katsojan peliasiakas poistaa humanoidirigin muiden pelaajien avatareilta verkko-IK-ohjauksen ajaksi, jos avatarissa on enintään 256 tasoa ja 1024 parametria. Eleanimaation ajaksi peliasiakas palauttaa rigin ja säilyttää Animatorin tilan. Valikossa varoitetaan, että eleanimaatiot saattavat nytkähtää ja käynnissä olevat tilasiirtymät nollautua.

## Verkko-IK:n päivitystarve [#network-ik-interest]

Piilottamisesta riippumatta katsojan peliasiakas saa sitä vähemmän pelaajan seurantatietoja, mitä kauempana pelaaja on katsojan huomioitavista kameroista. Tietoja saadaan vielä vähemmän avatarin ollessa piilossa tai näkökentän ulkopuolella. Palvelin määrittää tarkat etäisyysportaat.

Kasvonseurannan, silmänseurannan ja sormien tietoja pyydetään vain näkökentässä olevilta pelaajilta. Päivitystarpeen pienentyessä ensimmäisenä jäävät pois kasvojen ja silmien seurantatiedot, sitten sormien tiedot. Pienimmillä tasoilla lähetetään lähinnä juuriobjektin tiedot ja kehon päivitystiheyttä rajoitetaan. Jos piilotetun avatarin tilalla piirretään Lookalike, kehon päivityksiä saadaan edelleen kyseistä etäisyyttä vastaavalla normaalilla tiheydellä, mutta kasvojen, silmien tai sormien tietoja ei saada. Piilotettujen avatarien pienennettyä päivitystarvetta käytetään vain, kun pelaajan kohdalle ei piirretä mitään (pelaaja on näkökentän ulkopuolella ja Cull Avatars by View on käytössä).

Kun toisen pelaajan avatarin päivityksiin ei enää sisälly kasvotietoja, peli poistaa sen huulisynkronoinnin ja silmänliikkeet käytöstä. Viseemit, räpyttely, silmänliikkeet ja [OSC-kasvonseurannan](/avatars/osc-face-tracking) arvot eivät enää päivity kyseisessä avatarin kopiossa, kunnes pelaaja on taas lähellä ja näkökentässä. Ota tämä huomioon kasvonseurantaparametreihin perustuvia tehosteita tehdessä. Tehosteiden liike ei näy kaukana oleville katsojille eikä silloin, kun pelaaja on katsojan takana.

## Aiheesta lisää [#related]

[Animator-parametrit](/avatars/animator-parameters) luettelee parametrin `IsAnimatorEnabled` ja muut ydinparametrit. [Lookaliket](/avatars/lookalikes) kuvaa, mitä katsojat näkevät piilotetun avatarin tilalla. Muut OSC-toiminnot kuvataan sivulla [OSC ja OSCQuery](/avatars/osc), ja View Position asetetaan komponentissa [CVR Avatar](/cck/components/cvr-avatar).
