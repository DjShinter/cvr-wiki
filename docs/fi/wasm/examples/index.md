---
title: Esimerkit
description: Kuusi toisiaan täydentävää WASM-esimerkkiä lokituksesta tilan synkronointiin verkossa, kontekstikohtaisia esimerkkejä avatareille, esineille ja maailmoille sekä UdonSharp-sovituksia.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Näissä kuudessa itsenäisessä esimerkissä näet, miten tavallisimmat CVR WASM -skriptit toimivat yksinkertaisesta lokituksesta tilan synkronointiin verkossa. Voit tutustua myös avatarien, esineiden ja maailmojen kontekstikohtaisiin esimerkkeihin sekä [UdonSharp-sovituksiin](/wasm/examples/ports/), jos siirrät sisältöä VRChatista. Kaikki esimerkit on tehty CCK-versiolle 4.0.3-Preview.2-WASM.

## Käyttöönotto

1. Lisää `CCKWasmProjectDescriptor` sisältöjuureen (maailman tai esineen juuriobjektiin) Unity-projektissa, johon olet tuonut paketin `CVR.CCK.Wasm`.
2. Kopioi esimerkin `.cs`-tiedosto projektisi `Assets/`-kansioon.
3. Lisää komponentti sisällön GameObjectiin tai lisää skripti projektikuvaajan `includedScripts`-luetteloon.
4. Määritä serialisoidut viitteet Inspectorissa (TMP-teksti, painikkeet, Transform-komponentit ja tarkistuspisteiden taulukko).
5. Kokoa sisältö CCK:lla. Se kääntää mukaan otetut skriptit yhdeksi sisältökohtaiseksi moduuliksi ja sitoo moduulin ajon aikana.

## Esimerkit

Jokainen esimerkki jatkaa edellisestä. Jos olet vasta aloittamassa WASM-skriptausta, käy ne läpi järjestyksessä.

| Nro | Esimerkki | Konteksti | Mitä opit |
| --- | --- | --- | --- |
| 01 | [Hei maailma](/wasm/examples/01-hello-world/) | maailma, esine | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time` ja `[WasmSerialized]` |
| 02 | [Napsautuslaskuri](/wasm/examples/02-click-counter/) | maailma | Tapahtuman `Button.onClick` uudelleenkytkentä, `[ExternallyVisible]` ja `TextMeshProUGUI` |
| 03 | [Jaksollinen animaatio](/wasm/examples/03-timed-animator/) | maailma, esine | Transform-komponentin animointi metodilla `Update`, ajonaikaiset ohjausmetodit ja kirjoittaminen käyttöalueella `Self` |
| 04 | [Kierroskilpailu](/wasm/examples/04-racing-system/) | maailma | Usean skriptin kytkentä, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kierroksen tarkistus ja HUD-näyttö |
| 05 | [Tiedostoon tallentava muistio](/wasm/examples/05-file-storage-notepad/) | maailma | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` ja toiminta rajatuilla käyttöoikeuksilla |
| 06 | [Verkossa synkronoitava laskuri](/wasm/examples/06-networked-counter/) | maailma | `Networking.SendMessage` ja `OnReceiveMessage`, `BufferWriter` ja `BufferReader`, pienimmän verkkotunnisteen pelaajan ohjausvastuu sekä sen siirto tapahtumilla `OnPlayerJoined` ja `OnPlayerLeft` |

## Kontekstikohtaiset esimerkit

Pienemmät skriptit on ryhmitelty sisältötyypin mukaan. Valitse [Avatar](/wasm/examples/avatar/), [Esine](/wasm/examples/prop/) tai [Maailma](/wasm/examples/world/).

## UdonSharp-sovitukset

Jos siirrät projektia VRChatista, [sovitusten hakemisto](/wasm/examples/ports/) esittelee viisi yhteisön pakettia (AAChair, OpenFlight, HnFClimbing, PlayerPicker ja UdonChat) sekä [kuusi VRChatin dokumentaation koodikatkelmaa](/wasm/examples/ports/snippets/). Esimerkeistä näet, mitkä osat siirtyivät CVR WASMiin sellaisinaan ja mitkä vaativat muutoksia.

## Ennen koontia

Varmista, että olet tuonut paketin `CVR.CCK.Wasm` projektiisi. Ensimmäinen koonti lataa koontityökalut välimuistiin kansioon `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, joten seuraavat koonnit sujuvat nopeammin.

Maailmoilla ja esineillä on eri sidonnat. Avatarit käyttävät esineiden sidontoja. Maailmojen sidontoihin kuuluvat lisäksi `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` ja vain maailmoissa käytettävät Unity-tyypit (`Graphics`, `ComputeShader`, `Input` ja muut). Jos esineen tai avatarin moduuli kutsuu vain maailmoissa käytettävää jäsentä, kutsu ohjataan tyhjään tynkään, joka palauttaa oletusarvon. Nykyisessä koontiversiossa avatarin kohdalla jokainen käyttöoikeustarkistuksen tekevä jäsen aiheuttaa lisäksi poikkeuksen, joten useimmat Unity-kutsut epäonnistuvat. Katso tarkemmin sivulta [Avatarin kontekstiesimerkit](/wasm/examples/avatar/).

Kaikki esimerkit noudattavat [käyttöoikeusmallia](/wasm/permissions/). Voit kirjoittaa kohteeseen vain omassa sisällössäsi, ja jotkin kutsut edellyttävät tiettyä omistajakontekstia.

## Aiheesta lisää

[WASM-skriptin kirjoittaminen](/wasm/authoring/) kuvaa työnkulun, [Tapahtumat](/wasm/events/) luettelee koonnissa etsittävät metodien nimet ja [Rajapintaviite](/wasm/api/) ohjaa kunkin esimerkin käyttämien tyyppien kuvauksiin.
