---
title: Avatarin kontekstiesimerkit
description: "Mitä avatarin WASM-skripti voi tehdä nykyisessä koontiversiossa, mitkä ovat sen rajat ja miten voit kiertää ne."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Avatarin skripti toimii jokaisella peliasiakkaalla, joka lataa avatarin, sekä käyttäjällä että katsojilla. Avatarin moduuli käyttää samoja sidontoja kuin esineet. Siksi `FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` ovat avatarissa tyhjiä tynkiä. Nykyisessä koontiversiossa avatarin juuriobjekti jää lisäksi kokonaan ilman skriptikontekstia, joten jokainen käyttöoikeustarkistuksen tekevä kutsu aiheuttaa poikkeuksen. Lue seuraava osio ennen kuin toteutat skriptejä avatariin.

## Tilanne versiossa 4.0.3-Preview.2-WASM

Nykyisessä koontiversiossa `CVRScriptContext` määrittää kontekstit vain esineen `CVRSpawnable`-juurelle ja maailman `CVRWorld`-juurelle. Avatarin juuren (`CVRAvatar`) objektikontekstiksi ja omistajakontekstiksi tulee `None`. Jokainen käyttöoikeustarkistuksen tekevä sidonta aiheuttaa siksi poikkeuksen `WasmAccessDeniedException`. `None` ei vastaa mitään vaadittua omistajaa, ei edes arvoa `Any`.

Tämä koskee kaikkia Unity-jäseniä paitsi jäseniä `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode`. Esimerkiksi `transform.position`, `Time.time` ja `GetComponent` aiheuttavat kaikki poikkeuksen. Sama koskee käyttöoikeudet tarkistavia CVR-kutsuja, kuten `Player.GetUsername`, `LocalPlayer.Respawn` ja `Avatar.SetCollisionExcludeLayers`. Avatarin sisäisiä objekteja ei tunnisteta käyttöalueeseen `Self` kuuluviksi, joten esimerkiksi `GameObject.SetActive` hylätään myös avatarin omilla lapsiobjekteilla. `WasmUtils.GetOwnerContext()` palauttaa aina arvon `None`. Arvot `Self` ja `Other` jäävät tällöin käyttämättä.

Kutsut, jotka ohittavat käyttöoikeustarkistuksen, toimivat edelleen. Näihin kuuluvat `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, tyyppien `Player`, `Avatar`, `AvatarPoint`, `Prop` ja `Portal` muut lukumetodit, `LocalPlayer.PlayerObject`, `LocalPlayer.CharacterController`-rajapinnan lukumetodit ja syötteen lukeminen rajapinnasta `CVRInput`. Voit tunnistaa avatarin käyttäjän vertaamalla arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject`, koska kumpikin kutsu ohittaa käyttöoikeustarkistuksen.

`Networking`-kutsut toimivat, mutta verkkotunnisteet rajoittavat viestien kulkua. Tunniste muodostetaan juuriobjektin nimestä. Avatarin käyttäjän pelaajaobjektin nimi on hänen omalla peliasiakkaallaan `_PLAYERLOCAL`, kun taas muut näkevät sen hänen käyttäjätunnisteellaan. Käyttäjän kopio avatarista saa siksi eri verkkotunnisteen kuin muut kopiot. Käyttäjän lähettämät viestit eivät saavuta muita kopioita, eivätkä muut kopiot saa lähetettyä viestejä käyttäjän kopiolle. [Verkkoliikenne](/wasm/networking/#batching-and-flushing) kuvaa tunnisteen käytön.

[Tyyppiviitteen](/wasm/api/types/) jokaisella sivulla on merkitty avatarissa toimivat jäsenet. Testaa avatarin skriptit nykyisellä peliasiakkaalla ennen kuin otat ne käyttöön. Sivun loput ohjeet ja esimerkit kuvaavat suunniteltua toimintatapaa avatarin skriptikontekstin valmistuttua.

## Avatarin skriptien suunniteltu toiminta

Alla kuvattu hierarkian käsittely kuuluu suunniteltuun toimintaan. Nykyisessä koontiversiossa hierarkiaan kohdistuvat kutsut aiheuttavat poikkeuksen ja `WasmUtils.GetOwnerContext()` palauttaa kaikilla peliasiakkailla arvon `None`.

Avatarin skripti lukee ja muuttaa omaa hierarkiaansa eli jäsentä `transform`, `GameObject`-lapsiobjekteja ja niiden komponentteja. Skripti reagoi Unityn elinkaaritapahtumiin (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) sekä omien törmäyttimiensä laukaisu- ja törmäystapahtumiin. Se voi myös kuunnella CVR:n pelitapahtumia, kuten `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (laukeaa instanssin omistajan vaihtuessa, vaikka `Networking.GetInstanceOwner()` ei nykyisessä koontiversiossa palauta todellista pelaajaa) ja `OnInputReady`.

Skripti erottaa avatarin käyttäjän muista metodilla `WasmUtils.GetOwnerContext()`, jonka on tarkoitus palauttaa käyttäjän peliasiakkaalla `Self` ja katsojien peliasiakkailla `Other`. Viestien lähettämiseen ja vastaanottamiseen se käyttää rajapintaa `WasmScripting.Networking`, joka nykyisessä koontiversiossa ei yhdistä käyttäjän kopiota muihin kopioihin. Skripti lukee syötteen rajapinnasta `CVR.CVRInput`. Arvot kuvaavat aina paikallisen pelaajan syötettä, ja `CVRInput.Set*`-kutsut vaikuttavat vain maailman virtuaalikoneissa.

## Avatarin skriptien rajoitukset

`FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` ovat avatarissa vailla sidontoja, joten kutsut niihin eivät tee mitään eivätkä anna virhettä. Myös vain maailmoissa käytettävät Unity-tyypit (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) ovat avatarin ulottumattomissa.

Käyttöaluetarkistus estää avatarin skriptiä muuttamasta objekteja oman juuriobjektinsa ulkopuolella. `OnWorldPermissionsChanged` laukeaa vain maailman virtuaalikoneissa, joten avatarin skripti ei saa tapahtumaa.

## Näin toimit rajoitusten puitteissa

Nykyisessä koontiversiossa `WasmUtils.GetOwnerContext()` palauttaa avatarissa arvon `None`, joten ehto `== Self` ei koskaan toteudu. Selvitä, käyttääkö paikallinen pelaaja avataria, vertaamalla arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject` kerran metodissa `Start` ja tallenna tulos.

Toteuta näkyvät muutokset ja verkkosynkronointi mieluummin esineessä. Kun kiinnität esineen avatariin komponentilla `CVR Attachment`, esine voi kutsua metodia `SetActive` omilla lapsiobjekteillaan ja synkronoitua peliasiakkaiden välillä. Tavalliset vaihtovalinnat voit tehdä suoraan avatarin Advanced Settings -kohdassa ilman skriptiä.

Ulkonäköä päivittävä koodi ajetaan kaikilla peliasiakkailla. Jos jokin toiminto pitää tehdä vain kerran, anna se avatarin käyttäjän tehtäväksi. Tarkista yllä kuvatulla tavalla, onko paikallinen pelaaja avatarin käyttäjä, ennen kuin ajat raskasta tai yhteistä tilaa ohjaavaa koodia. Rajaa myös syötteeseen reagoiva koodi avatarin käyttäjälle, sillä katsojan peliasiakkaalla `CVRInput` kuvaa katsojan omaa syötettä.

Kytke käyttöliittymä pysyvillä UnityEvent-kutsuilla `public`-metodeihin, joilla on attribuutti `[ExternallyVisible]`. Merkitse Inspectorissa määritettävää tilaa, kuten vaihtovalinnan tilaa tai asusteen indeksiä, säilyttävät yksityiset kentät attribuutilla `[WasmSerialized]`.

## Yleisiä virheitä

Avatarin skriptistä tehty maailman tilan muutos epäonnistuu käyttöaluetarkistuksessa. Sama tarkistus estää muutokset toisen sisällön Transform-komponenttiin, vaikka sinulla olisi siihen viite. Myös lukeminen riippuu sidonnan käyttöaluemaskista.

Avatarilla ei ole tallennusrajapintaa. Skriptin tila säilyy vain niin kauan kuin avatar on ladattuna. Tapahtumia `OnApplicationQuit`, `OnGUI` ja `OnApplicationFocus` ei välitetä avatarin skriptille. Sivulla [Tapahtumat](/wasm/events/) luetellaan ne tapahtumat, joihin voit kytkeytyä avatarista.

## Tämän oppaan esimerkki

[Asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/) näyttää kaksi tapaa vaihtaa asusteita nykyisessä koontiversiossa. Voit tehdä vaihtovalinnan ilman skriptiä kohdassa Advanced Settings tai kiinnittää avatariin esineen, jonka skripti synkronoi valinnan kaikille katsojille.

## Aiheesta lisää

[Käyttöoikeudet](/wasm/permissions/) kuvaa käyttöoikeusmallin, [Verkkoliikenne](/wasm/networking/) viestien lähettämisen muille peliasiakkaille ja [CVR:n syötteet](/wasm/api/cvr-input/) syötteen luku- ja kirjoitussäännöt.
