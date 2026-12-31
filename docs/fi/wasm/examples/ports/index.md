---
title: UdonSharp-sovitukset
description: Viisi VRChat-yhteisön UdonSharp-pakettia CVR WASM -skriptaukselle sovitettuna sekä kunkin paketin säilyneet ominaisuudet ja tarvittavat muutokset.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Viisi VRChat-yhteisön UdonSharp-pakettia on sovitettu CVR WASMille. Kunkin paketin sivulla on lähdekoodi ja kuvaus siitä, mitkä osat säilyivät sovituksessa ja mihin tarvittiin muutoksia. Jos UdonSharp on ennestään tuttu, tutustu ensin sivuun [UdonSharpin ja CVR WASMin rajapintavastineet](/wasm/udonsharp-mapping/) ja katso sitten pakettien sivuilta, miltä samat toteutustavat näyttävät käytännössä.

## Koodikatkelmat [#snippets]

Kokonaisten pakettien lisäksi tarjolla on lyhyitä esimerkkejä yksittäisten toimintojen sovittamisesta. Sivulla [UdonSharp-koodikatkelmien sovitukset](/wasm/examples/ports/snippets/) esitetään rinnakkain kuusi VRChatin dokumentaation koodikatkelmaa (mm. pyörivä kuutio, teleporttaus, pelaajien haku ja käyttäytymiskomponenttien välinen viestintä) ja niiden CVR WASM -versiot.

## Paketit [#the-packages]

| Paketti | Päätoiminto | Sovituksen kattavuus |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Avatarin mukaan automaattisesti säätyvä tuoli | Osittainen. Asema jää pois ja luulaskennan korvaa pituus. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Lentäminen siivillä, siiveniskujen tunnistus | Vain perustoiminnot. Siiveniskuihin perustuva lento edellyttää kädenseurantaa. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Seinillä kiipeäminen tarttumalla | Osittainen. Käden Transform-komponentin vastineena käytetään katselupistettä. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Muiden pelaajien nostaminen ja siirtäminen | Uusi kytkentä. CVR välittää toiminnon erikseen lähetettävillä viesteillä. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Maailman sisäinen keskustelu näppäimistöllä | Vain ohjain. Näppäimistön käyttöliittymän toteuttaminen jää harjoitukseksi. |

## Kaikille paketeille yhteiset rajoitukset [#what-doesnt-translate-regardless-of-package]

Joillekin Udonin toiminnoille ei ole suoraa vastinetta CVR WASMissa. Niitä käyttävän paketin sovittaminen edellyttää toteutuksen muuttamista, sillä pelkkä tunnisteiden korvaaminen ei riitä.

| Udonin toiminto | Toteutus CVR WASMissa |
| --- | --- |
| VRChatin asemat | WASMissa ei ole asemarajapintaa. Lisää CVR Interactable -komponentti ja Sit At Position -toiminto ja kytke sen On Enter Seat- ja On Exit Seat -tapahtumat skriptin `[ExternallyVisible]`-metodeihin. |
| Käsien Transform-komponentit ja seurantadata | Kutsulle `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` ei ole vastinetta. Käytä metodin `Player.GetViewPoint()` palauttamaa pään katselupistettä tai ohjaa liikettä `CVRInput`-akseleilla. |
| Luiden sijainnit | Kutsulle `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` ei ole vastinetta. Käytä metodin `Player.GetCurrentHeight()` palauttamaa skalaaria tai jätä toiminto pois. |
| `UdonSynced`-kentät | WASMissa kaikki synkronointi tehdään erikseen. Korvaa kentät jäsenillä `Networking.SendMessage` ja `Networking.OnReceiveMessage` ja pakkaa ja pura tiedot tyypeillä `BufferWriter` ja `BufferReader`. |
| `OnDeserialization` ja `RequestSerialization` | Ei vastinetta. Lähetä tila uudelleen sen muuttuessa. |
| VRChatin latausapumetodit | Merkkijonojen tai kuvien lataamiseen ei ole rajapintaa. Maailman käyttöoikeuksiin kuuluu HTTPS Requests (`HttpApiAllowed` ja `HttpAllowedDomains`), mutta nykyisessä CCK-moduulissa ei ole rajapintaa pyyntöjen tekemiseen skripteistä. |

Koko vertailutaulukko on rajapintavastineita käsittelevällä sivulla.

## Sovitusten käyttöönotto [#running-the-ports]

Kaikkien sovitusten lähdekoodit ovat ladattavissa polusta `/assets/examples/ports/<package>/`. Kopioi paketin skriptit Unity-projektin `Assets/`-kansioon ja kytke paketin sivulla kuvatut kentät. Kaikki viisi pakettia on tehty maailmoille.

CCK:n koontipaneelin Build & Test lataa maailman paikalliselle peliasiakkaalle. Tämä riittää OpenFlightin ja HnFClimbingin testaamiseen. AAChair, PlayerPicker ja UdonChat välittävät viestejä pelaajien välillä, joten lähetä maailma peliin ja testaa niitä toisella peliasiakkaalla samassa instanssissa (toinen pelaaja tai toinen käyttäjätili). Kunkin paketin sivulla kuvataan testattavat toiminnot.
