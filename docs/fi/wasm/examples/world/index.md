---
title: Maailmojen WASM-esimerkit
description: "Maailmaskriptin lisätoiminnot propin skriptiin verrattuna, maailmaskriptien rajoitukset ja kaikki oppaan peliesimerkit."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Maailmaskripti saa käyttöönsä kaikki sidonnat. Propien sidontojen lisäksi sillä on käytettävissään luvanvarainen `FileStorage` sekä `WorldPermissions`, `WorldSettings`, `World` ja vain maailmoille sidotut Unity-tyypit. Käyttöaluetarkistus sallii muutokset, kun niiden kohteena oleva objekti kuuluu ladattuun maailman skeneen. Useimmat pelit sopivat maailmaan, sillä ne tarvitsevat pysyvää tallennusta ja jaetun tilan, jonka ohjausvastuu on yhdellä pelaajalla.

## Maailmaskriptin käytettävissä olevat toiminnot [#what-world-scripts-can-do]

Maailmaskripti voi käyttää kaikkia propin skriptin toimintoja sekä liikeohjainta `LocalPlayer.CharacterController`, jolla voi liikuttaa paikallista pelaajaa ja säätää tämän liikkumista. Liikeohjaimen metodeja ovat esimerkiksi `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` ja `IgnoreCollision`. Kutsu `LocalPlayer.Respawn()` palauttaa pelaajan aloituspisteeseen.

Maailmakohtainen tallennus käyttää rajapintaa `FileStorage`, joka edellyttää käyttöoikeutta `FileStorageApiAllowed` ja pelin nykyisessä buildissa tiedostojen luomiseen lisäksi oikeutta `FileStorageReadRawFiles`. Pyydä käyttäjältä tunnistetietojen, HTTP-kutsujen tai tallennuksen käyttöoikeudet kutsulla `WorldPermissions.Request(...)`.

Propien ja pelaajien näkyvyyttä voi muuttaa metodeilla `WorldSettings.SetPropVisibility` ja `WorldSettings.SetPlayerVisibility`. CCK:n muut `WorldSettings`-tyngät (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) eivät vaikuta pelissä, koska niille ei vielä ole isäntäsidontaa. Maailmaskripti voi myös lukea maailman nimen ja sisältötunnisteen arvoista `World.GetCurrentWorld().Name` ja `ContentId`.

Maailmaskripti voi lukea ja muuttaa maailman skenen Transform-komponentteja käyttöalueella `Self`. Se voi myös siirtää ja kääntää portaaleja metodeilla `Portal.SetPosition` ja `SetRotation` sekä käyttää tyyppejä `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` ja `RenderParams`.

Syötearvojen kirjoittaminen kutsuilla `CVRInput.Set*` toimii metodissa `OnInputReady()`. Maailman virtuaalikone kopioi arvot takaisin peliin heti tapahtuman jälkeen, joten ilman tätä metodia uudet arvot eivät välity peliin.

## Maailmaskriptin rajoitukset [#what-world-scripts-still-cannot-do]

Käyttöaluetarkistus estää maailmaskriptiä muuttamasta toisen pelaajan avatarin hierarkiaa, koska avatar on ulkoista sisältöä. Skripti ei voi myöskään liikuttaa toista pelaajaa suoraan, sillä kukin peliasiakas voi liikuttaa vain paikallista pelaajaansa. Lähetä tällöin viesti toiselle peliasiakkaalle ja anna sen siirtää omaa pelaajaansa.

Maailmaskripti ei voi luoda portaaleja eikä tuoda propeja maailmaan. Skriptillä ei ole suoraa pääsyä tiedostojärjestelmään tai verkkoon, joten se voi käsitellä tiedostoja ja verkkoliikennettä vain rajapintojen `FileStorage` ja `Networking` sekä HTTP-käyttöoikeuden puitteissa. Koska `[DefaultExecutionOrder]` määrittää vain samassa virtuaalikoneessa toimivien käyttäytymiskomponenttien keskinäisen suoritusjärjestyksen, attribuutti ei vaikuta skriptin ajoitukseen suhteessa Unityn tai CVR:n järjestelmiin.

## Suositellut toteutustavat [#patterns-that-work]

Pyydä käyttöoikeuksia kerran metodissa `Start`. Tarkista oikeudet uudelleen metodissa `OnWorldPermissionsChanged`, kun ne muuttuvat.

Anna jaetun tilan ohjausvastuu yhdelle pelaajalle, olipa kyse pistemäärästä, vuorosta tai pelivaiheesta. Koska `Networking.GetInstanceOwner()` ei pelin nykyisessä buildissa palauta pelaajaa, valitse kullakin peliasiakkaalla metodin `Player.GetAllPlayers()` palauttamista pelaajista se, jolla on pienin verkkotunniste. Näin kaikki peliasiakkaat päätyvät samaan valintaan. Apumetodi on sivulla [Verkkoliikenne](/wasm/networking#authority-patterns).

Tarkista jokaisesta saapuvasta viestistä, että lähettäjä on valittu ohjaava pelaaja tai tehtävään erikseen nimetty pelaaja. Pakkaa viestit luokalla `BufferWriter` ja pura ne luokalla `BufferReader`. Yhden tavun viestitunniste ja muutama perustyypin arvo vievät vähemmän tilaa kuin JSON, ja samat arvot tuottavat aina saman viestisisällön.

Koska `FileStorage.WriteFile` kirjoittaa koko tiedoston uudelleen, jätä tallennus pois joka ruudulla tehtävästä päivityksestä. Tallenna pelin kannalta olennaisen tapahtuman yhteydessä tai käytä ajastinta, jonka viive alkaa alusta jokaisesta muutoksesta. Päivitä myös HUD-näytön TMP-teksti vain tilan muuttuessa. Palauta pelin päätyttyä skriptin muuttamat pelaajan asetukset metodilla `LocalPlayer.CharacterController.Reset()` tai `ResetOverrideGravity()`.

## Tavalliset virheet [#common-mistakes]

Vältä joka ruudulla tehtävää työtä, jonka määrää ei ole rajattu, kuten pelaajalistojen läpikäyntiä tai väliaikaisten objektien luomista. Jokaisella isännästä vierasmoduuliin tehdyllä kutsulla on epookkibudjetti, joka on pelin nykyisessä buildissa maailman virtuaalikoneelle 50 ms. Jos budjetti loppuu, virtuaalikone keskeyttää suorituksen WASM-suoritusvirheeseen. Budjetissa pysymistä käsitellään sivulla [Suorituskyky](/wasm/performance/).

Peli ei välitä skriptille tapahtumaa `OnApplicationQuit` eikä muita kiellettyjä tapahtumia. Unityn `[RuntimeInitializeOnLoadMethod]` ei myöskään käynnistä WASM-koodia. Käytä alustukseen metodia `Start` tai CCK:n attribuuttia `[WasmRuntimeInitializeOnLoadMethod]`.

Koska `Time.time` nollautuu skenen latautuessa, se ei sovellu todellisen kellonajan mittaamiseen. Käytä pelikertojen välillä kuluneen ajan laskemiseen arvoa `DateTimeOffset.UtcNow`.

## Peliesimerkit [#included-in-this-book]

| Esimerkki | Mitä se näyttää |
|---------|---------------|
| [Napsautuspeli](/wasm/examples/world/clicker/) | Yksi painike kasvattaa laskuria. Kynnysarvot avaavat kohteita. |
| [Joutopeli](/wasm/examples/world/idle/) | Resursseja kertyy ajan mittaan myös pelaajan poissa ollessa. |
| [Visuaalinen romaani](/wasm/examples/world/visual-novel/) | Haarautuva dialogipuu, jossa teksti tulee näkyviin vähitellen. |
| [Vuoropeli](/wasm/examples/world/turn-based/) | Kahden pelaajan ruudukkopeli, jossa ohjaava pelaaja tarkistaa jokaisen siirron. |
| [Roolipeli](/wasm/examples/world/rpg/) | Yksinpelin hahmoarvot, tasonnousu, tallennus ja lataus. |
| [Verkossa pelattava roolipeli](/wasm/examples/world/networked-rpg/) | Moninpeliversio, jossa yksi pelaaja ohjaa ryhmän tilaa. |

## Aiheesta lisää [#related]

Käyttöoikeusmalli kuvataan sivulla [Käyttöoikeudet](/wasm/permissions/) ja käyttäjän myöntämät oikeudet sivulla [Maailman käyttöoikeudet](/wasm/world-permissions/). Pelitietojen tallentamista käsitellään sivulla [Tiedostotallennus](/wasm/file-storage/) ja peliasiakkaiden välisiä viestejä sivulla [Verkkoliikenne](/wasm/networking/).
