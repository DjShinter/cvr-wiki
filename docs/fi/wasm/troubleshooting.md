---
title: Vianmääritys
description: Näin tunnistat ja korjaat yleisimmät CVR:n WASM-skriptien koonti- ja ajonaikaiset ongelmat.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Tältä sivulta löydät CVR:n WASM-skriptien tavallisimmat ongelmat, niiden oireet, syyt ja korjaukset. Osa ongelmista ilmenee koonnissa (Unityssä tai CCK:n julkaisuvaiheessa), osa ajon aikana CVR:ssä. Mukana on myös käyttöoikeuksiin, serialisointiin, verkkoliikenteeseen ja tallennukseen liittyviä skriptilogiikan ongelmia.

Sivulta [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) löydät tarkistimen kaikki tunnisteet sekä C#-kääntäjän virheet ja niiden syyt ChilloutVR:ssä. Sivulla kerrotaan myös, mistä löydät pelin lokin ja mitä rivejä siitä kannattaa etsiä.

## Koonnin aikana

### Ensimmäinen CCK-koonti jumittuu kohtaan "Installing..."

Edistymispalkki pysyy ensimmäisessä koonnissa kohdassa "Installing .NET SDK" tai "Installing WASI SDK" useita minuutteja. Ensimmäinen koonti lataa .NET SDK:n, WASI SDK:n ja CCK:n WASM-moduulin paikallisten sovellustietojen alla olevaan kansioon `ChilloutVR/CVRBuildTools/`, joten hetken odotus kuuluu asiaan. Anna koonnin valmistua kerran, niin seuraavat koonnit käyttävät välimuistia. Jos lataus on oikeasti jumissa, poista keskeneräiset `local-dotnet/`- ja `wasi-sdk/`-kansiot ja yritä uudelleen. `WasmBuildUtility.EnsureDotnetInstalled` lataa ne uudestaan.

### `error CS0103` WasmBehaviour-aliluokassa

Unityn Console näyttää virheen `The name 'Foo' does not exist in the current context`, vaikka tyyppi on tuotu. WASM-julkaisu käyttää `Microsoft.NET.Sdk`-kehityspakettia ja CCK:n WASM-moduulin sovitekokoonpanoja. Unityn editorin oma kääntäjä käyttää täyttä `UnityEngine`-DLL-tiedostoa, joten se voi hyväksyä tyypin, joka puuttuu sovitteesta (esimerkiksi `UnityEngine.Application`). Tällöin dotnet publish -vaihe epäonnistuu. Poista tyypin käyttö tai korvaa se tyypillä, jolle on sidonta. Sivulla [Puuttuvat rajapinnat](api/not-exposed.md) on luettelo puuttuvista sidonnoista.

### `error NETSDK1005`: No matching frameworks

Jos dotnet publish ilmoittaa kohdekehyksen virheestä, asennettu dotnet-versio poikkeaa kohdassa `WasmBuildUtility.DotnetVersion` kiinnitetystä versiosta (nykyisessä CCK:ssa `10.0.100-preview.5.25277.114`). Poista `local-dotnet`-kansio `CVRBuildTools`-kansiosta ja anna koonnin asentaa tarvittava versio uudelleen.

### `WasmCompilationException: Failed To Compile Wasm`

CCK-koonti päättyy tähän poikkeukseen, ja juuri sen yläpuolella näkyy vähintään yksi `error`-rivi, yleensä `error CS*`. Poikkeuksen tekstissä näkyy myös komennon `dotnet publish` paluukoodi sekä kaikki tulosteen rivit varoituksia lukuun ottamatta. Skriptin WASM-käännös epäonnistui. Selaa Unityn Consolessa ylöspäin virheriveille ja korjaa niissä ilmoitetut ongelmat. Tavallisia syitä ovat rajapinta, jolta puuttuu sidonta (katso edeltä), geneerinen metodi, joka jää ratkaisematta asetuksella `IlcDisableReflection=true`, koska se tarvitsee reflektiota, sekä `async void` -metodit, jotka palauttavat `Task`-olion `Update`-metodin tai tapahtumankäsittelijän ulkopuolelle.

### ILC ilmoittaa reflektiosta

Virheiksi tulkitut varoitukset `IL2026` / `IL3050` / `IL3002` sisältävät tekstin "Using dynamic code". Jokin kohta koodissasi tarvitsee ajonaikaista reflektiota, ja oletusarvoisessa csproj-tiedostossa on `<IlcDisableReflection>true</IlcDisableReflection>`. Poista mieluiten reflektio, sillä Unityn rajapinnan sidonnat tarvitsevat sitä vain harvoin. Voit myös asettaa `CCKWasmProjectDescriptor.enableReflection = true`, jolloin moduulin koko kasvaa huomattavasti.

## Ajon aikana CVR:n lokissa näkyvät virheet

Kun sidonta välittää poikkeuksen skriptillesi, isäntä kirjaa lokiin rivin `<import> threw <Type>, dispatching to the wasm module to handle.` Näet CVR:n lokista tuonnin nimen, esimerkiksi `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Yritit muuttaa objektia sisältöjuuresi ulkopuolella, esimerkiksi toisen pelaajan avataria tai esineen skriptistä maailman objektia. Ulkoisia objekteja voi lukea. Kirjoittamiseen tarvitset viitteen oman sisältöjuuresi lapsiobjektiin. Jos kohteen käyttöalue on `None`, objekti kuuluu prefab-resurssiin. Käytä silloin skenessä olevaa instanssia.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Kutsu toimii vain sisältöä omistavassa peliasiakkaassa. Esineen omistaja on sen maailmaan tuonut pelaaja. Esimerkiksi `Prop.Destroy` toimii näin. Tarkista `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` ennen kutsua tai lähetä omistajalle verkkoviesti, jotta sen peliasiakas tekee kutsun.

### Jokainen Unity-kutsu aiheuttaa poikkeuksen avatarin skriptissä

Avatarin skripti antaa poikkeuksen `WasmAccessDeniedException` ja viestin "this script runs as None" jopa lukumetodeista, kuten `transform.position`. Sama skripti toimii CCK:n testitilassa ja esineissä. Peliasiakas antaa avatarin juuriobjektin objekti- ja omistajakontekstiksi arvon `None`. Yksikään käyttöoikeusmaski ei hyväksy arvoa `None` (katso [Käyttöoikeudet](permissions.md#layer-2-the-script-context)). Nykyisessä koontiversiossa ongelmaa ei voi korjata skriptistä. Käytä avatarin skriptissä vain kutsuja, joilla ei ole käyttöoikeustarkistuksia, tai siirrä logiikka esineen tai maailman skriptiin.

### Skripti ei tee mitään eikä ilmoita virhettä

Kutsulla ei ole vaikutusta, eikä lokiin tule merkintää. Tavallisimmat syyt ja tarkistukset ovat taulukossa.

| Syy | Tarkistus |
| --- | --- |
| Funktio on käytettävissä vain maailmoissa ja kutsut sitä esineen tai avatarin skriptistä. Esineen linkittäjästä puuttuu funktio, joten tuonnin tilalla on tyhjä tynkä. | [Rajapinnan sidonnat](api/bindings-surface.mdx) ja [Arkkitehtuuri](architecture.md#what-only-the-world-linker-has). |
| Funktiolla ei ole sidontaa tässä peliasiakkaassa. | Etsi pelistä tyypin sidontaluokka (esimerkiksi `WasmScripting.Bindings.UnityEngine.TransformLinks`) tai tarkista CVR:n sidontaluokat (`PlayerBindings` ja muut vastaavat). |
| Vain osa ylikuormituksista on sidottu esineille ja avatareille, ja kutsuit jotakin muuta ylikuormitusta (nykyisessä pelin koontiversiossa tällaisia jäseniä ei ole, mutta niitä voi tulla myöhemmin). | Jäsenen kohdalla oleva merkintä [tyyppiviitteessä](api/types/) kertoo, mikä ylikuormitus toimii. |
| CCK:n moduuli määrittelee rajapinnan, jolle pelissä ei ole sidontaa (`CVR.CVRClone`). | [Puuttuvat rajapinnat](api/not-exposed.md#in-the-module-but-not-callable). |
| Tynkäkutsu palautti objektin. Tynkä palauttaa kahvan `0`, joka ei ole null. Null-tarkistus menee siis läpi, ja seuraava kutsu epäonnistuu tai kohdistuu eri objektiin. | Tarkista sisältötyyppi ennen kutsua. Pelkkä paluuarvon tarkistus ei riitä. |
| Tapahtumametodin nimi poikkeaa luettelotyypissä `UnityEvents` tai `GameEvents` olevasta nimestä. | Käytä nimeä `OnWorldPermissionsChanged` nimen `OnPermissionsResult` tilalla. |
| UnityEventin pysyvää kutsua ei kytketty uudelleen. | Varmista, että kutsun kohde on `WasmBehaviour`-aliluokka, ja kokoa sisältö uudelleen. |
| Suojaus rajasi arvoa. Esimerkiksi `Light.cullingMask` jättää tasot 13, 14 ja 15 pois, ja varjoetäisyydelle on rajat. | [Rajoitukset](limits.md#guards). |

Vertaa tapahtumiesi nimiä luettelotyyppeihin `WasmScripting.Enums.UnityEvents` ja `GameEvents` ja kutsujasi sidontaluetteloihin. Rajaa vain maailmoissa käytettävä koodi ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Lokissa näkyy `TrapException`

Kutsu ylitti laskentabudjettinsa tai vierasmoduulissa tapahtui WASM-suoritusvirhe (viittaus muistialueen ulkopuolelle, unreachable-käsky tai käsittelemätön poikkeus vierasmoduulissa). Seuraukset riippuvat virheen ajankohdasta. Jos virhe tapahtuu latauksen tai käyttäytymiskomponentin luonnin aikana, virtuaalikone merkitään kaatuneeksi eikä tapahtumia enää suoriteta. Myöhemmässä tapahtumassa sattunut virhe kirjataan lokiin ja virtuaalikone jatkaa ajoa. Jos `Update` ylittää budjetin, virhe toistuu joka ruudulla.

Jaa raskas työ usealle ruudulle, vältä pitkiä silmukoita pelaajien tai skenen objektien läpi ja ota odotettavissa olevat poikkeukset kiinni tapahtumankäsittelijöissäsi. Esineillä ja avatareilla on laskenta-aikaa enintään 50 ms kutsua kohti ja 50 ms sekunnissa. Maailmoissa rajat ovat 200 ms kutsua kohti ja 200 ms sekunnissa (katso [Rajoitukset](limits.md#compute-budget)).

### Tekstuuri-, varjostin- tai fysiikkakutsu aiheuttaa poikkeuksen `InvalidOperationException`

Suojaus hylkäsi argumentit. Suojaukset estävät yli 16384 pikselin tai yli 1 GiB:n tekstuurit, alustamattomat tekstuurit, globaalit varjostinominaisuudet, joiden nimen alussa ei ole etuliitettä `_CCK`, `_AudioTexture` tai `_Udon`, yli 1000:n painovoima-arvot sekä NaN-arvot ja äärettömyydet. Noudata sivulla [Rajoitukset](limits.md#guards) annettuja rajoja.

### `OnWorldPermissionsChanged` ei käynnisty

Käyttäjä muuttaa käyttöoikeutta CVR:n käyttöliittymässä ja skriptisi ei reagoi. Metodin nimi poikkeaa luettelotyypissä määritellystä tapahtuman nimestä, metodi on staattinen tai sillä on parametreja. Yksityinen metodi toimii, koska haku käyttää lippuja `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. Tapahtuma edellyttää parametritonta metodia. Tarkista, että allekirjoitus on täsmälleen `void OnWorldPermissionsChanged()`.

## Ajonaikaiset muutokset, joista ei tule ilmoitusta uudelleenkoonnin jälkeen

### Julkinen kenttä palaa oletusarvoonsa uudelleenkoonnissa

Unityn Inspectorissa asettamasi arvo palaa oletusarvoon CCK-koonnin jälkeen. Kenttä on `public`, mutta sen tyyppiä ei tueta, tai kentän sisältävältä luokalta puuttuu `[WasmSerialized]`. Vaihda tuettuun tyyppiin (katso [Serialisointi](serialization.md)) tai lisää omaan luokkatyyppiisi `[WasmSerialized]`.

### Yksityinen kenttä nollautuu jokaisella latauksella

Yksityinen laskuri tai välimuisti, jonka pitäisi säilyä skriptin uudelleenlatausten välillä, palaa nollaan, koska yksityisiä kenttiä ei oletusarvoisesti serialisoida. Lisää kenttään `[WasmSerialized]`.

### Julkisen kentän arvo säilyy odottamatta

Käyttöliittymän tilaa kuvaava laskuri tai virheenkorjauslaskuri ei nollaudu, koska julkiset kentät serialisoidaan oletusarvoisesti. Lisää kenttään `[NonWasmSerialized]`.

## Verkkoliikenne

### `Networking.SendMessage` epäonnistuu ilman virheilmoitusta

Kutsut metodia `Networking.SendMessage(...)`, mutta yksikään toinen peliasiakas ei saa viestiä. Tarkista ensin koko. Viestin sisältö voi ylittää 8113 tavua tai jono 256 KB. Molemmissa tapauksissa `Networking.WillMessageBeDropped(size)` palauttaa arvon true. Lähetyspiikin budjetti voi olla lopussa. Tarkista se metodilla `Networking.NetworkCloggedPercentage()` ja harvenna lähetyksiä, kun lukema on korkea. Kaikki `playerIds`-listan tunnisteet voivat kuulua jo poistuneille pelaajille tai listalla voi olla vain oma tunnisteesi. Jos haluat vastaanottaa myös oman kaikille lähettämäsi viestin, käytä argumenttia `loopback: true`.

Jaa viestin sisältö osiin, harvenna lähetyksiä tai päivitä pelaajalista sen mukaan, mistä ongelma johtuu. Sivulla [Verkkoliikenne](networking.md) on lueteltu kaikki ehdot, joilla viestejä pudotetaan.

### Tapahtumankäsittelijät käynnistyvät väärässä peliasiakkaassa

Yhdelle peliasiakkaalle tarkoitettu logiikka ajetaan kaikissa peliasiakkaissa tai ei yhdessäkään. Jokainen peliasiakas ajaa saman skriptin, ja skriptisi päättää, kenellä on ohjausvastuu. Jos käytät ehtoa `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, logiikkaa ei ajeta missään. Nykyisessä pelin koontiversiossa `GetInstanceOwner()` on paikkamerkki, joka ei palauta oikeaa pelaajaa, joten vertailu on epätosi jokaisessa peliasiakkaassa.

Valitse ohjaava pelaaja skriptissäsi. Poimi jokaisessa peliasiakkaassa listalta `Player.GetAllPlayers()` pelaaja, jolla on pienin verkkotunniste. Näin kaikki päätyvät samaan valintaan. Poistu metodista heti, jos valittu pelaaja ei ole `LocalPlayer.PlayerObject`. Hyväksy vastaanotettu tila vain ohjaavalta pelaajalta. Sivulla [Verkkoliikenne](networking.md#authority-patterns) on apumetodi sekä ohjeet liittymisen ja poistumisen käsittelyyn. Käytä esineen skriptissä ehtoa `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, jotta ohjausvastuu on esineen maailmaan tuoneella pelaajalla.

## Tiedostotallennustila

### `FileStorage`-kutsut aiheuttavat poikkeuksen tai eivät tee mitään

Esineissä ja avatareissa funktioiden tilalla on tyhjiä tynkiä, joista ei tule poikkeusta. Maailmassa kutsusta tulee poikkeus "File Storage API is currently not permitted.", kunnes käyttäjä myöntää käyttöoikeuden `FileStorageApiAllowed`.

Siirrä avatarin tai esineen skriptin tiedostotallennus maailman skriptiin ja anna sen päättää, mikä peliasiakas tallentaa tiedot. Kutsu maailman skriptissä `WorldPermissions.Request(...)` kerran metodissa `Start` ja tee `FileStorage`-kutsut vain, jos `CurrentPermissions.FileStorageApiAllowed` on tosi.

### Ensimmäinen tallennus aiheuttaa poikkeuksen `ArgumentNullException`

Käyttäjä on antanut luvan käyttää tiedostotallennustilaa, mutta uuden tiedoston kirjoittaminen aiheuttaa poikkeuksen `ArgumentNullException`. Saman poikkeuksen aiheuttavat `ReadFile`, `GetFileSize` ja `DeleteFile`, jos tiedostonimeä ei löydy. Nykyisessä pelin koontiversiossa haku palauttaa puuttuvalle tiedostolle tyhjän tuloksen, ellei myös käyttöoikeutta `FileStorageReadRawFiles` ole myönnetty. Pyydä `FileStorageReadRawFiles = true` samalla kun pyydät käyttöoikeutta `FileStorageApiAllowed`, ja tarkista `FileExists` ennen lukemista. Ongelma ei näy editorin CCK-testitilassa, sillä CCK 4.0.3-Preview.2-WASM sisältää uudemman tallennuskoodin kuin pelin koontiversio. Sivulla [Tiedostotallennustila](file-storage.md#differences-in-the-current-game-build) on lueteltu kaikki erot.

### Tallennuskiintiö ylittyy

Kirjoitukset alkavat epäonnistua, kun maailman tallennustila on lähes täynnä. Kirjoitus nostaisi maailman `LocalStorage`-kansion yhteenlasketun tavumäärän yli rajan `FileStorageStorageLimit`, tai maailmalla on jo 1000 tiedostoa. Poista tiedostoja ennen kirjoittamista tai pyydä suurempaa tallennuskiintiötä kutsumalla uudelleen metodia `WorldPermissions.Request` suuremmalla `FileStorageStorageLimit`-arvolla.

## Unity-tapahtumien uudelleenkytkentä

### Pysyvä kutsu ei saavuta skriptiä

Unityn painike laukaisee tapahtuman, mutta metodia ei ajeta WASM:ssa. Syy löytyy yleensä taulukosta.

| Syy | Korjaus |
| --- | --- |
| Pysyvän kutsun kohteena on edelleen `WasmBehaviour`. Tarkista kohde Inspectorista koonnin jälkeen. Siinä pitäisi lukea `WasmRuntimeBehaviour`. | Kokoa sisältö uudelleen CCK:lla, jotta kutsu kytketään uudestaan. |
| Skriptin metodi ei ole `public`. Uudelleenkytkentä olettaa, että metodi on julkinen. | Tee metodista julkinen. |
| Metodilla on useita parametreja. Uudelleenkytkentä onnistuu vain, jos metodilla on enintään yksi parametri. | Pakkaa argumentit tietuerakenteeseen ja välitä se yhtenä merkkijono- tai tavuargumenttina. |

## Avun pyytäminen

Kun ilmoitat ongelmasta, kerro CCK:n ja Unityn versiot sekä käyttämäsi `CCKWasmProjectDescriptor`-asetukset. Liitä tarkka virherivi koontiongelmissa Unityn Consolesta ja ajonaikaisissa ongelmissa tiedostosta `Player.log` (katso sijainti sivulta [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md#where-the-log-is)). Liitä mielellään myös mahdollisimman pieni skripti, jolla ongelman voi toistaa. Jos skripti pohjautuu johonkin [esimerkeistä](/wasm/examples/), liitä mukaan diff, josta muutokset näkyvät.

## Aiheeseen liittyvää

Sivu [Käyttöoikeudet](permissions.md) käsittelee linkittäjien eroja ja käyttöoikeustarkistuksia. Sivulta [Maailman käyttöoikeudet](world-permissions.md) näet, miten käyttöoikeuksia pyydetään ja myönnetään. Sivu [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) kertoo, miten pysyvät kutsut kytketään uudelleen.
