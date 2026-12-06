---
title: Kääntäjän virheet ja virheenkorjaus
description: ChilloutVR:n WASM-skriptien virheiden selvittäminen tarkistimen tunnisteiden, Unityn koontitulosteiden ja pelin lokin avulla.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

WASM-skriptin virheet voivat tulla ilmi tarkistuksessa, koonnissa tai vasta pelissä. cvr.wikin tarkistin näyttää C#-käännöksen virhetunnisteet (`CS` ja `WASM`) sekä ChilloutVR:n tarkistusten tunnisteet (`CVR`). Unityn Console-ikkunasta selviää, miksi moduulin koonti CCK:ssa epäonnistui, ja pelin lokitiedostoon `Player.log` kirjataan, mitä skriptin ajon aikana tapahtuu. Korjaa ensin kaikki tarkistimen ilmoittamat virheet ja etsi vasta sitten mahdollisia koontivirheitä Unityn Console-ikkunasta. Jos skripti kääntyy mutta ei toimi pelissä, ota `Player.log` talteen ennen pelin käynnistämistä uudelleen.

## Virheiden lähteet [#where-errors-come-from]

Skripti tarkistetaan kolmessa vaiheessa, ja kunkin vaiheen ilmoitukset löytyvät eri paikasta.

| Vaihe | Mistä näet ilmoitukset | Tunnisteet tai hakusanat | Mitä tarkistetaan |
| --- | --- | --- | --- |
| 1. Tarkistin | [Skriptitarkistin](validator.mdx), `POST https://cvr.wiki/api/validate` tai MCP-työkalu `validate_script` | `CS####`, `WASM####` (lähde `roslyn`) ja `CVR####` (lähde `cvr`) | C#-virheet, jotka ilmenevät, kun skripti käännetään CCK:n WASM-moduulin 0.0.86 ja sen lähdekoodigeneraattorin kanssa. Lisäksi tarkistin valvoo ChilloutVR:n sääntöjä. Se tunnistaa rajapinnat, joilta puuttuu sidonta, vain maailmoissa käytettävät kutsut esineissä ja avatareissa, sisällöstä poistettavat komponentit sekä puuttuvat määreet `partial` ja `[ExternallyVisible]`. |
| 2. CCK:n koonti Unityssä | Unityn Console-ikkuna ja sen jälkeen Script Compilation Failed -valintaikkuna | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Samat kääntäjän virheet kaikista koontiin kerätyistä skripteistä sekä työkaluketjun lataus- ja asennusongelmat. |
| 3. Ajo pelissä | `Player.log` pelin tietokansiossa | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` ja muut ilmoitukset | Käyttöoikeustarkistukset, laskentabudjetin ylitykset, suojaukset, puuttuvat moduulit, maailman käyttöoikeudet, verkkovirheet ja omat `Debug.Log`-tulosteesi. |

Käy vaiheet läpi tässä järjestyksessä, sillä tarkistuksessa hylätty skripti ei läpäise CCK:n koontiakaan. Kun tarkistus ja koonti onnistuvat mutta skripti ei silti tee pelissä mitään, syytä voi etsiä enää pelin lokista.

## ChilloutVR:n tarkistukset (CVR-tunnisteet) [#chilloutvr-checks-cvr-ids]

Tarkistin ilmoittaa nämä tunnisteet merkinnällä `source: "cvr"`, ja kukin tunniste tarkoittaa aina samaa asiaa. Automaattitilassa tarkistin käyttää taulukon ensimmäistä vakavuustasoa. Kun sisältötyyppi (`world`, `prop` tai `avatar`) valitaan erikseen, tarkistin käyttää taulukon jälkimmäistä, korkeampaa vakavuustasoa sisältötyypin tarkistuksissa tunnisteesta `CVR0101` tunnisteeseen `CVR0104`.

| Tunniste | Vakavuustaso | Merkitys | Korjaus |
| --- | --- | --- | --- |
| `CVR0001` | Virhe | Sulkumerkiltä `{` `(` `[` puuttuu pari tai merkkijono, interpoloitu merkkijono, merkkiliteraali tai lohkokommentti jää kesken. | Lisää ilmoituksen osoittamaan kohtaan puuttuva sulkumerkki tai literaalin lopetusmerkki. Myöhemmät virheet häviävät usein samalla. |
| `CVR0002` | Virhe | `using` viittaa nimiavaruuteen, jota hiekkalaatikko ei tarjoa, esimerkiksi `System.IO`, `System.Net` tai `System.Runtime.InteropServices`. | Poista `using` ja sitä tarvitseva koodi. Katso korvaavat rajapinnat sivulta [Puuttuvat rajapinnat](api/not-exposed.md). |
| `CVR0003` | Virhe | Hiekkalaatikosta puuttuva tyyppi, kuten `UnityEngine.Application` tai `System.IO.File`. | Käytä tyyppiä, jolle on sidonta. Maailmassa voit esimerkiksi korvata tyypin `File` tyypillä `FileStorage`. |
| `CVR0004` | Virhe | `[DllImport]`. Moduuli ei voi ladata natiivikirjastoja. | Poista attribuutti. Yhteiskäyttöä natiivikoodin kanssa ei tueta. |
| `CVR0005` | Varoitus | Reflektio, esimerkiksi `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` tai `dynamic`. Oletuskoonnissa on käytössä `IlcDisableReflection`. | Korvaa reflektio `switch`-rakenteella tai delegaattitaulukolla. Voit myös ottaa käyttöön asetuksen `enableReflection` komponentissa `CCKWasmProjectDescriptor`, jolloin moduulista tulee suurempi. |
| `CVR0006` | Virhe | Luokka perii luokan `MonoBehaviour`. | Peri luokka `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Varoitus | Mikään tiedoston luokka ei peri luokkaa `WasmBehaviour`, joten koonti ei löydä tiedostosta mitään ajettavaa. | Aputiedostossa tämä on normaalia. Muussa tapauksessa peri skriptiluokassa `WasmBehaviour`. |
| `CVR0008` | Varoitus | Luokalta `WasmBehaviour` tai tyypiltä, jolla on `[WasmSerialized]`, puuttuu määre `partial`. | Käytä määritystä `public partial class`. Jos määre puuttuu `WasmBehaviour`-luokalta, kääntäjä ilmoittaa myös virheen `CS0260`. |
| `CVR0009` | Varoitus | WASM ei välitä kyseistä Unity-tapahtumaa, esimerkiksi `OnGUI` tai `OnApplicationQuit`. Luokassa `WasmBehaviour` sille on tyhjä tynkä. | Siirrä logiikka tapahtumaan, jonka WASM välittää. Katso [Tapahtumat](events.md). |
| `CVR0010` | Tieto | Luettelee skriptin toteuttamat Unity-tapahtumat. | Korjausta ei tarvita. Tarkista, että kaikki odottamasi tapahtumat ovat luettelossa. Väärin kirjoitettu nimi jää pois. |
| `CVR0011` | Tieto | Luettelee skriptin toteuttamat pelitapahtumat. | Sama kuin kohdassa `CVR0010`. |
| `CVR0012` | Virhe | Skripti kutsuu CVR-rajapinnan jäsenmetodia, joka puuttuu CCK:n tyngistä. Ilmoitus luettelee käytettävissä olevat metodit ja lähimmän vastineen. | Käytä jotakin luetelluista metodeista. Älä oleta, että muita apumetodeja on olemassa. |
| `CVR0013` | Varoitus | Unity-tyypillä on sidonta, mutta pelin sidontaluokka ei tarjoa kyseistä jäsentä. Ilmoitus kertoo lähimmän vastineen. | Korjaa kirjoitusvirhe tai valitse sidottu jäsen sivulta [Rajapinnan sidonnat](api/bindings-surface.mdx). |
| `CVR0014` | Varoitus | Paikallisen muuttujan tyypillä ei ole sidontaa, eikä tyyppi löydy CCK:sta tai skriptin määrityksistä. | Lisää puuttuva `using` tai tarkista tyyppi lähettämällä kaikki skriptisi yhdessä (katso `CS0246` alempana). |
| `CVR0015` | Varoitus | Sama ongelma koskee kentän tyyppiä. | Sama kuin kohdassa `CVR0014`. |
| `CVR0016` | Tieto | Yksityisellä kentällä ei ole attribuuttia `[WasmSerialized]`. Sen arvo ei säily serialisoinnissa. | Lisää `[WasmSerialized]`, jos arvon pitää säilyä. Muuten voit ohittaa ilmoituksen. Katso [Serialisointi](serialization.md). |
| `CVR0017` | Varoitus | Käyttöliittymätyyppi, jolla ei ole omaa sidontaluokkaa. Esimerkiksi `UnityEngine.UI.Button` tai `TMP_InputField`. | Kytke käyttöliittymä skriptiin Inspectorissa pysyvillä UnityEvent-kutsuilla. Älä kutsu käyttöliittymätyypin metodeja skriptistä. |
| `CVR0018` | Tieto | Julkinen, ei-staattinen `void`-metodi, joka ottaa enintään yhden argumentin ja jota ei käsitellä tapahtumana. Jos UnityEvent kutsuu metodia, se tarvitsee attribuutin `[ExternallyVisible]`. | Lisää `[ExternallyVisible]` jokaiseen metodiin, jota painike, vaihtovalinta tai `CVRInteractable` kutsuu. |
| `CVR0019` | Varoitus | Attribuutti `[ExternallyVisible]` on metodilla, joka ei ole julkinen. | Lisää metodille määre `public`. |
| `CVR0020` | Varoitus | Attribuutti `[ExternallyVisible]` on metodilla, joka ottaa useita argumentteja. Pysyvä kutsu välittää enintään yhden argumentin. | Määritä metodille yksi argumentti, jonka tyyppi on `int`, `float`, `string`, `bool` tai `Object`. |
| `CVR0021` | Varoitus | Kutsussa `TriggerScriptEvent("Name")` tai `SendCustomEvent("Name")` nimetystä metodista puuttuu `[ExternallyVisible]`, joten tapahtuman välitys ei löydä metodia nimellä. | Lisää `[ExternallyVisible]`. |
| `CVR0101` | Varoitus, virhe | Vain maailmoissa käytettävää rajapintaa kutsutaan esineessä tai avatarissa. Skripti latautuu, mutta kutsu ei tee mitään ja palauttaa oletusarvot. | Rajaa kutsu ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD` tai siirrä logiikka maailmaan. |
| `CVR0102` | Varoitus, virhe | Komponenttityyppi poistetaan tästä sisältötyypistä, joten `GetComponent` ei löydä sitä. | Käytä komponenttia, joka on sisältötyypin sallittujen luettelossa. |
| `CVR0103` | Tieto, virhe | Rajapinta heittää poikkeuksen tässä sisältötyypissä. Nykyisessä pelin koontiversiossa tämä koskee avatarin skriptissä kaikkia jäseniä, joille tehdään käyttöoikeustarkistus. | Vältä kutsua kyseisessä sisältötyypissä. Katso [Käyttöoikeudet](permissions.md). |
| `CVR0104` | Tieto, varoitus | Komponentti säilyy vain omassa avatarissasi. | Ota huomioon, että muiden pelaajien kopioista komponentti puuttuu. |
| `CVR0105` | Tieto, varoitus | Esineitä ja avatareja varten on sidonta vain osalle jäsenen ylikuormituksista. Nykyisessä pelin koontiversiossa tällaisia jäseniä ei ole, joten ilmoitusta ei pitäisi näkyä. | Käytä tyyppisivulla mainittua ylikuormitusta tai siirrä kutsu maailman skriptiin. |

Vastauksen `success` on epätosi, jos jompikumpi lähde antaa edes yhden virhetason diagnostiikkailmoituksen. Koska CVR-tarkistukset käsittelevät yhden tiedoston kerrallaan, toisessa skriptissä määritelty tyyppi aiheuttaa ilmoituksen `CVR0014` tai `CVR0015`. Lähetä kaikki tiedostot yhdessä kentässä `files`, jotta tarkistin löytää myös muissa skripteissä määritellyt tyypit.

## C#-kääntäjän virheet [#c-compiler-errors]

Tarkistin käyttää skriptin kääntämiseen CCK:n WASM-moduulia, joten lähteen `roslyn` diagnostiikkailmoituksissa näkyvät samat virheet kuin CCK:n koonnissa Unityssä. Taulukkoon on koottu yleisimmät virheet, tarkistimen ilmoitustekstit ja virheiden syyt ChilloutVR:ssä.

| Tunniste | Ilmoitus (lyhennetty) | Syy ChilloutVR:ssä | Korjaus |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK:n lähdekoodigeneraattori lisää jokaiseen `WasmBehaviour`-luokkaan toisen `partial`-osan serialisointia ja tapahtumien välitystä varten. | Kirjoita `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Kirjoitusvirhe tai sovitekokoonpanoista puuttuva jäsen. Näet myös ilmoituksen `CVR0013` ja korjausehdotuksen. | Käytä ehdotettua jäsentä tai tarkista [Rajapinnan sidonnat](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Staattinen jäsen puuttuu CVR-rajapinnan tyypistä. Ilmoitus `CVR0012` luettelee käytettävissä olevat metodit. | Valitse metodi luettelosta. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Puuttuva `using` tai tyyppi, joka on määritetty toisessa, käännöksen ulkopuolelle jääneessä skriptissä. | Lisää `using`. Lähetä tarkistimeen kaikki skriptit kentässä `files`. Varmista Unityssä, että toinen skripti on hierarkiassa `WasmBehaviour`-komponentissa tai että se on lueteltu komponentin `CCKWasmProjectDescriptor` kentässä `includedScripts`. Apuluokat, jotka eivät ole käyttäytymiskomponentteja, on lisättävä tähän kenttään. |
| `CS0103` | The name 'Application' does not exist in the current context | Muuttujaa ei ole määritetty tai Unity-tyyppi puuttuu sovitteesta. Unityn editori kääntää koodin, mutta WASM-käännös epäonnistuu. Hiekkalaatikosta puuttuvista tyypeistä tulee myös `CVR0003`. | Määritä muuttuja tai käytä tyyppiä, jolle on sidonta. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Tyyppivirhe. Usein syynä on väärä oletus CVR-metodin paluutyypistä. | Tarkista metodin allekirjoitus sivulta [CVR:n isäntäfunktiot](api/cvr-bindings.md) ja tee tyyppimuunnos eksplisiittisesti. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Luokan `WasmBehaviour` Unity-tapahtumat haetaan nimellä, joten niitä ei ylikirjoiteta. | Poista `override` ja kirjoita `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Luokka perii luokan `MonoBehaviour`, jonka sovitteessa ei ole parametritonta konstruktoria. Näet myös ilmoituksen `CVR0006`. Sama virhe tulee, jos tyypin ainoa konstruktori ottaa parametreja ja tyypillä on attribuutti `[WasmSerialized]`, koska generoitu koodi kutsuu konstruktoria muodossa `new T()`. | Peri `WasmBehaviour` tai lisää serialisoitavaan tyyppiin julkinen parametriton konstruktori. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Tyypillä, jolla on attribuutti `[WasmSerialized]`, on yksityinen parametriton konstruktori. Näet myös ilmoituksen `WASM0001`. | Tee konstruktorista julkinen. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK:n lähdekoodigeneraattori ilmoittaa virheestä, jos tyypin `WasmBehaviour` tai attribuutilla `[WasmSerialized]` merkityn tyypin parametriton konstruktori ei ole käytettävissä. Peli luo käyttäytymiskomponentit kutsulla `new T()`. | Poista konstruktori tai tee siitä julkinen. Siirrä alustuskoodi konstruktorista metodiin `Awake` tai `Start`. |

Koonti jatkuu varoituksista huolimatta, vaikka kääntäjä esimerkiksi ilmoittaisi käyttämättömästä kentästä tunnisteella `CS0169`. CCK:n WASM-moduulin versiossa 0.0.86 lähdekoodigeneraattori määrittelee vain tunnisteen `WASM0001`.

## Koontivirheet Unityssä [#build-errors-in-unity]

Kun sisältö kootaan tai lähetetään, CCK kerää skriptit ja asentaa tarvittaessa työkaluketjun ennen kuin se ajaa komennon `dotnet publish`. [Koontiprosessi](build-pipeline.md) kuvaa koonnin vaiheet ja siinä luotavan projektin. Koontivirheistä kertovat Unityn Console-ikkunan tulosteet ja valintaikkuna.

Edistymispalkki kertoo, missä vaiheessa koonti on. Tekstit ”Installing .NET SDK”, ”Installing WASI SDK” ja ”Installing CCK Wasm Module” näkyvät kertaluonteisten latausten aikana, kun CCK tallentaa paketit paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`. Käännöksen aikana palkissa näkyvät ”Compiling Wasm” ja ”Compiling Scripts”. Kun tekstiksi vaihtuu ”Importing Compiled Wasm Module”, käännös on valmis.

Kokoonpanoon `Assembly-CSharp-Editor.dll` kuuluva `WasmBuildUtility` lukee kääntäjän vakio- ja virhetulosteen rivi kerrallaan. Se kirjaa merkkijonon `: warning ` sisältävät rivit varoituksiksi ja merkkijonon `: error ` sisältävät rivit virheiksi tunnisteesta riippumatta, joten virheiksi lasketaan niin `error CS` ja `error NETSDK` kuin lähdekoodigeneraattorin `error WASM0001`. Jos tulosteessa on virherivi tai komennon `dotnet publish` paluukoodi poikkeaa nollasta, koonti keskeytyy poikkeukseen `WasmCompilationException`, joka sisältää paluukoodin sekä kaikki tulosterivit varoituksia lukuun ottamatta. Tämän jälkeen avautuvassa Script Compilation Failed -valintaikkunassa lukee ”Check logs for more info.” Valintaikkuna ohjaa lokiin, sillä virheen syy selviää punaisilta virheriveiltä ja poikkeuksen tekstistä.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Etsi tunnistetta edeltävistä taulukoista tai liitä skripti tarkistimeen, joka ilmoittaa saman virheen ja kertoo, millä rivillä ja missä sarakkeessa se on.

Ota CCK:n ohjauspaneelin Settings-välilehdellä käyttöön Verbose Wasm Build, jotta Unityn Console-ikkunassa näkyvät varoitusten ja virheiden lisäksi muutkin tulosterivit. Jos koonti epäonnistuu, muut tulosterivit sisältyvät poikkeuksen tekstiin asetuksesta riippumatta. Jos käännös onnistuu mutta `Assets/WasmModule.wasm` puuttuu edelleen tai sen tuonti epäonnistuu, koonti keskeytyy poikkeukseen `FileNotFoundException`, joka ilmoittaa tiedoston nimen.

CCK:n versiota 4.0.3-Preview.2-WASM edeltävissä versioissa koonti tulkitsi virheiksi vain rivit `error CS` ja `error NETSDK` eikä tarkistanut paluukoodia. Siksi koonti jatkui virheestä `WASM0001` huolimatta ja käytti tiedostoa `Assets/WasmModule.wasm`, jos se oli jo olemassa. Vanhalla CCK-versiolla kootussa sisällössä voi sen vuoksi olla vanhentunut moduuli, tai moduuli voi puuttua kokonaan. Kokoa sisältö uudelleen nykyisellä CCK-versiolla, jos skriptiin tehty muutos ei näy pelissä tai lokissa lukee `No WasmModuleAsset found`.

Latausongelma näkyy ilmoituksena `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` tai `Failed to install latest CCK Wasm Module`. Ilmoitusta seuraa poikkeus, joka johtuu yleensä latauksen aikaisesta verkkovirheestä, ja sen jälkeen avautuu sama valintaikkuna. Tarkista, että editori saa yhteyden osoitteisiin `dot.net`, `github.com` ja `files.chilloutvr.net`, ja käynnistä koonti uudelleen. CCK tarkistaa sekä .NET-asennusskriptin että WASI SDK:n purkavan `tar`-komennon paluukoodin. Jos jompikumpi komento epäonnistuu, poikkeuksessa näkyvät komento, sen paluukoodi ja tuloste. Jos asennuskansio jää käyttökelvottomaksi, poista `local-dotnet`-alikansio kansiosta `CVRBuildTools` ja käynnistä koonti uudelleen. Toimi samoin, jos ongelma on kansiossa `wasi-sdk` tai `CCKWasmModule`. CCK voi asentaa työkaluketjun vain Unity-editorin Windows- ja Linux-versioissa. Katso [vianmäärityksen koontia käsittelevä osio](troubleshooting.md#build-time), jos ensimmäinen koonti pysähtyy tai tulosteessa näkyy `NETSDK1005`.

CCK kirjaa koonnin aikana jokaisesta skriptiin kohdistuvasta pysyvästä UnityEvent-kutsusta oman `[RewireUnityEvents]`-rivin, esimerkiksi `Door.Open() -> TriggerScriptEvent`. Etsi näiltä riveiltä painikkeen kutsuma metodi, jos painikkeella ei ole vaikutusta. Rivin lopussa näkyvä `-> no-op (disabled)` tai varoitus `Unhandled argument mode` kertoo, miksi kutsu ei toimi. Sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) kuvataan, miten CCK vaihtaa kutsujen kohteet.

CCK:n testitila sopii nopeaan tarkistukseen, sillä moduuli suoritetaan editorissa ja `Debug.Log`-tulosteet näkyvät Unityn Console-ikkunassa. Varmista skriptin toiminta myös pelissä, jossa omistajuus ja käyttöoikeustarkistukset toimivat eri tavoin kuin editorissa, etenkin avatarien skripteissä. Erojen syyt selitetään [Käyttöoikeudet](permissions.md)-sivulla.

## Ajonaikainen virheenkorjaus [#runtime-debugging-in-the-game]

Kun sisältö on pelissä, Unity kirjaa pelilokiin kaikki isännän ja WASM-skriptin ilmoitukset. Loki kuvataan yleisesti sivulla [Pelin lokit](/logs/).

### Lokitiedoston sijainti [#where-the-log-is]

Pelin nykyinen build tallentaa tiedoston `Player.log` Unityn pysyvien tietojen kansioon. ChilloutVR:ssä lokikansio on `ChilloutVR\ChilloutVR` hakemistossa `AppData\LocalLow`, ja pelin omissa virheilmoituksissa lokitiedoston polku on `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Käyttöjärjestelmä | Kansio |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` siinä Steam-kirjastossa, johon peli on asennettu |

Unity luo jokaisella käynnistyskerralla uuden `Player.log`-tiedoston ja vaihtaa edellisen lokin nimeksi `Player-prev.log`, joten ota loki talteen ennen pelin uudelleenkäynnistystä. Yhden uudelleenkäynnistyksen jälkeen ongelman aikaiset merkinnät ovat vielä tiedostossa `Player-prev.log`, mutta toisen jälkeen ne eivät enää ole tallessa.

### Lokikansion avaaminen [#opening-the-logs-folder]

Avaa päävalikosta Settings ja valitse Support. Paina sitten ”Open Logs Folder” -painiketta, jolloin Windowsissa avautuu Resurssienhallinta ja `Player.log` on valmiiksi valittuna. Avaa Protonissa mieluummin edellä mainittu kansio suoraan, sillä painike käynnistää Winen oman resurssienhallinnan eikä välttämättä avaa työpöydän tiedostonhallintaa.

### Lokin sisältö [#what-the-log-looks-like]

Pelin omissa lokimerkinnöissä on aikaleima ja ilmoituksen kirjanneen metodin nimi, kuten rivillä `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Unityn `Debug`-luokan kirjaamissa merkinnöissä aikaleimaa ei ole, ja merkintää seuraa usein muutama rivi kutsupinon tulostetta.

Metodien `Debug.Log`, `Debug.LogWarning` ja `Debug.LogError` sidonnat toimivat kaikissa sisältötyypeissä ja välittävät viestin sellaisenaan Unityn metodeille `Debug.Log`, `LogWarning` ja `LogError`. Koska lokirivistä ei selviä, mikä skripti viestin kirjoitti, lisää jokaisen viestin alkuun tunniste, jolla sen voi hakea, esimerkiksi `[Door]`. Kirjaa lokiin skriptin toimintaan vaikuttavat arvot, kuten omistajakonteksti, pelaajatunnisteet ja kutsun `WorldPermissions.CurrentPermissions` tulos, jotta lokista selviää muutakin kuin se, mihin kohtaan suoritus eteni.

Kun sidonta aiheuttaa poikkeuksen, isäntä kirjaa rivin `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` ja poikkeuksen tiedot kokonaisuudessaan. Sen jälkeen isäntä välittää poikkeuksen skriptille, joka voi ottaa sen kiinni. Tuonnin nimestä, esimerkiksi `FileStorage_fn_FileExists_1`, selviää, mikä rajapintakutsu epäonnistui. Jos skripti ei ota poikkeusta kiinni, sama ilmoitus tulostuu yleensä heti toistamiseen, tällä kertaa heksadesimaaliosoite rivin alussa.

### Lokista haettavat rivit [#log-lines-to-search-for]

| Hakusana | Merkitys | Mitä tehdä |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Maailman moduulia alustetaan. | Jos maailmassa on skriptejä ja rivi puuttuu, maailmasta puuttuu `WasmVMAnchor`. Kokoa maailma uudelleen. |
| `Registering wasm for` | Moduulin sisältävää esinettä tai avataria alustetaan. | Jos rivi puuttuu, esine tai avatar lähetettiin ilman moduulia. |
| `No WasmModuleAsset found on` | Sisällössä on `WasmVMAnchor`, mutta moduuli puuttuu. Yksikään sisällön skripti ei käynnisty. | Kokoa sisältö uudelleen nykyisellä CCK-versiolla ja korjaa kaikki sen ilmoittamat virheet yllä olevien ohjeiden mukaan. |
| `World processing was done late, WASM will not be available for this world.` | Isäntä ohitti WASM-alustuksen koko maailmassa. | Poistu maailmasta ja liity uudelleen. Ongelma johtuu maailman käsittelyn ajoituksesta. |
| `requires Self scope, the target object is ExternalContent` | Poikkeus `WasmAccessDeniedException`. Skripti muutti objektia oman sisältöjuurensa ulkopuolella. | Muuta vain oman sisältöjuuresi alla olevia objekteja. Katso [Käyttöoikeudet](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kutsu toimii vain omistajan peliasiakkaassa, esimerkiksi sen pelaajan pelissä, joka toi esineen maailmaan. | Tarkista ensin `WasmUtils.GetOwnerContext()` tai lähetä omistajalle verkkoviesti. |
| `this script runs as None` | Avatarin skripti osui käyttöoikeustarkistukseen. Nykyisessä pelin koontiversiossa nämä tarkistukset epäonnistuvat aina. | Käytä avatarin skriptissä vain kutsuja, joille ei tehdä käyttöoikeustarkistusta, tai siirrä logiikka esineeseen tai maailmaan. |
| `File Storage API is currently not permitted.` | Maailma kutsui rajapintaa `FileStorage` ennen kuin käyttäjä myönsi käyttöoikeuden. | Pyydä oikeutta kutsulla `WorldPermissions.Request` ja odota tapahtumaa `OnWorldPermissionsChanged`. Katso [Maailman käyttöoikeudet](world-permissions.md). |
| `only https protocol is allowed in http api` | Maailman käyttöoikeuspyynnössä oli osoite, joka ei käyttänyt HTTPS:ää. | Käytä vain osoitteita, jotka alkavat merkkijonolla `https://`. |
| `WasmVM threw a trap exception:` | WASM-suoritusvirhe käyttäytymiskomponentin luonnin tai latauksen aikana. Virtuaalikone merkitään kaatuneeksi, eikä se enää saa tapahtumia. | Lue ilmoitus. Pidä `Awake`, `Start` ja kenttien alustukset lyhyinä ja ota poikkeukset kiinni niissä. |
| `TrapException` | WASM-suoritusvirhe tapahtuman aikana. Kutsu ylitti [laskentabudjettinsa](limits.md#compute-budget), tai vierasmoduulissa ilmeni käsittelemätön poikkeus tai virheellinen muistiviittaus. Virtuaalikone jatkaa ajoa, joten virhe toistuu. | Jaa raskas työ usealle ruudulle ja ota odotettavissa olevat poikkeukset kiinni. |
| `WasmInvalidHandleException` ja `is stale` | Skripti käytti objektia, joka oli tuhottu. | Tarkista `obj.IsDestroyed()` ennen kuin käytät tallennettua viitettä. |
| `InvalidOperationException` ja `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` tai `Global shader properties must use an id` | Suojaus hylkäsi argumentit. | Noudata [suojausten](limits.md#guards) asettamia rajoja. |
| `NotImplementedException` | Sidonta on olemassa, mutta sen toteutus puuttuu tästä koontiversiosta. | Ratkaise asia toisella tavalla. Katso [CVR:n isäntäfunktiot](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skripti kutsui metodia `WasmUtils.CrashVM()`. | Ilmoitus on odotettu, jos kaadoit virtuaalikoneen tarkoituksella. |
| `No WasmBehaviour Exists With Id:` | Sisältö pyysi käyttäytymiskomponenttia, jota moduulissa ei ole. Yleensä moduuli on skeneä vanhempi. | Kokoa sisältö uudelleen, jotta moduuli ja sisältö vastaavat toisiaan. |
| `Destroying the wrapper.` | Skriptejä sisältävän objektin instanssin luonti epäonnistui, ja isäntä poisti sen. | Lue seuraavaksi kirjattu poikkeus. |
| `Failed to stub unresolved import` | Moduuli tuo funktion, jolle isäntä ei pystynyt tarjoamaan toteutusta. | Kokoa sisältö uudelleen nykyisellä CCK-versiolla. |
| `Failed to load cached Wasm module` tai `Failed to cache Wasm module for asset` | Vain moduulin välimuistin käyttö epäonnistui. Moduuli käännetään sen sijaan sisältöpaketista. | Pelkkä ilmoitus ei vaadi toimenpiteitä. |
| `[Outbound] Dropped` | Verkkoviestierän lähetys heitti poikkeuksen, ja viestit katosivat. | Lähetä vähemmän viestejä. Katso [Verkkorajapinta](networking.md). |

Kaikista ongelmista ei synny lokimerkintää. Vain maailmoissa käytettävällä kutsulla ei ole vaikutusta propissa tai avatarissa, ja peli hylkää ilman lokimerkintää verkkoviestit, jotka ylittävät 8 113 tavua tai eivät mahdu 256 kilotavun jonoon. Myös UnityEvent-kutsu jää tekemättä, jos kohteelta puuttuu `[ExternallyVisible]`. Käytä tällaisten ongelmien selvittämiseen tarkistinta ja lisää skriptiin tunnisteilla varustettuja `Debug.Log`-viestejä, sillä muita vihjeitä ei ole saatavilla.

## Ohjeet tekoälyavustajille [#for-ai-assistants]

Noudata seuraavia ohjeita aina, kun tehtävänä on kirjoittaa käyttäjälle ChilloutVR-skripti.

1. Kysy tai selvitä muuten, tuleeko skripti maailmaan, propiin vai avatariin, sillä sisältötyyppi ratkaisee, mitkä rajapinnat toimivat.
2. Käytä skriptissä vain dokumentoituja rajapintoja, ylikuormituksia ja apumetodeja. Tarkista kaikki skriptin käyttämät CVR:n ja Unityn jäsenet [Rajapinnan sidonnat](api/bindings-surface.mdx) -sivun selaimesta, [CVR:n isäntäfunktioista](api/cvr-bindings.md) tai tarkistimesta.
3. Tarkista skripti, jos cvr.wikiin saa yhteyden. Käytä MCP-palvelimen työkalua `validate_script` osoitteessa `https://cvr.wiki/api/mcp` tai lähetä pyyntö `POST https://cvr.wiki/api/validate`. Ilmoita pyynnön lähettävän asiakkaan nimi `User-Agent`-otsakkeessa ja aseta kentän `target` arvoksi kyseinen sisältötyyppi. Lähetä toisiinsa viittaavat skriptit yhdessä kentässä `files`. Korjaa kaikki virhetason diagnostiikkailmoituksissa mainitut ongelmat ja toista tarkistus, kunnes `success` on tosi. Jos kentän `compiler` arvo on `unavailable`, kerro, ettei C#-käännöstä voitu tarkistaa.
4. Vältä toistuvia yhteysyrityksiä, jos cvr.wikiin ei saa yhteyttä. Monet tekoälytyökalujen hiekkalaatikot sallivat yhteydet vain ennalta määritettyihin sivustoihin, jolloin pyyntö ei pääse ajoympäristön ulkopuolelle. Anna skripti käyttäjälle ja pyydä liittämään se [skriptien tarkistimeen](validator.mdx) sekä lähettämään tarkistimen ilmoittamat virheet. Claude.ai:ssa käyttäjä voi vaihtoehtoisesti lisätä asetuksissa verkkotunnuksen `cvr.wiki` sallittujen verkkotunnusten luetteloon tai osoitteen `https://cvr.wiki/api/mcp` mukautetuksi liitännäksi.
5. Lue myös varoitukset. Tunnisteet `CVR0101`, `CVR0102` ja `CVR0103` kertovat, että skripti kääntyy mutta jää jossakin sisältötyypissä toimettomaksi tai epäonnistuu. Tunnisteet `CVR0018` ja `CVR0021` osoittavat, että attribuutti `[ExternallyVisible]` puuttuu.
6. Kerro käyttäjälle kentän `summary` perusteella, missä sisältötyypeissä skripti toimii ja mitä Inspectorissa pitää määrittää (UnityEvent-kytkennät, `includedScripts` ja maailman käyttöoikeudet).

Jos käyttäjän mukaan skripti kääntyy mutta ei toimi pelissä, pyydä pelin loki ennen kuin arvioit vian syytä.

1. Kysy, onko skripti maailmassa, propissa vai avatarissa ja onko käyttäjä sisällön omistaja eli esimerkiksi tuonut propin maailmaan tai lähettänyt maailman. Selvitä myös, mitä käyttäjä odotti ja miten skripti todellisuudessa toimi.
2. Lähetä seuraava viesti, jossa kerrotaan, miten pelin loki otetaan talteen.
3. Etsi lokista [edellä olevan taulukon](#log-lines-to-search-for) rivit, skriptiin lisättyjen `Debug.Log`-viestien tunnisteet sekä luokkien ja metodien nimet.
4. Lisää tunnisteilla varustettuja `Debug.Log`-viestejä ongelmakohtaa edeltävään ja seuraavaan koodiin, jos lokista ei selviä, mitä kohdassa tapahtuu. Tarkista skripti uudelleen ja pyydä uusi loki.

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

Perusta arvio skriptin toiminnasta muuhunkin kuin onnistuneeseen käännökseen, sillä tarkistin ei näe skeneä, Inspectorin kytkentöjä eikä muita pelaajia. Suosittele vain rajapintoja, jotka löytyvät Rajapinnan sidonnat -sivun selaimesta tai tarkistimesta, ja lainaa käyttäjälle lokista vain ongelman kannalta olennaiset rivit.

## Aiheesta lisää [#related]

[Skriptien tarkistin](validator.mdx) sisältää editorin ja sen rajapintaviitteen, ja [Vianmääritys](troubleshooting.md) kokoaa tavallisimmat ongelmat oireittain. Koonnin kulku kuvataan sivulla [Koontiprosessi](build-pipeline.md). Lokimerkintöjen taustalla olevat ajonaikaiset säännöt selitetään sivuilla [Rajoitukset](limits.md), [Käyttöoikeudet](permissions.md), [Ajonaikainen elinkaari](runtime-lifecycle.md) ja [Verkkoliikenne](networking.md). Tekoälytyökalujen ohjeet ovat sivulla [Skriptien kirjoittaminen tekoälyn avulla](ai-assisted-authoring.md).
