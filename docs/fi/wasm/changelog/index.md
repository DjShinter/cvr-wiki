---
title: WASM CCK:n muutosloki
description: CVR:n WASM CCK:n koko historia ensimmäisestä testiesiversiosta versioon 4.0.3-Preview.2-WASM julkaistujen pakettien perusteella tarkistettuna.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Tälle sivulle on koottu kaikki suljetulla testihaaralla julkaistut CVR:n WASM CCK:n buildit sarjoista `Preview.N-WASM.M` ja `Release-WASM.M` sarjoihin `4.0.2 Preview.N` ja `4.0.3` saakka (uusin on `4.0.3-Preview.2-WASM`). Versiossa 4.0.2 Preview.3 sidontaluokka kirjoitettiin uudelleen, minkä vuoksi aiemmin koottu sisältö lakkaa toimimasta. Lue kyseisen version muutokset ennen päivitystä.

Jokaisen buildin kohdalla on kehittäjien julkaisema muutosloki ja mahdollinen Steamin koontitunnus. Steamin haara-avaimet on poistettu, mutta haarojen nimet ja koontitunnukset ovat mukana. Merkinnät **[varmistettu]** ja **[ei ilmoitettu]** osoittavat havainnot, jotka perustuvat pakettien sisällön ja kehittäjien keskustelukanavalle lähettämien ilmoitusten vertailuun.

## Versiot [#versions]

| Sivu | Koontiversiot |
| --- | --- |
| [Version 4.0.3 buildit](./4-0-3.md) | 4.0.3-Preview.2-WASM (uusin) |
| [Version 4.0.2 buildit](./4-0-2.md) | Preview.1:stä Preview.3-Wasm.44:ään |
| [Version 4.0.1 buildit](./4-0-1.md) | Release-WASM.35:stä Release-WASM.38:aan |
| [Version 4.0.0 julkaisuversiot](./4-0-0-release.md) | Release-WASM.28:sta Release-WASM.34:ään |
| [Version 4.0.0 esiversiot](./4-0-0-preview.md) | Preview.11.WASM.1:stä Preview.27-WASM.27:ään |

## Keskeiset muutokset [#at-a-glance]

| Versio | Koontitunnus | Muutos |
| --- | --- | --- |
| Preview.11.WASM.1 | Puuttuu | Ensimmäinen julkaisu. WASM-moduuli latautuu automaattisesti, ja WASM-metodia voi kutsua attribuutin `[ExternallyVisible]` avulla. |
| Preview.11-WASM.2 | Puuttuu | Korjauksia paikalliseen testaukseen ja Play Mode -testaukseen. Valikkokomento WasmBehaviour-komponentin luontiin. |
| Preview.11-WASM.3 | Puuttuu | Metodikutsut Interactable-komponentin ja WASM:n välillä toimivat nyt kumpaankin suuntaan. |
| Preview.11-WASM.4 | 20022802 | Kehityshaaran develop muutokset otettiin mukaan ja `WasmScriptingBridge`-alustus korjattiin. |
| Preview.11-WASM.5 | 20023329 | Tapahtumat `OnBecameVisible/Invisible` kytkettiin käyttöön. LocalPlayer sai metodit `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | Puuttuu | Maailmojen koonti ei enää vioita valokarttadataa. Lisättiin projektikuvaaja ja mahdollinen Linux-tuki. |
| Preview.12-WASM.8 | Puuttuu | `CCKWasmProjectDescriptor`-komponentti tuli mukaan. Valinta WASM-koonnin yksityiskohtaiselle lokille. |
| Preview.12-WASM.9 | Puuttuu | Sidontaluokan kytkennät luotiin uudelleen. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayerin `Get/Set`-ominaisuudet. Lähdekoodigeneraattorin korjauksia. |
| Preview.12-WASM.12 | Puuttuu | Portaalitapahtumat sekä sidonnat tyypeille `CustomRenderTexture`, `Texture2DArray` ja `Texture3D`. WasmBehaviourin alustus ilman reflektiota. |
| Preview.12-WASM.13 | 20599241 | Tyyppien `List<Object>` ja `List<WasmBehaviour>` serialisointi korjattiin. |
| Preview.12-WASM.14 | 20599241 | **Uusi käyttöoikeusjärjestelmä.** Sidontojen poikkeukset välitetään virtuaalikoneeseen. Tietuerakenteiden serialisointi. |
| Preview.12-WASM.15 | Puuttuu | WASM-moduuliin sisällytetään editorin attribuutit vain, jos esikääntäjän määrittely `UNITY_EDITOR_ATTRIBUTES` on käytössä. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` toimii metodien `Instantiate`, `AddComponent` ja `GetComponent` kanssa. CVR:n syöterajapinta. FileStorage luo tallennuskansion. |
| Preview.13-WASM.17 | 20940079 | VR-syötteiden ja FileStoragen nullptr-tiedoston korjaukset. |
| Preview.13-WASM.18 | 21097861 | Sidonnat tyypeille `GraphicsBuffer`, `GeometryUtility` ja `CVRCamera`. Skriptausmäärittelyt sisältökontekstin perusteella. |
| Preview.13-WASM.18.1 | Puuttuu | Newtonsoft.Json-kokoonpanon ristiriita korjattiin. |
| Preview.16-WASM.18.1 | Puuttuu | Sisällön lähetys korjattiin Unity 2022:n versioissa. |
| Preview.16-WASM.19 | Puuttuu | Lisättiin `Unity.Mathematics`. Useaan osaan jaettujen tyyppien serialisointi. Käyttäytymiskomponentit toimivat ilman reflektiota. |
| Preview.16-WASM.20 | Puuttuu | Korjattiin WasmBehaviourin perintäketjut ja metodin `Object.Instantiate` toiminta ilman reflektiota. |
| Preview.16-WASM.20.1 | Puuttuu | Pelitapahtumien korjaus. |
| Preview.16-WASM.20.2 | Puuttuu | Kaikkien WasmBehaviour-tapahtumien korjaus. |
| Preview.16-WASM.21 | Puuttuu | Serialisointi uudistettiin ja lisättiin testikehys. WasmBehaviour-komponenttien UnityEvent-tapahtumien serialisointi. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions`-rajapinta.** Username ja UserId edellyttävät User-Identity-käyttöoikeutta. Kahvojen hallinta uudistettiin. Polttoainebudjetin tilalle tuli epookkikeskeytys. |
| Preview.27-WASM.23 | 22724834 | Rajapinnat propien törmäyksistä poissuljettavien tasojen määrittämiseen. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils`-rajapinta kontekstin kyselyyn. Sidontojen poikkeusten kirjaus Unityn lokiin. |
| Preview.27-WASM.25 | 22791065 | LocalPlayerin metodit `IgnoreCollision`, `SetHeadHiddenCamera` ja `Respawn`. WorldSettings-rajapinta. Käyttämättömät FileStoragen käyttöoikeustyngät poistettiin. |
| Preview.27-WASM.26 | 22792582 | LocalPlayerin metodit `SetPositionAndRotation` ja `SignalDiscontinuity`. Networking sai palvelinajan käsittelyyn liittyviä metodeja. |
| Preview.27-WASM.27 | 22810120 | **Yhteensopivuutta rikkova muutos.** CVR:n rajapintojen ominaisuudet muuttuivat `Get*()`-metodeiksi. `CVR.Avatar`-sidonnat tulivat käyttöön. Username ei enää edellytä User-Identity-käyttöoikeutta. |
| Release-WASM.28 | Puuttuu | **Ensimmäinen Release-merkinnällä julkaistu WASM CCK.** Kaikki poikkeukset kääritään `ScriptException`-poikkeukseen, joka sisältää lähdetiedoston ja rivinumeron, virheen aiheuttaneen rivin esikatselun ja kutsupinon tiedot kehyksittäin. Ajoympäristön moduuli päivitettiin versiosta 0.0.65 versioon 0.0.66. |
| Release-WASM.29 | Puuttuu | Korjattiin poikkeusten käsittelyn ongelma projekteissa, joissa on runsaasti koodia. Ajoympäristön moduuli versiosta 0.0.66 versioon 0.0.67. |
| Release-WASM.30 | Puuttuu | Korjattiin Unityn matematiikkatyyppien toiminta. Ajoympäristön moduuli versiosta 0.0.67 versioon 0.0.68. |
| Release-WASM.31 | 23402374 | **Ensimmäinen rajapintamuutos version .28 jälkeen.** Sidonnat tyypeille `JointSpring`, `WheelCollider`, `WheelFrictionCurve` ja `WheelHit` sekä attribuutille `RequireComponent`. Kohteena olevan Behaviour-komponentin ominaisuuksien Unity-tapahtumien uudelleenkytkentä uudistettiin. Ajoympäristön moduuli versiosta 0.0.68 versioon 0.0.71. |
| Release-WASM.32 | Puuttuu | **CCK:n perusversio vaihtui versiosta 4.0.0 versioon 4.0.1.** Serialisointi uudistettiin. Unityn näennäinen null-arvo käsitellään oikein, ja viitteillä on nyt `.Value`-kääre. Uusi esiversioiden tiedostonimien generaattori (`PreviewNumber`). Komponentin `CVRLineRendererHelper` valikkonimi attribuutissa `[AddComponentMenu]` korjattiin. Ajoympäristön moduuli versiosta 0.0.71 versioon 0.0.72. |
| Release-WASM.33 | Puuttuu | **Pikakorjaus.** Null-arvon kohdalla serialisoinnin `return` vaihtui lauseeseen `continue`, sillä lista katkesi aiemmin null-arvoisen alkion kohdalla ja tallennusdata vioittui ilman virheilmoitusta. Koontikäsittelijä serialisoi nyt jokaisen `WasmBehaviour`-komponentin kerran etukäteen sanakirjaan, jolloin serialisointia ei tarvitse tehdä erikseen kunkin kohteen käsittelyn yhteydessä. Muutos koskee vain CCK-editoria. Ajoympäristön moduuli pysyy versiossa 0.0.72. |
| Release-WASM.34 | Puuttuu | Viittaukset tyyppeihin `AnimationCurve` ja `Gradient` säilyvät `WasmBehaviour`-komponentin serialisoinnissa. Ajoympäristön moduuli versiosta 0.0.72 versioon 0.0.73. |
| Release-WASM.35 | Puuttuu | Tiedostonimessä käytetään nyt versiota `4.0.1`. Koontikäsittelijä säilyttää alkuperäisen komponentin, kunnes viitteet on kohdistettu uudelleen. Korjattiin UnityEvent-kentän indeksi. |
| Release-WASM.36 | Puuttuu | **Lähdekoodin yhteensopivuutta rikkova muutos.** Luokan `LocalPlayer` liikkumiseen liittyvät jäsenet siirtyivät uuteen `LocalPlayer.CharacterController`-rajapintaan (noin 140 jäsentä). Ajoympäristön moduuli 0.0.75. |
| Release-WASM.38 | Puuttuu | **Lähdekoodin yhteensopivuutta rikkova muutos.** `BufferReaderWriter` jaettiin tyyppeihin `BufferReader` ja `BufferWriter`, ja tavumuoto uudistui. Verkkoliikenteen budjetti nelinkertaistui. Kameran renderöinnin takaisinkutsut. `GetComponent(string)` poistettiin. Ajoympäristön moduuli 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, tiedostonimessä etuliite `CCK_WASM_`. Sidonnat TMP:n pudotusvalikolle ja syöttökentälle sekä UGUI:n tyypeille `Selectable`, `Slider` ja `Toggle`. Vanhat `LocalPlayer`-isäntäfunktiot poistettiin. `CVRContentPlacard`. FileStoragen suojauksia tiukennettiin. |
| 4.0.2 Preview.2 | 25082814 | Muutoksia vain CCK:ssa. Maailman koonti ei enää edellytä Force Text -serialisointia. Binäärimuotoisten skenejen valaistusdata kopioidaan. |
| 4.0.2 Preview.3 | 25084587 | **Yhteensopivuutta rikkova sidontaluokan uudistus.** Maailmoilla ja propeilla on nyt erilliset sidonnat. Kaikki isäntäfunktiot nimettiin uudelleen. UTF-8-merkkijonot, versioidut kahvat, suoritusaikaan perustuva laskentabudjetti, suojaukset ja CVR:n kokoama Wasmtime-sidonta. Aiemmin lähetetty sisältö on koottava uudelleen. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Propien yhteensopivuutta rikkova muutos.** `GameObject.AddComponent` toimii jatkossa vain maailmoissa. `RenderParams` palasi vain maailmojen käyttöön. Korjattiin `TriggerScriptEvent`-kutsu objektiargumentilla. Ajoympäristön moduuli 0.0.86. |
| 4.0.3-Preview.2-WASM | Ei tiedossa | CCK 4.0.3, sidontoihin ei muutoksia. Kasvonseurannan ilmemerkinnät ja niiden tarkistus, Animator-komponentin Update Mode -tarkistus, uudet Parameter Stream -tyypit, tiukempi WASM-koontivirheiden käsittely ja FileStorage-uudistus vain CCK:n versiossa. Ajoympäristön moduuli pysyy versiossa 0.0.86. |

Kaikki `Preview.27-WASM.2x`-buildit julkaistiin Steamin `feature_wasm`-haaralla. Tätä edeltävät buildit julkaistiin ennen testaamisen keskittämistä kyseiselle haaralle. `Release-WASM.28` oli ensimmäinen build, jonka tiedostonimestä jätettiin pois etuliite `Preview.N` (`CCK_4.0.0_Release-WASM.28.unitypackage`). Esiversiomerkinnästä luovuttiin, vaikka rajapintojen suunnittelu oli yhä kesken. Release-WASM.35:stä alkaen tiedostonimessä on `4.0.1`. Versiossa 4.0.2 esiversiomerkintään palattiin ensin nimellä `CCK_WASM_4.0.2_Preview.N.unitypackage` ja sitten nimellä `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Release-WASM.34:stä lähtien kehittäjät eivät julkaisseet muutoslokeja, joten näiden versioiden tiedot perustuvat yksinomaan pakettien sisältöön. Arkistossa ei ole `Release-WASM.37`-pakettia.

## Peliasiakkaan buildit ilman uutta CCK-pakettia [#client-builds-without-a-cck]

Seuraavista `feature_wasm`-haaran peliasiakkaan buildeista ilmoitettiin ilman uutta CCK-pakettia. CCK-sarakkeessa on paketti, jonka kanssa buildia oli tarkoitus käyttää.

| Ilmoitettu | Koontitunnus | CCK | Muutos |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM:n alustuksen lokimerkinnät selkeytyivät. Kokeellinen moduulien lataus välimuistista Winessä ja Protonissa. WasmBehaviour-komponentin luonnin epäonnistuessa peli poistaa käytöstä vain kyseisen komponentin koko virtuaalikoneen sijaan. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Taulukkojen, listojen, luettelotyyppien ja WasmBehaviour-komponenttien serialisointi toimii kuten Unityssa. WasmBehaviour-luokkiin on nyt lisättävä `partial`, ja ne on käännettävä uudelleen. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Korjattiin virhe, jonka vuoksi `GetAllPlayers` lisäsi paikallisen pelaajan väärin tuloksiin. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Jokaisen `Object.Instantiate`-kutsun yhteydessä suodatetaan nyt komponentit ja UnityEvent-tapahtumat. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Korjattiin huomattava hidastuminen, kun tuhansille komponenteille luotiin kääreet skriptikontekstijärjestelmässä. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Metodien parametreina välitettävien objektien käyttöalue tarkistetaan nyt. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Ajon aikana konstruktorilla tai metodilla `Object.Instantiate` luodut Unity-objektit tuhotaan sisällön mukana. Saman päivän toisessa buildissa käsittely laajennettiin koskemaan myös jäseniä `.materials` ja `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Sidontojen käyttöoikeudet voidaan määrittää jäsenkohtaisesti yleisen asetuksen sijaan. `GetComponent`-sidonnat korjattiin Any-omistajakontekstissa. Tyyppien `Transform` ja `Camera` vain lukuun tarkoitetut sidonnat avattiin Any-käyttöalueelle. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Päivitettiin uusimman yökoonnin tasalle. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Päivitettiin uusimman yökoonnin tasalle. Virtuaalikone löytää lisäksi objektin indeksin nopeammin. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Päivitettiin uusimman vakaan julkaisun tasalle. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Päivitettiin uusimman vakaan julkaisun tasalle. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkronoitiin julkisen skriptaushaaran kanssa. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Koottu GS2:lla, joten muiden haarojen pelaajien seuraan ei voi liittyä. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Koottu uudelleen develop-haaran uusimmilla muutoksilla (GS2). Näyttää Unityn aloitusruudun. |
| 2026-11-24 | Ei ilmoitettu | 4.0.2 Preview.3-Wasm.44 | Synkronoitiin haaran `public-scripting` kanssa GS2:ta varten. Ennen version 4.0.2 sidontaluokan muutosta koottu sisältö on koottava uudelleen. |
| 2026-11-27 | Ei ilmoitettu | 4.0.2 Preview.3-Wasm.44 | Synkronoitiin uusimman yökoonnin kanssa. Unity 2022:n väliaikaiset WASM-sidonnat kattavat peliasiakkaan Unity 6 -päivityksessä poistetut toiminnot. |

## Public-scripting-haaran peliasiakkaan buildit [#public-scripting-client-builds]

Seuraavat `public-scripting`-haaran peliasiakkaan buildit julkaistiin ilman uutta CCK-pakettia tai kehittäjien ilmoitusta. Merkinnöissä kuvataan itse peliversiossa tapahtuneet muutokset.

### 2027-01-01 [#2027-01-01]

Buildissa 27823568 käytetään edelleen samaa WASM-rajapintaa ja CCK:n versiota 4.0.3-Preview.2-WASM. Katso [version 2026.6.1 äänikorjaukset](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, käytössä CCK 4.0.3-Preview.2-WASM:n kanssa. Sidontoihin ei muutoksia. Scripts-sisältösuodatin poistaa nyt WASM-skriptit avatareista ja propeista niillä peliasiakkailla, joilla ne suodatetaan. Avatarin pisteiden lukumetodit noudattavat nyt etäpelaajan Lookalikea. Katso [version 4.0.3 buildit](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, käytössä CCK 4.0.3-Preview.2-WASM:n kanssa. Metodilla `AudioSource.SetSpatializerFloat` ei enää ole sidontaa, ja ominaisuuksien `priority` ja `spatialize` kirjoitusmetodit toimivat jatkossa vain maailmoissa. Katso [version 4.0.3 buildit](./4-0-3.md#game-build-27542724).

## Huomautukset [#notes]

**Kehittäjän ilmoitus** -osioissa lainataan CVR:n suljetun testikanavan ilmoituksia, jotka on säilytetty sellaisina kuin ne julkaistiin buildien yhteydessä. WASM CCK:sta ei ole virallista erillistä muutoslokitiedostoa, joten nämä ilmoitukset ovat ainoa kronologinen kuvaus muutoksista.

Merkinnät **[varmistettu]**, **[ei ilmoitettu]** ja **[korjaus]** osoittavat havainnot, jotka perustuvat julkaistujen buildien ja nykyisen peliversion tarkasteluun kehittäjien ilmoitusten sijaan. Jos ilmoitus ja julkaistun buildin sisältö poikkeavat toisistaan, tiedot esitetään buildin mukaisina ja ero mainitaan. Steamin haara-avaimet on tarkoituksella jätetty pois. Haarojen nimet (`WASM`, `NAK`, `feature_wasm`) ja koontitunnukset ovat mukana.

## Aiheesta lisää [#related]

Sivulla [WASM-rajapinnan käytännöt](../api-conventions.md) kuvataan rajapinta nykyisessä muodossaan uudistusten jälkeen. Sivulla [WASM-ajoympäristön arkkitehtuuri](../architecture.md) esitellään ajoympäristön nykyinen rakenne. [Skriptien tarkistimella](../validator.mdx) voi tarkistaa skriptin yhteensopivuuden nykyisten rajapintojen kanssa.
