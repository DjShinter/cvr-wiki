---
title: Kääntäjän virheet ja virheenkorjaus
description: ChilloutVR:n WASM-skriptien virheet tarkistimen tunnisteista Unityn koontivirheisiin ja pelin lokimerkintöihin sekä niiden selvittäminen.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

WASM-skripti voi epäonnistua kolmessa eri vaiheessa. cvr.wikin tarkistin ilmoittaa C#-kääntäjän virhetunnisteet (`CS` ja `WASM`) sekä ChilloutVR:n omat tunnisteet (`CVR`). Unityn Console-ikkuna kertoo, mikä meni vikaan CCK:n kootessa moduulia, ja pelin `Player.log`-tiedosto tallentaa ajonaikaiset tapahtumat. Korjaa ensin kaikki tarkistimen ilmoittamat virheet ja selvitä sitten koontivirheet Unityn Console-ikkunasta. Jos skripti kääntyy mutta ei toimi, ota `Player.log` talteen ennen pelin uudelleenkäynnistystä.

## Virheiden lähteet [#where-errors-come-from]

Skripti tarkistetaan matkalla peliin kolmessa vaiheessa. Jokaisessa vaiheessa ongelmat ilmoitetaan eri paikassa.

| Vaihe | Ilmoituksen sijainti | Tunnisteet tai hakusanat | Mitä tarkistus havaitsee |
| --- | --- | --- | --- |
| 1. Tarkistin | [Skriptien tarkistin](validator.mdx), `POST https://cvr.wiki/api/validate` tai MCP-työkalu `validate_script` | `CS####`, `WASM####` (lähde `roslyn`) ja `CVR####` (lähde `cvr`) | C#-virheet, jotka ilmenevät käännettäessä CCK:n WASM-moduulin versiolla 0.0.86 ja sen lähdekoodigeneraattorilla, sekä ChilloutVR:n sääntöjen vastainen koodi, kuten puuttuvat rajapintasidonnat, vain maailmoissa käytettävät kutsut propeissa ja avatareissa, sisältösuodattimen poistamat komponentit ja puuttuva `partial` tai `[ExternallyVisible]`. |
| 2. CCK:n koonti Unityssä | Unityn Console-ikkuna ja sen jälkeen Script Compilation Failed -valintaikkuna | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Samat kääntäjän virheet kaikista koontiin kerätyistä skripteistä sekä työkaluketjun lataus- ja asennusongelmat. |
| 3. Ajo pelissä | `Player.log` pelin tietokansiossa | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` ja muut tunnisteet | Pelin hylkäämät kutsut, laskentabudjetin ylitykset, suojaukset, puuttuvat moduulit, maailman käyttöoikeudet, verkkovirheet ja skriptin omat `Debug.Log`-tulosteet. |

Käy vaiheet läpi tässä järjestyksessä. Tarkistimen ilmoittama `CS`- tai `WASM`-virhe estää myös CCK:n koonnin, koska molemmat perustuvat samaan käännökseen (paitsi jos tarkistettavista skripteistä puuttuu muiden käyttämä skripti, katso jäljempänä `CS0246`). `CVR`-tarkistukset ovat koontia tiukempia. Vain maailmoissa käytettävä kutsu kääntyy propin skriptissä mutta ei tee mitään, ja `System.IO.Path` aiheuttaa ilmoituksen `CVR0003`, vaikka koonti onnistuu. Skripti voi jäädä ajon aikana kokonaan toimettomaksi onnistuneesta koonnista huolimatta. Kun kaksi ensimmäistä vaihetta sujuvat virheittä, ongelmaa voi enää selvittää pelin lokista.

## ChilloutVR:n tarkistukset (CVR-tunnisteet) [#chilloutvr-checks-cvr-ids]

Tarkistin ilmoittaa nämä tunnisteet lähdemerkinnällä `source: "cvr"`. Kunkin tunnisteen merkitys pysyy samana. Automaattisessa tilassa tarkistuksissa käytetään taulukon ensimmäistä vakavuustasoa. Kun valittuna on sisältötyyppi (`world`, `prop` tai `avatar`), sisältötyyppikohtaisten tarkistusten (`CVR0101` alkaen tunnisteeseen `CVR0104` asti) vakavuustaso nousee taulukon toiseen arvoon.

| Tunniste | Vakavuustaso | Merkitys | Korjaus |
| --- | --- | --- | --- |
| `CVR0001` | Virhe | Sulku `{` `(` `[` on jäänyt auki tai merkkijonon, interpoloidun merkkijonon, merkkiliteraalin tai lohkokommentin loppumerkintä puuttuu. | Sulje ilmoituksessa osoitettu sulku tai literaali. Myöhemmät virheet katoavat usein samalla. |
| `CVR0002` | Virhe | `using` viittaa nimiavaruuteen, jota hiekkalaatikossa ei ole, esimerkiksi `System.IO`, `System.Net` tai `System.Runtime.InteropServices`. | Poista `using` ja sitä tarvitseva koodi. Korvaavia vaihtoehtoja on sivulla [Puuttuvat rajapinnat](api/not-exposed.md). |
| `CVR0003` | Virhe | Tyyppiä ei ole hiekkalaatikossa. Esimerkkejä ovat `UnityEngine.Application` ja `System.IO.File`. | Käytä vaihtoehtoa, jolle on sidonta, esimerkiksi maailmassa `FileStorage` tyypin `File` sijaan. |
| `CVR0004` | Virhe | `[DllImport]`. Moduuli ei voi ladata natiivikirjastoja. | Poista attribuutti. Natiivikoodin kutsumista ei tueta. |
| `CVR0005` | Varoitus | Reflektio: `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` tai `dynamic`. Koonti asettaa oletusarvoisesti asetuksen `IlcDisableReflection`. | Korvaa toiminto `switch`-rakenteella tai delegaattitaulukolla tai ota `enableReflection` käyttöön komponentissa `CCKWasmProjectDescriptor`, jolloin moduulin koko kasvaa. |
| `CVR0006` | Virhe | Luokka perii tyypin `MonoBehaviour`. | Peri sen sijaan `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Varoitus | Yksikään tiedoston luokka ei peri tyyppiä `WasmBehaviour`, joten CCK ei löydä koonnissa ajettavaa skriptiä. | Apuluokkia sisältävässä tiedostossa tämä on normaalia. Muussa tapauksessa määritä skriptin luokka perimään `WasmBehaviour`. |
| `CVR0008` | Varoitus | `WasmBehaviour`-luokalta tai attribuutilla `[WasmSerialized]` merkityltä tyypiltä puuttuu `partial`. | Määritä luokka muodossa `public partial class`. Tyypin `WasmBehaviour` tapauksessa myös käännös epäonnistuu virheeseen `CS0260`. |
| `CVR0009` | Varoitus | Unity-tapahtuma, jota WASM ei välitä skriptille, kuten `OnGUI` tai `OnApplicationQuit`. Tapahtumalla on vain tyhjä tynkä tyypissä `WasmBehaviour`. | Siirrä logiikka tapahtumaan, jonka peli välittää skriptille. Katso [Tapahtumat](events.md). |
| `CVR0010` | Tieto | Luettelee skriptin toteuttamat Unity-tapahtumat. | Korjausta ei tarvita. Tarkista, että luettelossa on kaikki skriptin tarvitsemat tapahtumat. Esimerkiksi väärin kirjoitettu tapahtuman nimi ei näy tässä luettelossa. |
| `CVR0011` | Tieto | Luettelee skriptin toteuttamat pelitapahtumat. | Sama kuin `CVR0010`. |
| `CVR0012` | Virhe | Kutsu CVR:n rajapintatyypin jäseneen, jota CCK:n tyngissä ei ole. Ilmoitus luettelee olemassa olevat metodit ja lähimmän vastineen. | Käytä jotakin luetelluista metodeista. Älä oleta dokumentoimattomia apumetodeja olevan olemassa. |
| `CVR0013` | Varoitus | Unityn tyyppi on skriptien käytettävissä, mutta peli ei tarjoa kyseistä jäsentä. Ilmoitus kertoo lähimmän vastineen. | Korjaa kirjoitusvirhe tai valitse sidottu jäsen [Rajapinnan sidonnat](api/bindings-surface.mdx) -sivulta. |
| `CVR0014` | Varoitus | Paikallisen muuttujan tyypillä ei ole sidontaa, eikä sitä ole CCK:ssa tai skriptin omissa määrittelyissä. | Lisää puuttuva `using` tai tarkista tyyppi yhdessä kaikkien skriptien kanssa (katso jäljempänä `CS0246`). |
| `CVR0015` | Varoitus | Sama ongelma kentän tyypissä. | Sama kuin `CVR0014`. |
| `CVR0016` | Tieto | Yksityisellä kentällä ei ole attribuuttia `[SerializeField]` tai `[WasmSerialized]`, joten kenttä ei saa arvoa editorista. Pelissä kenttä saa alustuksessa määritetyn arvon. | Lisää `[SerializeField]`, jos arvo on tarkoitus asettaa Inspector-ikkunassa. Pelkkä ajonaikainen tila ei tarvitse attribuuttia. Katso [Serialisointi](serialization.md). |
| `CVR0017` | Varoitus | Skripti viittaa tyyppiin `UnityEngine.UI.Button`. CCK:n WASM-moduulissa ei ole tyyppiä `Button`, joten tyyppiä `Button` olevan kentän tai muuttujan käyttö aiheuttaa myös CCK:n koonnissa virheen `CS0246`. | Kytke painikkeen On Click -tapahtuma attribuutilla `[ExternallyVisible]` merkittyyn metodiin Inspector-ikkunassa. Jos skriptin pitää muuttaa ominaisuutta `interactable`, määritä kentän tyypiksi `Selectable` ja vedä painike kenttään. |
| `CVR0018` | Tieto | Julkinen, ei-staattinen `void`-metodi, jolla on enintään yksi argumentti ja joka ei ole tapahtuma. Jos UnityEvent kutsuu metodia, se tarvitsee attribuutin `[ExternallyVisible]`. | Lisää `[ExternallyVisible]` jokaiseen metodiin, jota painike, vaihtovalinta tai `CVRInteractable` kutsuu. |
| `CVR0019` | Varoitus | Attribuutilla `[ExternallyVisible]` merkitty metodi ei ole julkinen. | Merkitse se määritteellä `public`. |
| `CVR0020` | Varoitus | Attribuutilla `[ExternallyVisible]` merkityllä metodilla on useampi kuin yksi argumentti. Pysyvät kutsut välittävät joko yhden argumentin tai eivät yhtään. | Käytä yhtä argumenttia, jonka tyyppi on `int`, `float`, `string`, `bool` tai `Object`. |
| `CVR0021` | Varoitus | Kutsun `TriggerScriptEvent("Name")` tai `SendCustomEvent("Name")` kohdemetodilta puuttuu `[ExternallyVisible]`, joten metodia ei löydy nimen perusteella. | Lisää `[ExternallyVisible]`. |
| `CVR0101` | Varoitus, virhe | Propissa tai avatarissa käytetään vain maailmoissa käytettävää rajapintaa. Skripti latautuu, mutta kutsu ei tee mitään ja palauttaa oletusarvot. | Rajaa kutsu ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD` tai siirrä logiikka maailmaan. |
| `CVR0102` | Varoitus, virhe | Sisältösuodatin poistaa tämän komponenttityypin kyseisestä sisältötyypistä, joten `GetComponent` ei koskaan löydä komponenttia. | Käytä kyseisessä sisältötyypissä sallittujen komponenttien luetteloon kuuluvaa komponenttia. |
| `CVR0103` | Tieto, virhe | Rajapinta aiheuttaa poikkeuksen tässä sisältötyypissä. Nykyisessä pelin buildissa tämä koskee avatarin skriptissä kaikkia jäseniä, joille tehdään käyttöoikeustarkistus. | Vältä kutsua kyseisessä sisältötyypissä. Katso [Käyttöoikeudet](permissions.md). |
| `CVR0104` | Tieto, varoitus | Rajapinta toimii tässä sisältötyypissä vain osittain. Komponentti joko säilyy vain paikallisen pelaajan avatarissa tai vain osa jäsenen ylikuormituksista toimii propeissa ja avatareissa (propissa toimii ainoastaan kahdeksan argumentin konstruktori `new Texture2D(...)`). | Käytä ilmoituksessa mainittua ylikuormitusta tai ota huomioon, että komponentti puuttuu muiden pelaajien kopioista. |

Vastauksen `success` on epätosi heti, jos kummasta tahansa lähteestä tulee yksikin virhetason diagnostiikkailmoitus. CVR-tarkistukset lukevat yhden tiedoston kerrallaan, joten toisessa skriptissä määritetyistä tyypeistä tulee ilmoitus `CVR0014` tai `CVR0015`, elleivät kaikki tiedostot sisälly samaan pyyntöön kentässä `files`.

## C#-kääntäjän virheet [#c-compiler-errors]

Lähteen `roslyn` diagnostiikkailmoitukset syntyvät, kun skripti käännetään CCK:n WASM-moduulia vasten. Unity ilmoittaa siis samat virheet CCK:n koonnin aikana. Taulukossa on sisällöntuottajien yleisimmin kohtaamia virheitä tarkistimen todellisine ilmoituksineen ja niiden syyt ChilloutVR:ssä.

| Tunniste | Ilmoitus (lyhennetty) | Syy ChilloutVR:ssä | Korjaus |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK:n lähdekoodigeneraattori lisää serialisointia ja tapahtumien välittämistä varten toisen `partial`-osan jokaiseen luokkaan, joka perii tyypin `WasmBehaviour`. | Kirjoita `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Kirjoitusvirhe tai jäsen, jota CCK:n WASM-moduulissa ei ole. Tarkistin antaa myös ilmoituksen `CVR0013` ja ehdottaa korjausta. | Käytä ehdotettua jäsentä tai tarkista [Rajapinnan sidonnat](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Staattinen jäsen, jota CVR:n rajapintatyypissä ei ole. Tarkistin antaa myös ilmoituksen `CVR0012`, jossa luetellaan olemassa olevat metodit. | Valitse metodi luettelosta. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Puuttuva `using` tai tyyppi, jonka määrittelevä toinen skripti ei ollut mukana käännöksessä. | Lisää `using`. Lähetä tarkistimelle kaikki skriptit kentässä `files`. Varmista Unityssä, että toinen skripti on liitetty hierarkiassa olevaan `WasmBehaviour`-komponenttiin tai että se sisältyy kenttään `includedScripts` komponentissa `CCKWasmProjectDescriptor`. Apuluokat, jotka eivät ole käyttäytymiskomponentteja, on lisättävä tähän kenttään. |
| `CS0103` | The name 'Application' does not exist in the current context | Määrittelemätön muuttuja tai Unityn tyyppi, jota sovitteessa ei ole. Unityn oma käännös editorissa hyväksyy sen, mutta WASM-käännös ei. Hiekkalaatikosta puuttuvista tyypeistä tulee myös ilmoitus `CVR0003`. | Määrittele muuttuja tai korvaa tyyppi sellaisella, jolle on sidonta. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Tavallinen tyyppivirhe, jonka syynä on usein väärä oletus CVR-metodin paluutyypistä. | Tarkista metodin allekirjoitus sivulta [CVR-rajapinta](api/cvr-bindings.md) ja tee tyyppimuunnos eksplisiittisesti. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-tapahtumat löytyvät tyypistä `WasmBehaviour` nimen perusteella, joten niitä ei ylikirjoiteta. | Poista `override` ja kirjoita `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Luokka perii tyypin `MonoBehaviour`, jonka sovitteessa ei ole parametritonta konstruktoria. Tarkistin antaa myös ilmoituksen `CVR0006`. Sama virhe ilmenee, jos attribuutilla `[WasmSerialized]` merkityn tyypin ainoa konstruktori ottaa parametreja, koska generoitu koodi kutsuu konstruktoria muodossa `new T()`. | Peri `WasmBehaviour` tai lisää serialisoitavaan tyyppiin julkinen parametriton konstruktori. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Attribuutilla `[WasmSerialized]` merkityllä tyypillä on yksityinen parametriton konstruktori. Tarkistin antaa myös ilmoituksen `WASM0001`. | Tee konstruktorista julkinen. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK:n lähdekoodigeneraattori ilmoittaa virheen, jos tyypin `WasmBehaviour` tai attribuutilla `[WasmSerialized]` merkityn tyypin parametriton konstruktori ei ole käytettävissä. Peli luo käyttäytymiskomponentit kutsulla `new T()`. | Poista konstruktori tai tee siitä julkinen. Sijoita alustuskoodi konstruktoria käyttämättä metodiin `Awake` tai `Start`. |

Varoitukset, kuten käyttämättömästä kentästä kertova `CS0169`, eivät keskeytä koontia. CCK:n WASM-moduulin version 0.0.86 lähdekoodigeneraattori määrittelee ainoastaan tunnisteen `WASM0001`.

## Koontivirheet Unityssä [#build-errors-in-unity]

Sisältöä koottaessa tai lähetettäessä CCK kerää skriptit, asentaa tarvittaessa työkaluketjun ja ajaa komennon `dotnet publish`. [Koontiprosessi](build-pipeline.md) kuvaa koonnin vaiheet ja generoidun projektin. Koontivirheen sattuessa tietoja ongelmasta saa seuraavista kohdista.

Edistymispalkki kertoo käynnissä olevan vaiheen. Installing .NET SDK, Installing WASI SDK ja Installing CCK Wasm Module tarkoittavat kertaluonteisia latauksia paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`. Käännöksen aikana näkyvät Compiling Wasm ja Compiling Scripts. Importing Compiled Wasm Module tarkoittaa, että käännös on valmis.

CCK lukee kääntäjän vakio- ja virhetulosteen rivi kerrallaan. Merkkijonon `: warning ` sisältävä rivi kirjataan varoituksena. Merkkijonon `: error ` sisältävä rivi kirjataan virheenä tunnisteesta riippumatta, joten myös `error CS`, `error NETSDK` ja lähdekoodigeneraattorin `error WASM0001` lasketaan virheiksi. Koonti epäonnistuu, jos tulosteessa on virherivi tai komennon `dotnet publish` paluukoodi on muu kuin 0. Tällöin CCK aiheuttaa poikkeuksen `WasmCompilationException`, joka sisältää paluukoodin ja kaikki tulosterivit varoituksia lukuun ottamatta. Sen jälkeen avautuu Script Compilation Failed -valintaikkuna, jossa lukee ”Check logs for more info.” Virheen syy löytyy punaisilta virheriveiltä ja poikkeuksen tekstistä.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Etsi tunniste yllä olevista taulukoista tai liitä skripti tarkistimeen, joka ilmoittaa saman virheen sekä sen rivi- ja sarakenumeron.

Muut kuin varoitus- ja virherivit eivät näy Console-ikkunassa, ellei CCK:n ohjauspaneelin Settings-välilehdellä ole valittu Verbose Wasm Build. Koontivirheen sattuessa ne kuitenkin sisältyvät poikkeuksen tekstiin. Jos käännös onnistuu mutta `Assets/WasmModule.wasm` puuttuu yhä tai tiedoston tuonti epäonnistuu, koonti keskeytyy poikkeukseen `FileNotFoundException`, joka ilmoittaa tiedoston nimen.

Ennen CCK:n versiota 4.0.3-Preview.2-WASM CCK tulkitsi virheiksi vain rivit `error CS` ja `error NETSDK` ja jätti paluukoodin huomiotta. Virheestä `WASM0001` huolimatta koonti saattoi silloin jatkua käyttämällä jo olemassa olevaa tiedostoa `Assets/WasmModule.wasm`. Vanhalla CCK-versiolla kootussa sisällössä voi siis olla vanhentunut moduuli tai moduuli voi puuttua. Jos skriptiin tehty muutos ei vaikuta pelissä tai peli kirjaa lokiin `No WasmModuleAsset found`, kokoa sisältö uudelleen nykyisellä CCK-versiolla.

Latausongelmasta kertovat ilmoitukset `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` tai `Failed to install latest CCK Wasm Module`. Ilmoituksen jälkeen näkyy poikkeus (yleensä latauksen aikainen verkkovirhe) ja sama valintaikkuna. Tarkista, että editori saa yhteyden osoitteisiin `dot.net`, `github.com` ja `files.chilloutvr.net`, ja käynnistä koonti uudelleen. CCK tarkistaa .NET-asennusskriptin ja WASI SDK:n purkavan `tar`-komennon paluukoodit. Jos jompikumpi epäonnistuu, syntyvään poikkeukseen sisältyvät komento, sen paluukoodi ja tuloste. Jos asennuksesta jää käyttökelvoton kansio, poista alikansio `local-dotnet` kansiosta `CVRBuildTools` ja käynnistä koonti uudelleen. Toimi samoin, jos ongelma koskee kansiota `wasi-sdk` tai `CCKWasmModule`. CCK asentaa työkaluketjun vain Unityn Windows- ja Linux-editoreissa. Jos ensimmäinen koonti jumittuu tai ilmenee virhe `NETSDK1005`, katso [vianmäärityksen koontia käsittelevä osio](troubleshooting.md#build-time).

CCK kirjaa koonnin aikana yhden `[RewireUnityEvents]`-rivin jokaisesta skriptiin kohdistuvasta pysyvästä UnityEvent-kutsusta, esimerkiksi `Door.Open() -> TriggerScriptEvent`. Jos painike ei tee mitään, etsi näistä riveistä sen kohdemetodi. Rivin lopussa oleva `-> no-op (disabled)` tai varoitus `Unhandled argument mode` kertoo syyn. [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) käsittelee itse kytkentöjen muuttamista.

CCK:n testitilassa moduuli suoritetaan editorissa ja sen `Debug.Log`-tulosteet näkyvät Unityn Console-ikkunassa. Testitila sopii nopeisiin tarkistuksiin, mutta varmista toiminta myös pelissä. Omistajuus ja käyttöoikeustarkistukset toimivat pelissä eri tavoin, etenkin avatarien skripteissä ([Käyttöoikeudet](permissions.md) selittää syyn). Myös tiedostotallennuksen toteutus on editorissa peliä uudempi ([Tiedostotallennus](file-storage.md#differences-in-the-current-game-build)).

## Ajonaikainen virheenkorjaus pelissä [#runtime-debugging-in-the-game]

Kun sisältö on pelissä, sekä peli että skripti kirjaavat ilmoituksensa Unityn pelilokiin. [Pelin lokit](/logs/) käsittelee lokia yleisesti. Tässä osiossa käsitellään WASM-skriptien lokimerkintöjä.

### Lokitiedoston sijainti [#where-the-log-is]

Pelin nykyinen build tallentaa tiedoston `Player.log` Unityn pysyvien tietojen hakemistoon, joka on ChilloutVR:ssä `ChilloutVR\ChilloutVR`-kansio hakemistossa `AppData\LocalLow`. Pelin omissa virheilmoituksissa tiedoston polku on `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Käyttöjärjestelmä | Kansio |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` siinä Steam-kirjastossa, johon peli on asennettu |

Unity luo jokaisella pelin käynnistyskerralla uuden `Player.log`-tiedoston ja nimeää edellisen uudelleen tiedostoksi `Player-prev.log`. Ota siis loki talteen ennen pelin uudelleenkäynnistystä. Yhden uudelleenkäynnistyksen jälkeen loki ongelman ilmenemisen ajalta on vielä tiedostossa `Player-prev.log`. Toisen uudelleenkäynnistyksen jälkeen se on poissa.

### Lokikansion avaaminen [#opening-the-logs-folder]

Päävalikossa on painike lokikansion avaamiseen. Avaa Settings, valitse Support ja paina Open Logs Folder. Windowsissa avautuu tällöin Resurssienhallinta, jossa `Player.log` on valittuna. Protonissa painike käynnistää Winen oman resurssienhallinnan, jolloin työpöydän tiedostonhallinta ei välttämättä avaudu. Avaa siksi yllä mainittu kansio suoraan.

### Lokin sisältö [#what-the-log-looks-like]

Pelin omissa lokiriveissä on aikaleima ja ilmoituksen kirjannut metodi, esimerkiksi `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Unityn `Debug`-luokan kirjaamilla riveillä ei ole aikaleimaa. Niitä seuraa usein muutama rivi kutsupinon tulostetta.

Metodeilla `Debug.Log`, `Debug.LogWarning` ja `Debug.LogError` on sidonnat kaikissa sisältötyypeissä. Ne välittävät tekstin muuttumattomana Unityn metodeille `Debug.Log`, `LogWarning` ja `LogError`. Lokirivistä ei selviä, mikä skripti sen kirjoitti, joten lisää jokaisen viestin alkuun helposti haettava tunniste, kuten `[Door]`. Kirjaa pelkän suorituskohdan lisäksi skriptin toiminnan kannalta olennaiset arvot (omistajakonteksti, pelaajatunnisteet ja kutsun `WorldPermissions.CurrentPermissions` tulos).

Kun peli hylkää kutsun tai kutsu epäonnistuu, peli kirjaa rivin `threw ... dispatching to the wasm module to handle.` ja välittää poikkeuksen skriptille. Kohdassa [Skriptin poikkeukset](#exceptions-in-your-script) on esimerkki tästä sekä ohje poikkeuksen sieppaamiseen.

### Skriptin poikkeukset [#exceptions-in-your-script]

Kun peli hylkää Unityn tai CVR:n rajapintakutsun tai kutsu epäonnistuu, lokiin kirjataan kutsun ja poikkeuksen tyypin nimet sekä itse poikkeus. Kutsun nimi on pelin sisäinen nimi skriptin tekemälle kutsulle. Esimerkiksi `FileStorage_fn_FileExists_1` tarkoittaa kutsua `FileStorage.FileExists` ja `Transform_set_position_1` ominaisuuden `transform.position` kirjoitusmetodia.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Seuraavaksi kutsu aiheuttaa poikkeuksen skriptissä. Se, minkä poikkeuksen `catch` saa, riippuu siitä, miten CCK kokosi moduulin.

| Build | Poikkeus, jonka `catch` saa |
| --- | --- |
| Release: Build & Test ja sisällön lähetys, ellei Enable Debugging ole käytössä | Pelin aiheuttamista poikkeuksista muodostuu aina `WasmScripting.WasmRemoteException`, joka sisältää pelin ilmoituksen lokissa mainitusta poikkeustyypistä riippumatta. Skriptin oman koodin aiheuttamat poikkeukset säilyttävät tyyppinsä. |
| Debug: CCK:n testitila Unityssä tai Enable Debugging komponentissa `CCKWasmProjectDescriptor` | Kaikki skriptissä aiheutuneet poikkeukset ovat kääreen sisällä. Varsinainen poikkeus on ominaisuudessa `InnerException`. Kääreen oma `Message` ei anna hyödyllistä tietoa, eikä tietylle poikkeustyypille määritetty `catch` koskaan täsmää. |

Sieppaa siis `Exception` ja lue `e.GetBaseException()`, joka palauttaa varsinaisen poikkeuksen kummassakin buildissa.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

Älä määritä tyyppiä `WasmRemoteException` tai `WasmAccessDeniedException` suoraan `catch`-lauseessa. Myös Unity kääntää skriptit CCK:n omaa rajapintaversiota vasten. Siinä ei ole tyyppiä `WasmRemoteException`, joten Unityn käännös epäonnistuu. WASM-koonnissa tyyppi `WasmAccessDeniedException` ei kuulu nimiavaruuteen `WasmScripting`, joten CCK:n koonti puolestaan epäonnistuu virheeseen `CS0246`.

Virheenkorjausbuild auttaa myös selvittämään sieppaamatta jääneitä poikkeuksia. Lokiin kirjattava virhe kertoo alkuperäisen poikkeuksen ja luettelee koodin lauseet, joiden kautta poikkeus kulki, tiedosto- ja rivitietoineen. Ota Enable Debugging käyttöön vianmäärityksen ajaksi ja poista asetus käytöstä ennen sisällön lähettämistä. Virheenkorjausbuildia ei optimoida, ja jokaisen lauseen suorittamiseen liittyy ylimääräistä työtä.

Jos skriptin koodi ei sieppaa poikkeusta, skriptien ajoympäristö sieppaa sen tapahtuman lopussa, kirjaa virheen lokiin ja sisällön ajo jatkuu. Ruuduittain välitettävissä tapahtumissa seuraukset eivät rajoitu yhteen käyttäytymiskomponenttiin. Jokainen käytössä oleva käyttäytymiskomponentti saa tapahtuman `Update` (samoin `LateUpdate`, `FixedUpdate` ja jälkivaiheiden tapahtumat) yhdellä kierroksella peräkkäin sellaisessa järjestyksessä, johon sisällöntuottaja ei voi vaikuttaa (katso [Suoritusjärjestys](events.md#execution-order)). Yhden komponentin poikkeus päättää kierroksen ja loput komponentit jäävät kyseisellä ruudulla ilman tapahtumaa. Sieppaa poikkeukset ruuduittain ajettavassa koodissa, joka tekee kutsuja pelin rajapintoihin. Tästä on kaksi poikkeusta. Ajoympäristö ei sieppaa tapahtuman `OnWorldPermissionsChanged` poikkeusta, joten tapahtuman välittäminen päättyy poikkeuksen aiheuttaneeseen skriptiin ja lokissa näkyy poikkeuksen sijaan `TrapException` (katso [Maailman käyttöoikeudet](world-permissions.md#when-your-script-learns-the-answer)). Poikkeus metodissa `OnAfterDeserialize`, konstruktorissa tai kentän alustuksessa pysäyttää koko moduulin (katso [Skriptien suoritus](architecture.md#when-your-script-throws)).

### Lokista haettavat rivit [#log-lines-to-search-for]

| Hakusana | Merkitys | Korjaus |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Kirjataan jokaisen maailman latautuessa ennen skriptien käynnistymistä. | Jos lokissa näkyy sen sijaan `World processing was done late`, katso kyseinen rivi. |
| `Registering wasm for` | Skriptejä sisältävää propia tai avataria alustetaan. | Jos rivi puuttuu, prop tai avatar lähetettiin ilman skriptejä. |
| `No WasmModuleAsset found on` | Sisältö on koottu skriptien kanssa, mutta käännetty moduuli puuttuu, joten yksikään sisällön skripti ei käynnisty. | Kokoa sisältö uudelleen nykyisellä CCK-versiolla ja korjaa kaikki sen ilmoittamat virheet yllä olevien ohjeiden mukaan. |
| `World processing was done late, WASM will not be available for this world.` | Peli ohitti koko maailman skriptien alustuksen. | Syy on skriptin ulkopuolella. Liity maailmaan uudelleen. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: skripti yritti muuttaa omaan maailmaansa, propiinsa tai avatariinsa kuulumatonta objektia. | Muuta vain skriptin omaan sisältöön kuuluvia objekteja. Katso [Käyttöoikeudet](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kutsu toimii vain omistajan peliasiakkaassa, esimerkiksi propin maailmaan tuoneen pelaajan pelissä. | Tarkista ensin `WasmUtils.GetOwnerContext()` tai lähetä omistajalle verkkoviesti. |
| `this script runs as None` | Avatarin skriptissä tehtiin käyttöoikeustarkistus. Nykyisessä pelin buildissa kaikki nämä tarkistukset epäonnistuvat. | Käytä avatarin skriptissä kutsuja, joille ei tehdä käyttöoikeustarkistusta, tai siirrä logiikka propiin tai maailmaan. |
| `File Storage API is currently not permitted.` | Maailma kutsui rajapintaa `FileStorage` ennen kuin pelaaja hyväksyi käyttöoikeuspyynnön. | Pyydä käyttöoikeutta kutsulla `WorldPermissions.Request` ja odota tapahtumaa `OnWorldPermissionsChanged`. Katso [Maailman käyttöoikeudet](world-permissions.md). |
| `only https protocol is allowed in http api` | Maailman käyttöoikeuspyyntö sisälsi osoitteen, joka ei käytä HTTPS-protokollaa. | Käytä vain osoitteita, joiden alussa on `https://`. |
| `WasmVM threw a trap exception:` | Kutsu keskeytyi sisällön käyttäytymiskomponenttien luomisen ja kenttien palauttamisen aikana. Sisällön skriptit merkitään kaatuneiksi, eivätkä ne enää saa tapahtumia. | Lue ilmoitus. Pidä konstruktorit ja kenttien alustukset lyhyinä. |
| `TrapException` | Kutsu keskeytyi, koska sen [laskentabudjetti](limits.md#compute-budget) ylittyi, skripti kohtasi kohtalokkaan virheen tai tapahtuman `OnWorldPermissionsChanged` poikkeus jäi sieppaamatta. Kesken koodin suorituksen tapahtuvasta budjetin ylityksestä ei palauduta. Jokainen myöhempi kyseiseen sisältöön kohdistuva kutsu aiheuttaa saman lokimerkinnän, kunnes sisältö ladataan uudelleen. | Jaa raskas työ usealle ruudulle ja sieppaa poikkeukset tapahtumassa `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Skripti kutsui tuhotun objektin jäsentä. | Tarkista `obj == null` (tai `obj.IsDestroyed()`) ennen tallennetun viitteen käyttöä. |
| `InvalidOperationException` ja `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` tai `Global shader properties must use an id` | Suojaus hylkäsi argumentit. | Noudata [suojausten](limits.md#guards) rajoja. |
| `NotImplementedException` | Kutsu on olemassa, mutta sen toteutus puuttuu tästä buildista. Esimerkkejä ovat `World.Name` ja `Player.SetOriginPosition`. | Käytä muuta toteutustapaa. Katso [CVR-rajapinta](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skripti kutsui metodia `CVRUtils.CrashVM()`, joka pysäyttää sisällön skriptit. | Ilmoitus on odotettu, jos pysäyttäminen oli tarkoituksellista. |
| `No WasmBehaviour Exists With Id:` | Sisältö pyysi käyttäytymiskomponenttia, jota moduulissa ei ole. Yleensä moduuli on skeneä vanhempi. | Kokoa sisältö uudelleen, jotta moduuli vastaa sisältöä. |
| `Destroying the wrapper.` | Skriptejä sisältävän objektin instanssin luominen epäonnistui, ja peli poisti objektin. | Lue seuraavaksi kirjattu poikkeus. |
| `Failed to stub unresolved import` | Peli ei pystynyt valmistelemaan jotakin moduulin käyttämää kutsua. | Kokoa sisältö uudelleen nykyisellä CCK-versiolla. |
| `Failed to load cached Wasm module` tai `Failed to cache Wasm module for asset` | Ainoastaan moduulin välimuistin käyttö epäonnistui. Moduuli käännetään sen sijaan sisältöpaketista. | Pelkkä ilmoitus on harmiton. |
| `[Outbound] Dropped` | Verkkoviestierän lähetys aiheutti poikkeuksen ja viestit katosivat. | Lähetä vähemmän viestejä. Katso [Verkkoliikenne](networking.md). |

Kaikista ongelmista ei synny lokimerkintää. Vain maailmoissa käytettävällä kutsulla ei ole vaikutusta propissa tai avatarissa. Yli 8 113 tavun kokoiset verkkoviestit sekä 256 kilotavun jonoon mahtumattomat viestit hylätään ilman lokimerkintää. UnityEvent-kutsua ei koskaan tehdä metodiin, jolta puuttuu `[ExternallyVisible]`, eikä pelaajan sivuuttamasta käyttöoikeuspyynnöstä tule mitään ilmoitusta. Tällaisten ongelmien selvittämiseen on käytettävissä vain tarkistin ja skriptiin lisätyt tunnisteelliset `Debug.Log`-rivit.

## Ohjeet tekoälyavustajille [#for-ai-assistants]

Noudata seuraavia vaiheita aina, kun kirjoitat käyttäjälle ChilloutVR-skriptejä tekoälyavustajana.

1. Kysy tai selvitä muuten, mihin sisältötyyppiin skripti tulee (maailma, prop tai avatar). Sisältötyyppi ratkaisee, mitkä rajapinnat toimivat.
2. Kirjoita skripti käyttäen ainoastaan dokumentoitua rajapintaa. Tarkista kaikki CVR:n ja Unityn jäsenet [Rajapinnan sidonnat](api/bindings-surface.mdx) -sivun selaimesta, [CVR-rajapinta](api/cvr-bindings.md) -sivulta tai tarkistimesta. Älä keksi rajapintoja, ylikuormituksia tai apumetodeja.
3. Jos cvr.wikiin saa yhteyden, tarkista skripti. Kutsu MCP-palvelimen työkalua `validate_script` osoitteessa `https://cvr.wiki/api/mcp` tai lähetä pyyntö `POST https://cvr.wiki/api/validate`. Ilmoita asiakkaan nimi otsakkeessa `User-Agent` ja aseta kentän `target` arvoksi kyseinen sisältötyyppi. Lähetä toisiinsa viittaavat skriptit yhdessä kentässä `files`. Korjaa kaikki virhetason diagnostiikkailmoitusten ongelmat ja toista tarkistus, kunnes `success` on tosi. Jos kentän `compiler` arvo on `unavailable`, kerro, ettei C#-käännöstä voitu tarkistaa.
4. Jos cvr.wikiin ei saa yhteyttä, vältä toistuvia yhteysyrityksiä. Monet tekoälytyökalujen hiekkalaatikot sallivat yhteydet vain ennalta määritettyihin sivustoihin, joten pyyntö epäonnistuu jo ennen kuin se poistuu ajoympäristöstä. Anna skripti käyttäjälle ja pyydä liittämään se [skriptien tarkistimeen](validator.mdx) sekä lähettämään tarkistimen ilmoittamat virheet. Claude.ai:ssa käyttäjä voi vaihtoehtoisesti lisätä asetuksiin verkkotunnuksen `cvr.wiki` sallittujen verkkotunnusten luetteloon tai osoitteen `https://cvr.wiki/api/mcp` mukautetuksi liitännäksi.
5. Lue myös varoitukset. Tunnisteet `CVR0101`, `CVR0102` ja `CVR0103` tarkoittavat, että skripti kääntyy mutta jää tietyssä sisältötyypissä toimettomaksi tai epäonnistuu. Tunnisteet `CVR0018` ja `CVR0021` viittaavat puuttuvaan attribuuttiin `[ExternallyVisible]`.
6. Kerro käyttäjälle kentän `summary` perusteella, missä sisältötyypeissä skripti toimii ja mitä Inspector-ikkunassa on määritettävä (UnityEvent-kytkennät, `includedScripts`, maailman käyttöoikeudet).

Jos käyttäjä kertoo, että skripti kääntyy mutta ei toimi pelissä, pyydä loki ennen syyn arviointia.

1. Kysy, onko skripti maailmassa, propissa vai avatarissa ja omistaako käyttäjä sisällön (onko hän tuonut propin maailmaan tai lähettänyt maailman). Selvitä, mitä käyttäjä odotti tapahtuvan ja mitä todellisuudessa tapahtui.
2. Anna käyttäjälle ohjeet lokin talteenottoon käyttämällä alla olevaa viestiä.
3. Etsi lokista [yllä olevan taulukon](#log-lines-to-search-for) rivit, skriptiin kirjoitettujen `Debug.Log`-viestien tunnisteet sekä luokkien ja metodien nimet.
4. Jos lokista ei selviä vian syy, lisää tunnisteellisia `Debug.Log`-rivejä ongelmakohdan ympärille skriptiin, tarkista skripti uudelleen ja pyydä uusi loki.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Tarkistin ei näe skeneä, Inspectorin kytkentöjä eikä muita pelaajia, joten älä väitä skriptin toimivan pelkän onnistuneen käännöksen perusteella. Suosittele vain rajapintoja, jotka löytyvät Rajapinnan sidonnat -sivun selaimesta tai tarkistimesta. Lainaa käyttäjälle lokista vain ongelman kannalta olennaiset rivit.

## Aiheesta lisää [#related]

[Skriptien tarkistin](validator.mdx) sisältää editorin ja sen rajapintaviitteen. [Vianmääritys](troubleshooting.md) kokoaa yleiset ongelmat oireittain. [Koontiprosessi](build-pipeline.md) kuvaa koonnin kulun. Lokirivien taustalla olevia ajonaikaisia sääntöjä käsitellään sivuilla [Rajoitukset](limits.md), [Käyttöoikeudet](permissions.md), [Ajonaikainen elinkaari](runtime-lifecycle.md) ja [Verkkoliikenne](networking.md). Tekoälytyökalujen ohjeet ovat sivulla [Skriptien kirjoittaminen tekoälyn avulla](ai-assisted-authoring.md).
