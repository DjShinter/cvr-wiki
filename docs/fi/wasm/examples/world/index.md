---
title: Maailman kontekstiesimerkit
description: "Mitä maailman WASM-skripti voi tehdä esineskriptin lisäksi, mitkä ovat sen rajat ja millaisia pelejä sillä voi toteuttaa."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Maailman skriptillä on käytössä kaikki sidonnat. Esineiden sidontojen lisäksi se saa käyttöönsä rajapinnat `FileStorage` (käyttöoikeudella), `WorldPermissions`, `WorldSettings` ja `World` sekä vain maailmoissa käytettävät Unity-tyypit. Muutokset skenen objekteihin läpäisevät käyttöaluetarkistuksen, kun kohde kuuluu ladattuun maailman skeneen. Useimmat pelit kannattaa toteuttaa maailmassa, koska ne tarvitsevat pysyvää tallennusta ja yhteisen tilan, jolla on yksi ohjaava pelaaja.

## Mitä maailman skripti voi tehdä

Maailman skripti voi tehdä kaiken saman kuin esineskripti. Sillä voit myös liikuttaa paikallista pelaajaa ja säätää tämän liikkumista rajapinnalla `LocalPlayer.CharacterController`. Käytettävissä ovat muun muassa `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` ja `IgnoreCollision`. `LocalPlayer.Respawn()` palauttaa pelaajan aloituspisteeseen.

Maailmakohtaiseen tallennukseen voit käyttää rajapintaa `FileStorage`. Se tarvitsee oikeuden `FileStorageApiAllowed` ja nykyisessä koontiversiossa tiedostojen luomiseen lisäksi oikeuden `FileStorageReadRawFiles`. Pyydä käyttäjältä lupa tunnistetietojen käsittelyyn, HTTP-kutsuihin tai tallennukseen metodilla `WorldPermissions.Request(...)`. `WorldSettings.SetPropVisibility` ja `WorldSettings.SetPlayerVisibility` toimivat. CCK:n muut `WorldSettings`-tyngät (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) ovat vielä vailla isäntäsidontaa, joten niiden kutsuilla ei ole vaikutusta. Maailman skripti voi myös lukea arvot `World.GetCurrentWorld().Name` ja `ContentId`.

Voit lukea ja muuttaa maailman skenen Transform-komponentteja (käyttöalue `Self`), siirtää portaaleja metodeilla `Portal.SetPosition` ja `SetRotation` sekä käyttää tyyppejä `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` ja `RenderParams`.

Kirjoita syötearvot kutsuilla `CVRInput.Set*` metodissa `OnInputReady()`. Maailman virtuaalikone kopioi arvot takaisin peliin heti tapahtuman jälkeen. Ilman metodia arvoja ei kopioida.

## Maailman skriptin rajoitukset

Maailman skripti ei voi muuttaa toisen pelaajan avatarin hierarkiaa. Avatar on ulkoista sisältöä, joten käyttöaluetarkistus estää muutokset. Kukin peliasiakas voi liikuttaa vain omaa pelaajaansa. Jos toisen pelaajan pitää liikkua, lähetä viesti ja anna tämän oman peliasiakkaan liikuttaa häntä.

Skripti ei voi luoda portaaleja tai tuoda esineitä maailmaan. Tiedostoihin ja verkkoon pääsee vain rajapintojen `FileStorage` ja `Networking` sekä HTTP-käyttöoikeuden kautta. Attribuutti `[DefaultExecutionOrder]` järjestää vain saman virtuaalikoneen käyttäytymiskomponentit, joten se ei muuta skriptin ajoitusta suhteessa Unityn tai CVR:n järjestelmiin.

## Toimivat käytännöt

Pyydä käyttöoikeudet kerran metodissa `Start` ja tarkista ne uudelleen metodissa `OnWorldPermissionsChanged`.

Anna yhteisen tilan, kuten pistemäärän, vuoron tai pelivaiheen, ohjausvastuu yhdelle pelaajalle. `Networking.GetInstanceOwner()` ei palauta oikeaa pelaajaa nykyisessä koontiversiossa. Valitse siksi jokaisella peliasiakkaalla pienimmän verkkotunnisteen pelaaja metodin `Player.GetAllPlayers()` palauttamasta taulukosta. Näin kaikki päätyvät samaan pelaajaan. Apumetodi löytyy sivulta [Verkkoliikenne](/wasm/networking#authority-patterns). Tarkista jokaisesta saapuvasta viestistä, että se tulee valitulta ohjaavalta pelaajalta tai erikseen määrittämältäsi pelaajalta. Pakkaa viestit luokalla `BufferWriter` ja lue ne luokalla `BufferReader`. Yhden tavun viestitunniste ja muutama perustyypin arvo vievät vähemmän tilaa kuin JSON, ja tavumuoto pysyy samana joka kerta.

`FileStorage.WriteFile` kirjoittaa koko tiedoston uudelleen. Tallenna pelin kannalta olennaisen tapahtuman yhteydessä tai ajastimella, joka odottaa muutosten rauhoittumista. Päivitä HUD-näytön TMP-teksti vain tilan muuttuessa. Kun peli päättyy, palauta pelaajalle muuttamasi asetukset metodilla `LocalPlayer.CharacterController.Reset()` tai `ResetOverrideGravity()`.

## Tavalliset virheet

Vältä joka ruudulla toistuvaa työtä, jonka määrää et ole rajannut, kuten pelaajalistan läpikäyntiä tai väliaikaisten objektien luomista. Jokaisella isännästä vierasmoduuliin tehdyllä kutsulla on epookkibudjetti. Nykyisessä koontiversiossa maailman virtuaalikoneen budjetti on 50 ms. Kun budjetti loppuu, virtuaalikone antaa WASM-suoritusvirheen. [Suorituskyky](/wasm/performance/) kertoo, miten pysyt budjetissa.

`OnApplicationQuit` ja muut kielletyt tapahtumat jäävät välittämättä, eikä Unityn `[RuntimeInitializeOnLoadMethod]` suorita koodiasi. Käytä metodia `Start` tai CCK:n attribuuttia `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` nollautuu skenen mukana. Kun tarvitset todellisen kellonajan yli pelikertojen, käytä arvoa `DateTimeOffset.UtcNow`.

## Tämän oppaan esimerkit

| Esimerkki | Mitä se näyttää |
|---------|---------------|
| [Napsautuspeli](/wasm/examples/world/clicker/) | Yksi painike kasvattaa laskuria. Kynnysarvot avaavat kohteita. |
| [Joutopeli](/wasm/examples/world/idle/) | Resursseja kertyy ajan mittaan myös pelaajan poissa ollessa. |
| [Visuaalinen romaani](/wasm/examples/world/visual-novel/) | Haarautuva dialogipuu, jossa teksti tulee näkyviin vähitellen. |
| [Vuoropeli](/wasm/examples/world/turn-based/) | Kahden pelaajan ruudukkopeli, jossa ohjaava pelaaja tarkistaa jokaisen siirron. |
| [Roolipeli](/wasm/examples/world/rpg/) | Yksinpelin hahmoarvot, tasonnousu, tallennus ja lataus. |
| [Verkossa pelattava roolipeli](/wasm/examples/world/networked-rpg/) | Moninpeliversio, jossa yksi pelaaja ohjaa ryhmän tilaa. |

## Katso myös

[Käyttöoikeudet](/wasm/permissions/) kuvaa käyttöoikeusmallin ja [Maailman käyttöoikeudet](/wasm/world-permissions/) käyttäjän myöntämät oikeudet. Tallennuksesta kertoo [Tiedostotallennustila](/wasm/file-storage/) ja peliasiakkaiden välisistä viesteistä [Verkkoliikenne](/wasm/networking/).
