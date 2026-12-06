---
title: UdonSharp-sovitukset
description: Viisi VRChat-yhteisön UdonSharp-pakettia CVR WASMille sovitettuna sekä kuvaus siitä, mitkä osat toimivat sellaisinaan ja mitkä vaativat muutoksia.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Viiden VRChat-yhteisön UdonSharp-paketin sovitukset havainnollistavat, miten samat toiminnot voi toteuttaa CVR WASMilla. Kunkin paketin sivulla on sovituksen lähdekoodi ja kuvaus siitä, mitkä osat säilyivät sellaisinaan ja mitä piti muuttaa. Jos UdonSharp on ennestään tuttu, aloita sivulta [UdonSharpin ja CVR WASMin rajapintavastineet](/wasm/udonsharp-mapping/) ja katso sitten pakettien sivuilta, miten vastineita käytetään käytännössä.

## Koodikatkelmat [#snippets]

Yksittäisten toimintojen sovittamista havainnollistaa sivu [UdonSharp-koodikatkelmien sovitukset](/wasm/examples/ports/snippets/), jolla esitetään rinnakkain kuusi VRChatin dokumentaation koodikatkelmaa ja niiden CVR WASM -vastineet. Esimerkeissä käsitellään muun muassa kuution pyörittämistä, teleporttausta, pelaajien hakemista ja käyttäytymiskomponenttien välistä viestintää.

## Paketit [#the-packages]

| Paketti | Päätoiminto | Sovituksen kattavuus |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Avatarin mukaan säätyvä tuoli | Osittainen. Asema jää pois, ja luiden sijasta käytetään avatarin pituutta. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Lentäminen siipiä räpyttämällä | Vain perustoiminnot. Räpyttelyyn perustuva lento vaatii kädenseurantaa. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Seinillä kiipeäminen tarttumalla | Osittainen. Käden Transform-komponentin tilalla käytetään katselupistettä. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Muiden pelaajien nostaminen ja siirtäminen | Kytkentä on tehty uudelleen. CVR välittää toiminnon erikseen lähetettävillä viesteillä. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Maailman sisäinen keskustelu näppäimistöllä | Vain ohjain. Voit toteuttaa näyttönäppäimistön itse. |

## Kaikille paketeille yhteiset rajoitukset [#what-doesnt-translate-regardless-of-package]

Osalla Udonin toiminnoista ei ole suoraa vastinetta CVR WASMissa, joten niitä käyttävän paketin toteutusta on muutettava. Pelkkä tunnisteiden korvaaminen ei riitä.

| Udonin toiminto | Toteutus CVR WASMissa |
| --- | --- |
| VRChatin asemat | WASMissa ei ole asemarajapintaa. Käytä CCK:n `CVRSeat`-komponenttia ja sen UnityEvent-tapahtumia `onEnterSeat` ja `onExitSeat`. |
| Käsien Transform-komponentit ja seurantadata | Kutsulle `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` ei ole vastinetta. Käytä metodin `Player.GetViewPoint()` palauttamaa pään katselupistettä tai ohjaa liikettä `CVRInput`-akseleilla. |
| Luiden sijainnit | Kutsulle `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` ei ole vastinetta. Käytä metodin `Player.GetCurrentHeight()` palauttamaa skalaaria tai jätä toiminto pois. |
| `UdonSynced`-kentät | WASMissa synkronointi tehdään aina erikseen. Käytä `Networking.SendMessage`- ja `Networking.OnReceiveMessage`-jäseniä. Pakkaa data `BufferWriter`-tyypillä ja pura se `BufferReader`-tyypillä. |
| `OnDeserialization` ja `RequestSerialization` | Suoraa vastinetta ei ole. Lähetä tila uudelleen, kun se muuttuu. |
| VRChatin latausapumetodit | CVR:n maailman käyttöoikeuksiin kuuluu HTTP-lippu (`HttpApiAllowed` ja `HttpAllowedDomains`), jonka käyttäjän on hyväksyttävä. Merkkijonojen tai kuvien lataamiseen ei ole valmista komponenttia. |

Koko vertailutaulukko on rajapintavastineita käsittelevällä sivulla.

## Sovitusten käyttöönotto [#running-the-ports]

Kaikkien sovitusten lähdekoodin voi ladata polusta `/assets/examples/ports/<package>/`. Kopioi tarvittavat `.cs`-tiedostot CVR WASMia käyttävän Unity-projektin `Assets/`-kansioon ja määritä GameObject-viitteet paketin sivun ohjeiden mukaan.
