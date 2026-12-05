---
title: WASM-skriptaus
description: Miten ChilloutVR ajaa C#-skriptejä WebAssembly-moduuleina Wasmtimen hiekkalaatikossa ja mistä löydät ohjeet arkkitehtuurista, skriptien kirjoittamisesta ja käyttöoikeuksista sekä rajapintaviitteen ja esimerkit.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR ajaa C#-skriptisi WebAssembly-moduuleina sisäisessä Wasmtime-ajoympäristössä. CCK kääntää ne .NET 10:n esiversion NativeAOT-työkaluketjulla ja WASI SDK 25:llä. Peliasiakas lataa yhden moduulin sisältöjuurta kohti eli yhden kullekin maailmalle, esineelle tai avatarille. Maailmoilla on käytössään koko rajapinta. Esineiden ja avatarien suppeammasta rajapinnasta puuttuvat objektien luonti, globaalit asetukset ja maailman palvelut.

Tämä osio käsittelee CCK-versiota 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) ja pelin public-scripting-koontiversiota 2026-11-28 (koontitunnus 27001621).

> WASM-sisältö toimii jo vakaata julkaisua seuraavassa public-scripting-haarassa sekä public-nightly-haarassa. Sen kokoamiseen käytettävä WASM CCK on yhä suljetussa testauksessa. Suunnitelmana on korvata CVR:n Lua-skriptaus WASMilla. Sekä rajapinta että työkaluketju muuttuvat vielä CCK-julkaisujen välillä.

## Maailman, esineen ja avatarin skriptit

| | Maailma | Esine | Avatar |
| --- | --- | --- | --- |
| Isännän linkittäjä | Maailman linkittäjä | Esineen linkittäjä | Esineen linkittäjä |
| Laskentabudjetti kutsua kohti | 10 ms:stä 200 ms:iin | 2 ms:sta 50 ms:iin | 2 ms:sta 50 ms:iin |
| Objektien luonti (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Kyllä | Ei | Ei |
| Globaalit renderöinti-, fysiikka-, aika- ja laatuasetukset | Kyllä | Ei | Ei |
| `Input`, laskentavarjostimet, `Graphics` | Kyllä | Ei | Ei |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Kyllä | Ei | Ei |
| Rajapinnat Player, Prop, Portal, Networking ja LocalPlayer | Kyllä | Kyllä | Vain jäsenet, jotka eivät tee käyttöoikeustarkistusta (lukumetodit ja `Networking`) |
| Käyttöoikeustarkistuksen tekevät Unityn jäsenet (lähes kaikki, mukaan lukien `transform.position`) | Kyllä | Kyllä, jos tarkistus sallii kohteen | Ei, kutsut aiheuttavat poikkeuksen |
| Omistajakonteksti | `Any` | `Self` esineen maailmaan tuoneella pelaajalla, `Other` muualla | `None` tässä koontiversiossa |

Jos esineen tai avatarin skripti kutsuu vain maailmoissa käytettävää jäsentä, skripti kääntyy ja latautuu, mutta kutsu ei tee mitään. Avatarien säännöt ovat tiukemmat. Nykyisessä peliversiossa avatarin skripti saa poikkeuksen jokaisesta käyttöoikeustarkistuksen tekevästä jäsenestä. Unityn jäsenistä tarkistuksen ohittavat vain `Debug.Log*`, `Object.ToString` ja `Object.GetHashCode`. Avatarissa toimii noin 137 sidottua jäsentä, joista suurin osa on CVR:n lukumetodeja. Katso [Arkkitehtuuri](architecture.md) ja [Käyttöoikeudet](permissions.md).

Jos kirjoitat skriptiä esineelle, aloita [esineiden skriptausoppaasta](/wasm/prop-scripting/). Siinä kerrotaan, mitä esine voi kutsua, miten tähtäät ja teet sädetestin pelaajan näkymästä, miten luet napsautukset ja mitkä kutsut eivät tee mitään eivätkä ilmoita siitä.

## Ennen kuin kirjoitat koodia

Kaikille Unityn jäsenille ei ole sidontaa. Skripti kääntyy, vaikka käyttäisit puuttuvaa tai vain maailmoissa käytettävää jäsentä. Kutsu palauttaa arvon `0`, arvon `false`, nollavektorin tai kahvan, jonka ensimmäinen käyttökerta epäonnistuu, vaikka kahva ei ole `null`. Näistä ei tule virhettä lokiin. Ennen kuin käytät jäsentä, tarkista sen tiedot [tyyppiviitteestä](/wasm/api/types/) tai sivulta [Rajapinnan sidonnat](/wasm/api/bindings-surface/). Lue myös omaa sisältötyyppiäsi käsittelevä sivu, sillä Unity ei aina käyttäydy tässä kuten tavallisesti. Alla ovat asiat, joissa ihmiset ja tekoälyavustajat erehtyvät useimmin.

| Kysymys | Vastaus nykyisessä peliversiossa |
| --- | --- |
| Voiko esine lukea hiiren tai näppäimistön syötteitä? | `UnityEngine.Input` toimii vain maailmoissa. Lue syötteet rajapinnasta `CVR.CVRInput`. Työpöytätilassa hiiren vasen painike on `InteractRight` ja oikea painike `GripRight`. Katso [CVR:n syötteet](/wasm/api/cvr-input/). |
| Laukeavatko `OnMouseDown` ja muut `OnMouse*`-tapahtumat? | Eivät missään sisältötyypissä. Katso [Tapahtumat](/wasm/events/). |
| Voiko esine tehdä sädetestin? | Kyllä. Kaikki `Physics`-kyselyt on sidottu esineille, mukaan lukien `Ray`-ylikuormitukset ja `QueryTriggerInteraction`. Vain arvon `Physics.gravity` asettaminen on rajattu maailmoihin. |
| Mistä esine tähtää? | Käytä `Camera.main`-ominaisuutta, jota voi vain lukea. Varalla voit käyttää kutsua `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Kuka suorittaa syötteitä käsittelevän koodin? | Jokainen peliasiakas ajaa skriptin. Käsittele syötteet vain, kun `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` toteutuu. Ehto toteutuu vain esineen maailmaan tuoneella pelaajalla. |
| Voiko esine luoda objekteja tai lisätä komponentteja? | Ei. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` ja kaikki tekstuurikonstruktorit ovat esineissä tynkiä. Lisää kaikki tarvittava esineeseen etukäteen ja kytke osat tarpeen mukaan päälle tai pois. Pienet arvo-objektit, kuten `new MaterialPropertyBlock()` ja `new Keyframe(...)`, toimivat. |
| Mitä avatarin skripti voi kutsua? | Vain jäseniä, jotka eivät tee käyttöoikeustarkistusta. Näitä ovat CVR:n lukumetodit (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` ja `CharacterController`-lukumetodit), `Networking`, `WasmUtils.GetOwnerContext` ja `Debug.Log*`. Kaikki muut, myös `transform.position` ja `SetActive`, aiheuttavat nykyisessä peliversiossa poikkeuksen `WasmAccessDeniedException`. `GetOwnerContext()` palauttaa arvon `None`, eivätkä avatarin käyttäjän skriptikopion viestit koskaan saavu muille peliasiakkaille. Toteuta siis näkyvä tai verkossa toimiva logiikka avatariin kiinnitetyssä esineessä. Katso [Asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/). |
| Toimiiko `Rigidbody.velocity`? | Ei. Nykyisestä peliversiosta on poistettu Unity 2022:n nimet, joita CCK-moduuli yhä tarjoaa (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` ja noin 110 muuta). Unity 6:n nimiä, kuten `linearVelocity`, ei myöskään ole sidottu. Kutsut kääntyvät, mutta eivät tee mitään ja palauttavat oletusarvot myös maailmoissa. Lue nopeus kutsulla `rb.GetPointVelocity(rb.worldCenterOfMass)` ja muuta sitä kutsulla `AddForce(..., ForceMode.VelocityChange)`. Katso [Puuttuvat rajapinnat](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Voiko skripti ohjata CVR Wheel Hub Controller -komponenttia? | CCK:n ajoneuvokomponenteilla ei ole suoria WASM-sidontoja. Ohjaa komponenttien syötteitä Animatorin kautta, lue nopeus CVR Parameter Stream -komponentilla tai ohjaa itse `WheelCollider`-komponenttia. Katso [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Voiko maailma tallentaa tiedostoja? | Kyllä, `FileStorage`-rajapinnalla, kun käyttäjä on myöntänyt käyttöoikeuden `FileStorageApiAllowed`. Tiedoston luomiseen tarvitaan nykyisessä peliversiossa myös `FileStorageReadRawFiles`. Editorin testitila käyttää uudempaa tallennustoteutusta, joten ongelma ei näy siellä. Katso [Tiedostotallennustila](/wasm/file-storage/#differences-in-the-current-game-build). |
| Saavatko myöhemmin liittyvät pelaajat aiemmat verkkoviestit? | Eivät. Pyydä nykyinen tila omistajalta metodissa `Start`. Katso [Verkkoliikenne](/wasm/networking/). |

## Sivujen lukeminen tekstimuodossa

Jokaisesta sivusta on Markdown-versio, jonka saat lisäämällä osoitteen loppuun `.md`, esimerkiksi https://cvr.wiki/wasm/events.md tai https://cvr.wiki/wasm/prop-scripting.md. Saat saman version, kun pyydät tavallista osoitetta otsakkeella `Accept: text/markdown`. Osoitteessa https://cvr.wiki/llms.txt on luettelo kaikista sivuista, ja osoitteissa https://cvr.wiki/wasm/llms-full.txt ja https://cvr.wiki/wasm/api/llms-full.txt on kokonaisia osioita yhdessä tiedostossa. Käytä näitä, jos työkalu palauttaa sivusta vain tiivistelmän tai jättää koodilohkot pois.

## Osion sisältö

### Aloita tästä

[Pikaoppaalla](/wasm/quickstart/) saat "Hello, world!" -skriptin toimimaan viidessä minuutissa. Jos haluat käyttää tekoälytyökalua apuna, lue opas [Skriptien kirjoittaminen tekoälyn avulla](/wasm/ai-assisted-authoring/) ja käytä [kehotteen koostajaa](/wasm/prompt-builder/).

### Käsitteet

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

Jos jokin menee pieleen, lue [Vianmääritys](/wasm/troubleshooting/) ja [Kääntäjän virheet ja virheenkorjaus](/wasm/errors-and-debugging/) tai käytä [tarkistinta](/wasm/validator/). Jos siirryt VRChatista, lue [UdonSharp-vastaavuudet](/wasm/udonsharp-mapping/).

### Koonti

[Koontiprosessi](/wasm/build-pipeline/) kertoo luodusta `WasmModule.csproj`-tiedostosta, `dotnet publish` -vaiheesta ja työkalujen asentamisesta tarpeen mukaan.

### Syöttö ja tulostus

[Verkkoliikenne](/wasm/networking/) käsittelee `SendType`-tyyppiä, erälähetystä, verkkoliikenteen budjetteja ja testikutsuja. [Tiedostotallennustila](/wasm/file-storage/) kuvaa maailman omat avaimilla haettavat tiedostot ja niiden tallennuskiintiöt.

### Suorituskyky

[Suorituskyky](/wasm/performance/) käsittelee rajapinnan ylittämisen kustannuksia, välimuistin käyttöä, työn jakamista eriin ja muistivarausten vähentämistä.

### Rajapintaviite

Aloita [rajapinnan yleiskatsauksesta](/wasm/api/).

| Sivu | Sisältö |
| --- | --- |
| [Rajapinnan sidonnat](/wasm/api/bindings-surface/) | Kaikki sidotut Unityn tyypit. Vain maailmoissa käytettävät tyypit on merkitty. |
| [CVR:n isäntäfunktiot](/wasm/api/cvr-bindings/) | Tuontimoduuli `CVR` (`Player_fn_GetUserId_1` ja muut funktiot). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Paikallisen pelaajan liikkuminen ja fysiikka. |
| [UnityEngine-rajapinta](/wasm/api/unity-surface/) | Miten Unity-sidonnat luodaan, jaetaan ja suojataan. |
| [Puuttuvat rajapinnat](/wasm/api/not-exposed/) | Mitä hiekkalaatikosta puuttuu ja mitä voit käyttää tilalla. |

### Esimerkit

[Esimerkkisivulta](/wasm/examples/) löydät kontekstikohtaiset esimerkit [avatareille](/wasm/examples/avatar/), [esineille](/wasm/examples/prop/) ja [maailmoille](/wasm/examples/world/) sekä [UdonSharp-sovitukset](/wasm/examples/ports/). Muiden sisällöntuottajien skriptit löydät sivulta [Yhteisön esimerkit](/wasm/community-examples/).

## Lähteet

Pelissä isännän ajoympäristö on nimiavaruudessa `WasmScripting`, DLL:ssä `Assembly-CSharp.dll` (virtuaalikone, sidonnat ja suojaukset), ja nimiavaruudessa `ABI_RC.Systems.WasmScripting` (sisällön latauksen sovite ja käyttöoikeussivu). Luodut Unity-sidonnat ovat nimiavaruuksissa `WasmScripting.Bindings.*`.

CCK:ssa editorin ja koonnin koodi kääntyy DLL:ään `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Ajoympäristön vastine sekä attribuutit, luettelotyypit, tyngät ja sidonnat kääntyvät DLL:ään `Assembly-CSharp.dll`, pääosin nimiavaruuksiin `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` ja `CVR`.

Wasmtime tulee CCK:n mukana kansiossa `Assets/CVR.CCK.Wasm/Wasmtime/`. Kansiossa on `CVR.Wasmtime.dll` sekä natiivit ajoympäristöt alustoille `win-x64` ja `android-aarch64`.
