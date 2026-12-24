---
title: Vianmääritys
description: CVR:n WASM-skriptien yleisimpien koonti- ja ajonaikaisten ongelmien tunnistaminen ja korjaaminen.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Tällä sivulla kuvataan CVR:n WASM-skriptien tavallisimmat ongelmat, niiden oireet ja syyt sekä keinot niiden korjaamiseen. Sivu käsittelee erikseen Unityssä tai CCK:n julkaisuvaiheessa ilmeneviä koontiongelmia, pelissä ilmeneviä ajonaikaisia ongelmia sekä käyttöoikeuksiin, serialisointiin, verkkoliikenteeseen ja tallennukseen liittyviä skriptilogiikan ongelmia.

Sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) luetellaan skriptien tarkistimen kaikki tunnisteet ja selitetään, mistä C#-kääntäjän virheet ChilloutVR:ssä johtuvat. Samalla sivulla kerrotaan, missä pelin loki on ja mitä merkintöjä siitä kannattaa etsiä.

## Koontiongelmat [#build-time]

### Miksi ensimmäinen CCK-koonti jää kohtaan "Installing..."? [#first-cck-build-hangs-at-installing]

Jos edistymispalkissa lukee ensimmäisellä koontikerralla vielä usean minuutin jälkeen "Installing .NET SDK" tai "Installing WASI SDK", koonti saattaa yhä ladata .NET SDK:ta, WASI SDK:ta ja CCK:n WASM-moduulia paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`. Anna ensimmäisen koonnin valmistua rauhassa, sillä seuraavat koonnit käyttävät välimuistiin tallennettuja työkaluja. Jos lataus on pysähtynyt, poista keskeneräiset `local-dotnet/`- ja `wasi-sdk/`-kansiot ja käynnistä koonti uudelleen, jotta `WasmBuildUtility.EnsureDotnetInstalled` lataa työkalut uudestaan.

### Miksi WasmBehaviour-aliluokasta tulee `error CS0103`? [#error-cs0103-inside-a-wasmbehaviour-subclass]

Unityn Console-ikkunassa näkyy virhe `The name 'Foo' does not exist in the current context`, vaikka tyyppi on tuotu. WASM-julkaisussa `Microsoft.NET.Sdk` käyttää CCK:n WASM-moduulin sovitekokoonpanoja Unityn täydellisen `UnityEngine`-DLL:n sijaan. Jos tyyppi, kuten `UnityEngine.Application`, puuttuu sovitekokoonpanoista, dotnet publish -vaihe epäonnistuu, vaikka Unity-editorin kääntäjä hyväksyisi tyypin. Poista viittaus tyyppiin tai käytä tilalla tyyppiä, jolle on sidonta. Puuttuvat sidonnat on lueteltu sivulla [Puuttuvat rajapinnat](api/not-exposed.md).

### Mistä kohdekehysvirhe `error NETSDK1005` johtuu? [#error-netsdk1005-no-matching-frameworks]

Jos dotnet publish ilmoittaa, ettei sopivaa kohdekehystä löydy ("No matching frameworks"), asennettu .NET SDK:n versio ei vastaa kohdassa `WasmBuildUtility.DotnetVersion` määritettyä versiota (nykyisessä CCK:ssa `10.0.100-preview.5.25277.114`). Poista `local-dotnet`-alikansio kansiosta `CVRBuildTools` ja anna koonnin asentaa juuri määritetty versio uudelleen.

### Miksi koonti päättyy poikkeukseen `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Kun CCK-koonti päättyy tähän poikkeukseen, sen yläpuolella näkyy vähintään yksi `error`-rivi, tavallisesti `error CS*`. Poikkeusviesti sisältää myös komennon `dotnet publish` paluukoodin ja kaikki sen tulosterivit varoituksia lukuun ottamatta. Poikkeus kertoo, että skriptin WASM-käännös epäonnistui. Selaa Unityn Console-ikkunassa virheriveille ja korjaa niissä ilmoitetut virheet. Tavallisia syitä ovat edellä kuvattu puuttuva rajapintasidonta, reflektiota tarvitseva geneerinen metodi, jota kääntäjä ei pysty ratkaisemaan asetuksella `IlcDisableReflection=true`, sekä `async void` -metodi, joka palauttaa `Task`-olion `Update`-metodin tai tapahtumankäsittelijän ulkopuolelle.

### Miksi ILC ilmoittaa reflektioon liittyvistä virheistä? [#ilc-complains-about-reflection]

Varoitukset `IL2026`, `IL3050` ja `IL3002` käsitellään virheinä, ja niissä mainitaan "Using dynamic code". Koodi tarvitsee jossakin kohdassa ajonaikaista reflektiota, jonka oletusarvoinen csproj-tiedosto estää asetuksella `<IlcDisableReflection>true</IlcDisableReflection>`. Poista reflektio koodista, jos mahdollista, sillä Unity-sidonnat tarvitsevat sitä vain poikkeustapauksissa. Ota reflektio tarvittaessa käyttöön asetuksella `CCKWasmProjectDescriptor.enableReflection = true`. Tällöin moduulin koko kasvaa huomattavasti.

## CVR:n lokiin kirjattavat ajonaikaiset virheet [#runtime-errors-visible-in-the-cvr-log]

Aina kun sidonta välittää poikkeuksen skriptille, isäntä kirjaa CVR:n lokiin rivin `<import> threw <Type>, dispatching to the wasm module to handle.` Lokiriviltä selviää tuonnin nimi, esimerkiksi `Transform_set_position_1`.

### Mistä poikkeus `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` johtuu? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Skripti yritti muuttaa objektia, joka on sen oman sisällön juuriobjektin ulkopuolella. Näin käy esimerkiksi, kun skripti yrittää muuttaa toisen pelaajan avataria tai propin skripti yrittää muuttaa maailman objektia. Ulkoisten objektien tietoja voi lukea, mutta kirjoittaminen edellyttää viitettä oman sisällön juuriobjektin lapsiobjektiin. Jos kohteen käyttöalue on `None`, objekti kuuluu prefab-resurssiin. Käytä siinä tapauksessa skenessä olevaa instanssia.

### Mistä poikkeus `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` johtuu? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Kutsu toimii vain sisällön omistajan peliasiakkaassa. Esimerkiksi `Prop.Destroy` edellyttää, että kutsun tekee propin maailmaan tuoneen pelaajan peliasiakas. Tarkista ennen kutsua, että ehto `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` täyttyy, tai lähetä omistajan peliasiakkaalle verkkoviesti, jotta se tekee kutsun.

### Miksi kaikki Unity-kutsut aiheuttavat poikkeuksen avatarin skriptissä? [#every-unity-call-throws-in-an-avatar-script]

Avatarin skriptissä kutsut aiheuttavat poikkeuksen `WasmAccessDeniedException` ja viestin "this script runs as None" silloinkin, kun skripti vain lukee arvon, kuten lausekkeella `transform.position`. Sama skripti kuitenkin toimii CCK:n testitilassa ja propeissa. Peliasiakas asettaa avatarin juuriobjektin objekti- ja omistajakontekstiksi arvon `None`. Käyttöoikeustarkistukset epäonnistuvat, koska yksikään käyttöoikeusmaski ei hyväksy arvoa `None`. Katso [Käyttöoikeudet](permissions.md#layer-2-the-script-context). Pelin nykyisessä buildissa ongelmaa ei voi korjata skriptissä. Rajaa avatarin skripti kutsuihin, joissa käyttöoikeuksia ei tarkisteta, tai siirrä logiikka propin skriptiin tai maailmaskriptiin.

### Miksi skripti ei tee mitään eikä näytä virheilmoitusta? [#the-script-silently-does-nothing]

Jos kutsulla ei ole vaikutusta eikä siitä jää lokimerkintää, käy läpi taulukon tavallisimmat syyt.

| Syy | Tarkistus |
| --- | --- |
| Funktio on käytettävissä vain maailmoissa ja kutsut sitä esineen tai avatarin skriptistä. Esineen linkittäjästä puuttuu funktio, joten tuonnin tilalla on tyhjä tynkä. | [Rajapinnan sidonnat](api/bindings-surface.mdx) ja [Arkkitehtuuri](architecture.md#what-only-the-world-linker-has). |
| Funktiolla ei ole sidontaa tässä peliasiakkaassa. | Etsi sidontaa pelin tyyppikohtaisesta sidontaluokasta (esimerkiksi `WasmScripting.Bindings.UnityEngine.TransformLinks`), yhteensopivuussidontaluokasta `WasmScripting.Bindings.Legacy2022.Legacy2022Links` tai CVR:n sidontaluokista (`PlayerBindings` ja muut vastaavat). |
| Kutsu kohdistuu ylikuormitukseen, jota peli ei sido esineille eikä avatareille, vaikka osalle ylikuormituksista on sidonta. Nykyisessä pelin koontiversiossa tämä koskee kutsuja `new Texture2D(...)` ja `Graphics.DrawMeshInstanced`. Esineissä kummastakin on sidottu vain Unity 2022:n yhteensopivuustuontien lisäämä ylikuormitus. | Jäsenen kohdalla oleva merkintä [tyyppiviitteessä](api/types/) kertoo, mikä ylikuormitus toimii. |
| CCK:n moduuli määrittelee rajapinnan, jolle pelissä ei ole sidontaa (`CVR.CVRClone`). | [Puuttuvat rajapinnat](api/not-exposed.md#in-the-module-but-not-callable). |
| Tynkäkutsu palautti objektin. Tynkä palauttaa kahvan `0`, joka ei ole null. Null-tarkistus menee siis läpi, ja seuraava kutsu epäonnistuu tai kohdistuu eri objektiin. | Tarkista sisältötyyppi ennen kutsua. Pelkkä paluuarvon tarkistus ei riitä. |
| Tapahtumametodin nimi poikkeaa luettelotyypissä `UnityEvents` tai `GameEvents` olevasta nimestä. | Käytä nimeä `OnWorldPermissionsChanged` nimen `OnPermissionsResult` tilalla. |
| UnityEventin pysyvää kutsua ei kytketty uudelleen. | Varmista, että kutsun kohde on `WasmBehaviour`-aliluokka, ja kokoa sisältö uudelleen. |
| Suojaus rajasi arvoa. Esimerkiksi `Light.cullingMask` jättää tasot 13, 14 ja 15 pois, ja varjoetäisyydelle on rajat. | [Rajoitukset](limits.md#guards). |

Vertaa tapahtumametodien nimiä luettelotyyppien `WasmScripting.Enums.UnityEvents` ja `GameEvents` arvoihin ja varmista sidontaluetteloista, että kutsuttaville jäsenille on sidonta. Rajaa vain maailmoissa käytettävä koodi ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Miksi lokissa näkyy `TrapException`? [#trapexception-in-the-log]

Kutsu on ylittänyt laskentabudjettinsa tai vierasmoduulissa on tapahtunut WASM-suoritusvirhe, jonka syynä voi olla muistialueen rajat ylittävä viittaus, unreachable-käsky tai käsittelemätön poikkeus. Jos virhe sattuu latauksen tai käyttäytymiskomponentin luonnin aikana, virtuaalikone merkitään kaatuneeksi eikä se enää käsittele tapahtumia. Myöhemmissä tapahtumissa virhe kirjataan lokiin ja virtuaalikone jatkaa suoritusta. Jos budjetti ylittyy `Update`-metodissa, virhe toistuu joka ruudulla.

Jaa raskas laskenta usealle ruudulle, vältä pitkiä silmukoita, jotka käyvät läpi pelaajia tai skenen objekteja, ja käsittele ennakoitavat poikkeukset tapahtumankäsittelijöissä. Propeilla ja avatareilla laskenta-aikaa on enintään 50 ms kutsua kohti ja 50 ms sekunnissa, maailmoissa vastaavasti 200 ms kutsua kohti ja 200 ms sekunnissa. Katso [Rajoitukset](limits.md#compute-budget).

### Miksi tekstuuri-, varjostin- tai fysiikkakutsu aiheuttaa poikkeuksen `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

Suojaus on hylännyt kutsun argumentit. Suojaus hylkää tekstuurit, joita ei ole alustettu tai joiden koko ylittää 16 384 pikseliä tai 1 GiB:n. Suojaus hylkää myös globaalit varjostinominaisuudet, joiden nimi ei ala etuliitteellä `_CCK`, `_AudioTexture` tai `_Udon`, sekä yli 1 000:n painovoima-arvot ja arvot, jotka eivät ole äärellisiä. Noudata sivulla [Rajoitukset](limits.md#guards) annettuja rajoja.

### Miksi `OnWorldPermissionsChanged` ei laukea? [#onworldpermissionschanged-never-fires]

Skripti ei reagoi, kun käyttäjä vaihtaa käyttöoikeuden tilaa CVR:n käyttöliittymässä. Tapahtuma jää käsittelemättä, jos metodin nimi ei vastaa täsmälleen luettelotyypin arvoa, metodi on staattinen tai sillä on parametreja. Metodi voi olla yksityinen, sillä haku käyttää lippuja `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. Tapahtuma edellyttää parametritonta metodia, joten tarkista, että metodin allekirjoitus on täsmälleen `void OnWorldPermissionsChanged()`.

## Ajonaikaiset muutokset uudelleenkoonnin jälkeen [#runtime-silent-behaviour-changes-after-rebuild]

### Miksi julkinen kenttä palaa oletusarvoonsa koonnin jälkeen? [#public-field-reset-after-rebuild]

Unityn Inspector-ikkunassa asetettu arvo korvautuu oletusarvolla CCK-koonnin jälkeen, jos `public`-kentän tyyppiä ei tueta tai kentän sisältävältä luokalta puuttuu `[WasmSerialized]`-attribuutti. Vaihda kenttä tuettuun tyyppiin (katso [Serialisointi](serialization.md)) tai lisää omaan luokkaan attribuutti `[WasmSerialized]`.

### Miksi yksityinen kenttä nollautuu jokaisella latauskerralla? [#private-field-resets-on-every-load]

Yksityisiä kenttiä ei oletusarvoisesti serialisoida, joten yksityinen laskuri tai välimuisti palautuu nollaan, kun skripti ladataan uudelleen. Jos kentän arvon on säilyttävä latauskertojen välillä, lisää kenttään `[WasmSerialized]`-attribuutti.

### Miksi julkisen kentän arvo säilyy, vaikka sen pitäisi nollautua? [#public-field-unexpectedly-persists]

Esimerkiksi käyttöliittymän tilaa seuraava laskuri tai virheenkorjauslaskuri ei nollaudu, koska julkiset kentät serialisoidaan oletusarvoisesti. Lisää kenttään `[NonWasmSerialized]`-attribuutti.

## Verkkoliikenne [#networking]

### Miksi `Networking.SendMessage` epäonnistuu ilman virheilmoitusta? [#networkingsendmessage-silently-fails]

Jos yksikään toinen peliasiakas ei saa kutsulla `Networking.SendMessage(...)` lähetettyä viestiä, viestin sisältö saattaa ylittää 8 113 tavua tai lähetysjono 256 kt. Kummassakin tapauksessa `Networking.WillMessageBeDropped(size)` palauttaa arvon true. Myös lähetyspiikin budjetti voi olla lopussa. Tarkista ruuhkatilanne metodilla `Networking.NetworkCloggedPercentage()` ja harvenna lähetyksiä, jos sen palauttama prosenttiluku on suuri. Luettelossa `playerIds` saattaa olla vain instanssista jo poistuneiden pelaajien tunnisteita tai pelkästään paikallisen pelaajan tunniste. Jos myös lähettäjän on saatava kaikille osoitettu viesti, käytä argumenttia `loopback: true`.

Jaa viestin sisältö osiin, harvenna lähetyksiä tai päivitä pelaajaluettelo sen mukaan, mistä ongelma johtuu. Kaikki viestien hylkäysehdot on kuvattu sivulla [Verkkoliikenne](networking.md).

### Miksi tapahtumankäsittelijät suoritetaan väärässä peliasiakkaassa? [#handlers-fire-on-the-wrong-client]

Yhdelle peliasiakkaalle tarkoitettu logiikka saattaa käynnistyä kaikissa peliasiakkaissa tai jäädä kokonaan suorittamatta. Kaikki peliasiakkaat suorittavat saman skriptin, joten skripti määrää, mikä pelaaja vastaa jaetusta tilasta. Ehto `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` on epätosi kaikissa peliasiakkaissa, koska pelin nykyisessä buildissa `GetInstanceOwner()` on paikkamerkki, joka ei palauta todellista pelaajaa.

Valitse tilasta vastaava pelaaja skriptissä. Poimi metodin `Player.GetAllPlayers()` palauttamasta luettelosta pelaaja, jolla on pienin verkkotunniste, jolloin kaikki peliasiakkaat päätyvät samaan valintaan. Poistu metodista heti, jos valittu pelaaja ei ole `LocalPlayer.PlayerObject`. Kun tila vastaanotetaan, hyväksy se vain tilasta vastaavalta pelaajalta. Sivulla [Verkkoliikenne](networking.md#authority-patterns) on apumetodi sekä ohjeet pelaajien liittymisen ja poistumisen käsittelyyn. Käytä propin skriptissä ehtoa `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, jotta jaetusta tilasta vastaa propin maailmaan tuonut pelaaja.

## Tiedostotallennus [#file-storage]

### Miksi `FileStorage`-kutsut aiheuttavat poikkeuksen tai jäävät vaille vaikutusta? [#filestorage-calls-throw-or-do-nothing]

Propeissa ja avatareissa funktioiden tilalla on tyhjät tyngät, joten kutsuilla ei ole vaikutusta eikä niistä seuraa poikkeusta. Maailmassa kutsu aiheuttaa poikkeuksen "File Storage API is currently not permitted.", kunnes käyttäjä myöntää käyttöoikeuden `FileStorageApiAllowed`.

Siirrä avatarin tai propin skriptin tiedostotallennus maailmaskriptiin ja määritä siinä, mikä peliasiakas tallentaa tiedot. Kutsu maailmaskriptissä metodia `WorldPermissions.Request(...)` kerran metodissa `Start` ja tee `FileStorage`-kutsut vain, jos `CurrentPermissions.FileStorageApiAllowed` on tosi.

### Miksi ensimmäinen tallennus aiheuttaa poikkeuksen `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Uuden tiedoston kirjoittaminen aiheuttaa poikkeuksen `ArgumentNullException`, vaikka käyttäjä on myöntänyt tiedostotallennuksen käyttöoikeuden. Myös `ReadFile`, `GetFileSize` ja `DeleteFile` aiheuttavat saman poikkeuksen, jos annetulla nimellä ei ole tiedostoa. Pelin nykyisessä buildissa haku palauttaa tällöin tyhjän tuloksen, ellei käyttäjä ole myöntänyt myös käyttöoikeutta `FileStorageReadRawFiles`. Pyydä `FileStorageReadRawFiles = true` samassa pyynnössä kuin käyttöoikeus `FileStorageApiAllowed` ja tarkista tiedoston olemassaolo kutsulla `FileExists` ennen lukemista. Ongelma ei ilmene CCK:n testitilassa Unity-editorissa, sillä CCK 4.0.3-Preview.2-WASM sisältää uudemman tallennustoteutuksen kuin pelin build. Kaikki erot on lueteltu sivulla [Tiedostotallennus](file-storage.md#differences-in-the-current-game-build).

### Miksi tallennuskiintiö ylittyy? [#quota-exceeded]

Tiedostojen kirjoittaminen alkaa epäonnistua, kun maailman tallennustila on lähes täynnä. Näin käy, jos kirjoitus kasvattaisi maailman `LocalStorage`-kansion tiedostojen yhteenlasketun koon yli rajan `FileStorageStorageLimit` tai jos maailmalla on jo 1 000 tiedostoa. Poista tiedostoja ennen kirjoittamista tai pyydä suurempaa tallennuskiintiötä kutsumalla metodia `WorldPermissions.Request` uudelleen suuremmalla `FileStorageStorageLimit`-arvolla.

## Unity-tapahtumien uudelleenkytkentä [#unityevent-rewiring]

### Miksi pysyvä kutsu ei tavoita skriptiä? [#persistent-call-doesnt-reach-the-script]

Unityn painike laukaisee tapahtuman, mutta WASM-skriptin metodia ei kutsuta. Tavallisimmat syyt ja korjaukset on koottu taulukkoon.

| Syy | Korjaus |
| --- | --- |
| Pysyvän kutsun kohteena on edelleen `WasmBehaviour`. Tarkista kohde Inspectorista koonnin jälkeen. Siinä pitäisi lukea `WasmRuntimeBehaviour`. | Kokoa sisältö uudelleen CCK:lla, jotta kutsu kytketään uudestaan. |
| Skriptin metodi ei ole `public`. Uudelleenkytkentä olettaa, että metodi on julkinen. | Tee metodista julkinen. |
| Metodilla on useita parametreja. Uudelleenkytkentä onnistuu vain, jos metodilla on enintään yksi parametri. | Pakkaa argumentit tietuerakenteeseen ja välitä se yhtenä merkkijono- tai tavuargumenttina. |

## Ongelman ilmoittaminen [#asking-for-help]

Ilmoita ongelmaraportissa CCK:n ja Unityn versiot sekä käytössä olleet `CCKWasmProjectDescriptor`-asetukset. Liitä mukaan virherivi sellaisenaan. Koontiongelmissa rivi löytyy Unityn Console-ikkunasta ja ajonaikaisissa ongelmissa tiedostosta `Player.log`, jonka sijainti on kuvattu sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md#where-the-log-is). Liitä mukaan myös mahdollisimman pieni skripti, jolla ongelman voi toistaa. Jos skripti perustuu johonkin sivuston [esimerkeistä](/wasm/examples/), esitä skripti mieluiten diff-tulosteena, josta muutokset esimerkkiin näkyvät.

## Aiheesta lisää [#related]

Sivulla [Käyttöoikeudet](permissions.md) kuvataan linkittäjien työnjako ja käyttöoikeustarkistukset. Sivulla [Maailman käyttöoikeudet](world-permissions.md) kerrotaan, miten käyttöoikeuksia pyydetään ja myönnetään, ja sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) kuvataan, miten pysyvät kutsut kytketään uudelleen.
