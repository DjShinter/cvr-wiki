---
title: CCK 4.0.0:n WASM-esiversiot
description: CCK:n WASM-esiversiot buildista 4.0.0 Preview.11.WASM.1 buildiin Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Sivu kattaa suljetun testauksen esiversiot ensimmäisestä WASM-buildista viimeiseen `Preview.27`-buildiin. Uusimmat merkinnät ovat sivun lopussa.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Tämä oli ensimmäinen suljetulle WASM-testiryhmälle jaettu build.

**Kehittäjän ilmoitus**

CCK:hon lisättiin `CVRDataStore`-komponentti, jolla ei ole sidontoja ja joka on tarkoitettu vain modaajille. `CVRParameterStream` sai jäsenen `TimeSinceAFK` ja `CVRInteractable` puolestaan jäsenen `DisplayGroupDetailPage`. Koontipaneeli sai panoraaman esikatselun, ja portaalikuvien tallennus uudistettiin syvyystietoa sisältäviä panoraamoja varten. Maailmojen käyttämä videomuisti jätetään tarkistamatta.

`CVRInteractable`-komponentin automaattinen korjaus käsittelee nyt ristiriitaiset verkkotunnisteet oikein. Lähetyksessä palvelin ilmoittaa kunkin tiedoston tilan erikseen, ja uusi lähetysrajapinta tukee muuttujien päivityksiä ja osittaisia lähetyksiä. Testitilassa sisältö käsitellään uudistuksen jälkeen ennen elinkaaritapahtumia. Myös uusimmalla LTCGI-versiolla ilmennyt sovittimen virhe korjattiin.

**WASM**

Testaus toimii jälleen Play Mode -tilassa, ja `CVRInteractable` voi kutsua WASM-metodeja. Anna kutsuttavan metodin nimi argumenttina `WasmBehaviour`-komponentin metodille `TriggerScriptEvent`. Kutsuttavalla metodilla on oltava attribuutti `[ExternallyVisible]`. WASM-moduuli ladataan ja puretaan nyt automaattisesti kansioon `%APPDATA%`, myöhemmissä versioissa kansioon `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`.

**[varmistettu]** Buildin mukana toimitetaan Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) sekä natiivikirjastot Windowsille, Linuxille ja macOS:n x64- ja arm64-versioille.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Kehittäjän ilmoitus**

Alkuperäisten skenejen purkaminen esti maailmojen testauksen sekä paikallisesti että Play Mode -tilassa. Virhe korjattiin tässä buildissa. **WASM.** `MenuItem` lisää valikkokomennon, joka luo `WasmBehaviour`-komponentin perusmallista.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Kehittäjän ilmoitus**

**WASM.** Päivitetyn moduulin myötä WASM toimii Interactable-komponentin kanssa.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

WASM-haaran koontitunnus oli **20022802**.

**Kehittäjän ilmoitus**

`EnvConfig` suoritetaan myöhemmin, jotta kohdealustan vaihtaminen editorin käynnistyessä ei kaada editoria. **WASM.** Maailman koontiin tehtiin korjaus, joka saattaa ratkaista WASM:n alustusvirheen sekä paikallisessa testauksessa että tavallisessa lähetyksessä.

**[varmistettu]** `WasmScriptingBridge` alustetaan jälleen, ja myöhempi tapahtumakoodi viittaa siihen.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

WASM-haaran koontitunnus oli **20023329**.

**Kehittäjän ilmoitus**

Tapahtumat `OnBecameVisible` ja `OnBecameInvisible` kytkettiin käyttöön, ja rajapinta sai metodit `LocalPlayer.GetPosition()` ja `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Kehittäjän ilmoitus**

Maailman koonti ei enää vioita kohdeskenen valokarttatietoja. **WASM.** CCK:hon lisättiin projektikuvaaja. Linux-tuki saattaa toimia, mutta sitä ei testattu.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Arkiston mukaan WASM.7:ää ei julkaistu julkisesti, joten se puuttuu luettelosta.

**Kehittäjän ilmoitus**

**WASM.** `CCKWasmProjectDescriptor`-komponentin toiminta korjattiin. Lisää komponentti sisällön juuriobjektiin, jos koonnissa tarvitaan virheenkorjausta, tiettyjen skriptien pakollista sisällyttämistä, projektikohtaisia esikääntäjän määrittelyjä tai ulkoista projektikansiota. Linux-tukeen tehtiin lisää korjauksia, ja asetuksiin lisättiin **Verbose Wasm Build**.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Kehittäjän ilmoitus**

**WASM.** Sidonnat luotiin uudelleen korjatulla `WasmBinder`-työkalulla, ja samalla päivitettiin moduulin versio.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Tilapäisen NAK-haaran koontitunnus oli **20249206**.

**Kehittäjän ilmoitus**

Paikallisen pelaajan rajapintaan lisättiin `LocalPlayer.Get/SetVelocity` sekä `LocalPlayer.Get/Set`-ominaisuudet, joilla käsitellään sijaintia, kiertoa ja nopeutta.

Serialisoijan lähdekoodigeneraattori käsittelee nyt nimiavaruuksissa määritellyt `WasmBehaviour`-komponentit ja instanssien automaattiset ominaisuudet oikein. Samalla korjattiin sisältöpaketin koontivirhe, jonka aiheuttivat generoidun varjoluokan tyypit, joita ei voinut serialisoida (”unserializable types”).

**[tausta]** Build julkaistiin tilapäisesti `NAK`-haarassa, koska WASM-haaran koontiasetukset olivat lakanneet toimimasta.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

Luettelossa siirrytään suoraan WASM.12:een.

**Kehittäjän ilmoitus**

Portaaleille lisättiin tapahtumat `OnPortalCreated(Portal portal)` ja `OnPortalDestroyed(Portal portal)`, ja tyypit `CustomRenderTexture`, `Texture2DArray` ja `Texture3D` saivat sidonnat.

WasmBehaviour-komponenttien alustus, deserialisointi ja metodikutsut uudistettiin niin, että ne **toimivat moduulin puolella ilman reflektiota**. Ota reflektio tarvittaessa käyttöön projektikuvaajan uudella `Enable Reflection` -asetuksella.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

WASM-haaran koontitunnus oli **20599241**.

**Kehittäjän ilmoitus**

Tyypit `List<Object>` ja `List<WasmBehaviour>` serialisoituvat nyt oikein.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

WASM-haara käytti uudelleen koontitunnusta **20599241**.

**Kehittäjän ilmoitus**

**Käyttöoikeusjärjestelmä otettiin käyttöön.** Osa aiemmista toiminnoista, kuten `Instantiate` propeissa ja avatareissa, estettiin tarkoituksella. Useimmat toimintahäiriöt johtuivat kuitenkin siitä, etteivät oletuskäyttöoikeudet vielä sopineet kaikille sidonnoille.

Kun sidonta heittää poikkeuksen, se välitetään vierasmoduuliin ja heitetään siellä, joten virtuaalikone ei enää pysähdy. Aiemmin puuttunut tuki tietuerakenteiden serialisoinnille lisättiin, ja attribuutin `[SerializeField]` toiminta korjattiin.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Kehittäjän ilmoitus**

`sbyte`-arvot serialisoituvat nyt oikein. Vain Unity-editorissa käytettävät attribuutit (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) jäävät oletuksena kootun WASM-moduulin ulkopuolelle. Sisällytä ne tarvittaessa esikääntäjän määrittelyllä `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

WASM-haaran koontitunnus oli **20913710**.

**Kehittäjän ilmoitus**

`WasmBehaviour`-komponentteja voi nyt käsitellä metodeilla `Instantiate`, `AddComponent` ja `GetComponent`. Korjauksen jälkeen `GetComponent` palauttaa objektin, jonka todellinen tyyppi vastaa haetun komponentin tyyppiä.

**Uusi `CVRInput`-rajapinta.** WASM sai oman syötemoduulin, jolla maailmaskriptit ja paikallisen pelaajan avatarin skriptit voivat asettaa syötteitä. `FileStorage` luo nyt tarvitsemansa kansiot.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

WASM-haaran koontitunnus oli **20940079**.

**Kehittäjän ilmoitus**

VR-syötteet toimivat nyt WASM:n syötemoduulissa, ja samalla korjattiin virhe, jonka vuoksi `FileStorage` saattoi palauttaa tiedoston, jonka osoitin oli null.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

WASM-haaran koontitunnus oli **21097861**.

**Kehittäjän ilmoitus**

Laskentavarjostimien tarvitsemat `GraphicsBuffer`-sidonnat korjattiin, ja tyypit `GeometryUtility` ja `CVRCamera` saivat omat sidontansa. Avataria, propia ja maailmaa varten lisättiin sisältökontekstin ilmaisevat esikääntäjän määrittelyt (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Kehittäjän ilmoitus**

CCK:n mukana toimitetun `Newtonsoft.Json`-kokoonpanon ristiriidat muiden `Newtonsoft.Json`-kokoonpanojen kanssa korjattiin.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Kehittäjän ilmoitus**

Sisällön lähetys toimii jälleen Unity 2022:n eri versioissa.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Kehittäjän ilmoitus**

WASM-moduuliin lisättiin `Unity.Mathematics`. Samalla korjattiin virhe, joka esti moduulin toiminnan, kun serialisoitavan tyypin määrittely oli jaettu useaan osaan. Useat ajonaikaiset toiminnot toimivat nyt ilman reflektiota.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Kehittäjän ilmoitus**

Käyttäytymiskomponentit toimivat nyt myös silloin, kun ne perivät kantaluokan `WasmBehaviour` toisen luokan kautta. Ilman reflektiota toimiva toteutus ulotettiin myös metodiin `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Kehittäjän ilmoitus**

Pelitapahtumat toimivat jälleen.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Kehittäjän ilmoitus**

Kaikki `WasmBehaviour`-komponentin tapahtumat toimivat jälleen.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Kehittäjän ilmoitus**

Serialisointi uudistettiin, ja mahdolliset regressiot voidaan nyt havaita testikehikolla. `WasmBehaviour`-komponenttien `UnityEvent`-tapahtumat voi serialisoida **vain omassa koodissa**. Tuki on tarkoitettu vetämällä ja pudottamalla lisättäviin prefabeihin, joiden tapahtumat voi kytkeä ilman WASM-osaamista. Korjaus ulotettiin myös niihin `GetComponent`-metodeihin, jotka vielä edellyttivät reflektiota.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

WASM-haaran koontitunnus oli **22346714**.

**Kehittäjän ilmoitus**

`ISerializableCallbackReceiver`-rajapintaan lisättiin tapahtumat OnBeforeSerialize ja OnAfterDeserialize.

**Uusi `WorldPermissions`-rajapinta.** Rajapinnasta voi tarkistaa voimassa olevat käyttöoikeudet ja pyytää niihin muutoksia kerran istunnossa. WasmBehaviour-komponentti sai tapahtuman `OnWorldPermissionsChanged`. **`UserId` ja `Username` edellyttävät User Identity -käyttöoikeutta**, ja tiedostotallennus edellyttää oikeuksia File Storage, Read Raw Files ja File Storage Limit. Maailman tiedostotallennustilan uudeksi poluksi tuli `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Avaa uusi käyttöoikeusnäkymä valitsemalla World Details -valikosta Permissions. Maailma voi pyytää käyttöoikeuksia kerran istunnossa kutsulla `WorldPermissions.RequestPermissions(...)`.

Verkkopelaajat tunnistetaan nyt DarkRiftin asiakastunnisteella, kun aiemmin käytössä oli pelaajan GUID-tunnisteen tiiviste. WASM:n käyttöoikeuksien hallinnassa kahvojen käsittely uudistettiin. **Virtuaalikoneen suoritusta rajoitetaan nyt Wasmtimen epookkikeskeytyksellä**, joka parantaa suorituskykyä aiempaan polttoaineeseen perustuvaan rajoitukseen verrattuna. Serialisoinnin toteutusta yksinkertaistettiin ja siitä poistettiin selittämättömät lukuvakiot.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

`feature_wasm`-haaran koontitunnus oli **22724834**.

**Kehittäjän ilmoitus**

Maailmaskriptit saivat käyttöönsä kolme uutta **Prop**-rajapinnan metodia, `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` ja `ResetCollisionExcludeLayers()`. Metodit toteutettiin myös avatareille, mutta niiden sidonnat eivät vielä toimineet oikein.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

`feature_wasm`-haaran koontitunnus oli **22727107**.

**Kehittäjän ilmoitus**

Uusi **`WasmUtils`-rajapinta** sisältää seuraavat metodit.

| Allekirjoitus |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Kun sidonta heittää poikkeuksen, Unity kirjaa lokiin sidontaluokan. Siksi jokaista vierasmoduulin kutsua ei tarvitse suojata try/catch-rakenteella.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

`feature_wasm`-haaran koontitunnus oli **22791065**.

**Kehittäjän ilmoitus**

**LocalPlayer** sai seuraavat uudet jäsenet, joita voi käyttää vain maailmoissa.

| Jäsen | Huomautukset |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Kutsuu metodia `Physics.IgnoreCollision` kaikille pelaajan törmäyttimille. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Paikallisen pelaajan pää piilotetaan, kun argumenttina annetun kameran `OnPreCull` laukeaa. |
| `Respawn()` | Ei huomautuksia. |

Myös uusi **WorldSettings**-rajapinta on käytettävissä vain maailmoissa. Sen metodeilla `SetPropVisibility(bool)` ja `SetPlayerVisibility(bool)` on sama vaikutus kuin metodeilla `CVRWorld.SetPlayerPropVisibility` ja `SetPlayerRemotePlayerVisibility`. `CanUseFileStorage` ja `RequestUseFileStorage` olivat käyttämättömiä metoditynkiä, joten ne poistettiin `FileStorage`-rajapinnasta.

**[varmistettu]** Nykyisessä CCK:n `FileStorage`-sovitteessa ei ole apumetodeja `CanUseFileStorage` ja `RequestUseFileStorage`. Pyydä käyttöoikeutta kutsulla `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` ja käytä tiedostotallennusta vain, jos `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` sallii sen tapahtumassa `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

`feature_wasm`-haaran koontitunnus oli **22792582**.

**Kehittäjän ilmoitus**

| Rajapinta | Jäsen | Huomautukset |
| --- | --- | --- |
| **LocalPlayer** (vain maailmoissa) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Tehokkaampi ja ennakoitavampi kuin peräkkäiset `SetPosition`- ja `SetRotation`-kutsut. Aseta `updateGround = true`, jos haluat laskea uudelleen pelaajan kosketuksen maahan tai kiinnityksen alustaan. |
| **LocalPlayer** (vain maailmoissa) | `SignalDiscontinuity()` | Kutsu pelaajan siirtämisen jälkeen. Avatarin dynamiikka ja muille pelaajille näkyvän liikkeen interpolointi ohittavat siirtymän välivaiheet. Pelaaja näkyy heti uudessa paikassa sekä itselleen että muille. |
| **Networking** | `long GetServerStartTime()` | Palvelimen käynnistyshetki Unix-aikaleimana (ms). |
| **Networking** | `long GetServerUptime()` | Palvelimen käynnissäoloaika (ms). |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

`feature_wasm`-haaran koontitunnus oli **22810120**.

> *”Tässä buildissa on useita yhteensopivuutta rikkovia muutoksia nykyisiin rajapintoihin. Kuten aiemmin kerroimme, suunnittelu ja kehitys ovat vielä alkuvaiheessa, joten tällaisia muutoksia tulee melko usein. Kun rajapinta muuttuu, koodia on yleensä muokattava hieman ja se on käännettävä uudelleen.”*

**Yhteensopivuutta rikkova muutos ominaisuuksien lukemiseen.** Tiimin mukaan ominaisuudet korvattiin `Get*()`-metodeilla, jotta tietojen muuntamisesta rajapinnan yli aiheutuva kustannus käy ilmi kutsusta. Käytäntö koskee vain CVR:n omia rajapintoja. Tiimi harkitsee lisäksi `Api`-päätettä kaikille CVR-rajapinnoille (esimerkiksi `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`), jotta rajapintojen nimet erottuisivat tyypin `UnityEngine.Avatar` ja komponentin `CVRAvatar` nimistä.

**Prop-rajapinnan muutokset**

| Vanha | Uusi |
| --- | --- |
| Ominaisuus `Spawner` | `GetSpawner()` |
| Ominaisuus `RootObject` | `GetRootObject()` |
| Ominaisuus `RootTransform` | `GetRootTransform()` |
| Ominaisuus `Name` | `GetName()` |
| Ominaisuus `ContentId` | `GetContentId()` |

**Player-rajapinnan muutokset**

| Vanha | Uusi |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar-rajapinnan muutokset**

| Vanha | Uusi |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** sai lisäksi metodit `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` ja `ResetCollisionExcludeLayers()`.

`CVR.Avatar`-rajapinta sidontoineen on nyt käytössä, esimerkiksi kutsussa `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Käyttöoikeuksien hallinnan kahvauudistuksessa rikkoutuneet elinkaaritarkistukset korjattiin. **`Username` ei enää edellytä maailman User Identity -käyttöoikeutta.** `GetUsername()` toimii ilman oikeutta `AccessUserIdentity`, jota `GetUserId()` edelleen edellyttää. Avatar-, Prop- ja Player-sidonnat liitettiin rajapinnan yli välittyvien poikkeusten käsittelyyn, ja Unity kirjaa sidonnan poikkeuksen yhteydessä nyt myös sidontaluokan.
