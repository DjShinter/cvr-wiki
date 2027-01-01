---
title: Avatarin WASM-esimerkit
description: "Avatarin WASM-skriptin käytettävissä olevat toiminnot, niiden rajoitukset pelin nykyisessä buildissa ja vaihtoehtoiset toteutustavat."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Avatarin skripti suoritetaan jokaisella peliasiakkaalla, joka lataa avatarin ja sallii sen skriptien suorituksen. Oletusarvoisesti katsojan Scripts-sisältösuodatin sallii skriptin vain, jos avatarin käyttäjä on katsoja itse tai hänen ystävänsä, tai jos katsoja pakottaa avatarin näkyviin (katso [Skriptin suoritus eri peliasiakkailla](/wasm/runtime-lifecycle#who-runs-your-code)). Pelin nykyisessä buildissa lähes jokainen Unity-objektiin kohdistuva kutsu epäonnistuu avatarin skriptissä, myös avatarin omien lapsiobjektien kohdalla. Lue seuraava osio ennen avatarin skriptin toteuttamista, sillä skripti kannattaa yleensä sijoittaa avatariin kiinnitettävään propiin.

## Avatarissa tällä hetkellä toimivat kutsut [#what-runs-on-an-avatar-today]

Pelin nykyisessä buildissa (public-scripting 27823568) peli käsittelee avatarin skriptiä omistajattomana ja kaikkia objekteja, myös avatarin omia lapsiobjekteja, muiden sisältönä. Tämän vuoksi jokainen Unity-objektia lukeva tai muuttava kutsu aiheuttaa poikkeuksen. Tämä koskee jäseniä `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` ja lähes kaikkia muita Unityn jäseniä sekä CVR-kutsuja, kuten `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` ja rajapinnan `LocalPlayer.CharacterController` kirjoitusmetodeja. Poikkeusviesti ilmoittaa jäsenen ja syyn, esimerkiksi lukiessa `requires Any owner context, this script runs as None.` tai kirjoittaessa `requires Self scope, the target object is ExternalContent.`. Sama teksti näkyy pelin lokissa.

Seuraavat kutsut toimivat edelleen.

| Avatarissa toimiva jäsen | Huomioita |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Viestit kirjoitetaan pelin lokiin. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` sekä tyyppien `Player`, `Avatar`, `AvatarPoint`, `Prop` ja `Portal` muut lukumetodit | Myös `Player.GetAllPlayers`, `GetRemotePlayers` ja `GetNetworkId` toimivat. `GetUsername` ja `GetUserId` eivät toimi. |
| `LocalPlayer.PlayerObject` ja rajapinnan `LocalPlayer.CharacterController` lukumetodit | Kirjoitusmetodit aiheuttavat poikkeuksen. |
| `CVRInput`-syötteen lukeminen | Aina kyseisen peliasiakkaan paikallisen pelaajan syöte. |
| `Networking.SendMessage` ja `Networking.OnReceiveMessage` | Toimivat jäljempänä kuvatulla rajoituksella. |
| `WasmUtils.GetObjectContext()` | Palauttaa arvon `Avatar`. Arvo määräytyy, kun CCK kokoaa skriptin. |
| `WasmUtils.GetOwnerContext()` | Palauttaa kaikilla peliasiakkailla arvon `None`, joten avatarin käyttäjää ei voi erottaa katsojasta tämän perusteella. |

Tunnista avatarin käyttäjä vertaamalla arvoa `Avatar.GetCurrentAvatar().GetWearer()` arvoon `LocalPlayer.PlayerObject`. Molemmat kutsut toimivat avatarissa.

Verkkoliikenne toimii rajallisesti. Avatarin käyttäjän ja muiden pelaajien peliasiakkaiden kopiot avatarista eivät tunnista toisiaan samaksi objektiksi. Käyttäjän kopiosta lähetetyt viestit eivät saavu muiden kopioihin, eivätkä käyttäjän kopioon lähetetyt viestit mene perille. Kahden katsojan peliasiakkaiden kopiot voivat viestiä keskenään. Sivulla [Verkkoliikenne](/wasm/networking/#batching-and-flushing) kerrotaan, miten kopiot yhdistetään toisiinsa.

[Tyyppiviitteen](/wasm/api/types/) jokaisella sivulla on merkitty avatarissa toimivat jäsenet. Testaa avatarin skriptejä itse pelissä editorissa testaamisen lisäksi.

## Avatarin skriptien suunniteltu toiminta [#what-avatar-scripts-are-meant-to-do]

CCK-moduuli kuvaa avatarin skriptejä, jotka erottavat käyttäjän (`Self`) katsojista (`Other`) ja muuttavat oman avatarinsa objekteja. Pelin nykyinen build ei vielä anna avatarin skripteille tätä kontekstia, joten toteuta näkyvät tai verkossa synkronoitavat toiminnot propissa ja käytä avatarin skripteissä vain yllä olevan taulukon kutsuja.

## Avatarin skriptien rajoitukset [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` ja `World` toimivat vain maailmoissa. Avatarissa kutsut kääntyvät, mutta niillä ei ole vaikutusta ja ne palauttavat oletusarvoja. `OnWorldPermissionsChanged` ei koskaan laukea muiden pelaajien avatarikopioissa. Pelin nykyisessä buildissa käyttäjän oma kopio saa tiedon maailman käyttöoikeusvalinnoista, mutta se ei edelleenkään voi pyytää käyttöoikeuksia tai käyttää rajapintaa `FileStorage` (katso [Maailman käyttöoikeudet](/wasm/world-permissions/#props-and-avatars)). Objektien luominen (`Instantiate`, `AddComponent`, `new GameObject()` ja vastaavat) ja Unityn vain maailmoissa käytettävät tyypit, kuten `Graphics`, `ComputeShader` ja `Input`, toimivat samoin. Muut Unity-objekteihin kohdistuvat kutsut aiheuttavat edellä kuvatun poikkeuksen, joten käytä avatarin skripteissä vain taulukon kutsuja.

Avatarille ei ole tallennusrajapintaa, joten tila säilyy vain niin kauan kuin avatar on ladattuna. Peli ei kutsu minkään skriptin metodeja `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` tai `OnGUI` (käytettävissä olevat tapahtumat on lueteltu sivulla [Tapahtumat](/wasm/events/)).

## Toteutustavat nykyisillä rajoituksilla [#working-with-these-limits]

Tavallisia vaihtovalintoja varten ei tarvita skriptiä. Avatarin Advanced Settings -asetuksilla voi näyttää ja piilottaa objekteja, ja peli synkronoi tilan kaikille katsojille.

Toteuta näkyvät tai verkossa synkronoitavat toiminnot propissa, joka kiinnitetään avatariin komponentilla `CVR Attachment`. Propissa `SetActive` toimii sen omille lapsiobjekteille kaikilla skriptin suorittavilla peliasiakkailla, `WasmUtils.GetOwnerContext()` erottaa propin maailmaan tuoneen pelaajan muista ja viestit tavoittavat kaikki skriptin kopiot. Esimerkki [Avatarin asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/) havainnollistaa tätä toteutustapaa.

Jos skripti jää avatariin, huomioi, että se suoritetaan kaikilla sen sallivilla peliasiakkailla. Rajaa vain kerran tarvittavat toiminnot avatarin käyttäjän peliasiakkaalle edellä kuvatulla tarkistuksella. Reagoi `CVRInput`-syötteeseen vain avatarin käyttäjän peliasiakkaalla, sillä katsojan peliasiakkaalla se kuvaa katsojan omaa syötettä.

## Testaus [#test-it]

Lähetä avatar peliin (tai käytä CCK:n Build & Test -toimintoa, joka lataa sen vain omalle peliasiakkaalle), ota se käyttöön ja avaa pelin loki sivun [Pelin lokit](/logs/) ohjeen mukaan. Jokaisesta epäonnistuneesta kutsusta jää lokiin poikkeusrivi. Testaa katsojan näkymää liittymällä instanssiin toisella peliasiakkaalla, sillä skripti suoritetaan jokaisella erikseen. Ystävän peliasiakkaalla näkyy katsojan skriptikopion toiminta. Muun kuin ystävän peliasiakas vastaa useimpien katsojien tilannetta, jossa Scripts-suodattimen oletusasetuksilla skriptistä ei ole kopiota lainkaan.

## Asuste-esimerkki [#example-in-this-section]

[Avatarin asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/) näyttää kaksi tapaa vaihtaa asusteita pelin nykyisessä buildissa. Advanced Settings -vaihtovalinta toimii ilman skriptiä, ja avatariin kiinnitetyn propin skripti synkronoi asustevalinnan skriptin suorittaville katsojille.

## Aiheesta lisää [#related]

Käyttöoikeusmalli kuvataan sivulla [Käyttöoikeudet](/wasm/permissions/), viestien välitys muille peliasiakkaille sivulla [Verkkoliikenne](/wasm/networking/) ja syötteen lukemisen ja kirjoittamisen säännöt sivulla [CVR Input](/wasm/api/cvr-input/).
