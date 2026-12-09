---
title: WASM-skriptaus
description: ChilloutVR:n C#-skriptien suoritus Wasmtimen hiekkalaatikossa sekä arkkitehtuurin, skriptien kirjoittamisen ja käyttöoikeuksien ohjeet, rajapintaviite ja esimerkit.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

ChilloutVR suorittaa C#-skriptit WebAssembly-moduuleina peliin integroidussa Wasmtime-ajoympäristössä. CCK kääntää skriptit .NET 10:n esiversion NativeAOT-työkaluketjulla ja WASI SDK 25:llä, minkä jälkeen peliasiakas lataa yhden moduulin kutakin sisällön juuriobjektia kohti. Näin kullakin maailmalla, propilla ja avatarilla on oma moduulinsa. Maailmaskripteillä on käytössään koko rajapinta, kun taas propien ja avatarien skriptit eivät voi luoda objekteja, käyttää globaaleja asetuksia tai hyödyntää maailman palveluja.

Osio perustuu CCK-versioon 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) ja pelin public-scripting-haaran buildiin, joka on päivätty 8.12.2026 (koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu).

> WASM-sisältö toimii jo vakaata julkaisua seuraavassa public-scripting-haarassa sekä public-nightly-haarassa, mutta WASM-sisällön koontiin tarvittava CCK-versio on edelleen suljetussa testauksessa. WASM on tarkoitus ottaa käyttöön CVR:n Lua-skriptauksen tilalle, ja sekä rajapinta että työkaluketju muuttuvat yhä CCK-julkaisusta toiseen.

## Maailmojen, propien ja avatarien skriptit [#world-prop-and-avatar-scripts]

| | Maailma | Esine | Avatar |
| --- | --- | --- | --- |
| Isännän linkittäjä | Maailman linkittäjä | Esineen linkittäjä | Esineen linkittäjä |
| Laskentabudjetti kutsua kohti | 10 ms:stä 200 ms:iin | 2 ms:sta 50 ms:iin | 2 ms:sta 50 ms:iin |
| Objektien luonti (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` ja useimmat `new Texture2D`-ylikuormitukset) | Kyllä | Ei | Ei |
| Globaalit renderöinti-, fysiikka-, aika- ja laatuasetukset | Kyllä | Ei | Ei |
| `Input`, laskentavarjostimet, `Graphics` (paitsi yksi `DrawMeshInstanced`-ylikuormitus) | Kyllä | Ei | Ei |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Kyllä | Ei | Ei |
| Rajapinnat Player, Prop, Portal, Networking ja LocalPlayer | Kyllä | Kyllä | Vain jäsenet, jotka eivät tee käyttöoikeustarkistusta (lukumetodit ja `Networking`) |
| Käyttöoikeustarkistuksen tekevät Unityn jäsenet (lähes kaikki, mukaan lukien `transform.position`) | Kyllä | Kyllä, jos tarkistus sallii kohteen | Ei, kutsut aiheuttavat poikkeuksen |
| Omistajakonteksti | `Any` | `Self` esineen maailmaan tuoneella pelaajalla, `Other` muualla | `None` tässä koontiversiossa |

Jos propin tai avatarin skripti kutsuu vain maailmoissa käytettävää jäsentä, skripti kääntyy ja latautuu, mutta kutsulla ei ole vaikutusta. Avatarien käyttöoikeudet ovat vielä rajatummat, sillä nykyisessä peliversiossa avatarin skripti saa poikkeuksen jokaisesta jäsenestä, jonka käyttöoikeus tarkistetaan. Unityn jäsenistä ainoastaan `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode` eivät tee tällaista tarkistusta. Avatarissa toimii noin 137 sidottua jäsentä, joista valtaosa on CVR:n lukumetodeja. Tarkempi kuvaus on sivuilla [Arkkitehtuuri](architecture.md) ja [Käyttöoikeudet](permissions.md).

Lue propin skriptiä varten ensin [propien skriptausopas](/wasm/prop-scripting/). Oppaassa kuvataan, mitä skripti voi kutsua, miten pelaajan näkymästä tähdätään ja tehdään sädetesti, miten hiiren napsautukset luetaan ja mitkä kutsut eivät tee mitään eivätkä anna virheilmoitusta.

## Rajapinnan käytettävyys [#before-you-write-code]

Kaikkia Unityn jäseniä ei ole sidottu, mutta skripti kääntyy, vaikka se kutsuisi puuttuvaa tai vain maailmoissa käytettävää jäsentä. Kutsu palauttaa tällöin arvon `0` tai `false`, nollavektorin tai kahvan, joka ei ole `null` mutta jonka käyttö epäonnistuu heti ensimmäisellä kerralla. Näistä tilanteista ei tule virhemerkintää lokiin. Tarkista kunkin jäsenen tiedot [tyyppiviitteestä](/wasm/api/types/) tai sivulta [Rajapinnan sidonnat](/wasm/api/bindings-surface/) ennen kuin otat sen käyttöön. Tutustu myös kyseisen sisältötyypin ohjeeseen, sillä Unity ei tässä ympäristössä aina toimi tavalliseen tapaan. Taulukossa ovat asiat, joissa lukijat ja tekoälyavustajat erehtyvät useimmin.

| Kysymys | Vastaus nykyisessä peliversiossa |
| --- | --- |
| Voiko esine lukea hiiren tai näppäimistön syötteitä? | `UnityEngine.Input` toimii vain maailmoissa. Lue syötteet rajapinnasta `CVR.CVRInput`. Työpöytätilassa hiiren vasen painike on `InteractRight` ja oikea painike `GripRight`. Katso [CVR:n syötteet](/wasm/api/cvr-input/). |
| Laukeavatko `OnMouseDown` ja muut `OnMouse*`-tapahtumat? | Eivät missään sisältötyypissä. Katso [Tapahtumat](/wasm/events/). |
| Voiko esine tehdä sädetestin? | Kyllä. Kaikki `Physics`-kyselyt on sidottu esineille, mukaan lukien `Ray`-ylikuormitukset ja `QueryTriggerInteraction`. Vain arvon `Physics.gravity` asettaminen on rajattu maailmoihin. |
| Mistä esine tähtää? | Käytä `Camera.main`-ominaisuutta, jota voi vain lukea. Varalla voit käyttää kutsua `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Kuka suorittaa syötteitä käsittelevän koodin? | Jokainen peliasiakas ajaa skriptin. Käsittele syötteet vain, kun `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` toteutuu. Ehto toteutuu vain esineen maailmaan tuoneella pelaajalla. |
| Voiko esine luoda objekteja tai lisätä komponentteja? | Ei. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` ja tekstuurikonstruktorit ovat esineissä tynkiä. Lisää kaikki tarvittava esineeseen etukäteen ja kytke osat tarpeen mukaan päälle tai pois. Pienet arvo-objektit, kuten `new MaterialPropertyBlock()` ja `new Keyframe(...)`, toimivat. Myös `new PhysicMaterial()` ja kahdeksan argumentin `new Texture2D(...)`-ylikuormitus toimivat, sillä pelin Unity 2022 -yhteensopivuustuonnit sitovat ne myös esineille. |
| Mitä avatarin skripti voi kutsua? | Vain jäseniä, jotka eivät tee käyttöoikeustarkistusta. Näitä ovat CVR:n lukumetodit (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` ja `CharacterController`-lukumetodit), `Networking`, `WasmUtils.GetOwnerContext` ja `Debug.Log*`. Kaikki muut, myös `transform.position` ja `SetActive`, aiheuttavat nykyisessä peliversiossa poikkeuksen `WasmAccessDeniedException`. `GetOwnerContext()` palauttaa arvon `None`, eivätkä avatarin käyttäjän skriptikopion viestit koskaan saavu muille peliasiakkaille. Toteuta siis näkyvä tai verkossa toimiva logiikka avatariin kiinnitetyssä esineessä. Katso [Asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/). |
| Toimiiko `Rigidbody.velocity`? | Kyllä, maailmoissa ja esineissä. Peli rekisteröi Unity 2022:n yhteensopivuustuonnit kumpaankin linkittäjään, joten CCK-moduulin tarjoamat Unity 2022 -nimet ohjautuvat vastaaviin Unity 6:n jäseniin. `velocity` lukee ja kirjoittaa arvoa `linearVelocity`, ja `drag` ja `angularDrag` vastaavat ominaisuuksia `linearDamping` ja `angularDamping`. Samalla tavalla toimivat `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` ja noin 60 muuta jäsentä. Kohteen on kuuluttava skriptin omaan sisältöön, kun skripti kirjoittaa ominaisuuden arvon tai kutsuu metodia `GetInstanceID`. Sama vaatimus koskee muitakin kirjoitusmetodeja. Avatareissa nämä kutsut aiheuttavat poikkeuksen muiden käyttöoikeudet tarkistavien kutsujen tavoin. Katso [Puuttuvat rajapinnat](/wasm/api/not-exposed/#unity-2022-names). |
| Voiko skripti ohjata CVR Wheel Hub Controller -komponenttia? | CCK:n ajoneuvokomponenteilla ei ole suoria WASM-sidontoja. Ohjaa komponenttien syötteitä Animatorin kautta, lue nopeus CVR Parameter Stream -komponentilla tai ohjaa itse `WheelCollider`-komponenttia. Katso [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Voiko maailma tallentaa tiedostoja? | Kyllä, `FileStorage`-rajapinnalla, kun käyttäjä on myöntänyt käyttöoikeuden `FileStorageApiAllowed`. Tiedoston luomiseen tarvitaan nykyisessä peliversiossa myös `FileStorageReadRawFiles`. Editorin testitila käyttää uudempaa tallennustoteutusta, joten ongelma ei näy siellä. Katso [Tiedostotallennustila](/wasm/file-storage/#differences-in-the-current-game-build). |
| Saavatko myöhemmin liittyvät pelaajat aiemmat verkkoviestit? | Eivät. Pyydä nykyinen tila omistajalta metodissa `Start`. Katso [Verkkoliikenne](/wasm/networking/). |

## Sivujen Markdown-versiot [#reading-these-pages-as-plain-text]

Jokaisesta sivusta on Markdown-versio osoitteessa, jonka lopussa on `.md`, esimerkiksi https://cvr.wiki/wasm/events.md tai https://cvr.wiki/wasm/prop-scripting.md. Tavallinen sivuosoite palauttaa saman version, kun pyynnössä on otsake `Accept: text/markdown`. Osoitteessa https://cvr.wiki/llms.txt on luettelo kaikista sivuista, ja osoitteissa https://cvr.wiki/wasm/llms-full.txt ja https://cvr.wiki/wasm/api/llms-full.txt on kussakin kokonainen osio samassa tiedostossa. Käytä näitä versioita, jos työkalu palauttaa sivusta pelkän tiivistelmän tai jättää koodilohkot pois.

## WASM-ohjeiden sisältö [#how-this-section-is-organized]

### Käyttöönotto [#start-here]

[Pikaoppaan](/wasm/quickstart/) avulla ”Hello, world!” -skriptin saa toimimaan viidessä minuutissa. Tekoälyn käytöstä skriptin kirjoittamisen apuna kerrotaan oppaassa [Skriptien kirjoittaminen tekoälyn avulla](/wasm/ai-assisted-authoring/). Käytä silloin myös [kehotteen koostajaa](/wasm/prompt-builder/).

### Käsitteet [#concepts]

| Sivu | Sisältö |
| --- | --- |
| [Rajapinnan käytännöt](/wasm/api-conventions/) | Metodeihin perustuva rajapinta, nimiavaruudet ja nimeäminen. |
| [Arkkitehtuuri](/wasm/architecture/) | Miten Wasmtime on kytketty peliin, maailman ja esineen linkittäjät sekä yksi Store-instanssi sisältöjuurta kohti. |
| [Ajonaikainen elinkaari](/wasm/runtime-lifecycle/) | Lataaminen, instanssin luonti, tapahtumien välitys ja purkaminen. |
| [WASM-skriptin kirjoittaminen](/wasm/authoring/) | `WasmBehaviour`-aliluokat, tapahtumien tunnistus ja `CCKWasmProjectDescriptor`. |
| [Tapahtumat](/wasm/events/) | Unityn tapahtumat, fysiikkatapahtumat ja pelitapahtumat. |
| [Käyttöoikeudet](/wasm/permissions/) | Jako eri linkittäjiin sekä omistajuuden ja käyttöalueen tarkistukset. |
| [Maailman käyttöoikeudet](/wasm/world-permissions/) | Käyttäjän hyväksymät käyttöoikeudet (käyttäjätiedot, tallennustila, HTTP-verkkotunnukset). |
| [Serialisointi](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` ja oletusarvot. |
| [Rajoitukset](/wasm/limits/) | Laskentabudjetti, suojaukset ja kiintiöt. |
| [Unity-tapahtumien uudelleenkytkentä](/wasm/unity-events-rewiring/) | Miten `Button.onClick` välittyy skriptillesi. |

Ongelmatilanteessa tutustu sivuihin [Vianmääritys](/wasm/troubleshooting/) ja [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) tai käytä [tarkistinta](/wasm/validator/). Tutustu VRChatista siirtyessäsi myös [UdonSharp-vastaavuuksiin](/wasm/udonsharp-mapping/).

### Koonti [#build]

[Koontiprosessi](/wasm/build-pipeline/) kuvaa, miten `WasmModule.csproj` muodostuu, mitä `dotnet publish` -vaiheessa tapahtuu ja miten työkalut asennetaan tarvittaessa.

### Verkkoliikenne ja tiedostotallennus [#io]

[Verkkoliikenne](/wasm/networking/) käsittelee `SendType`-tyyppiä, erälähetystä, verkkoliikenteen budjetteja ja testikutsuja. [Tiedostotallennus](/wasm/file-storage/) kuvaa, miten kukin maailma tallentaa tiedostoja ja hakee niitä avaimella sekä millaiset kiintiöt tallennusta koskevat.

### Suorituskyky [#performance]

[Suorituskyky](/wasm/performance/) käsittelee vierasmoduulin ja isännän välisten kutsujen kustannuksia sekä keinoja hyödyntää välimuistia, jakaa työtä eriin ja vähentää muistivarauksia.

### Rajapintaviite [#api-reference]

Tutustu ensin [rajapinnan yleiskatsaukseen](/wasm/api/).

| Sivu | Sisältö |
| --- | --- |
| [Rajapinnan sidonnat](/wasm/api/bindings-surface/) | Kaikki sidotut Unityn tyypit. Vain maailmoissa käytettävät tyypit on merkitty. |
| [CVR:n isäntäfunktiot](/wasm/api/cvr-bindings/) | Tuontimoduuli `CVR` (`Player_fn_GetUserId_1` ja muut funktiot). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Paikallisen pelaajan liikkuminen ja fysiikka. |
| [UnityEngine-rajapinta](/wasm/api/unity-surface/) | Miten Unity-sidonnat luodaan, jaetaan ja suojataan. |
| [Puuttuvat rajapinnat](/wasm/api/not-exposed/) | Mitä hiekkalaatikosta puuttuu ja mitä voit käyttää tilalla. |

### Esimerkit [#examples]

[Esimerkkihakemistoon](/wasm/examples/) on koottu omat esimerkkikokonaisuudet [avatareille](/wasm/examples/avatar/), [propeille](/wasm/examples/prop/) ja [maailmoille](/wasm/examples/world/) sekä [UdonSharp-sovitukset](/wasm/examples/ports/). Muiden sisällöntuottajien skriptejä on sivulla [Yhteisön esimerkit](/wasm/community-examples/).

## Lähteet [#reference-sources]

Pelin ajoympäristössä virtuaalikone, sidonnat ja suojaukset ovat `WasmScripting`-nimiavaruudessa kokoonpanossa `Assembly-CSharp.dll`. Sisällön latauksen sovite ja käyttöoikeussivu kuuluvat `ABI_RC.Systems.WasmScripting`-nimiavaruuteen, ja generoidut Unity-sidonnat ovat `WasmScripting.Bindings.*`-nimiavaruuksissa.

CCK:n editori- ja koontikoodi kääntyy `Assembly-CSharp-Editor.dll`-kokoonpanoon (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Pelin ajoympäristöä vastaava toteutus kääntyy attribuuttien, luettelotyyppien, tynkien ja sidontojen kanssa `Assembly-CSharp.dll`-kokoonpanoon, pääosin nimiavaruuksiin `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` ja `CVR`.

CCK toimittaa Wasmtimen kansiossa `Assets/CVR.CCK.Wasm/Wasmtime/`, jossa ovat `CVR.Wasmtime.dll` ja alustojen `win-x64` ja `android-aarch64` natiivit ajoympäristöt.
