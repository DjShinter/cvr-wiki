---
title: "Skaalaus ja näkyvyysrajaus"
description: "Avatarien yleinen skaalaus nykyisessä peliversiossa, sen rajat, skaalan käyttöönotto, vanhat skaalausanimaatiot ja OSC-osoitteet sekä muiden pelaajien avatarien näkyvyysrajaus ja verkkotiedon rajoittaminen."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Jokaisen avatarin kokoa voi muuttaa pelissä riippumatta siitä, onko avatarilla oma skaalausvalikko. Muiden pelaajien avatarit voidaan piilottaa tai niiden verkkotietoa vähentää, kun katsoja ei tarvitse sitä. Nämä toiminnot vaikuttavat siihen, miten avatarin juuren skaala, Animator ja kasvot toimivat muiden pelaajien näkymissä.

## Yleinen skaalaus [#universal-scaling]

Yleinen skaalaus antaa käyttäjän valita mille tahansa avatarille korkeuden. Korkeus tarkoittaa silmien korkeutta metreinä. Latauksessa peli lukee luonnollisen silmänkorkeuden [CVR Avatar](/cck/components/cvr-avatar) -komponentin View Position -asetuksen Y-koordinaatista ja suhteuttaa kaikki skaalat siihen. Skaalauslogiikka on tyypeissä `ABI_RC.Systems.AvatarScaling.UniversalScaling` ja `ABI_RC.Core.Player.PlayerSetup` kokoonpanossa `Assembly-CSharp.dll`.

### Arvoväli [#range]

Pyynnön lähde määrää sallitun arvovälin.

| Lähde | Arvoväli | Käyttökohteet |
|--------|-------|---------|
| Käyttäjä | `0.2` m:stä `5` m:iin tai maailman säännön määrittämä suppeampi väli | Avatar Scale -liukusäädin, skaalausele, korkeuden palautus ja pelaajasivun Copy Height -painike |
| Ulkoinen | `0.01` m:stä `10000` m:iin tai maailman määrittämä väli | OSC:n `/avatar/eyeheight` ja modit |
| Maailma | `0.01` m:stä `10000` m:iin | Maailman säännöt |

Maailman sääntö voi estää manuaalisen skaalauksen tai supistaa käyttäjän arvoväliä (molemmat rajat välillä `0.2` ja `5` m). Säännöt poistuvat maailmasta poistuttaessa. Jos maailma asetti korkeuden, pelaajan itse valitsema korkeus palautuu. Nykyisessä peliversiossa vain modit voivat asettaa näitä sääntöjä. CCK, Lua ja WASM eivät tarjoa siihen toimintoa. Kun manuaalinen skaalaus on estetty, käyttäjän ja OSC:n pyynnöt ohitetaan. Skriptit voivat lukea korkeuden (Luan `Avatar`-tyypin `GetHeight`, WASM:n `GetInitialHeight` ja `GetCurrentHeight`, katso [CVR-sidonnat](/wasm/api/cvr-bindings)), mutta eivät asettaa sitä.

### Skaalan käyttöönotto [#how-the-scale-is-applied]

Paikallisessa peliasiakkaassa peli kirjoittaa avatarin juuren `localScale`-arvon joka ruudulla.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` on juuren skaala, jolla avatar julkaistiin. Siitä käytetään vain Y-arvoa, joten juuren eri akseleilla oleva skaala yhdenmukaistuu yleisen skaalauksen aikana. Skaalan muututtua peli muuttaa pelaajahahmon törmäyttimen (vähintään `0.05`), pelialueen, kannettavan kameran, valikoiden ja ohjainten säteiden kokoa.

Korkeus välitetään silmien korkeutena juuren verkkotiedoissa. Muut peliasiakkaat skaalaavat avatarkopionsa samalla tavalla sen silmien korkeuden ja juuren skaalan perusteella. Lisäksi ne asettavat pelaajakapselin korkeudeksi vähintään `0.5` m ja säteeksi `height / 6` (vähintään `0.05` m). Muiden pelaajien kopioiden skaalaus koskee vain humanoidiavatareja, sillä se kulkee verkon kautta ohjattavan IK-rungon mukana.

| Asetusavain | Oletus | Merkitys |
|-------------|---------|---------|
| `AvatarHeight` | `0` (ei tallennettua arvoa) | Viimeksi valittu korkeus metreinä. |
| `AvatarScalingPersistHeight` | `false` | Säilyttää korkeuden avataria vaihdettaessa. Muuten kukin avatar aloittaa omasta silmänkorkeudestaan. |
| `AvatarScalingSmooth` | `false` | Siirtyy uuteen korkeuteen pehmeästi välittömän muutoksen sijaan. |
| `GestureAvatarScale` | `2` | VR-skaalausele. `0` pois käytöstä, `1` tarttumispainike, `2` tarttumispainike ja liipaisin. |
| `GestureAvatarScaleInvert` | `false` | Vaihtaa keskenään suurentavan ja pienentävän käden liikkeen. |
| `ControlScalingDetectLegacy` | `true` | Tunnistaa skaalausanimaatiot. Katso jäljempänä. |

### Vanhat skaalausanimaatiot [#legacy-scaling-animations]

Vanhat avatarit skaalaavat itseään animoimalla juuren `localScale`-arvoa valikon vaihtovalinnalla tai liukusäätimellä. Yleinen skaalaus ohittaisi animaation, joten peli tunnistaa tällaiset muutokset. Kun vanhan skaalauksen tunnistus on käytössä, peli vaihtaa vanhaan tilaan, jos juuren skaala vaihtuu muuksi kuin pelin itse kirjoittamaksi arvoksi yli sekunti edellisen yleisen skaalamuutoksen jälkeen. Peli lakkaa silloin korvaamasta juuren skaalaa ja asettaa tallennetun korkeuden vastaamaan animaatiota (`initialEyeHeight * animatedScale.y / InitialScale.y`). Koska tämä korkeus lähetetään verkon kautta, myös muut pelaajat näkevät animoidun koon.

Kun liukusäädintä, elettä tai OSC:tä käytetään seuraavan kerran, yleinen skaalaus ottaa taas juuren skaalan hallintaansa ja ohittaa animaation. Jos vanhan skaalauksen tunnistus on pois käytöstä, peli hallitsee juuren skaalaa jatkuvasti eivätkä juuren skaalausanimaatiot vaikuta. Tunnistus on estetty myös ensimmäisen sekunnin ajan avatarin latauduttua, joten peli korvaa oletustilan asettaman juuren skaalan.

### OSC-osoitteet [#osc-endpoints]

OSC:n avatarimoduuli tarjoaa skaalan luettavaksi ja asetettavaksi. Vain luettavat arvot näkyvät myös OSCQueryssa. Muita OSC-toimintoja kuvataan sivulla [OSC-kasvonseuranta](/avatars/osc-face-tracking).

| Osoite | Suunta | Tyyppi | Merkitys |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | vastaanotto ja lähetys | liukuluku | Nykyinen silmänkorkeus metreinä. Yhden liukuluvun lähettäminen asettaa korkeuden ulkoisena pyyntönä. Peli lähettää arvon korkeuden muuttuessa ja avatarin vaihdon jälkeen. |
| `/avatar/eyeheightmin` | lähetys | liukuluku | Pienin valittavissa oleva korkeus. |
| `/avatar/eyeheightmax` | lähetys | liukuluku | Suurin valittavissa oleva korkeus. |
| `/avatar/eyeheightscalingallowed` | lähetys | totuusarvo | `false`, kun maailman sääntö estää skaalauksen. Osoitteeseen `/avatar/eyeheight` kirjoitetut arvot ohitetaan silloin. |

### Avatarin valmistelu skaalaukseen [#what-to-do-as-a-creator]

1. Aseta [CVR Avatar](/cck/components/cvr-avatar) -komponentin View Position silmien kohdalle. Se määrittää silmänkorkeuden, johon skaala suhteutetaan. Liian korkea näkymäpiste tekee avatarista liian pienen kaikilla valituilla korkeuksilla.
2. Poista kokoa muuttavat vaihtovalinnat ja liukusäätimet, jotka animoivat juuren skaalaa. Yleinen skaalaus toimii kaikilla pelaajilla, ja pelaajat, joilla vanhan skaalauksen tunnistus on pois käytöstä, eivät näe animaatiota.
3. Animoi lapsiobjektia, jos vain avatarin osan koon on muututtava. Peli korvaa ainoastaan juuren skaalan.

## Muiden pelaajien avatarien näkyvyysrajaus [#remote-avatar-culling]

Kukin peliasiakas päättää erikseen, piirretäänkö kunkin muun pelaajan avatar ja kuinka paljon siitä pyydetään verkkotietoa. Toteutus on tyypissä `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` ja sen tyypissä `CullingJob` kokoonpanossa `Assembly-CSharp.dll`.

### Huomioitavat kamerat [#cameras-that-count]

Peli vertaa kaikkia muita pelaajia kameraluetteloon, johon kuuluu paikallinen näkymä (aktiivinen kuuntelukomponentti) ja enintään kahdeksan tärkeää kameraa. Kannettava kamera ja polkukamera rekisteröivät itsensä tärkeiksi kameroiksi, joten niiden kuvaamat avatarit katsotaan näkyviksi, vaikka pelaaja katsoisi muualle. Vain aktiiviset ja käytössä olevat kamerat huomioidaan. Peilit eivät kuulu luetteloon.

Pelaaja on näkökentässä, kun avatarin juuri on enintään `3` m:n päässä jostakin näistä kameroista tai kun suunta kamerasta juureen poikkeaa kameran etusuunnasta alle noin 101 astetta (pistetulo vähintään `-0.2`). Tarkistus käyttää leveää kartiota ilman kameran varsinaisen näkymätilavuuden testausta. Jäljempänä etäisyys tarkoittaa aina etäisyyttä lähimpään huomioitavaan kameraan.

### Näkyvyysrajauksen perusteet [#why-an-avatar-gets-culled]

Avatarien piilottaminen edellyttää, että katsoja ottaa sen käyttöön sisältösuodattimessa. Kun kaikki kolme asetusta ovat pois käytöstä, näkyvyysrajaus ei piilota avatareja.

| Peruste | Asetusavain | Oletus | Sääntö |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, etäisyys kentässä `ContentFilterBlockAvatarsAtDistanceDistance` | pois, `10` m | Avatar piilotetaan etäisyysrajan ulkopuolella. Piilotettu avatar palaa näkyviin `0.5` m rajan sisäpuolella. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | pois | Avatar piilotetaan, kun se ei ole näkökentässä. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, määrä kentässä `ContentFilterBlockAvatarsMaximumLimit` | pois, `10` | Vain lähimmät avatarit näytetään enimmäismäärään asti. Jo näkyvissä olevat avatarit saavat `1.5` m:n etumatkan, jotta ne eivät vilku rajalla. |

Kaverit ohittavat etäisyys- ja määrärajan, ellei katsoja ota käyttöön asetusta `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Rajauksen ohittavat kaverit eivät vie paikkoja enimmäismäärästä.

Nimikyltit rajataan erikseen. Nimikyltti näkyy, kun pelaaja on näkökentässä ja enintään `25` m:n päässä.

### Näkyvyysrajauksen vaiheet [#what-happens-when-an-avatar-is-culled]

1. Kun avatar rajataan pois, peli asettaa samalla ruudulla ydinparametrin `IsAnimatorEnabled` arvoksi `false`. Animator päivittyy vielä kerran tällä arvolla. Käytä parametria ohjataksesi avatarin tilaan, johon sen voi jättää pysäytetyksi (katso [Animator-parametrit](/avatars/animator-parameters)).
2. Seuraavalla ruudulla avatarin juuri-GameObject muuttuu passiiviseksi. Animator säilyttää tilansa poissa käytöstä.
3. Kun avatar on piilossa, peliasiakas lakkaa käyttämästä liikepaketin ydinparametreja ja lopettaa pelaajan [Advanced Avatar Settings](/avatars/aas-bookkeeping) -virran tilauksen.
4. Kun avatar näytetään uudelleen, juuri aktivoidaan, `IsAnimatorEnabled` palautuu arvoon `true`, puskuroidut AAS-arvot otetaan käyttöön, kaikki ydinparametrit kirjoitetaan uudelleen ja `CancelEmote` pakotetaan päälle yhdeksi ruuduksi.

Juuren ollessa passiivinen kaikki avatarissa pysähtyy, mukaan lukien Animator, Dynamic Bones ja Magica Cloth (katso [Toissijainen liike](/avatars/dynamics)), Unityn rajoitteet, hiukkaset, äänilähteet, valot, Lua-skriptit ja Custom Render Texture -päivitykset sekä muut aktiivista GameObjectia edellyttävät toiminnot. Avatarin ulkopuolella toimivat edelleen pelaajan puheääni, pelaajakapselin törmäytin (jonka koko seuraa verkosta saatua korkeutta), nimikyltti, juuren sijainti ja verkkotieto vähennetyllä päivitystarpeella.

Jos avatar pysyy piilossa etäisyys- tai määrärajan takia pidempään kuin `ExperimentalDormantAvatarSeconds` (oletus `60`), peli poistaa sen muistista kokonaan. Kun avatar palaa sallitulle alueelle, peli lataa ja luo sen uudelleen. Näkökenttärajaus ei poista avataria muistista.

Näkyvissä oleviin muiden pelaajien avatareihin sovelletaan yhä Unityn omaa näkyvyysrajausta. Peli asettaa niiden Animator-tilaksi Cull Update Transforms, joten tilakone jatkaa toimintaansa näkymän ulkopuolella, mutta luihin ei kirjoiteta, kun mikään avatarin renderöijä ei ole näkyvissä.

## Verkko-IK:n päivitystarve [#network-ik-interest]

Näkyvyysrajauksesta erillään kukin peliasiakas ilmoittaa palvelimelle, kuinka paljon päivityksiä se tarvitsee kustakin toisesta pelaajasta. Arvo lasketaan pelaajakohtaisesti lähimmän huomioitavan kameran etäisyyden, avatarin piirtotilan ja näkökentässä olemisen perusteella. `0.5` m:n hystereesi estää arvon sahaamisen. Muutokset lähetetään enintään kerran `0.15` sekunnissa, ja palvelin pienentää pelaajan verkko-IK-pakettien kokoa ja lähetystiheyttä tämän mukaan samaan tapaan kuin puheäänen vuonohjauksessa.

Kasvojen, silmien ja sormien seurantatietoja pyydetään vain näkökentässä olevilta pelaajilta. Päivitystarpeen laskiessa kasvojen ja silmien seuranta jää ensin pois ja seuraavaksi sormien seuranta. Pienimmillä tasoilla paketissa on lähinnä juuren tiedot ja kehon lihaspäivitysten tahtia rajoitetaan. Piilotetuille avatareille on oma pienennetty päivitystarpeen arvo. Tarkat etäisyysporrastukset kuuluvat palvelinprotokollaan, eivätkä ne näy kokoonpanossa `Assembly-CSharp.dll`.

Jos muun pelaajan avatarille ei enää pyydetä kasvotietoja, peli poistaa sen huulisynkronoinnin ja silmänliikkeet käytöstä. Viseemit, räpyttely, silmänliikkeet ja [OSC-kasvonseurannan](/avatars/osc-face-tracking) arvot lakkaavat päivittymästä kyseisessä kopiossa, kunnes pelaaja on jälleen lähellä ja näkökentässä. Huomioi tämä kasvonseurantaparametreihin perustuvissa tehosteissa. Kaukana tai katsojan takana olevien pelaajien kopioissa liike ei näy.

## Aiheesta lisää [#related]

[Animator-parametrit](/avatars/animator-parameters) luettelee parametrin `IsAnimatorEnabled` ja muut ydinparametrit. [OSC-kasvonseuranta](/avatars/osc-face-tracking) kuvaa muita OSC-toimintoja, ja silmien korkeuden määräävä View Position asetetaan komponentissa [CVR Avatar](/cck/components/cvr-avatar).
