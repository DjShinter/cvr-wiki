---
title: WASM-esimerkit
description: Kuusi toisiaan täydentävää WASM-esimerkkiä lokituksesta verkkosynkronointiin, omat esimerkit avatareille, propeille ja maailmoille sekä UdonSharp-sovituksia.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Kuusi itsenäistä esimerkkiskriptiä havainnollistaa CVR WASM -skriptauksen tavallisimpia toteutustapoja yksinkertaisesta lokituksesta jaetun tilan synkronointiin verkossa. Lisäksi sivustolla on omat esimerkit avatareille, propeille ja maailmoille sekä [UdonSharp-sovituksia](/wasm/examples/ports/) VRChatista siirtyville sisällöntuottajille. Kaikki esimerkit on tehty CCK-versiolle 4.0.3-Preview.2-WASM.

## Käyttöönotto [#how-to-use]

1. Lisää `CCKWasmProjectDescriptor` maailman tai propin juuriobjektiin Unity-projektissa, jossa on käytössä paketti `CVR.CCK.Wasm`.
2. Kopioi esimerkkiä vastaava `.cs`-tiedosto Unity-projektin `Assets/`-kansioon.
3. Lisää komponentti samaan sisältöön kuuluvaan GameObjectiin tai lisää skripti projektikuvaajan `includedScripts`-luetteloon.
4. Aseta Inspectorissa serialisoitavat viitteet TMP-tekstiin, painikkeisiin, Transform-komponentteihin ja tarkistuspisteiden taulukkoon.
5. Käynnistä koonti CCK:lla. CCK kääntää kaikki mukaan otetut skriptit yhdeksi sisältökohtaiseksi moduuliksi, joka sidotaan ajon aikana.

## Esimerkit [#the-examples]

Kukin esimerkki täydentää edellistä, joten käy ne läpi järjestyksessä, jos WASM-skriptaus on uutta.

| Nro | Esimerkki | Konteksti | Mitä opit |
| --- | --- | --- | --- |
| 01 | [Hei maailma](/wasm/examples/01-hello-world/) | maailma, esine | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time` ja `[WasmSerialized]` |
| 02 | [Napsautuslaskuri](/wasm/examples/02-click-counter/) | maailma | Tapahtuman `Button.onClick` uudelleenkytkentä, `[ExternallyVisible]` ja `TextMeshProUGUI` |
| 03 | [Jaksollinen animaatio](/wasm/examples/03-timed-animator/) | maailma, esine | Transform-komponentin animointi metodilla `Update`, ajonaikaiset ohjausmetodit ja kirjoittaminen käyttöalueella `Self` |
| 04 | [Kierroskilpailu](/wasm/examples/04-racing-system/) | maailma | Usean skriptin kytkentä, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kierroksen tarkistus ja HUD-näyttö |
| 05 | [Tiedostoon tallentava muistio](/wasm/examples/05-file-storage-notepad/) | maailma | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` ja toiminta rajatuilla käyttöoikeuksilla |
| 06 | [Verkossa synkronoitava laskuri](/wasm/examples/06-networked-counter/) | maailma | `Networking.SendMessage` ja `OnReceiveMessage`, `BufferWriter` ja `BufferReader`, pienimmän verkkotunnisteen pelaajan ohjausvastuu sekä sen siirto tapahtumilla `OnPlayerJoined` ja `OnPlayerLeft` |

## Kontekstikohtaiset esimerkit [#context-packs]

Lyhyet skriptiesimerkit on ryhmitelty sisältötyypin mukaan, sillä skriptin toiminta riippuu siitä, käytetäänkö sitä [avatarissa](/wasm/examples/avatar/), [propissa](/wasm/examples/prop/) vai [maailmassa](/wasm/examples/world/).

## UdonSharp-sovitukset [#udonsharp-ports]

VRChat-projektin siirron tueksi [sovitusten hakemistossa](/wasm/examples/ports/) esitellään viisi yhteisön pakettia (AAChair, OpenFlight, HnFClimbing, PlayerPicker ja UdonChat) sekä [kuusi VRChatin dokumentaation koodikatkelmaa](/wasm/examples/ports/snippets/). Kaikki on sovitettu CVR WASMille, ja esimerkeissä kerrotaan, mitkä osat toimivat sellaisinaan ja mitkä vaativat muutoksia.

## Koonnin edellytykset [#before-you-build]

Varmista, että paketti `CVR.CCK.Wasm` on tuotu Unity-projektiin. Ensimmäisellä koontikerralla CCK lataa koontityökalut ja tallentaa ne välimuistiin kansioon `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, joten seuraavat koonnit valmistuvat nopeammin.

Avatarit ja propit käyttävät propien sidontoja, kun taas maailmojen sidontoihin kuuluvat lisäksi `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` sekä vain maailmoissa käytettävät Unity-tyypit, kuten `Graphics`, `ComputeShader` ja `Input`. Jos propin tai avatarin moduuli kutsuu vain maailmoille tarkoitettua jäsentä, kutsun korvaa tyhjä tynkä, joka palauttaa oletusarvon tekemättä muuta. Pelin nykyisessä buildissa kaikki käyttöoikeudet tarkistavat jäsenet aiheuttavat avatarissa poikkeuksen, minkä vuoksi useimmat Unity-kutsut epäonnistuvat. Rajoituksista kerrotaan tarkemmin sivulla [Avatarin WASM-esimerkit](/wasm/examples/avatar/).

Kaikissa esimerkeissä sovelletaan samaa [käyttöoikeusmallia](/wasm/permissions/). Skripti voi muuttaa vain omaan sisältöönsä kuuluvia kohteita, ja osa kutsuista edellyttää lisäksi tiettyä omistajakontekstia.

## Aiheesta lisää [#related]

Työnkulku kuvataan sivulla [WASM-skriptin kirjoittaminen](/wasm/authoring/), ja koonnissa etsittävien metodien nimet luetellaan sivulla [Tapahtumat](/wasm/events/). Esimerkkien käyttämien tyyppien kuvaukset löytyvät [rajapintaviitteen yleiskatsauksen](/wasm/api/) kautta.
