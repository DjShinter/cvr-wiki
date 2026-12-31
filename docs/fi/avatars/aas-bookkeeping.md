---
title: "AAS-synkronointi ja profiilit"
description: "Advanced Avatar Settingsin kautta synkronoituvat Animator-parametrit, 3 200 bitin budjetti, arvojen lähetystiheys, valikon nimeämissäännöt, profiileihin tallennettavat arvot ja synkronointivirheiden lokirivit."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Advanced Avatar Settings (AAS) välittää avatarin omien Animator-parametrien arvot muille pelaajille. Omat parametrit synkronoituvat vain, jos [CVR Avatar](/cck/components/cvr-avatar) -komponentin Advanced Settings -valintaruutu on valittu (avattavan Advanced Settings -osion otsikkorivillä oleva ruutu). Parametreille on yhteensä 3 200 bitin budjetti. Jokainen synkronoitava liuku- tai kokonaisluku vie 32 bittiä, ja enintään kahdeksan totuusarvon ryhmä vie 8 bittiä. Budjetin ulkopuolelle jäävät parametrit ovat paikallisia. Väri- ja joystick-valikkokohdat tarvitsevat parametrinimiin päätteet (`-r`, `-g`, `-b` ja `-x`, `-y`, `-z`). Profiileihin tallennetaan vain valikkokohtiin kuuluvia parametreja.

## Synkronoitavat parametrit [#which-parameters-sync]

Avatarin latautuessa peli käy sen `Animator`-komponentin parametrit kerran läpi ohjaimen mukaisessa järjestyksessä. Parametri otetaan mukaan synkronointiin vain, jos kaikki ehdot täyttyvät. CVR Avatar -komponentin Advanced Settings -valintaruudun on oltava valittuna, parametrin nimi ei saa alkaa merkillä `#`, sen tyyppi ei saa olla Trigger, se ei saa olla [ydinparametri](/avatars/animator-parameters/) eikä animaatiokäyrän ohjaama, ja sen on mahduttava jäljellä olevaan budjettiin.

Advanced Settings -valikko ei vaikuta siihen, synkronoituuko parametri. Jokainen ehdot täyttävä ohjaimen parametri kuluttaa budjettia, myös tarpeettomaksi jääneet parametrit. Jos avatarin Advanced Settings -valintaruutu ei ole valittuna, yksikään oma parametri ei synkronoidu.

## Bittibudjetti [#bit-budget]

| Parametrin tyyppi | Bittien käyttö |
| --- | --- |
| Float | 32 bittiä |
| Int | 32 bittiä (koko kokonaislukujen arvoalue synkronoituu) |
| Bool | 8 bittiä kunkin kahdeksan totuusarvon ryhmän ensimmäisestä parametrista, `0` seuraavista seitsemästä |
| Trigger | 0 (aina paikallinen) |

Peli tarkistaa parametrit yksitellen ohjaimen mukaisessa järjestyksessä. Jos parametrin lisääminen ylittäisi 3 200 bitin rajan, peli ohittaa sen ja parametri jää paikalliseksi. Myöhempi vähemmän bittejä tarvitseva parametri voi silti mahtua budjettiin, esimerkiksi totuusarvo, jolle on tilaa jo aloitetussa ryhmässä. Peli ei varoita parametrin jäämisestä pois synkronoinnista, joten jätä budjettiin hieman varaa.

CCK näyttää bittimäärän CVR Avatar -komponentin avattavassa Advanced Settings -osiossa muodossa `(current, generated) of 3200 Synced Bits used`. Ensimmäinen luku kertoo nykyisen Animation Overrides -ohjaimen bittimäärän ja toinen sen ohjaimen bittimäärän, jonka CCK loisi valikkokohtien perusteella. CCK laskee mukaan myös animaatiokäyrän ohjaamat parametrit, jotka peli jättää pois, joten CCK:n luku voi olla hieman pelin käyttämää suurempi.

## Arvojen välittyminen muille pelaajille [#how-values-reach-other-players]

Muiden pelaajien peliasiakkaat käyttävät vastaanotettuja arvoja vain, kun niiden lataamassa avatarin kopiossa on samat synkronoitavat parametrit kuin käyttäjän kopiossa, samoilla nimillä ja tyypeillä samassa järjestyksessä. Näin on silloin, kun kaikilla on ladattuna sama julkaistu avatar. Jos kopio poikkeaa siitä, yleensä peliasiakkaan käyttämän vanhemman version vuoksi, peliasiakas ohittaa vastaanotetut arvot, säilyttää oletusarvot ja kirjoittaa lokiin kohdassa [Synkronointivirheet](#when-sync-fails) mainitun toisen rivin.

Avatarin käyttäjän peliasiakas lähettää muuttuneet synkronoitavat arvot noin neljän palvelinaskeleen välein (oletustaajuudella 40 kymmenen kertaa sekunnissa, mutta palvelin voi muuttaa taajuutta). Jos arvo muuttuu ja palautuu entiselleen lähetysten välissä, muutos ei välttämättä saavu muille lainkaan. Vastaanottaja, joka on juuri alkanut vastaanottaa avatarin tietoja tai jolta on jäänyt päivitys saamatta, saa ensin kaikki arvot ja ohittaa yksittäiset muutokset, kunnes koko arvojoukko on saapunut.

Jos toisen pelaajan peliasiakas saa avatarin ladattua ennen avatarin käyttäjän peliasiakasta, se pitää avatarin kopion piilossa, kunnes käyttäjän peliasiakas on ladannut avatarin tai ensimmäiset asento- ja parametriarvot ovat saapuneet. Avatarin komponenttien ja skriptien metodit `Awake` ja `OnEnable` suoritetaan silti ennen vastaanotettujen arvojen käyttöönottoa, joten niissä käytössä ovat ohjaimen oletusarvot. Ennen versiota 2026.4.0 vastaanottaja aktivoi avatarin ja piilotti sen uudelleen odotuksen ajaksi.

Odotuksen aikana toinen pelaaja näkee avatarin [Lookaliken](/avatars/lookalikes) tai varahahmon sekä nimikyltin alla tekstin Waiting for wearer. Odottava kopio ei enää estä muiden avatarien latautumista kyseisen pelaajan peliasiakkaalla. Jos avatarin käyttäjän peliasiakas ilmoittaa latauksen epäonnistuneen esimerkiksi siksi, että avatarin skriptin alustus ei valmistu tai käyttäjän omat suodattimet estävät avatarin, muut peliasiakkaat keskeyttävät kopion lataamisen ja näyttävät avatarin latausvirheen. Varahahmo näkyy punaisena hologrammina ja nimikyltin alla lukee Failed to load. Kun käyttäjän peliasiakas myöhemmin ilmoittaa avatarin latautuneen, muut lataavat sen uudelleen. Avataria ladattaessa käyttäjän peliasiakas ilmoittaa latauksen etenemisestä vähintään 20 sekunnin välein niin kauan kuin lataus edistyy, joten hidas lataus ei enää näytä muille pelaajille epäonnistuneelta.

## Advanced Settings -valikkokohdat ja parametrien nimet [#advanced-settings-entries-and-parameter-names]

Peli käy läpi Advanced Settings -valikon kaikki kohdat ja määrittää kunkin kohdan parametrinimen perusteella, mitä Animator-parametreja se ohjaa.

| Valikkokohdan tyyppi | Animator-parametrit |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Kaikki muut (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Esimerkiksi `HairColor`-niminen värivalitsin tarvitsee Animator-ohjaimeen liukulukuparametrit `HairColor-r`, `HairColor-g` ja `HairColor-b`. Pelkkä `HairColor`-niminen parametri ei saa värivalitsimelta arvoa. Parametrin voi tallentaa profiiliin, kun se on nimetty valikkokohdan mukaisesti.

## Profiilit [#profiles]

Profiiliin tallennetaan jokaisen valikkokohtaan kuuluvan parametrin arvo tallennushetkellä, lukuun ottamatta ydinparametreja ja animaatiokäyrän ohjaamia parametreja. Yksinomaan laukaisimien, parametriohjainten, parametrivirtojen tai OSC:n kautta ohjatut parametrit synkronoituvat, jos ne mahtuvat budjettiin, mutta niitä ei tallenneta profiiliin.

Kun oma avatar latautuu, peli asettaa ensin valikkokohtien oletusarvot ja lataa sitten pelaajan viimeksi kyseiselle avatarille valitseman profiilin, jos sellainen on. Kun profiili ladataan valikosta tai OSC-komennolla `/avatar/profile/change`, tallennetut arvot asetetaan samalla tavalla kuin valikosta, joten ne synkronoituvat kuten valikossa tehdyt muutokset. Peli ottaa oletusarvot ja profiilit käyttöön tällä tavalla vain omalla avatarilla. Muiden pelaajien kopioihin arvot tulevat synkronoinnin kautta.

Peli säilyttää kunkin avatarin profiilit yhdessä tiedostossa `<avatar id>.advavtr` pelin tietokansion alikansiossa `AvatarsAdvancedSettingsProfiles` (samassa tietokansiossa on `Player.log`, katso [Pelin lokit](/logs/)). Palauta avatar oletusarvoihin ja poista kaikki sen tallennetut profiilit poistamalla tiedosto. Profiili tunnistaa parametrit vain nimien perusteella, joten nimen muuttamisen jälkeen vanhat profiilit eivät enää aseta kyseisen parametrin arvoa.

## Synkronointivirheet [#when-sync-fails]

Seuraavat pelilokin rivit kertovat synkronointivirheestä.

| Lokirivi | Merkitys |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Avatarin käyttäjän peliasiakas ei pystynyt muodostamaan synkronointirakennetta. Yksikään avatarin oma parametri ei synkronoidu. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Vastaanottajan avatarin kopiossa on eri synkronoitavat parametrit, yleensä koska peliasiakkaat latasivat eri versiot avatarista. Kopion oletusarvot säilyvät. |

Testaa synkronointi muuttamalla valikkokohdan arvoa yhdellä peliasiakkaalla ja tarkastelemalla avataria toisella samassa instanssissa. Jos parametrin arvo muuttuu omassa näkymässä mutta ei toisella peliasiakkaalla, parametri on paikallinen. Tarkista `#`-etuliite, tyyppi, bittibudjetti ja CVR Avatar -komponentin Advanced Settings -valintaruutu. Käytä testissä palveluun lähetettyä avataria. Build & Test -avatarin käyttäjä näkyy muille pelaajille Incompatible-tilassa (varahahmona), eikä peli lähetä heille mitään parametrien arvoja (katso [Paikallisten buildien testaus](/cck/testing-and-performance#testing-local-builds)).
