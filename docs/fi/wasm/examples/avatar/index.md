---
title: Avatarin WASM-esimerkit
description: Avatarin WASM-skriptin käytettävissä olevat toiminnot, niiden rajoitukset pelin nykyisessä buildissa ja vaihtoehtoiset toteutustavat.
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Avatarin skripti suoritetaan jokaisella peliasiakkaalla, joka lataa avatarin. Tämä koskee sekä avatarin käyttäjän että katsojien peliasiakkaita. Avatarin moduuli käyttää samoja sidontoja kuin propin moduuli, joten `FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` ovat avatarissa tyhjiä tynkiä. Pelin nykyisessä buildissa avatarin juuriobjekti jää lisäksi kokonaan ilman skriptikontekstia, minkä vuoksi kaikki käyttöoikeudet tarkistavat kutsut aiheuttavat poikkeuksen. Lue seuraava osio ennen avatarin skriptin toteuttamista.

## Tilanne versiossa 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

Pelin nykyisessä buildissa (public-scripting, 8.12.2026, koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu) `CVRScriptContext` määrittää kontekstit vain propin `CVRSpawnable`-juuriobjektille ja maailman `CVRWorld`-juuriobjektille. Avatarin juuriobjektilla (`CVRAvatar`) sekä objekti- että omistajakontekstin arvo on `None`, joten jokainen käyttöoikeudet tarkistava sidonta aiheuttaa poikkeuksen `WasmAccessDeniedException`. Arvo `None` ei täytä mitään omistajavaatimusta, vaikka vaatimuksena olisi `Any`.

Unityn jäsenistä poikkeuksen aiheuttavat kaikki muut paitsi `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode`. Käyttö estyy siis esimerkiksi jäseniltä `transform.position`, `Time.time` ja `GetComponent` sekä käyttöoikeudet tarkistavilta CVR-kutsuilta, kuten `Player.GetUsername`, `LocalPlayer.Respawn` ja `Avatar.SetCollisionExcludeLayers`. Avatarin omia objekteja ei lueta käyttöalueeseen `Self`, joten `GameObject.SetActive` hylätään myös silloin, kun kutsu kohdistuu avatarin omaan lapsiobjektiin. Lisäksi `WasmUtils.GetOwnerContext()` palauttaa aina arvon `None`, joten skripti ei saa arvoa `Self` eikä `Other`.

Käyttöoikeuksia tarkistamattomat kutsut toimivat edelleen. Niitä ovat `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` sekä tyyppien `Player`, `Avatar`, `AvatarPoint`, `Prop` ja `Portal` muut lukumetodit. Käytettävissä ovat myös `LocalPlayer.PlayerObject`, `LocalPlayer.CharacterController`-rajapinnan lukumetodit sekä syötteen lukeminen `CVRInput`-rajapinnasta. Avatarin käyttäjän voi tunnistaa vertaamalla arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject`, sillä kumpikaan kutsu ei tarkista käyttöoikeuksia.

`Networking`-kutsut toimivat, mutta viestien kulku riippuu verkkotunnisteesta, joka muodostetaan juuriobjektin nimen perusteella. Avatarin käyttäjän pelaajaobjekti on hänen omalla peliasiakkaallaan nimeltään `_PLAYERLOCAL`, kun taas muilla peliasiakkailla objektin nimi perustuu käyttäjätunnisteeseen. Käyttäjän avatarin kopio saa siksi eri verkkotunnisteen kuin katsojien kopiot, eivätkä käyttäjän lähettämät viestit tavoita muita kopioita tai niiden viestit käyttäjän kopiota. Verkkotunnisteen käyttöä kuvataan sivulla [Verkkoliikenne](/wasm/networking/#batching-and-flushing).

[Tyyppiviitteen](/wasm/api/types/) jokaiselta sivulta käy ilmi, mitkä jäsenet toimivat avatarissa. Testaa avatarin skriptit nykyisellä peliasiakkaalla ennen käyttöönottoa. Tämän sivun loput ohjeet ja esimerkit kuvaavat sitä, miten skriptien on tarkoitus toimia, kun avatarin skriptikonteksti on käytössä.

## Avatarin skriptien suunniteltu toiminta [#what-avatar-scripts-are-meant-to-do]

Alla kuvataan, miten hierarkian käsittelyn on tarkoitus toimia. Pelin nykyisessä buildissa hierarkiaan kohdistuvat kutsut aiheuttavat poikkeuksen, ja `WasmUtils.GetOwnerContext()` palauttaa arvon `None` kaikilla peliasiakkailla.

Avatarin skripti voi lukea ja muuttaa oman hierarkiansa jäsentä `transform` sekä `GameObject`-lapsiobjekteja ja niiden komponentteja. Se reagoi Unityn elinkaaritapahtumiin (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) ja omien törmäyttimiensä laukaisu- ja törmäystapahtumiin. Skripti voi kuunnella myös CVR:n pelitapahtumia, esimerkiksi `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` ja `OnInstanceOwnerChange`. Viimeksi mainittu laukeaa instanssin omistajan vaihtuessa, vaikka `Networking.GetInstanceOwner()` ei pelin nykyisessä buildissa palauta todellista pelaajaa. Kuunneltaviin tapahtumiin kuuluu myös `OnInputReady`.

Skripti erottaa avatarin käyttäjän katsojista metodilla `WasmUtils.GetOwnerContext()`, jonka on tarkoitus palauttaa käyttäjän peliasiakkaalla `Self` ja katsojien peliasiakkailla `Other`. Skripti lähettää ja vastaanottaa viestejä rajapinnalla `WasmScripting.Networking`, mutta pelin nykyisessä buildissa viestit eivät kulje käyttäjän ja katsojien kopioiden välillä. `CVR.CVRInput` antaa aina paikallisen pelaajan syötteen, ja `CVRInput.Set*`-kutsut vaikuttavat vain maailman virtuaalikoneissa.

## Avatarin skriptien rajoitukset [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` jäävät avatarissa ilman sidontoja, joten niihin kohdistuvilla kutsuilla ei ole vaikutusta eikä niistä tule virheilmoitusta. Avatarin skripti ei voi käyttää myöskään Unityn tyyppejä, jotka ovat käytettävissä vain maailmoissa (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Propin linkittäjässä on yksi `Graphics.DrawMeshInstanced`-ylikuormitus ja ominaisuus `RenderParams.lightProbeProxyVolume`. Niiden käyttöoikeudet tarkistetaan, joten ne aiheuttavat avatarissa poikkeuksen aivan kuten Unity 2022:n nimillä käytettävät jäsenet, esimerkiksi `Rigidbody.velocity` ja `PhysicMaterial`, jotka nyt toimivat propeissa.

Jos objekti on avatarin oman juuriobjektin ulkopuolella, käyttöaluetarkistus estää skriptiä muuttamasta sitä. Avatarin skripti ei myöskään saa tapahtumaa `OnWorldPermissionsChanged`, joka laukeaa vain maailman virtuaalikoneissa.

## Toteutustavat nykyisillä rajoituksilla [#working-with-these-limits]

Koska `WasmUtils.GetOwnerContext()` palauttaa pelin nykyisessä buildissa avatarille arvon `None`, ehto `== Self` ei koskaan täyty. Tunnista avatarin käyttäjä vertaamalla arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject`. Tee vertailu kerran metodissa `Start` ja säilytä tulos myöhempää käyttöä varten.

Toteuta näkyvät muutokset ja verkkosynkronointi mieluummin propissa. Kiinnitä prop avatariin komponentilla `CVR Attachment`, jolloin propin skripti voi kutsua metodia `SetActive` omille lapsiobjekteilleen ja synkronoida tilansa peliasiakkaiden välillä. Tavalliset vaihtovalinnat voi määrittää suoraan avatarin Advanced Settings -kohdassa ilman skriptiä.

Peliasiakkaat suorittavat ulkonäköä muuttavan koodin kukin omalta osaltaan, mutta vain kerran tarvittavat toiminnot kuuluvat avatarin käyttäjän peliasiakkaalle. Rajaa kuormittava tai yhteistä tilaa ohjaava koodi edellä kuvatun tarkistuksen avulla avatarin käyttäjän peliasiakkaalle. Rajaa samalla tavoin myös syötteeseen reagoiva koodi, sillä katsojan peliasiakkaalla `CVRInput` kuvaa katsojan omaa syötettä.

Kytke käyttöliittymä pysyvillä UnityEvent-kutsuilla niihin `public`-metodeihin, joilla on attribuutti `[ExternallyVisible]`. Jos yksityinen kenttä sisältää Inspectorissa määritettävän arvon, kuten vaihtovalinnan tilan tai asusteen indeksin, merkitse kenttä attribuutilla `[WasmSerialized]`.

## Yleiset virheet [#common-mistakes]

Käyttöaluetarkistus estää avatarin skriptiä muuttamasta maailman tilaa tai toisen sisällön Transform-komponentteja, vaikka skriptillä olisi niihin viite. Sidonnan käyttöaluemaskista riippuu, voiko viitteen kautta edes lukea arvoja.

Koska avatarilla ei ole tallennusrajapintaa, skriptin tila säilyy vain niin kauan kuin avatar on ladattuna. Avatarin skriptille ei myöskään välitetä tapahtumia `OnApplicationQuit`, `OnGUI` eikä `OnApplicationFocus`. Avatarissa kuunneltavat tapahtumat luetellaan sivulla [Tapahtumat](/wasm/events/).

## Asuste-esimerkki [#included-in-this-book]

Sivulla [Avatarin asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/) kuvataan kaksi tapaa vaihtaa asusteita pelin nykyisessä buildissa. Advanced Settings -kohdan vaihtovalinta toimii ilman skriptiä. Avatariin kiinnitetyn propin skripti puolestaan synkronoi asustevalinnan kaikille katsojille.

## Aiheesta lisää [#related]

Käyttöoikeusmalli kuvataan sivulla [Käyttöoikeudet](/wasm/permissions/), ja viestien kulkua peliasiakkaiden välillä käsitellään sivulla [Verkkoliikenne](/wasm/networking/). Syötteen lukemisen ja kirjoittamisen säännöt löytyvät sivulta [CVR Input](/wasm/api/cvr-input/).
