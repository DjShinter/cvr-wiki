---
title: "OSC ja OSCQuery"
description: "ChilloutVR:n kaikki OSC-osoitteet lähetykseen ja vastaanottoon: avatarin parametrit ja vaihdot, syöte, ChatBox, kasvonseuranta, portit ja OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR:n pieni OSC-palvelin mahdollistaa avatarin parametrien ohjaamisen, avatarin vaihtamisen, pelaajan liikuttamisen ja ChatBoxiin kirjoittamisen tietokoneella toimivista ohjelmista. Peli puolestaan välittää ohjelmille avatarin parametrien arvot. Tietoja tarvitaan rakennettaessa avatareja OSC-työkaluille, kuten kasvonseurantaa, sykemittausta, musiikin visualisointia ja ohjaimia varten, sekä kehitettäessä näitä työkaluja. Kasvonseurannan parametrien nimet ja kasvonseurannan binäärilohko kuvataan tarkemmin sivulla [OSC-kasvonseuranta](/avatars/osc-face-tracking/).

## OSC:n käyttöönotto [#turning-osc-on]

OSC on oletusarvoisesti käytössä kohdassa Settings > Implementation > OSC > Enable OSC (asetus `ImplementationOSCServerEnabled`). Asetuksen vaihtaminen käynnistää tai pysäyttää palvelimen välittömästi ilman pelin uudelleenkäynnistystä. Pelin käynnistäminen asetuksella `--safe-mode` poistaa OSC:n käytöstä ja tallentaa muutoksen. Ota OSC siis uudelleen käyttöön vikasietotilassa pelaamisen jälkeen. Kun näin tapahtuu, lokiin ilmestyy rivi `OSC has been disabled in the settings, this happens when starting the game in safe mode.`

Samassa osiossa on Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, oletusarvoisesti pois käytöstä). Kun asetus on käytössä, pelin lokiin kirjataan kaikki vastaanotetut ja lähetetyt viestit, kaikki viestit, joita mikään palvelimen osa ei hyväksynyt, sekä arvon hylkäämisen syy. Ota tämä asetus ensimmäisenä käyttöön, jos työkalu ei näytä vaikuttavan peliin. Etsittävät lokirivit on lueteltu kohdassa [Testaus](#testing-your-setup).

## Portit, palvelinnimi ja käynnistysasetukset [#ports-host-and-launch-arguments]

Peli kuuntelee UDP-liikennettä kaikissa verkkoliitännöissä ja lähettää viestit samasta vastakkeesta, joten vastaukset tulevat kuunteluportista.

| Kohde | Oletusarvo | Käynnistysasetus | Hyväksyttävät arvot |
| --- | --- | --- | --- |
| Kuunteluportti (pelin vastaanotto) | `9000` | `--osc-listener-port=<port>` | `1` ... `65535` |
| Lähetysosoite (pelin lähetys) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP-osoite tai palvelinnimi, jonka osoite selvitetään kerran käynnistyksessä (käyttöön otetaan ensimmäinen osoite) |
| Lähetysportti | `9001` | `--osc-sender-port=<port>` | `1` ... `65535` |
| OSCQuery-palvelun nimen etuliite | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Mikä tahansa teksti, joka ei ole tyhjä |

Virheellinen tai sallitun vaihteluvälin ulkopuolinen arvo kirjataan lokiin ja ohitetaan, jolloin oletusarvo jää voimaan. Jos portti 9000 on jo toisen ohjelman käytössä, palvelin ei käynnisty ja loki kehottaa valitsemaan toisen portin asetuksella `--osc-listener-port=`. Lisää käynnistysasetukset Steamissa pelin kohtaan Ominaisuudet > Yleiset > Käynnistysasetukset, esimerkiksi `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Palvelimen käynnistyessä peli käynnistää myös OSCQuery-palvelun. Nimi muodostuu etuliitteestä, yhdysmerkistä ja kuudesta satunnaisesta heksadesimaalimerkistä, esimerkiksi `ChilloutVR-GameClient-3FA91C`. Nimi vaihtuu joka kerta, kun palvelin käynnistyy. `--osc-query-prefix=` korvaa vain etuliitteen, ja satunnainen loppuosa lisätään aina. Etuliitteen vaihtaminen auttaa, jos OSC-sovellus etsii tiettyä palvelun nimeä eikä tunnista ChilloutVR:ää.

Peli ilmoittaa mDNS:n kautta kaksi palvelua, `_oscjson._tcp` (HTTP-palvelin) ja `_osc._udp` (OSC:n kuunteluportti), molemmat osoitteessa `127.0.0.1`. Palvelujen haku on siis tarkoitettu samalla tietokoneella toimiville sovelluksille. HTTP-portiksi valitaan käynnistyksessä vapaa TCP-portti, joka näkyy lokissa tekstillä `Starting OSCQuery Server on` alkavalla rivillä.

| HTTP-pyyntö | Palauttaa |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (kuunteluportti), `OSC_TRANSPORT` (`UDP`) ja tuetut laajennukset (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Koko osoitepuu solmuineen `avatar`, `input` ja `chatbox` |
| `GET /avatar` ja mikä tahansa sen alapuolinen solmu | Kyseinen solmu, esimerkiksi `/avatar/parameters/<name>` tai `/avatar/eyeheight` |
| `GET /input` ja `/input/<name>` | Syötesolmu tai yksittäinen syöte |

Kullakin solmulla on `FULL_PATH`, `ACCESS` (`0` ei käyttöoikeutta, `1` vain luku, `2` vain kirjoitus, `3` luku ja kirjoitus), `TYPE` (`f`, `i`, `T` tai `s`), `VALUE` ja joskus `DESCRIPTION` ja `RANGE`. Avatarin solmu rakennetaan uudelleen joka kerta, kun avatar ladataan, joten `VALUE` sisältää parametrien ajantasaiset arvot ja `ACCESS` on `1` niille parametreille, joihin peli ei salli kirjoittamista. Solmun `/avatar/profile/change` kenttä `RANGE` luettelee nykyisen avatarin profiilien nimet.

Peli etsii myös muita sovelluksia, jotka ilmoittavat palvelun `_oscjson._tcp`. Peli lukee jokaiselta sovellukselta osoitteen `?HOST_INFO` tiedot sekä koko osoitepuun ja lähettää sen jälkeen kaikki lähtevät viestit tavallisen lähetysosoitteen lisäksi sovelluksen ilmoittamaan osoitteeseen `OSC_IP` ja porttiin `OSC_PORT`. Osoitteen `/avatar` alaiset viestit lähetetään vain sovelluksille, joiden osoitepuussa on `avatar`-solmu. Kun sovellus poistuu mDNS:stä, peli lakkaa lähettämästä sille viestejä.

Palvelut, joiden nimi alkaa merkkijonolla `ChilloutVR-GameClient` (kirjainkoosta riippumatta), ohitetaan, sillä kyseessä ovat muut ChilloutVR:n peliasiakkaat, esimerkiksi samalla tietokoneella käynnissä oleva toinen peliasiakas. Peli ei lähetä niille viestejä ja kirjaa lokiin `Ignoring the service <name> because it's another ChilloutVR client`. Asetuksella `--osc-query-prefix=` eri etuliitteellä käynnistetty peliasiakas ei täytä tätä ehtoa, ja sitä käsitellään kuten muitakin sovelluksia.

## Arvotyypit [#value-types]

| OSC-tyyppi | Tunniste | Käyttö pelissä |
| --- | --- | --- |
| 32-bittinen liukuluku | `f` | Liukulukuparametrit, akselit, silmänkorkeus |
| 32-bittinen kokonaisluku | `i` | Kokonaislukuparametrit, eleanimaatioiden ja vaihtovalintojen arvot |
| Totuusarvo | `T` tai `F` | Totuusarvoparametrit, painikkeet, ChatBoxin liput |
| Merkkijono | `s` | Avatarin tunniste, profiilin nimi, ChatBoxin teksti, avatarin nimi |
| Binäärilohko | `b` | Kasvonseurannan binäärilohko |
| Ei argumenttia | | `/avatar/parameters/<name>` kirjoittaa ilman argumenttia arvon `1` |

Peli hyväksyy myös OSC-nippuja ja purkaa ne yksittäisiksi viesteiksi. Osoitteiden etuliitteet, kuten `/avatar/parameters/` ja `/input/`, täsmäävät kirjainkoosta riippumatta. Peli käsittelee vastaanotetut viestit kerran ruudussa, yksi viestityyppi kerrallaan. Saman tyypin viestit (esimerkiksi liukulukuparametrien kirjoitukset) käsitellään saapumisjärjestyksessä, mutta kukin tyyppi käsitellään omana eränään. Älä siis oleta, että saman ruudun aikana saapuvat kokonaisluku- ja liukulukukirjoitukset käsitellään saapumisjärjestyksessä suhteessa toisiinsa. Kun yhden ruudun aikana saapuu yli 8192 saman parametrityypin viestiä (tai 1024 saman syötetyypin viestiä), ylimääräiset viestit hylätään. Kasvonseurantaan välitetään lisäksi vain ruudun ensimmäiset 128 liukulukua.

## Avatarin osoitteet [#avatar-addresses]

Nämä osoitteet vaikuttavat vain paikallisen pelaajan omaan avatariin.

### Vastaanotettavat viestit [#received]

| Osoite | Argumentit | Vaikutus |
| --- | --- | --- |
| `/avatar/parameters/<name>` | yksi `f`, `i` tai `T`/`F`, tai ei argumenttia | Kirjoittaa parametriin `<name>`, katso jäljempänä. |
| `/avatar/change` | `s`, avatarin tunniste (GUID) | Vaihtaa avatarin ja kirjaa lokiin `Received OSC command to change avatar to <id>. Changing...`. Viesti ohitetaan kolmen sekunnin ajan edellisestä OSC:n kautta tehdystä avatarin vaihdosta (loki varoittaa, ettei käyttöväli ole vielä kulunut) ja myös silloin, jos teksti ei ole GUID-tunniste. |
| `/avatar/profile/change` | `s`, profiilin nimi | Lataa nimetyn Advanced Avatar Settings -profiilin. `default` lataa oletusarvot. Tuntematon nimi ohitetaan, ja lokiin kirjataan nykyisen avatarin profiilien nimet. |
| `/avatar/eyeheight` | `f`, metreinä | Asettaa silmänkorkeuden, katso [Skaalaus](#scaling). |

### Lähetettävät viestit [#sent]

| Osoite | Tyyppi | Lähetyshetki |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` tai `T`/`F` parametrin mukaan | Aina kun parametri saa uuden arvon, katso jäljempänä. |
| `/avatar/change` | `s` | Kun avatarin lataus valmistuu tai aktiivinen silmän- tai suunseurantamoduuli vaihtuu. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Heti jokaisen `/avatar/change`-viestin jälkeen. |
| `/avatar/profile/change` | `s` | Avatarin latautuessa ja jokaisella profiilin vaihdolla. Arvo on `default`, kun profiilia ei ole käytössä. |
| `/avatar/eyeheight` | `f` | Avatarin latautuessa ja silmänkorkeuden muuttuessa. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Avatarin latautuessa ja maailmasta poistuttaessa. Arvot ovat aina `0.2` ja `5`, eli pelin liukusäätimen vaihteluvälin rajat, koska maailmoille ei voi määrittää omaa vaihteluväliä nykyisessä peliversiossa. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Kuten edellä. Nykyisessä peliversiossa aina `true`. |

### Vain OSCQueryssa näkyvät tiedot [#oscquery-only]

`/avatar/name` on vain luettavissa oleva merkkijono, joka sisältää nykyisen avatarin nimen. Peli ei koskaan lähetä sitä viestinä. Lue nimi OSCQueryn kautta, jossa se päivittyy avatarin solmun uudelleenrakennuksen yhteydessä. Myös `/avatar/avatarfullfacetracking` on luettavissa sieltä.

### Parametrit [#parameters]

Osoitteen `/avatar/parameters/` jälkeinen teksti on Animator-parametrin täsmällinen nimi mahdollisine vinoviivoineen (osoite `/avatar/parameters/v2/JawOpen` kohdistuu parametriin `v2/JawOpen`). Myös kirjainkoon on täsmättävä. Peli etsii nimen avatarin Animatorista. Jos parametria ei ole määritetty avatarille, viesti ohitetaan ilman virheilmoitusta, vaikka yksityiskohtainen lokitus olisi käytössä. Liukuluvut välitetään silti kasvonseurantamoduuleille, minkä ansiosta OSC-kasvonseuranta toimii myös avatareissa, joille ei ole määritetty jokaista ilmettä (katso [OSC-kasvonseuranta](/avatars/osc-face-tracking/)). Peli hylkää viestin, jossa on useampi kuin yksi argumentti tai merkkijonoargumentti.

Arvo muunnetaan parametrille määritettyyn tyyppiin:

| Parametrin tyyppi | OSC:n kirjoittama arvo |
| --- | --- |
| Float | Luku sellaisenaan. `T` on `1` ja `F` on `0` |
| Int | Luku pyöristettynä lähimpään kokonaislukuun |
| Bool | `true`, kun arvo on vähintään `0.5` |
| Trigger | Laukeaa, kun arvo on vähintään `0.5`, ja nollautuu muulloin |

OSC käyttää samaa parametrien kirjoitusmetodia kuin Advanced Avatar Settings -valikko, joten myös valikot päivittyvät (katso [Parametrien asettaminen](/avatars/parameter-setters/)). Muutoksen välittyminen muille pelaajille riippuu yksittäisestä parametrista:

| Parametri | OSC-kirjoitus | Näkyy muille pelaajille |
| --- | --- | --- |
| Tavallinen nimi avatarilla, jolla Advanced Avatar Settings on käytössä, synkronointibudjetin rajoissa | otetaan käyttöön | kyllä |
| Nimi alkaa merkillä `#` | otetaan käyttöön | ei, vain paikallinen |
| Laukaisin | otetaan käyttöön | ei, laukaisimia ei koskaan synkronoida |
| Parametri ylittää synkronointibudjetin tai avatarin Advanced Avatar Settings ei ole käytössä | otetaan käyttöön | ei |
| Ydinparametri (esimerkiksi `GestureLeft`, `Grounded`) tai animaatiokäyrän ohjaama parametri | ohitetaan | |

Taulukko perustuu sivuihin [Animator-parametrit](/avatars/animator-parameters/) ja [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/). OSC:n kautta kirjoitetut arvot eivät tallennu itsestään profiiliin. Profiiliin tallentuvat valikkokohtien arvot tallennushetkellä.

Peli ilmoittaa määritetyn parametrin arvon aina, kun se todella muuttuu pelin oman kirjoitusmetodin kautta. Tähän kuuluvat ydinparametrit, kuten `GestureLeft` tai `MovementY`, valikkomuutokset, parametriohjaimet, parametrivirrat, laukaisimet, Lua sekä paikallisen pelaajan omien OSC-kirjoitusten kaiutus. Edellisen arvon toistavaa kirjoitusta ei ilmoiteta, eikä myöskään suoraan Unityn `Animator`-komponenttiin tehtyjä muutoksia. Parametrin arvo lähetetään vain, jos se eroaa viimeksi lähetetystä arvosta. Tieto edellisistä arvoista tyhjennetään avatarin vaihtuessa, joten uuden avatarin jokainen arvo ilmoitetaan uudelleen sitä mukaa kuin niitä kirjoitetaan.

## Skaalaus [#scaling]

`/avatar/eyeheight` pyytää tiettyä silmänkorkeutta metreinä. Pyyntö ohitetaan, jos luku ei ole äärellinen. Muutoin se rajataan välille `0.01` ... `10000` metriä. Tämä vaihteluväli on laajempi kuin pelin liukusäätimessä sallittu `0.2` ... `5` metriä, jonka rajat ilmoitetaan osoitteissa `/avatar/eyeheightmin` ja `/avatar/eyeheightmax`. Maailmat eivät voi kaventaa kumpaakaan vaihteluväliä nykyisessä peliversiossa (katso [Vaihteluväli](/avatars/scaling-and-culling/#range)). Sivulla [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling/) kuvataan, miten avatarin skaala muodostuu silmänkorkeuden perusteella.

## Kasvonseuranta [#face-tracking]

`/tracking/face/v1` hyväksyy yhden täsmälleen 102 tavun binäärilohkon argumenttina. Yksi tavu vastaa yhtä Unified Expressions -ilmettä. Muut viestit ohitetaan, ja kussakin ruudussa käytetään vain uusinta lohkoa. Silmän- ja suunseurannan OSC-moduulit lukevat lohkon. Kasvonseurannan liukuluvut voivat saapua myös osoitteen `/avatar/parameters/` kautta.

Peli lähettää osoitteeseen `/avatar/avatarfullfacetracking` arvon `true`, kun nykyisellä avatarilla on [CVR Face Tracking](/cck/components/cvr-face-tracking) -komponentti, minkään sen synkronoitavan parametrin nimi ei ala etuliitteellä `v2/` (eikä sisällä merkkijonoa `/v2/`) ja silmän- tai suunseurannan OSC-moduuli on käynnissä. Lähettävä sovellus voi lukea lipun ja valita sen perusteella binäärilohkon tai yksittäiset parametrit. Lohkon tavujärjestys, parametrien nimet ja OSCQueryn ylimääräiset `v2/`-merkinnät on lueteltu sivulla [OSC-kasvonseuranta](/avatars/osc-face-tracking/).

## Ohjaussyötteiden osoitteet [#input-addresses]

`/input/<name>` välittää syötteitä näppäimistön ja ohjainten rinnalla toimivaan syötelähteeseen. Nimet täsmäävät kirjainkoosta riippumatta. Kukin arvo säilyy, kunnes tilalle lähetetään uusi, joten painike pysyy painettuna, kunnes sille lähetetään `F` tai `0`.

### Akselit [#axes]

Akseli hyväksyy liukuluvun, kokonaisluvun tai lukua vastaavan merkkijonon. Arvo rajataan välille `-1` ... `1`.

| Nimi | Vaikutus |
| --- | --- |
| `Horizontal` | Liikuttaa vasemmalle (negatiivinen) tai oikealle (positiivinen). |
| `Vertical` | Liikuttaa taaksepäin (negatiivinen) tai eteenpäin (positiivinen). Välittää syötteen myös kiihdytykseen ja jarrutukseen. |
| `LookHorizontal` | Kääntää vasemmalle ja oikealle. Vain työpöytätilassa. |
| `LookVertical` | Kääntää katsetta alas tai ylös. Vain työpöytätilassa. Hiiren herkkyysasetus vaikuttaa käännökseen. |
| `MoveHoldFB` | Vieritysarvo, jolla kädessä pidettävää objektia työnnetään kauemmas tai vedetään lähemmäs. |
| `GripLeftValue`, `GripRightValue` | Analoginen tarttumissyöte, joka rajataan lisäksi välille `0` ... `1`. |

### Painikkeet [#buttons]

Painike hyväksyy arvon `T`/`F`, kokonaisluvun `0` tai `1`, liukuluvun `0` tai `1` tai merkkijonon `0`, `1`, `true` tai `false`. Muut arvot hylätään. Useimmat painikkeet vaikuttavat painallushetkellä eli tilan vaihtuessa pois päältä päälle.

| Nimi | Vaikutus |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Liikuttaa painettuna. Syöte lisätään akselien arvoihin. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Kääntää painettuna. Vain työpöytätilassa. |
| `Jump` | Hyppää painettuna. Myös nousee lentotilassa. |
| `Run` | Juoksee painettuna. |
| `Crouch`, `Prone` | Vaihtaa painalluksesta kyykky- tai makuuasentoon tai pois siitä. Painettuna `Crouch` laskeutuu myös lentotilassa. |
| `UseLeft`, `UseRight` | Vuorovaikutus kyseisellä kädellä (liipaisin). |
| `GrabLeft`, `GrabRight` | Tarttuu kyseisellä kädellä. `GrabLeft` toimii vain VR:ssä. |
| `DropLeft`, `DropRight` | Pakottaa pudottamaan kädessä pidettävän tartuttavan esineen. Työpöytätilassa molemmat pudottavat saman esineen. |
| `QuickMenuToggleLeft` | Avaa tai sulkee pikavalikon. |
| `QuickMenuToggleRight` | Avaa tai sulkee päävalikon. |
| `Voice` | Toimii puhepainikkeena. Sekä painallus että painettuna olemisen tila välitetään eteenpäin, joten käytettävissä ovat puhuminen painettuna ja mikrofonin tilan vaihtaminen painalluksella. |
| `IndependentHeadTurn` | Kääntää päätä erikseen painettuna. Kaksi nopeaa painallusta vaihtaa toiminnon tilaa. |
| `Zoom` | Zoomaa painettuna. |
| `Reload` | Lataa valikot ja HUD-näytön uudelleen. |
| `ToggleNameplates`, `ToggleHUD` | Vaihtaa nimikylttien tai HUD-näytön näkyvyyttä. |
| `SwitchMode` | Peli hyväksyy syötteen, mutta nykyisessä peliversiossa se ei aiheuta mitään toimintoa. |
| `ToggleFlightMode` | Vaihtaa lentotilan päälle tai pois päältä. |
| `Respawn` | Palauttaa aloituspisteeseen. |
| `ToggleCamera` | Ottaa kannettavan kameran esiin tai piilottaa sen. |
| `ToggleSeated` | Ottaa istuen pelaamisen käyttöön tai pois käytöstä. |
| `PanicButton` | Piilottaa kaikkien muiden pelaajien avatarit ja poistaa kaikki propit. Niiden palauttamiseksi voi olla tarpeen liittyä instanssiin uudelleen. |
| `QuitGame` | Sulkee pelin. |

### Arvosyötteet [#values]

Arvosyöte hyväksyy liukuluvun, kokonaisluvun tai lukua vastaavan merkkijonon. Uusi arvo otetaan käyttöön vain, jos se eroaa edellisestä lähetetystä arvosta.

| Nimi | OSCQuery-tyyppi | Vaikutus |
| --- | --- | --- |
| `Emote` | `i` | Toistaa numeron mukaisen eleanimaation (alkuarvo on `-1`, joten myös ensimmäinen `0` lasketaan muutokseksi). |
| `Toggle` | `i` | Asettaa vaihtovalinnan tilan. |
| `GestureLeft`, `GestureRight` | `f` | Asettaa kyseisen käden eleen arvon sivulla [Käsieleet](/avatars/hand-gestures/) kuvatulla asteikolla. |

Kaikki 44 syötteen nimeä ovat OSCQueryssa osoitteen `/input` alla solmuina, joihin voi vain kirjoittaa.

## ChatBox [#chatbox]

ChatBoxilla on kaksi osoitetta. Molemmat edellyttävät, että ChatBox ja asetus Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, oletusarvoisesti käytössä) ovat käytössä. Jos pelaaja poistaa asetuksen käytöstä, hän ei näe myöskään muiden pelaajien OSC-viestejä, ellei hän määritä käyttäjäkohtaista poikkeusta.

| Osoite | Argumentit | Vaikutus |
| --- | --- | --- |
| `/chatbox/input` | `s` viesti, `T`/`F` välitön lähetys, sitten valinnaiset `T`/`F` ääni-ilmoitus (oletuksena pois käytöstä), `T`/`F` näkyvyys ChatBox-kuplassa (oletuksena käytössä), `T`/`F` näkyvyys historiaikkunassa (oletuksena pois käytöstä) | Kun välitön lähetys on epätosi, peli avaa näyttönäppäimistön, johon teksti on täytetty valmiiksi. Kun arvo on tosi, peli lähettää viestin heti. |
| `/chatbox/typing` | `T`/`F` kirjoitustila, sitten valinnainen `T`/`F` ääni-ilmoitus (oletuksena pois käytöstä) | Näyttää tai piilottaa pelaajan yläpuolella olevan kirjoitusilmaisimen. |

Lippujen on oltava varsinaisia totuusarvoja. Kokonaisluvut hylätään. Jos ChatBox-viestin argumenttien määrä tai tyyppi on väärä, lokiin kirjataan tekstillä `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` tai `Attempted to set ChatBox typing notify value` alkava varoitus, jossa nimetään virheellinen argumentti. Varoitus kirjataan, vaikka yksityiskohtainen lokitus olisi pois käytöstä. Näin lähetettyihin viesteihin pätevät ChatBoxin tavalliset rajat: enintään 256 merkkiä, koodattuna enintään 1300 tavua (ASCII-merkistöön kuulumaton merkki vie enintään 4 tavua) ja enintään 4 viestiä minkä tahansa 10 sekunnin jakson aikana (ylimääräiset hylätään ilman ilmoitusta). Muut ohjausmerkit kuin rivinvaihdot ja sarkaimet poistetaan, ja muut pelaajat näkevät OSC-viestit sinivihreässä kuplassa.

## Yksinkertainen esimerkkityökalu [#a-minimal-tool]

Tämä Python-esimerkki käyttää pakettia `python-osc`. Se asettaa avatarin liukuluku- ja totuusarvoparametrin ja lähettää ChatBox-viestin. `HairColor-r` ja `HatOn` edustavat avatarille määritettyjä parametreja.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Lue pelin ilmoittamat arvot kuuntelemalla lähetysporttia:

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Testaus [#testing-your-setup]

Avaa pelin loki (sen sijainti on kuvattu sivulla [Pelin lokit](/logs/)) ja etsi seuraavia rivejä.

| Lokirivi | Merkitys |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (kirjoitusvirhe alkuperäisessä) | Palvelin käynnistyy näillä porteilla ja tällä palvelun nimellä. |
| `OSC Server started successfully` | Palvelin kuuntelee liikennettä. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Portti on toisen ohjelman käytössä. Sulje ohjelma tai käytä asetusta `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery löysi sovelluksen, joka vastaanottaa nyt lähtevät viestit. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery löysi toisen ChilloutVR-peliasiakkaan eikä lähetä sille viestejä. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Vain yksityiskohtaisessa lokituksessa. Viesti hyväksyttiin. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Vain yksityiskohtaisessa lokituksessa. Väärä osoite, argumenttien määrä tai tyyppi. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Vain yksityiskohtaisessa lokituksessa. Peli ilmoitti arvon. |

Jos peli hyväksyy kirjoituksen parametriin, jota avatarille ei ole määritetty, lokissa näkyy silti rivi `[Receiving] Found handler`, mutta sen jälkeen ei tapahdu mitään. Jos hyväksyttyä kirjoitusta määritettyyn parametriin ei seuraa saman parametrin `[Sending]`-rivi, parametri on vain luettavissa (ydinparametri tai animaatiokäyrän ohjaama parametri) tai sen arvo ei muuttunut. Tarkista, mitä muut pelaajat näkevät, katsomalla avataria toisesta peliasiakkaasta. Samalla tietokoneella toimiva toinen peliasiakas tarvitsee oman `--osc-listener-port=`-asetuksen, koska ensimmäinen käyttää porttia 9000. Palvelun oletusetuliitettä käytettäessä toinen peliasiakas ei vastaanota ensimmäisen OSC-viestejä OSCQueryn kautta.
