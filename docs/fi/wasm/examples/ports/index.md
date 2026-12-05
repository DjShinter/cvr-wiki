---
title: UdonSharp-sovitukset
description: Viisi VRChat-yhteisön UdonSharp-pakettia sovitettuna CVR WASM -skriptaukseen. Kunkin paketin sivu kertoo, mitkä osat soveltuivat sellaisinaan ja mitä piti muuttaa.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Täältä löydät viisi VRChat-yhteisön UdonSharp-pakettia, jotka on sovitettu CVR WASMille. Kunkin paketin sivulla on lähdekoodi ja kuvaus siitä, mitkä osat säilyivät ja mitä piti muuttaa. Jos olet käyttänyt UdonSharpia, tutustu ensin rajapintoihin sivulla [UdonSharpin ja CVR WASMin vastineet](/wasm/udonsharp-mapping/). Katso sitten näiltä sivuilta, miltä vastaavat toteutukset näyttävät käytännössä.

## Koodikatkelmat

Jos tarvitset vain lyhyen esimerkin tietystä toiminnosta, [UdonSharp-koodikatkelmien sovitukset](/wasm/examples/ports/snippets/) näyttää rinnakkain kuusi VRChatin dokumentaation koodikatkelmaa ja niiden CVR WASM -vastineet. Esimerkkeihin kuuluu kuution pyörittäminen, teleporttaus, pelaajien haku ja käyttäytymiskomponenttien välinen viestintä.

## Paketit

| Paketti | Päätoiminto | Sovituksen kattavuus |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Avatarin mukaan säätyvä tuoli | Osittainen. Asema jää pois, ja luiden sijasta käytetään avatarin pituutta. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Lentäminen siipiä räpyttämällä | Vain perustoiminnot. Räpyttelyyn perustuva lento vaatii kädenseurantaa. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Seinillä kiipeäminen tarttumalla | Osittainen. Käden Transform-komponentin tilalla käytetään katselupistettä. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Muiden pelaajien nostaminen ja siirtäminen | Kytkentä on tehty uudelleen. CVR välittää toiminnon erikseen lähetettävillä viesteillä. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Maailman sisäinen keskustelu näppäimistöllä | Vain ohjain. Voit toteuttaa näyttönäppäimistön itse. |

## Kaikille paketeille yhteiset rajoitukset

Joillakin Udonin toiminnoilla ei ole suoraa vastinetta CVR WASMissa. Jos paketti käyttää niitä, joudut muuttamaan toteutusta pelkän nimien vaihdon lisäksi.

| Udonin toiminto | Toteutus CVR WASMissa |
| --- | --- |
| VRChatin asemat | WASMissa ei ole asemarajapintaa. Käytä CCK:n `CVRSeat`-komponenttia ja sen UnityEvent-tapahtumia `onEnterSeat` ja `onExitSeat`. |
| Käsien Transform-komponentit ja seurantadata | Kutsulle `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` ei ole vastinetta. Käytä metodin `Player.GetViewPoint()` palauttamaa pään katselupistettä tai ohjaa liikettä `CVRInput`-akseleilla. |
| Luiden sijainnit | Kutsulle `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` ei ole vastinetta. Käytä metodin `Player.GetCurrentHeight()` palauttamaa skalaaria tai jätä toiminto pois. |
| `UdonSynced`-kentät | WASMissa synkronointi tehdään aina erikseen. Käytä `Networking.SendMessage`- ja `Networking.OnReceiveMessage`-jäseniä. Pakkaa data `BufferWriter`-tyypillä ja pura se `BufferReader`-tyypillä. |
| `OnDeserialization` ja `RequestSerialization` | Suoraa vastinetta ei ole. Lähetä tila uudelleen, kun se muuttuu. |
| VRChatin latausapumetodit | CVR:n maailman käyttöoikeuksiin kuuluu HTTP-lippu (`HttpApiAllowed` ja `HttpAllowedDomains`), jonka käyttäjän on hyväksyttävä. Merkkijonojen tai kuvien lataamiseen ei ole valmista komponenttia. |

Koko vertailutaulukon löydät rajapintojen vastineita käsittelevältä sivulta.

## Sovitusten käyttöönotto

Sovitusten lähdekoodi löytyy polusta `/assets/examples/ports/<package>/`. Kopioi tarvitsemasi `.cs`-tiedostot CVR WASM -projektisi `Assets/`-kansioon Unityssä ja kytke GameObject-viitteet paketin sivun ohjeiden mukaan.
