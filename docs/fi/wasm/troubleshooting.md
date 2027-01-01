---
title: Vianmääritys
description: "Kun skripti ei toimi: CVR:n WASM-skriptien yleisimmät koonti- ja ajonaikaiset ongelmat, niiden tunnistaminen oireista ja korjaaminen."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Tälle sivulle on koottu CVR:n WASM-skriptien kehityksessä käytännössä vastaan tulevia ongelmia, niiden oireita, syitä ja korjauskeinoja. Ongelmat on ryhmitelty sen mukaan, ilmenevätkö ne Unityssä koonnin aikana vai pelissä lokiin kirjattavan virheen kanssa tai ilman lokimerkintää. Lisäksi käsitellään käyttöoikeuksiin, tallennukseen, verkkoliikenteeseen ja Unity-tapahtumiin liittyviä ongelmia.

Sivulta [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) löytyvät kaikki skriptien tarkistimen ilmoitustunnisteet, C#-kääntäjän virheet ja niiden syyt ChilloutVR:ssä sekä ohjeet pelin lokin löytämiseen ja olennaisten rivien etsimiseen.

## Koontiongelmat [#build-time]

### Miksi ensimmäinen CCK-koonti jää kohtaan "Installing..."? [#first-cck-build-hangs-at-installing]

Edistymispalkissa lukee ensimmäisellä koontikerralla vielä useiden minuuttien jälkeen "Installing .NET SDK" tai "Installing WASI SDK". Ensimmäisellä kerralla CCK lataa .NET SDK:n, WASI SDK:n ja CCK:n WASM-moduulin paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`, joten odotus on normaalia. Anna koonnin valmistua. Seuraavilla kerroilla CCK käyttää jo ladattuja tiedostoja. Jos lataus on todella pysähtynyt, poista keskeneräinen `local-dotnet`- tai `wasi-sdk`-kansio ja käynnistä koonti uudelleen. CCK lataa työkalut uudestaan.

### Miksi tuodusta tyypistä tulee silti `error CS0103`? [#error-cs0103-for-a-type-that-is-clearly-imported]

Unityn Console-ikkunassa näkyy `The name 'Foo' does not exist in the current context`, vaikka Unityn oma kääntäjä hyväksyi skriptin. CCK kääntää skriptit toiseen kertaan CCK:n WASM-moduulia vasten. Moduuli sisältää vain skriptien käytettävissä olevat Unityn osat, joten sen ulkopuoliset tyypit (kuten `UnityEngine.Application`) aiheuttavat käännösvirheen. Poista viittaus tai korvaa tyyppi käytettävissä olevalla vaihtoehdolla. Puuttuvat rajapinnat on lueteltu sivulla [Puuttuvat rajapinnat](api/not-exposed.md).

### `error CS0104`: 'Object' is an ambiguous reference [#error-cs0104-object-is-an-ambiguous-reference]

CCK lisää käännösvaiheessa jokaiseen skriptiin direktiivin `using System;` ja muutamia muita nimiavaruuksia. Pelkkä `Object` voi siis tarkoittaa tyyppiä `System.Object` tai `UnityEngine.Object`. Kirjoita koko nimi `UnityEngine.Object`.

### `error NETSDK1005`: No matching frameworks [#error-netsdk1005-no-matching-frameworks]

Asennetun .NET SDK:n versio poikkeaa CCK:ssa määritetystä versiosta (nykyisessä CCK:ssa `10.0.100-preview.5.25277.114`). Poista `local-dotnet`-alikansio kansiosta `CVRBuildTools` ja anna koonnin asentaa täsmälleen oikea versio uudelleen.

### `WasmCompilationException: Failed To Compile Wasm` [#wasmcompilationexception-failed-to-compile-wasm]

CCK-koonti epäonnistuu tähän poikkeukseen, ja juuri sen yläpuolella on vähintään yksi `error`-rivi, yleensä `error CS`. Poikkeusviesti sisältää myös komennon `dotnet publish` paluukoodin ja kaikki tulosterivit varoituksia lukuun ottamatta. Selaa Unityn Console-ikkunassa ylöspäin virheriveille ja korjaa niissä ilmoitetut virheet. Tavallisia syitä ovat skriptien ulottumattomissa oleva rajapinnan jäsen, reflektiota tarvitseva koodi silloin, kun reflektio on pois käytöstä (oletusasetus), sekä `partial`-määreen puuttuminen `WasmBehaviour`-luokasta (`CS0260`).

### Reflektioon liittyvät varoitukset ja virheet [#reflection-warnings-or-errors]

Kääntäjä ilmoittaa reflektioon liittyvästä virheestä tai varoituksesta `IL2026`, `IL3050` tai `IL3002` tai mainitsee tekstin "Using dynamic code". Jokin koodin osa tarvitsee ajonaikaista reflektiota, jonka CCK kytkee oletusarvoisesti pois käytöstä. Poista mieluiten reflektio koodista, sillä skriptit tarvitsevat sitä hyvin harvoin. Vaihtoehtoisesti ota reflektio käyttöön valinnalla `enableReflection` komponentissa `CCKWasmProjectDescriptor`, mutta moduulin koko kasvaa tällöin huomattavasti.

## Ajonaikaiset virheet lokissa [#runtime-an-error-in-the-log]

Kun peli hylkää kutsun, lokissa näkyvät kutsun nimi ja poikkeuksen tyyppi. Skripti saa poikkeuksen samalla viestillä (katso [Skriptin poikkeukset](errors-and-debugging.md#exceptions-in-your-script)).

### Miksi tietylle poikkeustyypille määritetty `catch` ei koskaan suoritu tai käänny? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Julkaisuversiossa (Release) (oletusarvoisesti Build & Test -toiminnossa ja sisältöä lähetettäessä) kaikki pelin skriptissä aiheuttamat poikkeukset saapuvat tyyppinä `WasmScripting.WasmRemoteException` riippumatta lokissa mainitusta tyypistä. Virheenkorjausbuildissa (Debug) (CCK:n testitila tai Enable Debugging -valinta komponentissa `CCKWasmProjectDescriptor`) jokainen poikkeus kääritään toiseen poikkeukseen ennen kuin `catch` saa sen käsiteltäväksi. Poikkeustyyppien nimeäminen ei myöskään onnistu. `WasmRemoteException` puuttuu CCK:n versiosta, jota vasten Unity kääntää skriptit, ja `catch (WasmAccessDeniedException)` aiheuttaa CCK-koonnissa virheen `CS0246`. Sieppaa `Exception` ja lue `e.GetBaseException().Message` (katso [Skriptin poikkeukset](errors-and-debugging.md#exceptions-in-your-script)).

### `requires Self scope, the target object is ExternalContent.` [#requires-self-scope-the-target-object-is-externalcontent]

Skripti yritti muuttaa oman sisältönsä ulkopuolella olevaa objektia, esimerkiksi toisen pelaajan avataria tai propista käsin maailman objektia. Muiden sisältöjen tietoja voi lukea, mutta kirjoittaminen edellyttää oman maailman, propin tai avatarin sisällä olevaa objektia. Jos kohteen käyttöalueeksi ilmoitetaan `None`, kyseessä on prefab-resurssi. Käytä silloin skenessä olevaa instanssia.

### `requires Self owner context, this script runs as Other.` [#requires-self-owner-context-this-script-runs-as-other]

Kutsu toimii vain sisällön omistavassa peliasiakkaassa, propin tapauksessa sen maailmaan tuoneen pelaajan peliasiakkaassa. Yksi esimerkki on `Prop.Destroy`. Tarkista ehto `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` ennen kutsua tai lähetä verkkoviesti propin maailmaan tuoneen pelaajan peliasiakkaalle, jotta se tekee kutsun.

### Miksi kaikki Unity-kutsut aiheuttavat poikkeuksen avatarin skriptissä? [#every-unity-call-throws-in-an-avatar-script]

Avatarin skriptissä syntyy poikkeus, jonka viestissä lukee "this script runs as None", jopa pelkissä lukukutsuissa kuten `transform.position`. Sama skripti toimii kuitenkin CCK:n testitilassa ja propeissa. Nykyisessä pelin buildissa avatarin skripteillä ei ole omistajaa, joten jokainen skriptin käyttöoikeuksia tarkistava kutsu hylätään. Tätä ei voi korjata skriptissä (katso [Käyttöoikeudet](permissions.md#avatar-scripts)). Käytä avatarissa siellä toimivia kutsuja (CVR:n lukumetodeja, `Networking`, `Debug.Log`) tai siirrä logiikka propiin tai maailmaan.

### Miksi lokissa näkyy `TrapException`? [#trapexception-in-the-log]

Peli keskeytti kutsun, koska sen laskentabudjetti ylittyi tai skriptissä tapahtui vakava virhe. Jos keskeytys tapahtuu sisällön käyttäytymiskomponenttien luonnin aikana, peli merkitsee sisällön skriptit kaatuneiksi eikä niitä enää suoriteta. Laskentabudjetin ylittyminen myöhemmässä tapahtumassa kesken skriptin suorituksen pysäyttää skriptit yhtä lailla. Peli jatkaa kutsuja, mutta jokainen myöhempi kutsu kyseiseen sisältöön epäonnistuu heti. Lokissa näkyy siis `TrapException` joka ruudulla, eikä yksikään sisällön skripti toimi ennen sisällön uudelleenlatausta. Myös metodista `OnWorldPermissionsChanged` sieppaamatta jäänyt poikkeus aiheuttaa lokiin merkinnän `TrapException`, mutta silloin skriptit jatkavat toimintaansa.

Jaa raskas laskenta usealle ruudulle ja vältä pitkiä silmukoita, joissa käydään läpi pelaajia tai skenen objekteja. Propeilla ja avatareilla on laskenta-aikaa enintään 50 ms kutsua kohti ja noin 50 ms sekunnissa, maailmoilla 200 ms kutsua kohti ja noin 200 ms sekunnissa (katso [Rajoitukset](limits.md#compute-budget)).

### Miksi tekstuuri-, varjostin- tai fysiikkakutsu aiheuttaa poikkeuksen? [#an-exception-from-a-texture-shader-or-physics-call]

Suojaus on hylännyt kutsun argumentit. Se hylkää tekstuurit, joiden sivun pituus ylittää 16 384 pikseliä tai koko 1 GiB:n, sekä alustamattomat tekstuurit. Suojaus hylkää myös globaalit varjostinominaisuudet, joiden nimessä ei ole etuliitettä `_CCK`, `_AudioTexture` tai `_Udon`, yli 1 000:n painovoima-arvot ja arvot, jotka eivät ole äärellisiä lukuja. Noudata sivun [Rajoitukset](limits.md#guards) lukuarvoja.

### Miksi yhden skriptin virhe estää muiden skriptien `Update`-kutsut? [#one-scripts-error-stops-other-scripts-update]

Peli kutsuu sisällön kaikkien käytössä olevien käyttäytymiskomponenttien `Update`-metodia (ja muita joka ruudulla suoritettavia tapahtumametodeja) yhdellä kierroksella vuorotellen järjestyksessä, johon skripti ei voi vaikuttaa (`[DefaultExecutionOrder]` ei vaikuta siihen, katso [Suoritusjärjestys](events.md#execution-order)). Jos yhden käyttäytymiskomponentin `Update`-metodista pääsee poikkeus ulos, kierros päättyy siltä ruudulta. Komponentit, joiden vuoro ei vielä tullut, eivät myöskään saa `Update`-kutsua, ja lokissa näkyy poikkeus joka ruudulla. Korjaa poikkeuksen syy tai sieppaa poikkeus virheen aiheuttavassa `Update`-metodissa.

## Ajonaikaiset ongelmat ilman lokimerkintää [#runtime-nothing-in-the-log]

### Miksi skripti ei tee mitään eikä näytä virheilmoitusta? [#the-script-silently-does-nothing]

Kutsu ei vaikuta mihinkään eikä lokiin tule merkintää. Tavallisimmat syyt ovat seuraavat.

| Syy | Tarkistus |
| --- | --- |
| Kutsu toimii vain maailmoissa, ja skripti on propissa tai avatarissa, jossa kutsu kääntyy mutta ei tee mitään. | Jäsenen saatavuusmerkintä sen [tyyppiviitesivulla](api/types/) tai [Rajapinnan sidonnat](api/bindings-surface.mdx). |
| CCK:n moduuli sisältää rajapinnan, mutta pelissä sen kutsulla ei ole vaikutusta (`CVR.CVRClone`). | [Puuttuvat rajapinnat](api/not-exposed.md#in-the-module-but-not-callable). |
| Vain maailmoissa toimiva kutsu palautti objektin. Paluuarvo ei ole `null`, joten null-arvon tarkistus menee läpi ja seuraava objektiin kohdistuva kutsu epäonnistuu tai kohdistuu asiaankuulumattomaan objektiin. | Tarkista sisältötyyppi ennen kutsua. |
| Tapahtumametodin nimessä on kirjoitusvirhe, joten peli ei koskaan kutsu sitä. | Vertaa nimeä sivulla [Tapahtumat](events.md) annettuihin nimiin. Käyttöoikeustapahtuman nimi on `OnWorldPermissionsChanged`. CCK:n omissa kommenteissa mainitaan edelleen vanha nimi `OnPermissionsResult`, jota peli ei koskaan kutsu. |
| UnityEventin kohdemetodilta puuttuu `[ExternallyVisible]`. | Katso [Miksi UnityEvent-kutsut eivät tavoita skriptiä?](#unityevent-calls-do-not-reach-the-script). |
| Suojaus rajoitti arvoa. Esimerkiksi `Light.cullingMask` jättää tasot 13, 14 ja 15 pois, ja varjoetäisyyttä rajoitetaan. | [Rajoitukset](limits.md#guards). |
| Koodi suoritetaan sisällön kopiossa, jossa omistajuustarkistus päättää suorituksen ennenaikaisesti. | Kirjaa `WasmUtils.GetOwnerContext()` lokiin jokaisessa peliasiakkaassa. |

Rajaa vain maailmoissa toimiva koodi ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`, jotta propin tai avatarin buildiin ei päädy kutsuja, joilla ei ole vaikutusta.

### Miksi prop lakkaa reagoimasta sen maailmaan tuoneen pelaajan poistuttua? [#a-prop-stops-responding-after-its-spawner-leaves]

Propin omistaja määräytyy, kun kukin kopio ladataan. Jos prop jää maailmaan sen tuoneen pelaajan poistuttua, jäljellä olevien kopioiden omistajakonteksti on aina `Other`. Vain kontekstissa `Self` suoritettava koodi ei siten suoritu missään, ja `Prop.GetCurrentProp().GetSpawner()` vastaa vertailussa arvoa `null`. Käsittele propin maailmaan tuoneen pelaajan poistuminen tapahtumassa `OnPlayerLeft` ja pysäytä propin toiminta sivun [Propien skriptaus](prop-scripting.md#when-the-spawner-leaves) esimerkin mukaisesti.

## Serialisointi uudelleenkoonnin jälkeen [#serialization-after-a-rebuild]

### Miksi julkinen kenttä palaa oletusarvoonsa koonnin jälkeen? [#public-field-reset-after-rebuild]

Unityn Inspector-ikkunassa asetettu arvo palautuu oletusarvoonsa CCK-koonnin jälkeen. Kenttä on `public`, mutta sen tyyppiä ei tueta, tai kyseessä on oma luokka tai tietuerakenne, jonka jotakin kenttää ei tueta (yksikin yksityinen kenttä ilman `[SerializeField]`-attribuuttia, automaattinen ominaisuus tai kenttä, jonka tyyppiä ei tueta, riittää siihen, että koko tyyppi ohitetaan). Vaihda tuettuun tyyppiin, lisää omaan tyyppiin `[Serializable]` ja `partial` ja korjaa sen kentät (katso [Serialisointi](serialization.md#your-own-classes-and-structs)).

### Miksi yksityinen kenttä menettää Inspectorissa asetetun arvonsa? [#private-field-loses-its-inspector-value]

Yksityinen kenttä saa pelissä oletusarvonsa Inspectorissa asetetun arvon sijaan. Lisää siihen `[SerializeField]` kuten Unityssä yleensä. Attribuutti tuo kentän näkyviin Inspectoriin ja siirtää sen arvon buildiin. Pelkkä `[WasmSerialized]` ei tuo kenttää näkyviin Inspectorissa, vaan siirtää buildiin arvon, joka kentällä on editorissa koontihetkellä. Kumpikaan attribuutti ei tallenna arvoja, joita skripti muuttaa ajon aikana. Kenttä palautuu koonnissa asetettuun arvoon jokaisella sisällön latauskerralla, joten säilytä käyntikertojen yli tarvittavat tiedot [tiedostotallennuksessa](file-storage.md).

### Miksi julkinen kenttä säilyttää arvonsa odottamatta? [#public-field-unexpectedly-keeps-a-value]

Myös päinvastainen tilanne on mahdollinen. Ajonaikaiselle tilalle tarkoitettu julkinen kenttä säilyttää editorissa olleen arvonsa, sillä julkiset kentät serialisoidaan oletusarvoisesti. Lisää kenttään `[NonWasmSerialized]`-attribuutti.

## Maailman käyttöoikeudet [#world-permissions]

### Miksi käyttöoikeuspyyntö ei koskaan tule näkyviin? [#the-permission-prompt-never-appears]

Peli näyttää enintään yhden käyttöoikeuspyynnön maailman latauskertaa kohti. Pyyntöä ei näytetä lainkaan, jos pyydetyt oikeudet vastaavat pelaajan maailmalle jo tallentamia valintoja. Tarkista seuraavat asiat järjestyksessä.

1. Skripti on maailmaskripti. Propissa tai avatarissa `WorldPermissions.Request` ei tee mitään.
2. Pyyntö tehdään metodissa `Start` tai myöhemmin. Peli saattaa hylätä metodista `Awake` tehdyn pyynnön tai pyynnön, joka tehdään maailman latautuessa saapuvan `OnWorldPermissionsChanged`-kutsun aikana.
3. Mikään muu skripti ei ole tehnyt pyyntöä aiemmin samalla käyntikerralla. Vain ensimmäinen pyynnön näkyviin tuova kutsu huomioidaan.
4. Pelaaja ei ole jo tallentanut vastausta, joka vastaa täsmälleen pyydettyjä oikeuksia. Poista maailman tietokansiosta `WasmPermissions.json`, jotta pyyntöä voi testata uudelleen (kansion sijainti on sivulla [Maailman käyttöoikeudet](world-permissions.md#testing)).
5. `Request` ei aiheuttanut poikkeusta. Jos kohdassa `HttpAllowedDomains` on verkkotunnus, jonka alussa ei ole `https://`, poikkeuksen viesti on `only https protocol is allowed in http api`.

### Miksi käyttöoikeuspyyntö näkyy jokaisella käyntikerralla? [#the-prompt-appears-on-every-visit]

Pelaajan tallentama vastaus eroaa pyynnöstä, joten pyyntö näytetään jokaisella käyntikerralla uudelleen. Pelaaja on joko poistanut jonkin oikeuden käytöstä tai `FileStorageStorageLimit` ei vastaa mitään liukusäätimen askelarvoa, jolloin tallennettu arvo ei voi koskaan vastata pyydettyä. Pyydä liukusäätimen arvoa vastaavaa kiintiötä, esimerkiksi 64 kt, 1 Mt tai 4 Mt. Katso sivun [Maailman käyttöoikeudet](world-permissions.md#asking) ohjeet pyynnön näyttämiseen vain kerran.

### Miksi `OnWorldPermissionsChanged` ei koskaan laukea? [#onworldpermissionschanged-never-fires]

Metodin nimessä on kirjoitusvirhe (oikea nimi on `OnWorldPermissionsChanged`), tai skripti on propissa tai toisen pelaajan avatarin kopiossa, joissa metodia ei kutsuta (avatarin käyttäjän oma kopio saa maailman tapahtuman, katso [Maailman käyttöoikeudet](world-permissions.md#props-and-avatars)). Metodia ei myöskään kutsuta, kun pelaaja painaa käyttöoikeuspyynnössä Ignore-painiketta. Sekä `void OnWorldPermissionsChanged()` että `void OnWorldPermissionsChanged(WorldPermissions granted)` toimivat yksityisinä tai julkisina metodeina. Peli kutsuu metodia kerran maailman latautuessa, vaikka oikeuksia ei olisi pyydetty. Määritä metodille joko ei yhtään parametria tai täsmälleen yksi `WorldPermissions`-parametri. Muuntyyppisellä parametrilla koonti onnistuu, mutta kutsu epäonnistuu tyyppimuunnosvirheeseen aina tapahtuman saapuessa.

### Miksi `Player.GetUserId()` palauttaa arvon `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Pelaaja ei ole myöntänyt User Identity -käyttöoikeutta tälle maailmalle, tai arvo luetaan `OnWorldPermissionsChanged`-kutsussa, joka seuraa pelaajan Apply-painikkeen painallusta. Tällöin lukukutsu palauttaa vielä edellisen valinnan mukaisen arvon. Lue arvo seuraavalla ruudulla.

## Tiedostotallennus [#file-storage]

### Miksi `FileStorage`-kutsut aiheuttavat poikkeuksen tai eivät tee mitään? [#filestorage-calls-throw-or-do-nothing]

Propissa tai avatarissa kutsuilla ei ole vaikutusta ja ne palauttavat tyhjiä arvoja ilman virheilmoitusta. Maailmassa ne aiheuttavat poikkeuksen, jonka viesti on "File Storage API is currently not permitted.", kunnes pelaaja sallii File Storage -käyttöoikeuden.

Siirrä tallennus maailmaskriptiin, jossa määritetään tiedot tallentava peliasiakas. Kutsu maailmaskriptissä metodia `WorldPermissions.Request(...)` metodissa `Start` ja käytä rajapintaa `FileStorage` vasta, kun `OnWorldPermissionsChanged` ilmoittaa oikeuden `FileStorageApiAllowed` myönnetyksi.

### Miksi ensimmäinen tallennus aiheuttaa poikkeuksen `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Pelaaja on sallinut File Storage -käyttöoikeuden, mutta uuden tiedoston kirjoittaminen aiheuttaa poikkeuksen `ArgumentNullException`. Samoin käy kutsuissa `ReadFile`, `GetFileSize` ja `DeleteFile`, jos annetulla nimellä ei ole tiedostoa. Nykyisessä pelin buildissa näin käy, ellei myös Read User Files -käyttöoikeutta (`FileStorageReadRawFiles`) ole myönnetty. Pyydä molempia oikeuksia ja tarkista tiedoston olemassaolo kutsulla `FileExists` ennen lukemista. Ongelma ei ilmene editorin CCK-testitilassa, koska CCK 4.0.3-Preview.2-WASM sisältää peliä uudemman tallennustoteutuksen. Kaikki erot on lueteltu sivulla [Tiedostotallennus](file-storage.md#differences-in-the-current-game-build).

### Miksi tallentaminen lakkaa toimimasta jonkin ajan kuluttua? [#saves-stop-working-after-a-while]

Kirjoitus aiheuttaa poikkeuksen, jonka viesti on "The directory size limit was reach..." tai "The max file limit was reached...". Maailman tallennettujen tiedostojen, niiden otsakkeiden ja pelin oman indeksitiedoston yhteiskoko ylittäisi pelaajan valitseman tallennuskiintiön, tai maailmalla on jo 1 000 tiedostoa. Kirjoita tarpeettomien tiedostojen tilalle vähemmän tietoa ja käytä samoja nimiä uudelleen uusien tiedostojen luomisen sijaan (ylikirjoituksessa huomioidaan vain kokojen erotus, eikä `DeleteFile` voi poistaa tallennettua tiedostoa nykyisessä pelin buildissa). Pidä tiedot tiiviissä muodossa tai pyydä suurempaa kiintiötä kutsulla `WorldPermissions.Request`. Pelaaja on myös saattanut pienentää kiintiötä maailman Permissions-sivulla.

### Miksi tallennettua tiedostoa ei enää löydy? [#a-saved-file-cannot-be-found-again]

Nimessä on ASCII-merkistöön kuulumattomia merkkejä, jotka nykyinen pelin build tallentaa mutta joiden perusteella se ei enää löydä tiedostoa. Vaihtoehtoisesti kaksi nimeä eroavat vain sellaisten merkkien osalta, joita Windows ei salli tiedostonimissä (kuten `/`). Peli poistaa nämä merkit, joten kyseessä on sama tiedosto. Käytä lyhyitä tiedostonimiä ja vain ASCII-merkkejä.

## Verkkoliikenne [#networking]

### Miksi `Networking.SendMessage` epäonnistuu ilman virheilmoitusta? [#networkingsendmessage-silently-fails]

Skripti lähettää viestin, mutta yksikään toinen peliasiakas ei vastaanota sitä. Viestin sisältö saattaa ylittää 8 113 tavua tai lähetysjono 256 kt, jolloin `Networking.WillMessageBeDropped(size)` palauttaa kummassakin tapauksessa arvon true (mittaa koko arvolla `BufferWriter.Position` arvon `Length` sijaan). Viestit voivat joutua odottamaan, koska lähetysvaranto on käytetty loppuun. Tämän näkee metodilla `Networking.NetworkCloggedPercentage()`. Kaikki `playerIds`-luettelon tunnisteet saattavat kuulua poistuneille pelaajille tai pelkästään paikalliselle pelaajalle. Oman viestin vastaanottaminen edellyttää argumenttia `loopback: true`. On myös mahdollista, ettei vastaanottajan kopiota sisällöstä ollut vielä ladattu viestin saapuessa.

Jaa viestin sisältö osiin, harvenna lähetyksiä, päivitä pelaajaluettelo tai anna myöhemmin latautuvien kopioiden pyytää tilatiedot ongelman syyn mukaan. Kaikki säännöt löytyvät sivulta [Verkkoliikenne](networking.md).

### Miksi avatarista lähetetyt viestit eivät saavu perille? [#messages-from-an-avatar-never-arrive]

Nykyisessä pelin buildissa avatarin käyttäjän oma kopio ei voi vaihtaa viestejä muiden kopioiden kanssa, koska se saa eri verkko-osoitteen. Siirrä verkkoliikennettä käyttävä logiikka propiin, jonka avatar tuo maailmaan. Syystä kerrotaan tarkemmin sivulla [Verkkoliikenne](networking.md#avatar-scripts).

### Miksi tapahtumankäsittelijät suoritetaan väärässä peliasiakkaassa? [#handlers-run-on-the-wrong-client]

Yhdelle peliasiakkaalle tarkoitettu logiikka suoritetaan kaikissa peliasiakkaissa tai ei yhdessäkään. Kaikki peliasiakkaat suorittavat saman skriptin, ja skriptin koodi määrää, mikä pelaaja vastaa tilasta. Jos suorituksen ehtona on `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, koodi ei suoritu missään. Nykyisessä pelin buildissa `GetInstanceOwner()` palauttaa objektin, joka ei vastaa todellista pelaajaa, joten vertailu on epätosi kaikissa peliasiakkaissa.

Valitse tilasta vastaava pelaaja skriptissä. Poimi jokaisessa peliasiakkaassa metodin `Player.GetAllPlayers()` palauttamasta luettelosta pelaaja, jolla on pienin verkkotunniste. Näin kaikki peliasiakkaat päätyvät samaan valintaan. Poistu metodista heti, ellei valittu pelaaja ole `LocalPlayer.PlayerObject`. Hyväksy vastaanotettu tila vain tältä pelaajalta. Sivulla [Verkkoliikenne](networking.md#authority-patterns) on apumetodi sekä ohjeet pelaajien liittymisen ja poistumisen käsittelyyn. Käytä propissa ehtoa `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, jotta tilasta vastaa propin maailmaan tuonut pelaaja.

## Unity-tapahtumat [#unityevents]

### Miksi UnityEvent-kutsut eivät tavoita skriptiä? [#unityevent-calls-do-not-reach-the-script]

Painike laukaisee tapahtuman, mutta skriptin metodia ei suoriteta. Syynä on yleensä jokin seuraavista.

| Syy | Korjaus |
| --- | --- |
| Metodilta puuttuu `[ExternallyVisible]`. | Lisää attribuutti. Ilman sitä koonti kytkee kutsun uudelleen, mutta skripti ei löydä metodia. |
| Metodi ei ole `public`. | Tee metodista julkinen. |
| Metodilla on enemmän kuin yksi parametri. Pysyvä kutsu välittää enintään yhden argumentin. | Käytä yhtä tyyppiä `int`, `float`, `string`, `bool` tai `Object` olevaa parametria tai jätä parametrit pois kokonaan. |
| Kutsua ei kytketty uudelleen koonnin aikana. | Kokoa sisältö uudelleen CCK:lla ja etsi kutsun kohdetta Console-ikkunan `[RewireUnityEvents]`-riveiltä. |

Sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) kerrotaan uudelleenkytkennästä ja Console-ikkunan rivien merkityksestä.

## Ongelman ilmoittaminen [#asking-for-help]

Ilmoita ongelmaraportissa CCK:n ja Unityn versiot sekä `CCKWasmProjectDescriptor`-asetukset, joita on muutettu. Liitä mukaan tarkka virherivi Unityn Console-ikkunasta (koontiongelmat) tai tiedostosta `Player.log` (ajonaikaiset ongelmat, tiedoston sijainti on sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md#where-the-log-is)). Mahdollisimman pieni skripti, jolla ongelma toistuu, auttaa selvittämään syyn. Vertaa skriptiä mielellään johonkin sivuston [esimerkeistä](/wasm/examples/).

## Aiheesta lisää [#related]

Sivulla [Käyttöoikeudet](permissions.md) kuvataan, mitä objekteja skripti saa käsitellä. Sivulla [Maailman käyttöoikeudet](world-permissions.md) käsitellään käyttöoikeuspyyntöä ja siihen annettavia vastauksia, sivulla [Tiedostotallennus](file-storage.md) tallennuksen erityispiirteitä ja sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) pysyvien kutsujen välittymistä skriptille.
