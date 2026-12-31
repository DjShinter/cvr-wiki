---
title: Maailmakontekstin esimerkit
description: "Maailman WASM-skriptin lisämahdollisuudet propin skriptiin verrattuna, jäljellä olevat rajoitukset ja kaikki peliesimerkit."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Maailman skripteillä on laajimmat toimintamahdollisuudet. Niillä on käytössään kaikki propin skriptin toiminnot sekä `FileStorage` (pelaajan luvalla), `WorldPermissions`, `WorldSettings`, objektien luominen ajonaikaisesti ja vain maailmoissa käytettävät Unity-tyypit. Ne saavat myös muuttaa mitä tahansa maailman oman skenen objektia. Useimmat pelit kannattaa toteuttaa maailmaan, sillä ne tarvitsevat tallennettavan edistymisen ja kaikille yhteisen tilan.

## Maailmaskriptin toimintamahdollisuudet [#what-world-scripts-can-do]

Maailmaskripti voi tehdä kaiken, mihin propin skripti pystyy. Tähän kuuluvat paikallisen pelaajan liikuttaminen ja liikeasetusten muuttaminen `LocalPlayer.CharacterController`-ominaisuuden kautta (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` ja muut), pelaajan palauttaminen aloituspisteeseen kutsulla `LocalPlayer.Respawn()` sekä portaalien siirtäminen metodeilla `Portal.SetPosition` ja `SetRotation`. Seuraavat toiminnot ovat käytettävissä vain maailmoissa.

Pelaaja- ja maailmakohtaiseen tietojen tallentamiseen on käytössä `FileStorage`. Pelaajan on myönnettävä käyttöoikeus `FileStorageApiAllowed` ja pelin nykyisessä buildissa ennen uuden tiedoston luomista myös `FileStorageReadRawFiles`. `WorldPermissions.Request(...)` pyytää pelaajalta käyttöoikeutta käyttäjän tunnistetietoihin, tiedostotallennukseen tai HTTPS-pyyntöihin, ja `OnWorldPermissionsChanged` ilmoittaa, mitä pelaaja valitsi. `WorldSettings.SetPropVisibility` ja `WorldSettings.SetPlayerVisibility` toimivat. CCK:n `WorldSettings`-toteutuksessa `SetPropUsability`, `SetPenVisibility` ja `SetPenUsability` esiintyvät vain kommentissa, joten niitä ei ole Unityssa eikä skriptimoduulissa. Niitä kutsuva skripti ei käänny. `World.GetCurrentWorld()` on olemassa, mutta pelin nykyisessä buildissa se aiheuttaa poikkeuksen (pelin lokissa näkyy `NotImplementedException`), samoin `Name` ja `ContentId`.

Maailmaskripti voi lukea ja muuttaa mitä tahansa maailman skenen objektia, luoda objekteja kutsuilla `Instantiate`, `AddComponent`, `new GameObject()` ja `new Material(...)` sekä käyttää tyyppejä `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` ja `RenderParams`.

Maailmaskripti voi myös muuttaa pelaajan syötettä. Kun metodissa nimeltä `OnInputReady()` asetetaan arvot `CVRInput.Set*`-kutsuilla, ne korvaavat pelaajan syötteen kyseisellä ruudulla. Metodin `OnInputReady` ulkopuolella sekä propeissa ja avatareissa arvon kirjoittamisella ei ole vaikutusta.

## Maailmaskriptin rajoitukset [#what-world-scripts-still-cannot-do]

Maailmaskripti ei voi muuttaa propeja tai avatareja, vaikka ne ovat maailmassa, sillä ne kuuluvat muiden pelaajien sisältöön. Niihin kirjoittaminen aiheuttaa poikkeuksen, jonka ilmoituksen mukaan kohde ei kuulu omaan sisältöön. Propin poistaminen on poikkeus. `prop.Destroy()` poistaa paikallisen pelaajan maailmaan tuoman propin ja piilottaa muiden pelaajien propin vain tällä peliasiakkaalla, kuten valikon Hide-toiminto. Maailmaskripti toimii jokaisella peliasiakkaalla, joten kutsun tekeminen kaikilla peliasiakkailla poistaa propin kaikkien näkyvistä ([CVR-rajapinta](/wasm/api/cvr-bindings/#prop)). Skripti ei voi myöskään liikuttaa toista pelaajaa. Kukin peliasiakas voi liikuttaa vain omaa paikallista pelaajaansa, joten lähetä viesti kyseisen pelaajan peliasiakkaalle ja anna sen liikuttaa pelaajaa.

Maailmaskripti ei voi luoda portaaleja eikä tuoda propeja maailmaan, eikä sillä ole pääsyä tiedostojärjestelmään tai verkkoon rajapintojen `FileStorage` ja `Networking` ulkopuolella. Maailman käyttöoikeuksiin kuuluu HTTPS Requests, mutta nykyisessä CCK-moduulissa ei ole skripteille rajapintaa pyyntöjen tekemiseen. `[DefaultExecutionOrder]` kääntyy, mutta sillä ei ole vaikutusta nykyisessä CCK:ssa, joten se ei määritä omien skriptien eikä muidenkaan toimintojen suoritusjärjestystä. Jos järjestyksellä on merkitystä, kutsu yhtä skriptiä toisesta.

## Suositellut toteutustavat [#patterns-that-work]

Pyydä käyttöoikeudet kerran metodissa `Start` ja reagoi niihin metodissa `OnWorldPermissionsChanged`, jota kutsutaan tallennetuilla valinnoilla maailman latautuessa ja uudelleen aina, kun pelaaja ottaa käyttöön uudet valinnat.

Anna yhden pelaajan kantaa ohjausvastuu jaetusta tilasta, kuten pistemäärästä, vuorosta tai pelivaiheesta. `Networking.GetInstanceOwner()` ei sovellu tähän pelin nykyisessä buildissa, koska se ei palauta todellista pelaajaa. Valitse siksi jokaisella peliasiakkaalla metodin `Player.GetAllPlayers()` palauttamista pelaajista se, jonka verkkotunniste on pienin. Kaikki peliasiakkaat päätyvät samaan valintaan (apumetodi on sivulla [Verkkoliikenne](/wasm/networking#authority-patterns)). Tarkista jokaisesta saapuvasta viestistä, että lähettäjä on odotettu ohjaava pelaaja. Pakkaa viestit luokalla `BufferWriter` ja lue ne luokalla `BufferReader`. Yhden tavun viestitunniste ja muutama arvo vievät vähemmän tilaa ja ovat muodoltaan ennakoitavampia kuin JSON.

`FileStorage.WriteFile` kirjoittaa koko tiedoston uudelleen, joten tallenna olennaisten tapahtumien yhteydessä tai ajastetusti, älä koskaan joka ruudulla. Sama koskee HUD-näyttöä. Päivitä teksti vain tilan muuttuessa. Palauta pelin päätyttyä pelaajaan tehdyt muutokset metodilla `LocalPlayer.CharacterController.Reset()` tai `ResetOverrideGravity()`.

## Tavalliset virheet [#common-mistakes]

Vältä yksittäisessä tapahtumassa rajattomasti kasvavaa työmäärää, esimerkiksi pitkien pelaajalistojen läpikäyntiä tai suurten väliaikaisten objektien luomista joka ruudulla. Jokaisella skriptiin tehdyllä kutsulla on aikabudjetti, joka maailmassa on 10 ja 200 ms:n välillä. Jos kutsu ylittää budjetin, suoritus keskeytetään ja pelin lokiin kirjataan virhe. Tarkat arvot löytyvät sivulta [Rajoitukset](/wasm/limits/), ja budjetissa pysymistä käsitellään sivulla [Suorituskyky](/wasm/performance/).

Metodeja `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` ja `OnGUI` ei koskaan kutsuta. Unityn attribuutti `[RuntimeInitializeOnLoadMethod]` ja CCK:n attribuutti `[WasmRuntimeInitializeOnLoadMethod]` eivät ole skriptien käytettävissä eivätkä käänny, joten sijoita käynnistyskoodi metodiin `Awake` tai `Start`.

`Time.time` laskee sekunteja pelin käynnistyksestä lähtien, joten se ei sovellu ajan mittaamiseen pelikertojen välillä eikä ajan vertaamiseen peliasiakkaiden kesken. Käytä arvoa `DateTimeOffset.UtcNow`, joka antaa skriptille todellisen UTC-ajan.

## Maailmaskriptien testaus [#testing-world-scripts]

CCK:n Builder-ikkunan Build & Test -toiminto lataa maailman paikalliselle peliasiakkaalle. Sillä voi testata yksinpelilogiikan, tallennukset ja käyttöoikeuspyynnön. Lähetä maailma ja liity samaan instanssiin toiselta peliasiakkaalta (toinen pelaaja tai toinen käyttäjätili), kun testattava toiminto käyttää verkkoliikennettä. Nollaa maailman tallennetut tiedostot ja käyttöoikeusvalinnat poistamalla sen kansio hakemistosta `%LOCALAPPDATA%\ChilloutVR\WorldData\` sivun [05: Tiedostoon tallentava muistio](../05-file-storage-notepad.md) ohjeen mukaan. Build & Test käyttää omaa maailmatunnistettaan, joten sen kansio on eri kuin peliin lähetetyn maailman kansio.

## Tämän osion esimerkit [#examples-in-this-section]

| Esimerkki | Sisältö |
|---------|---------------|
| [Napsautuspeli](/wasm/examples/world/clicker/) | Yhdellä painikkeella etenevä peli, jossa kynnysarvot avaavat uusia kohteita. |
| [Joutopeli](/wasm/examples/world/idle/) | Resurssien kertyminen ajan mittaan myös pelaajan poissa ollessa. |
| [Visuaalinen romaani](/wasm/examples/world/visual-novel/) | Haarautuva dialogipuu, jossa teksti tulee näkyviin vähitellen. |
| [Vuoropeli](/wasm/examples/world/turn-based/) | Kahden pelaajan ruudukkopeli, jossa yksi ohjaava pelaaja tarkistaa jokaisen siirron. |
| [Roolipeli](/wasm/examples/world/rpg/) | Yksinpelin hahmoarvot, tasonnousu sekä tallennus ja lataus. |
| [Verkossa pelattava roolipeli](/wasm/examples/world/networked-rpg/) | Moninpeliversio, jossa yksi pelaaja ohjaa ryhmää. |

## Aiheesta lisää [#related]

Käyttöoikeusmalli kuvataan sivulla [Käyttöoikeudet](/wasm/permissions/) ja pelaajan tekemät käyttöoikeusvalinnat sivulla [Maailman käyttöoikeudet](/wasm/world-permissions/). Pelitietojen tallentamista käsitellään sivulla [Tiedostotallennus](/wasm/file-storage/) ja peliasiakkaiden välisiä viestejä sivulla [Verkkoliikenne](/wasm/networking/).
