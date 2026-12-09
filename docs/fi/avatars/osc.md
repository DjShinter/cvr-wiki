---
title: "OSC ja OSCQuery"
description: "Kaikki nykyisen ChilloutVR-version lähettämät ja vastaanottamat OSC-osoitteet. Avatarin parametrit, avatarin ja profiilin vaihto, silmänkorkeus, ohjaussyötteet, ChatBox, kasvonseuranta, portit, käynnistysparametrit ja OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR:n OSC-palvelimen kautta tietokoneen sovellukset voivat ohjata avatarin parametreja, vaihtaa avataria, liikuttaa pelaajaa ja kirjoittaa ChatBoxiin. Peli puolestaan ilmoittaa sovelluksille avatarin parametriarvot. Osoitteita tarvitaan sekä OSC-työkaluille rakennettavissa avatareissa että työkalujen toteutuksessa, esimerkiksi kasvon- ja sykkeenseurannassa, musiikin visualisoinnissa ja ohjainsovelluksissa. Kasvonseurannan parametrien nimet ja kasvonseurannan binäärilohko kuvataan sivulla [OSC-kasvonseuranta](/avatars/osc-face-tracking/).

## OSC:n käyttöönotto [#turning-osc-on]

OSC on oletusarvoisesti käytössä asetuksella **Settings > Implementation > OSC > Enable OSC** (`ImplementationOSCServerEnabled`). Asetuksen vaihtaminen käynnistää tai pysäyttää palvelimen heti ilman pelin uudelleenkäynnistystä. Jos peli käynnistetään parametrilla `--safe-mode`, asetus poistetaan käytöstä ja muutos tallennetaan. Ota asetus silloin uudelleen käyttöön vikasietotilassa pelaamisen jälkeen.

Samassa kohdassa on asetus **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`, oletusarvoisesti pois käytöstä). Kun asetus on käytössä, pelin loki näyttää kaikki vastaanotetut ja lähetetyt viestit, viestit, joita yksikään moduuli ei hyväksynyt, ja arvon hylkäämisen syyn. Ota asetus ensin käyttöön, jos työkalu ei näytä vaikuttavan peliin.

## Portit, palvelinnimi ja käynnistysparametrit [#ports-host-and-launch-arguments]

Peli kuuntelee UDP-liikennettä kaikissa verkkoliitännöissä ja lähettää samasta verkkopistokkeesta, joten vastaukset tulevat kuunteluportista.

| Kohde | Oletus | Käynnistysparametri | Sallitut arvot |
| --- | --- | --- | --- |
| Kuunteluportti (peli vastaanottaa) | `9000` | `--osc-listener-port=<port>` | `1` ... `65535` |
| Lähetysosoite (peli lähettää) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP-osoite tai palvelinnimi, joka ratkaistaan kerran käynnistyksessä. Ensimmäinen osoite valitaan. |
| Lähetysportti | `9001` | `--osc-sender-port=<port>` | `1` ... `65535` |
| OSCQuery-palvelun nimen etuliite | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Mikä tahansa epätyhjä teksti |

Virheellinen tai sallitun välin ulkopuolinen arvo kirjataan lokiin ja ohitetaan, jolloin oletusarvo jää voimaan. Jos portti 9000 on jo toisen ohjelman käytössä, palvelin ei käynnisty ja loki kehottaa valitsemaan toisen portin parametrilla `--osc-listener-port=`. Lisää käynnistysparametrit Steamissa pelin kohdassa **Properties > General > Launch Options**, esimerkiksi `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

OSC-palvelimen käynnistyessä peli käynnistää myös OSCQuery-palvelun (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` kokoonpanossa `OSCQuery.dll`). Palvelun nimi koostuu etuliitteestä, yhdysmerkistä ja kuudesta satunnaisesta heksadesimaalimerkistä, esimerkiksi `ChilloutVR-GameClient-3FA91C`. Nimi vaihtuu palvelimen jokaisella käynnistyskerralla. `--osc-query-prefix=` korvaa vain etuliitteen, ja satunnainen loppuosa lisätään aina. Vaihda etuliitettä tarvittaessa, jos OSC-sovellus etsii tiettyä palvelunimeä eikä tunnista ChilloutVR:ää.

Peli ilmoittaa mDNS:n kautta kaksi palvelua, `_oscjson._tcp` (HTTP-palvelin) ja `_osc._udp` (OSC:n kuunteluportti). Molemmat ilmoitetaan osoitteessa `127.0.0.1`, joten palveluhaku on tarkoitettu samalla tietokoneella toimiville sovelluksille. HTTP-palvelin valitsee käynnistyksessä vapaan TCP-portin ja kirjaa sen lokiriville, joka alkaa tekstillä `Starting OSCQuery Server on`.

| HTTP-pyyntö | Palauttaa |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (kuunteluportti), `OSC_TRANSPORT` (`UDP`) ja tuetut laajennukset (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Koko osoitepuu, myös solmut `avatar`, `input` ja `chatbox` |
| `GET /avatar` ja mikä tahansa sen alisolmu | Pyydetty solmu, esimerkiksi `/avatar/parameters/<name>` tai `/avatar/eyeheight` |
| `GET /input` ja `/input/<name>` | Syötesolmu tai yksittäinen syöte |

Jokaisella solmulla on `FULL_PATH`, `ACCESS` (`0` ei käyttöoikeutta, `1` vain luku, `2` vain kirjoitus, `3` luku ja kirjoitus), `TYPE` (`f`, `i`, `T` tai `s`), `VALUE` ja joskus `DESCRIPTION` ja `RANGE`. Avatarin solmu rakennetaan uudelleen jokaisella avatarin latauksella. `VALUE` sisältää parametrien nykyiset arvot, ja `ACCESS` on `1` parametreille, joihin peli ei salli kirjoittamista.

Peli etsii myös muita sovelluksia, jotka ilmoittavat palvelun `_oscjson._tcp`. Se lukee kunkin sovelluksen tiedot osoitteesta `?HOST_INFO` ja osoitepuun juuresta. Tämän jälkeen se lähettää jokaisen lähtevän viestin tavallisen lähetysosoitteen lisäksi sovelluksen ilmoittamaan osoitteeseen `OSC_IP` ja porttiin `OSC_PORT`. Osoitteen `/avatar` alaiset viestit lähetetään vain sovelluksille, joiden osoitepuussa on solmu `avatar`. Kun sovellus poistuu mDNS:stä, peli lopettaa lähetykset sille.

## Arvotyypit [#value-types]

| OSC-tyyppi | Tunniste | Käyttö pelissä |
| --- | --- | --- |
| 32-bittinen liukuluku | `f` | Liukulukuparametrit, akselit, silmänkorkeus |
| 32-bittinen kokonaisluku | `i` | Kokonaislukuparametrit, eleanimaatioiden ja vaihtovalintojen arvot |
| Totuusarvo | `T` tai `F` | Totuusarvoparametrit, painikkeet, ChatBoxin liput |
| Merkkijono | `s` | Avatarin tunniste, profiilin nimi, ChatBoxin teksti, avatarin nimi |
| Binäärilohko | `b` | Kasvonseurannan binäärilohko |
| Ei argumenttia | | `/avatar/parameters/<name>` kirjoittaa ilman argumenttia arvon `1` |

Peli vastaanottaa myös OSC-nippuja ja purkaa ne yksittäisiksi viesteiksi. Osoitteiden etuliitteet, kuten `/avatar/parameters/` ja `/input/`, täsmäävät kirjainkoosta riippumatta. Verkkosäie lisää viestit jonoihin, ja pääsäie käsittelee ne kerran ruudussa. Kun jono täyttyy, ylimääräiset viestit hylätään. Raja on 8 192 viestiä parametrityyppiä ja 1 024 viestiä syötetyyppiä kohden.

## Avatarin osoitteet [#avatar-addresses]

Näitä osoitteita käsittelee `ABI_RC.Systems.OSC.Modules.OSCAvatarModule`, ja ne vaikuttavat vain paikallisen pelaajan omaan avatariin.

### Vastaanotettavat viestit [#received]

| Osoite | Argumentit | Vaikutus |
| --- | --- | --- |
| `/avatar/parameters/<name>` | yksi `f`, `i` tai `T`/`F`, tai ei argumenttia | Kirjoittaa parametriin `<name>`. Katso jäljempänä. |
| `/avatar/change` | `s`, avatarin tunniste (GUID) | Vaihtaa kyseiseen avatariin. Viesti ohitetaan kolmen sekunnin ajan edellisestä OSC:n kautta tehdystä avatarin vaihdosta ja aina, jos teksti ei ole GUID. |
| `/avatar/profile/change` | `s`, profiilin nimi | Lataa nimetyn Advanced Avatar Settings -profiilin. `default` lataa oletusarvot. Tuntematon nimi kirjataan lokiin ja ohitetaan. |
| `/avatar/eyeheight` | `f`, metreinä | Asettaa silmänkorkeuden. Katso [Skaalaus](#scaling). |

### Lähetettävät viestit [#sent]

| Osoite | Tyyppi | Lähetyshetki |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` tai `T`/`F` parametrin mukaan | Aina, kun parametrin arvo vaihtuu. Katso jäljempänä. |
| `/avatar/change` | `s` | Kun avatarin lataus valmistuu tai aktiivinen silmän- tai suunseurantamoduuli vaihtuu. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Heti jokaisen `/avatar/change`-viestin jälkeen. |
| `/avatar/profile/change` | `s` | Avatarin latautuessa ja jokaisella profiilinvaihdolla. Arvo on `default`, kun profiilia ei ole käytössä. |
| `/avatar/eyeheight` | `f` | Avatarin latautuessa ja silmänkorkeuden muuttuessa. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Avatarin latautuessa ja maailman skaalaussääntöjen muuttuessa. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Samoin kuin edellä. |

### Vain OSCQueryssa näkyvät tiedot [#oscquery-only]

`/avatar/name` on vain luettava merkkijono, joka sisältää nykyisen avatarin nimen. Peli ei lähetä sitä viestinä. Lue nimi OSCQueryn kautta, jossa se päivittyy avatarin solmun uudelleenrakennuksessa. Myös `/avatar/avatarfullfacetracking` on luettavissa OSCQuerylla.

### Parametrit [#parameters]

Osoitteen `/avatar/parameters/` jälkeinen teksti on Animator-parametrin tarkka nimi kirjainkoko ja mahdolliset vinoviivat mukaan lukien. Esimerkiksi `/avatar/parameters/v2/JawOpen` kohdistuu parametriin `v2/JawOpen`. Peli hakee nimen paikallisen avatarin Animatorista. Jos sitä ei ole määritetty avatarissa, viesti hylätään virhettä kirjaamatta, vaikka yksityiskohtainen lokitus olisi käytössä. Liukuluku välitetään silti kasvonseurantamoduuleille, joten OSC-kasvonseuranta toimii myös avatareilla, joille ei ole määritetty kaikkia ilmeitä (katso [OSC-kasvonseuranta](/avatars/osc-face-tracking/)). Peli hylkää viestin, jossa on merkkijonoargumentti tai useampi kuin yksi argumentti.

Arvo muunnetaan parametrille määritettyyn tyyppiin.

| Parametrin tyyppi | OSC:n kirjoittama arvo |
| --- | --- |
| Liukuluku | Luku sellaisenaan. `T` on `1` ja `F` on `0`. |
| Kokonaisluku | Luku pyöristettynä lähimpään kokonaislukuun. |
| Totuusarvo | `true`, kun arvo on vähintään `0.5`. |
| Laukaisin | Aktivoituu, kun arvo on vähintään `0.5`, ja nollautuu muulloin. |

Jokainen kirjoitus kulkee metodin `PlayerSetup.ChangeAnimatorParam` kautta lähteellä `OSC`. Advanced Avatar Settings -valikko käyttää samaa metodia, joten myös valikot päivittyvät (katso [Parametrien asettaminen](/avatars/parameter-setters/)). Se, välittyykö muutos muille pelaajille, riippuu parametrista.

| Parametri | OSC-kirjoitus | Näkyy muille pelaajille |
| --- | --- | --- |
| Tavallinen nimi, Advanced Avatar Settings käytössä ja parametri mahtuu synkronointibudjettiin | otetaan käyttöön | kyllä |
| Nimi alkaa merkillä `#` | otetaan käyttöön | ei, vain paikallinen |
| Laukaisin | otetaan käyttöön | ei, laukaisimia ei synkronoida |
| Parametri ylittää synkronointibudjetin tai avatarin Advanced Avatar Settings ei ole käytössä | otetaan käyttöön | ei |
| Ydinparametri (esimerkiksi `GestureLeft` tai `Grounded`) tai animaatiokäyrän ohjaama parametri | ohitetaan | |

Taulukko perustuu sivuihin [Animator-parametrit](/avatars/animator-parameters/) ja [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/). OSC:n kautta kirjoitettuja arvoja ei tallenneta profiiliin.

Lähtevät parametriviestit perustuvat Animator-hallinnan muutostapahtumiin. Peli ilmoittaa, kun määritetyn parametrin arvo muuttuu sen kautta. Tämä koskee esimerkiksi ydinparametreja `GestureLeft` ja `MovementY`, valikkomuutoksia, parametriohjaimia, parametrivirtoja ja Lua-kirjoituksia. Peli myös kaiuttaa paikalliset OSC-kirjoitukset takaisin. Suoraan Unityn `Animator`-komponenttiin tehtyjä kirjoituksia (kontaktit, anturit ja WASM) ei ilmoiteta. Peli lähettää parametrin vain, kun sen arvo poikkeaa viimeksi lähetetystä. Muisti tyhjennetään avatarin vaihdossa, joten uuden avatarin arvot ilmoitetaan sitä mukaa kuin ne kirjoitetaan.

## Skaalaus [#scaling]

`/avatar/eyeheight` pyytää silmänkorkeutta metreinä tyypin `ABI_RC.Systems.AvatarScaling.UniversalScaling` kautta lähteellä `External`. Pyyntö ohitetaan, jos `/avatar/eyeheightscalingallowed` on epätosi (maailma on estänyt manuaalisen skaalauksen) tai luku ei ole äärellinen. Muulloin arvo rajataan maailman määrittämään vähimmäis- ja enimmäiskorkeuteen tai, jos niitä ei ole määritetty, välille `0.01` ja `10000` metriä. Tämä on pelin liukusäätimen sallimaa väliä `0.2` ja `5` metriä laajempi. `/avatar/eyeheightmin` ja `/avatar/eyeheightmax` ilmoittavat liukusäätimen rajat, kun maailma ei määritä omia rajoja.

## Kasvonseuranta [#face-tracking]

`/tracking/face/v1` vastaanottaa yhden täsmälleen 102 tavun binäärilohkon, jossa kukin tavu vastaa yhtä Unified Expressions -ilmettä. Muut viestimuodot ohitetaan, ja kultakin ruudulta käytetään vain uusinta lohkoa. Silmän- ja suunseurannan OSC-moduulit lukevat lohkon. Kasvonseurannan liukulukuja voi lähettää myös osoitteen `/avatar/parameters/` kautta.

Peli lähettää osoitteeseen `/avatar/avatarfullfacetracking` arvon `true`, kun nykyisellä avatarilla on kasvonseuranta, minkään synkronoitavan parametrin nimi ei ala merkkijonolla `v2/` eikä sisällä merkkijonoa `/v2/` ja silmän- tai suunseurannan OSC-moduuli on käynnissä. Lähettävä sovellus voi valita lipun perusteella joko binäärilohkon tai yksittäiset parametrit. Ilmeiden järjestys, parametrien nimet ja OSCQueryn ylimääräiset `v2/`-merkinnät ovat sivulla [OSC-kasvonseuranta](/avatars/osc-face-tracking/).

## Ohjaussyötteiden osoitteet [#input-addresses]

`/input/<name>` välittää syötteet näppäimistön ja ohjainten rinnalla toimivalle moduulille `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`. Nimet täsmäävät kirjainkoosta riippumatta. Kukin arvo säilyy, kunnes tilalle lähetetään uusi. Painike pysyy siis painettuna, kunnes sille lähetetään `F` tai `0`.

### Akselit [#axes]

Akseli hyväksyy liukuluvun, kokonaisluvun tai lukua vastaavan merkkijonon. Arvo rajataan välille `-1` ja `1`.

| Nimi | Vaikutus |
| --- | --- |
| `Horizontal` | Liike vasemmalle (negatiivinen) ja oikealle (positiivinen). |
| `Vertical` | Liike taakse (negatiivinen) ja eteen (positiivinen). Ohjaa myös kiihdytys- ja jarrutussyötteitä. |
| `LookHorizontal` | Kääntyminen vasemmalle ja oikealle. Vain työpöytätilassa. |
| `LookVertical` | Katsominen alas ja ylös. Vain työpöytätilassa. Skaalataan hiiren herkkyysasetuksella. |
| `MoveHoldFB` | Vieritysarvo, jolla siirretään kädessä pidettävää objektia kauemmas tai lähemmäs. |
| `GripLeftValue`, `GripRightValue` | Analoginen tarttumissyöte, joka rajataan edelleen välille `0` ja `1`. |

### Painikkeet [#buttons]

Painike hyväksyy arvon `T`/`F`, kokonaisluvun `0` tai `1`, liukuluvun `0` tai `1` tai merkkijonon `0`, `1`, `true` tai `false`. Muut arvot hylätään. Useimmat painikkeet vaikuttavat painallushetkellä eli tilan vaihtuessa pois päältä päälle.

| Nimi | Vaikutus |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Liikuttaa painettuna. Syöte lisätään akselien arvoihin. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Kääntää painettuna. Vain työpöytätilassa. |
| `Jump` | Hyppää painettuna ja nousee lentotilassa. |
| `Run` | Juoksee painettuna. |
| `Crouch`, `Prone` | Vaihtaa painalluksesta kyykky- tai makuuasentoa. `Crouch` laskee lentotilassa, kun painike pidetään painettuna. |
| `UseLeft`, `UseRight` | Vuorovaikutus kyseisellä kädellä (liipaisin). |
| `GrabLeft`, `GrabRight` | Tarttuu kyseisellä kädellä. `GrabLeft` toimii vain VR:ssä. |
| `DropLeft`, `DropRight` | Pakottaa pudottamaan kädessä pidettävän objektin. Työpöytätilassa molemmat pudottavat saman objektin. |
| `QuickMenuToggleLeft` | Avaa tai sulkee pikavalikon. |
| `QuickMenuToggleRight` | Avaa tai sulkee päävalikon. |
| `Voice` | Toimii puhepainikkeena. Sekä painallus että painettuna pysyminen välitetään, joten toiminto tukee puhetta painettuna ja mikrofonin tilan vaihtoa painalluksesta. |
| `IndependentHeadTurn` | Kääntää päätä erikseen painettuna. Vaihda toiminnon tilaa kahdella nopealla painalluksella. |
| `Zoom` | Zoomaa painettuna. |
| `Reload` | Lataa valikot ja HUD:n uudelleen. |
| `ToggleNameplates`, `ToggleHUD` | Vaihtaa nimikylttien tai HUD:n näkyvyyttä. |
| `SwitchMode` | Peli hyväksyy syötteen, mutta nykyisessä versiossa sillä ei ole vaikutusta. |
| `ToggleFlightMode` | Ottaa lentotilan käyttöön tai pois käytöstä. |
| `Respawn` | Palauttaa aloituspisteeseen. |
| `ToggleCamera` | Ottaa kannettavan kameran käyttöön tai pois käytöstä. |
| `ToggleSeated` | Ottaa istuen pelaamisen käyttöön tai pois käytöstä. |
| `PanicButton` | Piilottaa kaikkien muiden pelaajien avatarit ja poistaa kaikki propit. Niiden palauttaminen voi edellyttää liittymistä uudelleen instanssiin. |
| `QuitGame` | Sulkee pelin. |

### Arvosyötteet [#values]

Arvosyöte hyväksyy liukuluvun, kokonaisluvun tai lukua vastaavan merkkijonon. Uusi arvo otetaan käyttöön vain, jos se poikkeaa edellisestä lähetetystä arvosta.

| Nimi | OSCQuery-tyyppi | Vaikutus |
| --- | --- | --- |
| `Emote` | `i` | Toistaa numeron mukaisen eleanimaation. Alkuarvo on `-1`, joten ensimmäinen `0` lasketaan muutokseksi. |
| `Toggle` | `i` | Asettaa vaihtotilan. |
| `GestureLeft`, `GestureRight` | `f` | Asettaa kyseisen käden eleen arvon sivulla [Käsieleet](/avatars/hand-gestures/) kuvatulla asteikolla. |

Kaikki 44 syötenimeä näkyvät OSCQueryssa osoitteen `/input` alla solmuina, joihin voi vain kirjoittaa.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` käsittelee kahta osoitetta. Molemmat edellyttävät, että ChatBox ja **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, oletusarvoisesti käytössä) ovat käytössä. Jos pelaaja poistaa asetuksen käytöstä, muidenkaan OSC-viestit eivät näy, ellei pelaaja tee käyttäjäkohtaista poikkeusta.

| Osoite | Argumentit | Vaikutus |
| --- | --- | --- |
| `/chatbox/input` | `s` viesti, `T`/`F` välitön lähetys, sitten valinnaiset `T`/`F` ääni-ilmoitus (oletus pois), `T`/`F` näkyvyys ChatBox-kuplassa (oletus päällä), `T`/`F` näkyvyys historiaikkunassa (oletus pois) | Kun välitön lähetys on epätosi, peli avaa näppäimistön valmiiksi täytetyllä tekstillä. Kun se on tosi, viesti lähetetään heti. |
| `/chatbox/typing` | `T`/`F` kirjoitustila, sitten valinnainen `T`/`F` ääni-ilmoitus (oletus pois) | Näyttää tai piilottaa pelaajan yläpuolella olevan kirjoitusilmaisimen. |

Lippujen on oltava totuusarvoja. Kokonaisluvut hylätään. Näin lähetettyihin viesteihin sovelletaan tyypin `ABI_RC.Systems.ChatBox.ChatBoxNetwork` tavallisia ChatBox-rajoja, jotka ovat enintään 256 merkkiä, enintään 1 300 tavua koodattuna ja enintään neljä viestiä minkä tahansa 10 sekunnin aikana. Ylimääräiset viestit hylätään ilman ilmoitusta. Muut ohjausmerkit kuin rivinvaihdot ja sarkaimet poistetaan, ja muut pelaajat näkevät OSC-viestit sinivihreässä kuplassa.
