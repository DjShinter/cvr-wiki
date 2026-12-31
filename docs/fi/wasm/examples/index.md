---
title: WASM-esimerkit
description: Kuusi toisiaan täydentävää WASM-esimerkkiä lokituksesta jaettuun tilaan verkossa sekä omat esimerkit avatareille, propeille ja maailmoille ja joukko UdonSharp-sovituksia.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Kuusi kokonaista esimerkkiskriptiä esittelee CVR WASM -skriptauksen yleisiä toteutustapoja yksinkertaisesta lokituksesta kaikkien instanssin pelaajien jakamaan tilaan. Lisäksi tarjolla on kontekstikohtaisia esimerkkejä avatareille, propeille ja maailmoille sekä [UdonSharp-sovituksia](/wasm/examples/ports/) VRChatista siirtyville sisällöntuottajille. Kaikki esimerkit on tehty CCK-versiolle 4.0.3-Preview.2-WASM ja tarkistettu pelin buildissa public-scripting 27800895.

## Käyttöönotto [#how-to-use-an-example]

1. Tuo Unity-projektiin CCK ja paketti `CVR.CCK.Wasm`.
2. Kopioi esimerkin skripti projektin `Assets/`-kansioon. Kaikki skriptit ovat ladattavissa polusta `/assets/examples/` esimerkkisivuilla olevien linkkien kautta.
3. Lisää komponentti maailman, propin tai avatarin GameObjectiin sivun skenen valmisteluohjeiden mukaan.
4. Määritä kentät Inspectorissa (tekstit, painikkeet, Transform-komponentit ja tarkistuspistetaulukot) ja kytke mahdolliset painikkeet skriptin metodeihin.
5. Kokoa sisältö CCK:lla ja testaa se pelissä sivun testausohjeiden mukaan.

Näitä esimerkkejä varten ei tarvita komponenttia `CCK Wasm Project Descriptor`. Koontivaiheessa CCK kääntää kaikki sisällöstä löytämänsä `WasmBehaviour`-skriptit yhdeksi moduuliksi. Lisää projektikuvaaja sisällön juuriobjektiin vain, kun on tarpeen kääntää muita skriptitiedostoja, asettaa projektin esikääntäjän määrittelyjä tai ottaa käyttöön Enable Debugging tai Enable Reflection.

## Esimerkit [#the-examples]

Kukin esimerkki täydentää edellistä, joten käy ne järjestyksessä läpi, jos WASM-skriptaus on uutta.

| Nro | Esimerkki | Sisältötyyppi | Havainnollistaa |
| --- | --- | --- | --- |
| 01 | [Hei maailma](/wasm/examples/01-hello-world/) | maailma, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Napsautuslaskuri](/wasm/examples/02-click-counter/) | maailma | Skriptin metodien kutsuminen käyttöliittymän painikkeesta, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Jaksollinen animaatio](/wasm/examples/03-timed-animator/) | maailma, prop | Transform-komponentin animointi metodilla `Update`, painikkeista kutsuttavat metodit ja oman sisällön objektien muuttaminen |
| 04 | [Kierroskilpailu](/wasm/examples/04-racing-system/) | maailma | Kahden skriptin yhteistoiminta, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kierroksen tarkistus ja HUD-näyttö |
| 05 | [Tiedostoon tallentava muistio](/wasm/examples/05-file-storage-notepad/) | maailma | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` ja toiminnan jatkaminen, kun pelaaja kieltäytyy |
| 06 | [Verkossa synkronoitava laskuri](/wasm/examples/06-networked-counter/) | maailma | `Networking.SendMessage` ja `OnReceiveMessage`, `BufferWriter` ja `BufferReader`, yhden tilasta vastaavan pelaajan valinta pienimmän verkkotunnisteen perusteella ja vastuun siirto tapahtumissa `OnPlayerJoined` ja `OnPlayerLeft` |

## Kontekstikohtaiset esimerkit [#context-packs]

Lyhyemmät skriptiesimerkit on ryhmitelty sisältötyypin mukaan: [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) ja [maailma](/wasm/examples/world/).

## UdonSharp-sovitukset [#udonsharp-ports]

VRChat-projektin siirtämistä varten [sovitusten hakemistossa](/wasm/examples/ports/) esitellään viisi yhteisön pakettia (AAChair, OpenFlight, HnFClimbing, PlayerPicker ja UdonChat) sekä [kuusi VRChatin dokumentaation koodikatkelmaa](/wasm/examples/ports/snippets/), jotka on sovitettu CVR WASMille. Sivuilla kerrotaan, mitkä osat toimivat myös sovituksessa ja mitkä eivät.

## Koonnin edellytykset [#before-you-build]

Tietokoneen ensimmäinen koonti kestää jonkin aikaa, koska koontityökalut ladataan kansioon `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. Seuraavissa koonneissa hyödynnetään samoja työkaluja.

Skriptin käytettävissä olevat kutsut riippuvat sisältötyypistä. Maailmaskripteillä on laajimmat mahdollisuudet. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, objektien luominen (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) ja vain maailmoille tarkoitetut Unity-tyypit, kuten `Graphics`, `ComputeShader` ja `Input`, toimivat vain maailmoissa. Propissa tai avatarissa nämä kutsut kääntyvät, mutta eivät tee mitään ja palauttavat oletusarvoja, mikä voi peittää virheen. Pelin nykyisessä buildissa avatarien rajoitukset ovat vielä paljon tiukemmat. Tarkemmat tiedot ovat sivulla [Avatarin WASM-esimerkit](/wasm/examples/avatar/).

Skripti voi muuttaa vain oman sisältönsä objekteja. Maailmaskripti voi muuttaa maailman skenen objekteja ja propin skripti oman propinsa alaisia objekteja. Muiden objektien muuttaminen aiheuttaa poikkeuksen, jonka viesti kertoo syyn. Säännöt on kuvattu sivulla [Käyttöoikeudet](/wasm/permissions/).

## Testaus [#testing]

CCK:n koontipaneelin Build & Test kokoaa maailman tai avatarin ja avaa sen ChilloutVR:ssä paikallisella tietokoneella. Toiminto käynnistää tarvittaessa pelin. Se on nopein tapa testata useimpia esimerkkejä. Propit ovat poikkeus. Pelin nykyisessä buildissa Build & Test ei tuo niitä maailmaan (ChilloutVR näyttää tekstin "Loading local test prop", mutta mitään ei ilmesty). Lähetä siis prop peliin ja tuo se maailmaan. Verkkoliikennettä käyttävät esimerkit edellyttävät kahta peliasiakasta samassa instanssissa (toinen pelaaja tai toinen käyttäjätili), joten lähetä sisältö peliin ja liity molemmilla samaan instanssiin. Propin kohdalla toisen pelaajan on oltava ystävä tai asetettava propien Scripts-suodattimen arvoksi Show, jotta hänen peliasiakkaansa suorittaa skriptin. `Debug.Log`-tulosteet ja skriptien poikkeukset kirjataan pelin lokiin, jonka sijainti kerrotaan sivulla [Pelin lokit](/logs/).

## Aiheesta lisää [#related]

Työnkulku kuvataan sivulla [WASM-skriptin kirjoittaminen](/wasm/authoring/), skriptissä määritettävien metodien nimet luetellaan sivulla [Tapahtumat](/wasm/events/) ja esimerkkien käyttämien tyyppien kuvaukset löytyvät [rajapintaviitteen yleiskatsauksesta](/wasm/api/).
