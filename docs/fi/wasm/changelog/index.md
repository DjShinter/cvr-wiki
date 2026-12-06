---
title: WASM CCK:n muutosloki
description: CVR:n WASM CCK:n historia ensimmäisestä testiesiversiosta versioon 4.0.3-Preview.2-WASM. Tiedot on tarkistettu julkaistuista paketeista.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Muutosloki kattaa kaikki suljetulla testihaaralla julkaistut CVR:n WASM CCK:n buildit sarjoista `Preview.N-WASM.M` ja `Release-WASM.M` sarjoihin `4.0.2 Preview.N` ja `4.0.3` asti. Uusin build on `4.0.3-Preview.2-WASM`. Lue 4.0.2 Preview.3:n muutokset ennen päivitystä, sillä siinä tehty sidontaluokkien uudistus estää aiemmin kootun sisällön toiminnan.

Kunkin buildin kohdalla esitetään kehittäjien julkaisema muutosloki ja Steamin koontitunnus, jos se on tiedossa. Steam-haaroista ilmoitetaan nimet ja koontitunnukset, ja haara-avaimet on jätetty pois. Tunnisteilla **[varmistettu]** ja **[ei ilmoitettu]** merkitään havainnot, jotka perustuvat pakettien sisällön ja kehittäjien chat-ilmoitusten vertailuun.

## Versiot [#versions]

| Sivu | Koontiversiot |
| --- | --- |
| [Version 4.0.3 koontiversiot](./4-0-3.md) | 4.0.3-Preview.2-WASM (uusin) |
| [Version 4.0.2 koontiversiot](./4-0-2.md) | Preview.1:stä Preview.3-Wasm.44:ään |
| [Version 4.0.1 koontiversiot](./4-0-1.md) | Release-WASM.35:stä Release-WASM.38:aan |
| [Version 4.0.0 julkaisuversiot](./4-0-0-release.md) | Release-WASM.28:sta Release-WASM.34:ään |
| [Version 4.0.0 esiversiot](./4-0-0-preview.md) | Preview.11.WASM.1:stä Preview.27-WASM.27:ään |

## Keskeiset muutokset [#at-a-glance]

| Versio | Koontitunnus | Muutos |
| --- | --- | --- |
| Preview.11.WASM.1 | Puuttuu | Ensimmäinen julkaisu. Wasm-moduuli ladataan automaattisesti, ja WASM-metodeja voi kutsua attribuutin `[ExternallyVisible]` kautta. |
| Preview.11-WASM.2 | Puuttuu | Paikallisen testauksen ja Play Mode -testauksen korjaus. Valikkokomento WasmBehaviour-komponentin luomiseen. |
| Preview.11-WASM.3 | Puuttuu | Metodikutsut toimivat Interactable-komponentin ja WASM:n välillä molempiin suuntiin. |
| Preview.11-WASM.4 | 20022802 | Mukaan tuotiin develop-haaran muutokset ja korjattiin `WasmScriptingBridge`-alustus. |
| Preview.11-WASM.5 | 20023329 | Tapahtumat `OnBecameVisible/Invisible` kytkettiin käyttöön. LocalPlayer sai metodit `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | Puuttuu | Maailmojen koonti ei enää vioita valokarttadataa. Lisättiin projektikuvaaja ja mahdollisuus Linux-tukeen. |
| Preview.12-WASM.8 | Puuttuu | Mukana on `CCKWasmProjectDescriptor`-komponentti. WASM-koonnin lokiin saa tarkemmat tiedot. |
| Preview.12-WASM.9 | Puuttuu | Sidontaluokat luotiin uudelleen. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer sai `Get/Set`-ominaisuudet. Lähdekoodigeneraattorin korjauksia. |
| Preview.12-WASM.12 | Puuttuu | Portaalitapahtumat ja sidonnat tyypeille `CustomRenderTexture`, `Texture2DArray` ja `Texture3D`. WasmBehaviour alustetaan ilman reflektiota. |
| Preview.12-WASM.13 | 20599241 | Korjattiin tyyppien `List<Object>` ja `List<WasmBehaviour>` serialisointi. |
| Preview.12-WASM.14 | 20599241 | **Käyttöoikeusjärjestelmä otettiin käyttöön.** Sidontojen poikkeukset välitetään virtuaalikoneeseen. Tietuerakenteita voi serialisoida. |
| Preview.12-WASM.15 | Puuttuu | Editorin attribuutit jätetään pois WASM-moduulista, ellei esikääntäjän määrittely `UNITY_EDITOR_ATTRIBUTES` ole käytössä. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` sai metodit `Instantiate`, `AddComponent` ja `GetComponent`. CVR:n syöterajapinta. FileStorage luo tallennuskansion. |
| Preview.13-WASM.17 | 20940079 | Korjattiin VR-syötteitä ja FileStoragen nullptr-tiedosto. |
| Preview.13-WASM.18 | 21097861 | Sidonnat tyypeille `GraphicsBuffer`, `GeometryUtility` ja `CVRCamera`. Skriptien esikääntäjämäärittelyt sisältökontekstin mukaan. |
| Preview.13-WASM.18.1 | Puuttuu | Korjattiin Newtonsoft.Json-kokoonpanon ristiriita. |
| Preview.16-WASM.18.1 | Puuttuu | Korjattiin sisällön lähetys Unity 2022:n versioissa. |
| Preview.16-WASM.19 | Puuttuu | Lisättiin `Unity.Mathematics`. Useaan osaan jaettuja tyyppejä voi serialisoida. Käyttäytymiskomponentit toimivat ilman reflektiota. |
| Preview.16-WASM.20 | Puuttuu | Korjattiin WasmBehaviourin perintäketjuja ja `Object.Instantiate`-metodin toiminta ilman reflektiota. |
| Preview.16-WASM.20.1 | Puuttuu | Korjattiin pelitapahtumat. |
| Preview.16-WASM.20.2 | Puuttuu | Korjattiin kaikki WasmBehaviour-tapahtumat. |
| Preview.16-WASM.21 | Puuttuu | Uudistettiin serialisointi ja lisättiin testikehys. WasmBehaviour-komponenttien UnityEvent-tapahtumia voi serialisoida. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions`-rajapinta.** Username ja UserId vaativat User-Identity-käyttöoikeuden. Kahvojen hallinta uudistettiin. Suorituksen polttoainebudjetti vaihtui epookkikeskeytykseen. |
| Preview.27-WASM.23 | 22724834 | Rajapinnat tasojen jättämiseen esineiden törmäysten ulkopuolelle. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils`-rajapinta kontekstin kyselyyn. Sidontojen poikkeukset kirjataan myös Unityn lokiin. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer sai metodit `IgnoreCollision`, `SetHeadHiddenCamera` ja `Respawn`. Lisättiin WorldSettings-rajapinta ja poistettiin käyttämättömät FileStorage-käyttöoikeustyngät. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer sai metodit `SetPositionAndRotation` ja `SignalDiscontinuity`. Networking sai palvelinajan metodit. |
| Preview.27-WASM.27 | 22810120 | **Yhteensopivuutta rikkova muutos.** CVR-rajapintojen ominaisuuksista tuli `Get*()`-metodeja. `CVR.Avatar`-sidonnat toimivat nyt. Username ei enää vaadi User-Identity-käyttöoikeutta. |
| Release-WASM.28 | Puuttuu | **Ensimmäinen Release-merkitty WASM CCK.** Kaikki poikkeukset kääritään `ScriptException`-poikkeukseen, joka sisältää lähdetiedoston ja rivinumeron, virherivin esikatselun ja kutsupinon kehyskohtaiset tiedot. Ajoympäristön moduuli päivittyi versiosta 0.0.65 versioon 0.0.66. |
| Release-WASM.29 | Puuttuu | Korjattiin poikkeusten käsittely projekteissa, joissa on paljon koodia. Ajoympäristön moduuli päivittyi versiosta 0.0.66 versioon 0.0.67. |
| Release-WASM.30 | Puuttuu | Korjattiin Unityn matematiikkatyypit. Ajoympäristön moduuli päivittyi versiosta 0.0.67 versioon 0.0.68. |
| Release-WASM.31 | 23402374 | **Ensimmäinen muutos sidontoihin version .28 jälkeen.** Sidonnat tyypeille `JointSpring`, `WheelCollider`, `WheelFrictionCurve` ja `WheelHit` sekä attribuutille `RequireComponent`. Kohteen Behaviour-komponentin ominaisuuksien Unity-tapahtumien uudelleenkytkentä uudistettiin. Ajoympäristön moduuli päivittyi versiosta 0.0.68 versioon 0.0.71. |
| Release-WASM.32 | Puuttuu | **CCK:n perusversio vaihtui versiosta 4.0.0 versioon 4.0.1.** Serialisointi uudistettiin. Unityn näennäinen null käsitellään oikein, ja viitteillä on nyt `.Value`-kääre. Uusi nimigeneraattori esiversioiden tiedostoille (`PreviewNumber`). Korjattiin komponentin `CVRLineRendererHelper` valikkonimi attribuutissa `[AddComponentMenu]`. Ajoympäristön moduuli päivittyi versiosta 0.0.71 versioon 0.0.72. |
| Release-WASM.33 | Puuttuu | **Pikakorjaus.** Serialisoinnin `return` null-arvon kohdalla korvattiin komennolla `continue`. Aiemmin lista katkesi null-arvoon ja tallennusdata vioittui ilman virheilmoitusta. Koontiprosessori serialisoi nyt jokaisen `WasmBehaviour`-komponentin kerran sanakirjaan ennen kohteiden käsittelyä. Muutos koskee vain CCK-editoria. Ajoympäristön moduuli pysyy versiossa 0.0.72. |
| Release-WASM.34 | Puuttuu | `AnimationCurve`- ja `Gradient`-viitteet säilyvät `WasmBehaviour`-komponentin serialisoinnissa. Ajoympäristön moduuli päivittyi versiosta 0.0.72 versioon 0.0.73. |
| Release-WASM.35 | Puuttuu | Tiedoston versiotunnukseksi vaihtui `4.0.1`. Koontiprosessori säilyttää alkuperäisen komponentin, kunnes viittaukset on ohjattu uudelleen. Korjattiin UnityEvent-kentän indeksi. |
| Release-WASM.36 | Puuttuu | **Lähdekoodin yhteensopivuutta rikkova muutos.** Luokan `LocalPlayer` liikkumisjäsenet siirtyivät uuteen `LocalPlayer.CharacterController`-rajapintaan (noin 140 jäsentä). Ajoympäristön moduuli 0.0.75. |
| Release-WASM.38 | Puuttuu | **Lähdekoodin yhteensopivuutta rikkova muutos.** `BufferReaderWriter` jaettiin tyyppeihin `BufferReader` ja `BufferWriter`, joilla on uusi tavumuoto. Verkkoliikenteen budjetti nelinkertaistui. Kameran renderöinnin takaisinkutsut. `GetComponent(string)` poistettiin. Ajoympäristön moduuli 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, tiedostonimen alku `CCK_WASM_`. Sidonnat TMP:n pudotusvalikolle ja syöttökentälle sekä UGUI:n tyypeille `Selectable`, `Slider` ja `Toggle`. Vanhat `LocalPlayer`-isäntäfunktiot poistettiin. `CVRContentPlacard` lisättiin. FileStorage-tallennuksen tarkistuksia tiukennettiin. |
| 4.0.2 Preview.2 | 25082814 | Muutoksia vain CCK:ssa. Maailman koonti onnistuu ilman Force Text -serialisointia. Valaistusdatan voi kopioida binäärimuotoisissa skeneissä. |
| 4.0.2 Preview.3 | 25084587 | **Yhteensopivuutta rikkova sidontaluokkien uudistus.** Maailmoilla ja esineillä on omat linkittäjänsä. Kaikki isäntäfunktiot nimettiin uudelleen. UTF-8-merkkijonot, versioidut kahvat, laskentabudjetti suoritusajalle, suojaukset ja CVR:n kokoama Wasmtime-sidonta. Kokoa aiemmin lähettämäsi sisältö uudelleen. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Esineiden yhteensopivuus rikkoutuu.** `GameObject.AddComponent` toimii vain maailmoissa. `RenderParams` palasi vain maailmojen käyttöön. `TriggerScriptEvent` toimii nyt objektiargumentilla. Ajoympäristön moduuli 0.0.86. |
| 4.0.3-Preview.2-WASM | Ei tiedossa | CCK 4.0.3. Sidonnat säilyivät ennallaan. Kasvonseurannan ilmemerkinnät ja niiden tarkistus, Animator-komponentin Update Mode -tarkistus, uudet Parameter Stream -tyypit, tarkempi WASM-koontivirheiden käsittely ja FileStorage-uudistus vain CCK:ssa. Ajoympäristön moduuli pysyy versiossa 0.0.86. |

Kaikki `Preview.27-WASM.2x`-buildit julkaistiin Steamin `feature_wasm`-haaralla, jolle siirryttiin aiempien buildien jälkeen. `Release-WASM.28` oli ensimmäinen build, jonka tiedostonimestä jätettiin pois esiversion etuliite `Preview.N`. Paketin nimi oli `CCK_4.0.0_Release-WASM.28.unitypackage`, vaikka rajapinnat olivat vielä suunnitteilla. Release-WASM.35:stä lähtien tiedostonimessä käytettiin versiota `4.0.1`, ja 4.0.2-sarjassa esiversiomerkintä palasi ensin muodossa `CCK_WASM_4.0.2_Preview.N.unitypackage` ja myöhemmin muodossa `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Release-WASM.34:stä lähtien tiedot perustuvat kokonaan pakettien sisältöön, sillä kehittäjät eivät enää julkaisseet muutoslokeja. `Release-WASM.37`-paketti puuttuu arkistosta.

## Ilman uutta CCK-pakettia julkaistut peliasiakkaan buildit [#client-builds-without-a-cck]

Seuraavista `feature_wasm`-haaran peliasiakkaan buildeista ilmoitettiin ilman uutta CCK-pakettia. CCK-sarake kertoo, minkä paketin kanssa kukin build oli tarkoitettu käytettäväksi.

| Ilmoitettu | Koontitunnus | CCK | Muutos |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM:n alustuksen loki selkeytyi. Kokeellinen moduulien lataus välimuistista Winessä ja Protonissa. Jos WasmBehaviour-komponentin luonti epäonnistuu, vain kyseinen komponentti poistetaan käytöstä. Aiemmin koko virtuaalikone poistettiin käytöstä. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Taulukot, listat, luettelotyypit ja WasmBehaviour-komponentit voi serialisoida kuten Unityssa. WasmBehaviour-luokkiin pitää nyt lisätä `partial` ja kääntää ne uudelleen. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Korjattiin tapa, jolla `GetAllPlayers` lisää paikallisen pelaajan tuloksiin. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Jokainen `Object.Instantiate`-kutsu suodattaa nyt komponentit ja UnityEvent-tapahtumat. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Korjattiin vakava hidastuminen, joka ilmeni, kun skriptikontekstijärjestelmä kääri tuhansia komponentteja. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Metodien parametreina välitettyjen objektien käyttöalue tarkistetaan nyt. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Ajonaikana konstruktorilla tai metodilla `Object.Instantiate` luodut Unity-objektit tuhotaan sisällön mukana. Saman päivän toisessa koontiversiossa myös `.materials` ja `.mesh` liitettiin tähän käsittelyyn. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Sidontojen käyttöoikeudet voi ohittaa jäsenkohtaisesti. `GetComponent`-sidonnat korjattiin omistajakontekstissa Any. Tyyppien `Transform` ja `Camera` lukusidonnat avattiin käyttöalueelle Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Päivitettiin uusimman yökoonnin tasalle. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Päivitettiin uusimman yökoonnin tasalle ja nopeutettiin objektin indeksin hakua virtuaalikoneessa. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Päivitettiin uusimman vakaan version tasalle. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Päivitettiin uusimman vakaan version tasalle. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkronoitiin julkisen skriptaushaaran kanssa. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Koottu GS2:lla, joten muiden haarojen pelaajien seuraan ei voi liittyä. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Koottu uudelleen develop-haaran uusimmilla muutoksilla (GS2). Näyttää Unityn aloitusruudun. |
| 2026-11-24 | Ei ilmoitettu | 4.0.2 Preview.3-Wasm.44 | Synkronoitiin haaran `public-scripting` kanssa GS2:ta varten. Ennen 4.0.2:n sidontaluokkien uudistusta tehty sisältö pitää koota uudelleen. |
| 2026-11-27 | Ei ilmoitettu | 4.0.2 Preview.3-Wasm.44 | Synkronoitiin uusimman yökoonnin kanssa. Unity 2022:n väliaikaiset WASM-sidonnat säilyttävät Unity 6 -päivityksessä peliasiakkaasta poistetut sidonnat. |

## Huomautukset [#notes]

**Kehittäjän ilmoitus** -kohdissa lainataan CVR:n suljetun testikanavan ilmoituksia siinä muodossa, jossa kehittäjät julkaisivat ne buildien yhteydessä. Koska WASM CCK:sta ei ole erillistä virallista muutoslokitiedostoa, nämä ilmoitukset ovat ainoa aikajärjestyksessä säilynyt kuvaus muutoksista.

Tunnisteet **[varmistettu]**, **[ei ilmoitettu]** ja **[korjaus]** kertovat, että havainto perustuu julkaistujen buildien ja nykyisen peliversion tarkasteluun. Jos ilmoitus poikkeaa siitä, mitä paketti sisältää, paketin sisältö ratkaisee, ja poikkeama mainitaan erikseen. Steamin haara-avaimet on jätetty pois, mutta haarojen nimet (`WASM`, `NAK`, `feature_wasm`) ja koontitunnukset on säilytetty.

## Aiheesta lisää [#related]

Sivulla [WASM-rajapinnan käytännöt](../api-conventions.md) kuvataan, millaiseksi rajapinta muotoutui uudistusten myötä, ja sivulla [WASM-ajoympäristön arkkitehtuuri](../architecture.md) esitellään ajoympäristön nykyinen rakenne. [Skriptien tarkistimella](../validator.mdx) voi tarkistaa, onko skripti yhteensopiva nykyisten sidontojen kanssa.
