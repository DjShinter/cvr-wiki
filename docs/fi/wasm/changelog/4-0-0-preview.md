---
title: Version 4.0.0 esiversiot
description: CCK:n WASM-koontiversiot versiosta 4.0.0 Preview.11.WASM.1 versioon Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Tällä sivulla ovat suljetun testauksen esiversiot ensimmäisestä WASM-julkaisusta viimeiseen `Preview.27`-koontiversioon. Uusimmat merkinnät ovat lopussa.

## 4.0.0-Preview.11.WASM.1

Ensimmäinen WASM-testiryhmälle jaettu koontiversio.

**Kehittäjän ilmoitus:**

Lisättiin `CVRDataStore`-komponentti. Sille ei ole sidontoja, ja se on tarkoitettu vain modaajille. Komponentti `CVRParameterStream` sai jäsenen `TimeSinceAFK` ja `CVRInteractable` jäsenen `DisplayGroupDetailPage`. Koontipaneeliin lisättiin panoraaman esikatselu, ja portaaleille otettavien kuvien tallennus uudistettiin syvyystietoa sisältäviä panoraamoja varten. Maailmojen VRAM-käyttöä ei tarkisteta.

Korjattiin `CVRInteractable`-komponentin ristiriitaisten verkkotunnisteiden automaattinen korjaus. Lähetykseen tehtiin muutoksia. Palvelin ilmoittaa nyt kunkin tiedoston tilan, ja uusi lähetysrajapinta tukee muuttujien päivityksiä ja osittaisia lähetyksiä. Testitila uudistettiin niin, että sisältö käsitellään ennen elinkaaritapahtumia. Korjattiin LTCGI-sovittimen virhe uusimmassa LTCGI-versiossa.

**WASM:**

Korjattiin testaus Play Modessa. `CVRInteractable` voi kutsua WASM-metodeja. Kutsu `WasmBehaviour`-komponenttisi metodia `TriggerScriptEvent` ja anna argumentiksi kutsuttavan metodin nimi. Kutsuttavalla metodilla on oltava attribuutti `[ExternallyVisible]`. WASM-moduuli ladataan ja puretaan automaattisesti kansioon `%APPDATA%` (myöhemmissä versioissa kansioon `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[varmistettu]** Mukana on Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) sekä natiivikirjastot Windowsille, Linuxille, macOS-x64:lle ja macOS-arm64:lle.

## 4.0.0-Preview.11-WASM.2

**Kehittäjän ilmoitus:**

Korjattiin virhe, jossa alkuperäisten skenejen purkaminen esti maailmojen testaamisen paikallisesti ja Play Modessa. **WASM:** `MenuItem` luo `WasmBehaviour`-komponentin perusmallista.

## 4.0.0-Preview.11-WASM.3

**Kehittäjän ilmoitus:**

**WASM:** Moduuli päivitettiin, jotta Interactable toimii WASM:n kanssa.

## 4.0.0-Preview.11-WASM.4

Haara WASM, koontitunnus **20022802**.

**Kehittäjän ilmoitus:**

`EnvConfig` ajetaan myöhemmin, jotta kohdealustan vaihtaminen editorin käynnistyessä ei kaada editoria. **WASM:** Mahdollinen korjaus virheeseen, jossa maailman koonti ei alustanut WASM:ia oikein paikallisessa testauksessa tai tavallisessa lähetyksessä.

**[varmistettu]** `WasmScriptingBridge` alustetaan jälleen. Myöhempi tapahtumakoodi viittaa siihen.

## 4.0.0-Preview.11-WASM.5

Haara WASM, koontitunnus **20023329**.

**Kehittäjän ilmoitus:**

Tapahtumat `OnBecameVisible` ja `OnBecameInvisible` kytkettiin käyttöön. Lisättiin `LocalPlayer.GetPosition()` ja `GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**Kehittäjän ilmoitus:**

Korjattiin maailman koonti, joka vioitti kohdeskenen valokarttatietoja. **WASM:** Lisättiin projektikuvaajakomponentti. Linux saattaa toimia, mutta sitä ei testattu.

## 4.0.0-Preview.12-WASM.8

Versio 7 ohitetaan, sillä arkiston mukaan sitä ei julkaistu julkisesti.

**Kehittäjän ilmoitus:**

**WASM:** Korjattiin `CCKWasmProjectDescriptor`. Lisää se sisältöjuureen, kun haluat ottaa virheenkorjauksen käyttöön, sisällyttää tietyt skriptit aina koontiin, asettaa projektin esikääntäjän määrittelyjä tai käyttää ulkoista projektikansiota. Linux-tukea korjattiin lisää. Lisättiin asetus "Verbose Wasm Build".

## 4.0.0-Preview.12-WASM.9

**Kehittäjän ilmoitus:**

**WASM:** Sidonnat luotiin uudelleen korjatulla `WasmBinder`-työkalulla. Moduuliversio päivitettiin.

## 4.0.0-Preview.12-WASM.10

Haara NAK (väliaikainen), koontitunnus **20249206**.

**Kehittäjän ilmoitus:**

Lisättiin `LocalPlayer.Get/SetVelocity` sekä `LocalPlayer.Get/Set`-ominaisuudet sijainnille, kierrolle ja nopeudelle.

Serialisoijan lähdekoodigeneraattoria korjattiin. Nimiavaruuksiin sijoitetut `WasmBehaviour`-komponentit toimivat nyt, ja serialisoija käsittelee instanssien automaattiset ominaisuudet oikein. Korjattiin myös AssetBundle-koonnin virhe, jonka aiheuttivat luodun varjoluokan serialisoimattomat tyypit ("unserializable types").

**[tausta]** Koontiversio julkaistiin tilapäisesti `NAK`-haarassa, koska WASM-haaran koontiasetukset olivat lakanneet toimimasta.

## 4.0.0-Preview.12-WASM.12

Versio 11 ohitetaan.

**Kehittäjän ilmoitus:**

Lisättiin tapahtumat `OnPortalCreated(Portal portal)` ja `OnPortalDestroyed(Portal portal)`. Lisättiin sidonnat tyypeille `CustomRenderTexture`, `Texture2DArray` ja `Texture3D`.

WasmBehaviour-komponenttien alustus, deserialisointi ja metodikutsut uudistettiin. Moduulin puolella **ei enää tarvita reflektiota** näihin toimintoihin. Projektikuvaajaan lisättiin `Enable Reflection`, jolla voit ottaa reflektion käyttöön tarvittaessa.

## 4.0.0-Preview.12-WASM.13

Haara WASM, koontitunnus **20599241**.

**Kehittäjän ilmoitus:**

Korjattiin tyyppien `List<Object>` ja `List<WasmBehaviour>` serialisointi.

## 4.0.0-Preview.12-WASM.14

Haara WASM, koontitunnus **20599241** (sama tunnus kuin aiemmin).

**Kehittäjän ilmoitus:**

**Käyttöoikeusjärjestelmä otettiin käyttöön.** Osa aiemmasta toiminnasta estettiin tarkoituksella (esimerkiksi `Instantiate` esineissä ja avatareissa). Suurin osa rikkoutuneista toiminnoista johtui kuitenkin siitä, etteivät oletuskäyttöoikeudet vielä sopineet kaikille sidonnoille.

Sidontojen aiheuttamat poikkeukset eivät enää pysäytä virtuaalikonetta. Ne välitetään vierasmoduuliin, jossa ne heitetään. Aiemmin puuttunut tietuerakenteiden serialisointi lisättiin. Attribuutin `[SerializeField]` toiminta korjattiin.

## 4.0.0-Preview.12-WASM.15

**Kehittäjän ilmoitus:**

Korjattiin tyypin `sbyte` serialisointi. Vain Unity-editorissa käytettäviä attribuutteja (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) ei enää oletuksena sisällytetä koottuun WASM-moduuliin. Saat ne mukaan esikääntäjän määrittelyllä `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Haara WASM, koontitunnus **20913710**.

**Kehittäjän ilmoitus:**

Lisättiin `WasmBehaviour`-komponenttien käsittely metodeihin `Instantiate`, `AddComponent` ja `GetComponent`. Korjattiin `GetComponent` palauttamaan objekti, jonka todellinen tyyppi vastaa haettua komponenttia.

**Lisättiin `CVRInput`-rajapinta.** WASM:illa on oma syötemoduuli. Maailmojen ja oman avatarin skriptit voivat asettaa syötteitä. Korjattiin `FileStorage` luomaan tarvitsemansa kansiot.

## 4.0.0-Preview.13-WASM.17

Haara WASM, koontitunnus **20940079**.

**Kehittäjän ilmoitus:**

Korjattiin VR-syötteet toimimaan WASM:n syötemoduulin kanssa. Korjattiin virhe, jossa `FileStorage` palautti tiedoston, jonka osoitin oli null.

## 4.0.0-Preview.13-WASM.18

Haara WASM, koontitunnus **21097861**.

**Kehittäjän ilmoitus:**

Korjattiin laskentavarjostimien tarvitsemat `GraphicsBuffer`-sidonnat. Lisättiin `GeometryUtility`- ja `CVRCamera`-sidonnat. Avatarin, esineen ja maailman konteksteille lisättiin esikääntäjän määrittelyt (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Kehittäjän ilmoitus:**

Korjattiin CCK:n mukana tulevan `Newtonsoft.Json`-kokoonpanon ristiriita muiden `Newtonsoft.Json`-kokoonpanojen kanssa.

## 4.0.0-Preview.16-WASM.18.1

**Kehittäjän ilmoitus:**

Korjattiin sisällön lähettäminen Unity 2022:n versioissa.

## 4.0.0-Preview.16-WASM.19

**Kehittäjän ilmoitus:**

`Unity.Mathematics` lisättiin WASM-moduuliin. Korjattiin virhe, jossa useaan osittaiseen määrittelyyn jaettu serialisoitava tyyppi rikkoi moduulin. Reflektiota ei enää tarvitse ottaa käyttöön useita ajonaikaisia toimintoja varten.

## 4.0.0-Preview.16-WASM.20

**Kehittäjän ilmoitus:**

Korjattiin myös epäsuorasti `WasmBehaviour`-luokasta periytyvät käyttäytymiskomponentit toimimaan. Metodiin `Object.Instantiate` lisättiin puuttuneet korjaukset, jotta se toimii ilman reflektiota.

## 4.0.0-Preview.16-WASM.20.1

**Kehittäjän ilmoitus:**

Korjattiin pelitapahtumien toiminta.

## 4.0.0-Preview.16-WASM.20.2

**Kehittäjän ilmoitus:**

Korjattiin kaikkien `WasmBehaviour`-tapahtumien toiminta.

## 4.0.0-Preview.16-WASM.21

**Kehittäjän ilmoitus:**

Serialisointi uudistettiin, ja testikehikko auttaa havaitsemaan, jos toiminta rikkoutuu myöhemmin. `WasmBehaviour`-komponentteihin lisättiin `UnityEvent`-serialisointi, jota voi käyttää **vain omassa koodissa**. Se on tarkoitettu vetämällä lisättäviin prefabeihin, joiden tapahtumat voi kytkeä ilman WASM-osaamista. Korjattiin myös ne `GetComponent`-metodit, jotka eivät vielä toimineet ilman reflektiota.

## 4.0.0-Preview.22-WASM.22

Haara WASM, koontitunnus **22346714**.

**Kehittäjän ilmoitus:**

Lisättiin `ISerializableCallbackReceiver`-tapahtumat (OnBeforeSerialize / OnAfterDeserialize).

**Lisättiin `WorldPermissions`-rajapinta.** Voit tarkistaa nykyiset käyttöoikeudet ja pyytää niihin muutoksia kerran istunnossa. WasmBehaviour-komponenttiin lisättiin tapahtuma `OnWorldPermissionsChanged`. **`UserId` ja `Username` edellyttävät User Identity -käyttöoikeutta.** File Storage edellyttää käyttöoikeuksia File Storage, Read Raw Files ja File Storage Limit. Maailman tiedostotallennustilan poluksi tuli `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Maailman käyttöoikeuksille lisättiin oma näkymä. Löydät sen valitsemalla World Details -valikosta Permissions. Maailma voi pyytää oikeuksia kerran istunnossa kutsulla `WorldPermissions.RequestPermissions(...)`.

Pelaajat tunnistetaan verkossa nyt DarkRift-asiakastunnisteen perusteella. Aiemmin tunnisteena käytettiin pelaajan GUID-tunnisteen tiivistettä. WASM:n käyttöoikeuksien hallinnan kahvojen käsittely uudistettiin. **Virtuaalikoneen suorituksen rajoitus vaihdettiin Wasmtimen polttoaineesta epookkikeskeytykseen**, mikä parantaa suorituskykyä. Serialisoinnin rakenneuudistus yksinkertaistaa toteutusta ja poistaa selittämättömiä lukuvakioita.

## 4.0.0-Preview.27-WASM.23

Haara `feature_wasm`, koontitunnus **22724834**.

**Kehittäjän ilmoitus:**

Maailmoille avattiin kolme uutta **Prop**-rajapinnan metodia: `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` ja `ResetCollisionExcludeLayers()`. Ne toteutettiin myös avatareille, mutta sidonnat eivät vielä toimineet oikein.

## 4.0.0-Preview.27-WASM.24

Haara `feature_wasm`, koontitunnus **22727107**.

**Kehittäjän ilmoitus:**

Lisättiin **`WasmUtils`-rajapinta**:

| Allekirjoitus |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Kun sidonta heittää poikkeuksen, Unityn lokissa näkyy sidontaluokka. Jokaista vierasmoduulin kutsua ei siksi tarvitse ympäröidä try/catch-rakenteella.

## 4.0.0-Preview.27-WASM.25

Haara `feature_wasm`, koontitunnus **22791065**.

**Kehittäjän ilmoitus:**

Rajapintaan **LocalPlayer** lisättiin seuraavat jäsenet (käytettävissä vain maailmoissa):

| Jäsen | Huomautukset |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Kutsuu metodia `Physics.IgnoreCollision` kaikille pelaajan törmäyttimille. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Paikallisen pelaajan pää piilotetaan, kun argumenttina annetun kameran `OnPreCull` laukeaa. |
| `Respawn()` | Ei huomautuksia. |

Uusi **WorldSettings**-rajapinta on käytettävissä vain maailmoissa. Se lisää metodit `SetPropVisibility(bool)` ja `SetPlayerVisibility(bool)`, jotka vastaavat metodeja `CVRWorld.SetPlayerPropVisibility` ja `SetPlayerRemotePlayerVisibility`. Käyttämättömät tyngät `CanUseFileStorage` ja `RequestUseFileStorage` poistettiin rajapinnasta `FileStorage`.

**[varmistettu]** Nykyisessä CCK:n `FileStorage`-sovitteessa ei ole apumetodeja `CanUseFileStorage` ja `RequestUseFileStorage`. Kutsu `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` ja tarkista arvo `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` tapahtumassa `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26

Haara `feature_wasm`, koontitunnus **22792582**.

**Kehittäjän ilmoitus:**

| Rajapinta | Jäsen | Huomautukset |
| --- | --- | --- |
| **LocalPlayer** (vain maailmoissa) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Tehokkaampi ja ennakoitavampi kuin peräkkäiset `SetPosition`- ja `SetRotation`-kutsut. Aseta `updateGround = true`, jos haluat laskea uudelleen pelaajan kosketuksen maahan tai kiinnityksen alustaan. |
| **LocalPlayer** (vain maailmoissa) | `SignalDiscontinuity()` | Kutsu pelaajan siirtämisen jälkeen. Avatarin dynamiikka ja muille pelaajille näkyvän liikkeen interpolointi ohittavat siirtymän välivaiheet. Pelaaja näkyy heti uudessa paikassa sekä itselleen että muille. |
| **Networking** | `long GetServerStartTime()` | Palvelimen käynnistyshetki Unix-aikaleimana (ms). |
| **Networking** | `long GetServerUptime()` | Palvelimen käynnissäoloaika (ms). |

## 4.0.0-Preview.27-WASM.27

Haara `feature_wasm`, koontitunnus **22810120**.

> *"Tässä koontiversiossa on useita rajapintamuutoksia, jotka rikkovat yhteensopivuuden. Kuten aiemmin kerroimme, olemme vielä suunnittelun ja kehityksen alkuvaiheessa. Tällaisia muutoksia tulee siksi melko usein. Kun rajapinta muuttuu, koodia täytyy yleensä muokata ja se täytyy kääntää uudelleen."*

**Yhteensopivuutta rikkova muutos. Ominaisuudet vaihtuivat `Get*()`-metodeiksi.** Tiimin mukaan muutos tekee rajapinnan yli tapahtuvan tietojen muuntamisen kustannuksen näkyväksi. Käytäntö koskee CVR:n tarjoamia rajapintoja. UnityEnginen ja kirjastojen rajapinnat säilyvät ennallaan. Keskustelussa on lisäksi ehdotus lisätä kaikkien CVR-rajapintojen loppuun `Api` (esimerkiksi `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`). Näin nimet eivät menisi sekaisin tyypin `UnityEngine.Avatar` tai komponentin `CVRAvatar` kanssa.

**Prop-rajapinnan uudistus:**

| Vanha | Uusi |
| --- | --- |
| Ominaisuus `Spawner` | `GetSpawner()` |
| Ominaisuus `RootObject` | `GetRootObject()` |
| Ominaisuus `RootTransform` | `GetRootTransform()` |
| Ominaisuus `Name` | `GetName()` |
| Ominaisuus `ContentId` | `GetContentId()` |

**Player-rajapinnan uudistus:**

| Vanha | Uusi |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar-rajapinnan uudistus:**

| Vanha | Uusi |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Rajapintaan **Avatar** lisättiin myös metodit `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` ja `ResetCollisionExcludeLayers()`.

Muut muutokset koskivat sidontoja ja käyttöoikeuksia. `CVR.Avatar`-rajapinta ja sen sidonnat kytkettiin käyttöön (esimerkiksi `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Käyttöoikeuksien hallinnan kahvojen uudistuksessa rikkoutuneet elinkaaritarkistukset korjattiin. **`Username` ei enää vaadi maailman User Identity -käyttöoikeutta.** `GetUsername()` toimii ilman oikeutta `AccessUserIdentity`, jota `GetUserId()` edelleen vaatii. Avatar-, Prop- ja Player-sidonnat otettiin mukaan rajapinnan yli kulkevien poikkeusten käsittelyyn. Sidontapoikkeusten virheloki näyttää nyt sidontaluokan.
