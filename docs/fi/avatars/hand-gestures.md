---
title: "Käsieleet"
description: "GestureLeft- ja GestureRight-arvot ChilloutVR:ssä eri VR-ohjaimilla, työpöytätilassa ja peliohjaimella sekä käsien esittäminen Lookalikessa."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Peli kirjoittaa kummankin käden elettä vastaavan liukuluvun parametreihin `GestureLeft` ja `GestureRight`. Arvo on välillä `-1` ja `6`: `-1` tarkoittaa avointa kättä, `0` neutraalia asentoa ja väli `0`:sta `1`:een asteittain sulkeutuvaa nyrkkiä. Arvot `2`:sta `6`:een tarkoittavat järjestyksessä pystyssä olevaa peukaloa, sormipistoolia, osoitusta etusormella, V-merkkiä ja rock-merkkiä. Eri ohjaimilla eleet muodostetaan eri painikkeilla tai sormien koukistuksilla.

## Eleiden arvot [#gesture-values]

Arvot ja niitä vastaavat CCK:n eleet:

| Arvo | Ele |
| --- | --- |
| `-1` | Avoin käsi |
| `0` | Neutraali |
| `0`:sta `1`:een | Asteittain sulkeutuva nyrkki (`1` on täysin suljettu nyrkki) |
| `2` | Peukku pystyssä |
| `3` | Sormipistooli |
| `4` | Osoitus etusormella |
| `5` | V-merkki (rauhanmerkki) |
| `6` | Rock-merkki |

Parametrit `GestureLeftIdx` ja `GestureRightIdx` sisältävät samat arvot kokonaisluvuiksi pyöristettyinä (katso [Animator-parametrit](/avatars/animator-parameters/)). Lua lukee ne `Player.Core`-rajapinnasta (katso [PlayerAPI](/lua/api/player-api#gesture-values)).

## Eleiden tulkinta eri ohjaimilla [#per-device-behaviour]

VR-tilassa peli valitsee kummankin käden ohjaintyypin perusteella yhden kolmesta tulkintatavasta. Valve Index -ohjaimilla ja XR-kädenseurannassa ele määräytyy sormien koukistuksen mukaan. Viven sauvaohjaimilla ja Windows Mixed Reality -ohjaimilla käytetään kosketuslevyä, ja muilla ohjaimilla (esimerkiksi Touch-tyyppisillä ohjaimilla) käytetään oletustulkintaa.

### Oletustulkinta (Touch-tyyppiset ohjaimet) [#default-touch-style-controllers]

Oletustulkintaa käytetään muilla kuin Index-, Vive- ja Mixed Reality -ohjaimilla, kun kädenseurantaa ei käytetä. Peli tarkistaa, koskettaako peukalo ohjaussauvaa tai jompaakumpaa etupinnan painiketta ja kosketetaanko tai painetaanko liipaisinta ja tarttumispainiketta vähänkään.

| Peukalon kosketus | Liipaisin | Tarttumispainike | Ele |
| --- | --- | --- | --- |
| ei | ei | ei | `-1` avoin käsi |
| kyllä | kyllä | kyllä | asteittain sulkeutuva nyrkki tarttumispainikkeen arvon mukaan |
| ei | kyllä | `> 0.5` | `2` peukku pystyssä |
| ei | ei | `> 0.5` | `3` sormipistooli |
| kyllä | ei | `> 0.5` | `4` osoitus etusormella |
| kyllä | ei | ei | `5` V-merkki |
| kyllä | `> 0.5` | ei | `6` rock-merkki |

Muilla yhdistelmillä arvoksi tulee `0`. Asteittain sulkeutuva nyrkki edellyttää, että kaikki kolme syötettä ovat aktiivisia. Sulkeutumisaste määräytyy tarttumisakselin mukaan liipaisimen sijaan.

### Vive ja Windows Mixed Reality [#vive-and-windows-mixed-reality]

Peli lukee kosketuslevyn (`Primary2DAxis`) syötteen kulmana, ja ele määräytyy sen mukaan, millä sektorilla peukalo on. Kosketuslevyn keskellä olevalla kuolleella alueella (30 % levyn säteestä) nyrkki sulkeutuu asteittain liipaisimen arvon mukaan. Kun tarttumispainikkeen arvo ylittää `0.5` eikä kosketuslevyä paineta, eleen arvoksi tulee `-1`.

| Kosketuslevyn sektori | Vasen käsi | Oikea käsi |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` ja `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| kuolleella alueella, kosketuslevyä painamatta | liipaisimen arvo | liipaisimen arvo |
| tarttumispainike `> 0.5`, kosketuslevyä painamatta | `-1` | `-1` |

### Index ja XR-kädenseuranta [#index-and-xr-hand-tracking]

Peli vertaa viiden sormen koukistusarvoja (`0` tarkoittaa suoraa ja `1` täysin koukistettua sormea) raja-arvoihin `0.5` ja `0.75`.

| Sormien koukistusarvot | Ele |
| --- | --- |
| Kaikki viisi alle `0.5` | `-1` avoin käsi |
| Peukalo alle `0.5`, muut neljä vähintään `0.75` | `2` peukku pystyssä |
| Peukalo ja etusormi alle `0.5`, muut kolme vähintään `0.75` | `3` sormipistooli |
| Etusormi alle `0.5`, muut neljä vähintään `0.75` | `4` osoitus etusormella |
| Etu- ja keskisormi alle `0.5`, peukalo, nimetön ja pikkusormi vähintään `0.75` | `5` V-merkki |
| Keskisormi alle `0.5`, muut neljä vähintään `0.75` | `6` |
| Etu- ja pikkusormi alle `0.75`, keskisormi vähintään `0.5`, peukalo ja nimetön vähintään `0.75` | `6` rock-merkki |
| Muu asento, jossa jonkin sormen arvo on vähintään `0.75` | liipaisimen arvo (asteittain sulkeutuva nyrkki) |
| Muut asennot | edellinen arvo säilyy |

Index-ohjaimilla ele määräytyy taulukon mukaan, kun Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, oletuksena käytössä) tai luuranko-ohjaus on käytössä. Luuranko-ohjaus on vaihtovalinta, joka on Index-ohjaimilla aluksi pois käytöstä. Vaihda sen tilaa vasemman ohjaimen ensisijaisella painikkeella (kun yhden käden tila ei ole käytössä) tai SteamVR:n `ControllerToggleGestures`-sidonnalla. Luuranko-ohjauksen käyttöönotto poistaa myös yksittäisten sormien seurannan käytöstä. HUD-näytössä näkyy jokaisesta vaihdosta ilmoitus, ellei Skeletal Input Change -ilmoitusta ole poistettu käytöstä kohdassa Settings > User Interface > HUD Notifications. Kun kumpikin toiminto on pois käytöstä, eleen viimeisin arvo säilyy.

XR-kädenseurannassa ele määräytyy taulukon mukaan, kun luuranko-ohjaus ja Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, oletuksena käytössä) ovat käytössä. Luuranko-ohjaus on aluksi käytössä. Vaihda sen tilaa nipistämällä oikean käden pikkusormella, kun kämmen on VR-lasien suuntaan. Ele säilyttää viimeisimmän arvonsa myös silloin, kun kyseisen käden kämmen on VR-laseja kohti tai kun siinä asennossa aloitettua nipistystä pidetään edelleen yllä, sillä peli tulkitsee tällaiset nipistykset painikkeiden painalluksiksi.

SteamVR:ssä voi myös määrittää sidonnan `ControllerLockGestures`, joka lukitsee molempien käsien eleet seuraavaan painallukseen asti.

### Näppäimistö ja peliohjain [#desktop-and-gamepad]

Pidä oletusnäppäinasetuksilla Left Shift painettuna vasenta kättä tai Right Shift oikeaa kättä varten ja paina numeronäppäintä 1:stä 8:aan. Eleen arvo on näppäimen luku vähennettynä kahdella: 1 on avoin käsi (`-1`), 2 neutraali (`0`), 3 täysin suljettu nyrkki (`1`), 4 peukku pystyssä, 5 sormipistooli, 6 osoitus etusormella, 7 V-merkki ja 8 rock-merkki. Ele pysyy samana, kunnes valitaan toinen ele, joten Shift ja 2 palauttavat käden neutraaliin asentoon. Pidä peliohjaimen vasenta tai oikeaa olkapainiketta painettuna ja paina ristiohjainta johonkin suuntaan. Kahdeksan suuntaa ylhäältä myötäpäivään vastaavat numeroita 1:stä 8:aan. Näin eleanimaatioita voi testata nopeasti ilman VR-laseja.

## Kädet, kun avatar ei näy katsojalle [#when-a-viewer-doesnt-see-your-avatar]

Jos avatar ei näy katsojalle (se on estetty, suodatettu, vielä latautumassa tai etäisyyden vuoksi piilossa), katsoja näkee sen sijaan avatarin [Lookaliken](/avatars/lookalikes) tai varahahmon. Kumpikaan ei lue parametreja `GestureLeft` ja `GestureRight`. Molemmat kopioivat avatarin sormien asennon verkon kautta välittyvistä IK-tiedoista. Eleanimaatioiden ja sormenseurannan vaikutus avatarin sormiin näkyy niissä vain, kun katsojan peliasiakas vastaanottaa sormien tiedot. Tämä edellyttää, että pelaaja on katsojan näkökentässä ja tarpeeksi lähellä. Jos pelaajan avatar on piilossa etäisyyden tai näytettävien avatarien enimmäismäärän vuoksi ja pelaaja näkyy Lookalikena, katsojan peliasiakas pyytää vain kehon tiedot, joten sormet lakkaavat seuraamasta avatarin sormia.
