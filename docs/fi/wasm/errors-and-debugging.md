---
title: Kääntäjän virheet ja virheenkorjaus
description: Näin selvität ChilloutVR:n WASM-skriptin virheet tarkistimen ilmoituksista Unityn koontivirheisiin ja pelin lokiriveihin.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

WASM-skripti voi epäonnistua kolmessa eri vaiheessa. cvr.wikin tarkistin ilmoittaa C#-kääntäjän virhetunnisteet (`CS` ja `WASM`) sekä ChilloutVR:n tunnisteet (`CVR`). Unityn Console-ikkunasta näet, mikä meni pieleen, kun CCK kokosi moduulin. Pelin `Player.log` kertoo, mitä ajon aikana tapahtuu. Korjaa ensin kaikki tarkistimen ilmoittamat virheet ja etsi sitten mahdolliset koontivirheet Unityn Console-ikkunasta. Jos skripti kääntyy mutta ei toimi, ota `Player.log` talteen ennen kuin käynnistät pelin uudelleen.

## Mistä virheet tulevat

Skripti käy läpi kolme tarkistusta matkalla peliin. Jokaisen vaiheen ilmoitukset näkyvät eri paikassa.

| Vaihe | Mistä näet ilmoitukset | Tunnisteet tai hakusanat | Mitä tarkistetaan |
| --- | --- | --- | --- |
| 1. Tarkistin | [Skriptitarkistin](validator.mdx), `POST https://cvr.wiki/api/validate` tai MCP-työkalu `validate_script` | `CS####`, `WASM####` (lähde `roslyn`) ja `CVR####` (lähde `cvr`) | C#-virheet, jotka ilmenevät, kun skripti käännetään CCK:n WASM-moduulin 0.0.86 ja sen lähdekoodigeneraattorin kanssa. Lisäksi tarkistin valvoo ChilloutVR:n sääntöjä. Se tunnistaa rajapinnat, joilta puuttuu sidonta, vain maailmoissa käytettävät kutsut esineissä ja avatareissa, sisällöstä poistettavat komponentit sekä puuttuvat määreet `partial` ja `[ExternallyVisible]`. |
| 2. CCK:n koonti Unityssä | Unityn Console-ikkuna ja sen jälkeen Script Compilation Failed -valintaikkuna | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Samat kääntäjän virheet kaikista koontiin kerätyistä skripteistä sekä työkaluketjun lataus- ja asennusongelmat. |
| 3. Ajo pelissä | `Player.log` pelin tietokansiossa | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` ja muut ilmoitukset | Käyttöoikeustarkistukset, laskentabudjetin ylitykset, suojaukset, puuttuvat moduulit, maailman käyttöoikeudet, verkkovirheet ja omat `Debug.Log`-tulosteesi. |

Käy vaiheet läpi järjestyksessä. Jos skripti ei läpäise tarkistusta, myös CCK:n koonti epäonnistuu. Koonnin läpäissyt skripti voi silti jäädä ajon aikana toimettomaksi, joten kun kaksi ensimmäistä vaihetta onnistuvat, tutki pelin lokia.

## ChilloutVR:n tarkistukset (CVR-tunnisteet)

Tarkistin ilmoittaa nämä tunnisteet lähteellä `source: "cvr"`. Tunnisteen merkitys pysyy samana. Automaattitilassa kukin tarkistus käyttää taulukossa ensin mainittua vakavuustasoa. Kun valitset sisältötyypin (`world`, `prop` tai `avatar`), sisältötyyppiin liittyvät tarkistukset tunnisteesta `CVR0101` tunnisteeseen `CVR0104` käyttävät toisena mainittua tasoa.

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

Vastauksen `success` saa epätoden arvon heti, jos kumpi tahansa lähde antaa virhetason diagnostiikkailmoituksen. CVR-tarkistukset lukevat tiedostoja yksi kerrallaan. Toisessa skriptissä määritetystä tyypistä tulee siis ilmoitus `CVR0014` tai `CVR0015`, ellet lähetä kaikkia tiedostoja yhdessä kentässä `files`.

## C#-kääntäjän virheet

Lähteen `roslyn` diagnostiikkailmoitukset syntyvät, kun skripti käännetään CCK:n WASM-moduulin kanssa. Unity tulostaa CCK:n koonnissa samat virheet. Taulukossa ovat yleisimmät virheet, niiden ilmoitukset tarkistimessa ja syyt ChilloutVR:ssä.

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

Varoitukset, kuten `CS0169` (käyttämätön kenttä), eivät pysäytä koontia. `WASM0001` on CCK:n WASM-moduulin 0.0.86 ainoa lähdekoodigeneraattorin tunniste.

## Koontivirheet Unityssä

Kun kokoat tai lähetät sisältöä, CCK kerää skriptit, asentaa tarvittaessa työkaluketjun ja ajaa komennon `dotnet publish`. [Koontiprosessi](build-pipeline.md) kuvaa työvaiheet ja generoidun projektin. Tästä osiosta näet, miten koontivirheet näkyvät Unityssä.

Edistymispalkki näyttää meneillään olevan vaiheen. Installing .NET SDK, Installing WASI SDK ja Installing CCK Wasm Module ovat kertaluonteisia latauksia paikallisten sovellustietojen kansioon `ChilloutVR/CVRBuildTools/`. Compiling Wasm ja Compiling Scripts näkyvät käännöksen aikana. Importing Compiled Wasm Module kertoo, että käännös on valmis.

Kokoonpanon `Assembly-CSharp-Editor.dll` työkalu `WasmBuildUtility` lukee kääntäjän vakiotulosteen ja vakiovirhetulosteen rivi kerrallaan. Jos rivillä on `: warning `, työkalu kirjaa sen varoitukseksi. Jos rivillä on `: error `, työkalu kirjaa sen virheeksi tunnisteesta riippumatta. Tämä koskee siis rivejä `error CS` ja `error NETSDK` sekä lähdekoodigeneraattorin ilmoitusta `error WASM0001`. Koonti epäonnistuu, jos tulosteessa on virherivi tai komento `dotnet publish` palauttaa muun paluukoodin kuin 0. Työkalu heittää poikkeuksen `WasmCompilationException`, joka sisältää paluukoodin ja tulosteen kaikki muut rivit paitsi varoitukset. Sen jälkeen avautuu Script Compilation Failed -valintaikkuna, jossa lukee "Check logs for more info." Löydät syyn punaisilta riveiltä ja poikkeuksen tekstistä.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Etsi tunniste yllä olevista taulukoista tai liitä skripti tarkistimeen. Se ilmoittaa saman virheen sekä sen rivin ja sarakkeen.

Unityn Console näyttää muutkin tulosterivit varoitusten ja virheiden lisäksi, jos otat käyttöön asetuksen Verbose Wasm Build CCK:n ohjauspaneelin Settings-välilehdellä. Nämä rivit sisältyvät asetuksesta riippumatta poikkeuksen tekstiin, jos koonti epäonnistuu. Jos käännös onnistuu, mutta `Assets/WasmModule.wasm` puuttuu edelleen tai sen tuonti epäonnistuu, koonti keskeytyy. Poikkeus `FileNotFoundException` kertoo tiedoston nimen.

Ennen versiota CCK 4.0.3-Preview.2-WASM CCK käsitteli virheinä vain rivit `error CS` ja `error NETSDK` ja jätti paluukoodin huomiotta. Virheen `WASM0001` jälkeen koonti siis jatkui. Jos `Assets/WasmModule.wasm` oli jo olemassa, koonti käytti sitä. Vanhalla CCK-versiolla kootun sisällön mukana voi siksi tulla vanhentunut moduuli, tai moduuli voi puuttua kokonaan. Jos skriptimuutos ei vaikuta pelissä tai lokissa näkyy `No WasmModuleAsset found`, kokoa sisältö uudelleen nykyisellä CCK-versiolla.

Latausongelmista kertovat ilmoitukset `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ja `Failed to install latest CCK Wasm Module`. Niiden jälkeen näkyy poikkeus, yleensä latauksen verkkovirhe, ja avautuu sama valintaikkuna. Tarkista, että editori saa yhteyden osoitteisiin `dot.net`, `github.com` ja `files.chilloutvr.net`, ja käynnistä koonti uudelleen. CCK tarkistaa .NET-asennusskriptin ja WASI SDK:n purkavan `tar`-komennon paluukoodit. Jos jompikumpi epäonnistuu, poikkeus sisältää komennon, sen paluukoodin ja tulosteen. Jos asennus jättää jälkeensä rikkinäisen kansion, poista `local-dotnet` kansiosta `CVRBuildTools` ja käynnistä koonti uudelleen. Toimi samoin kansion `wasi-sdk` tai `CCKWasmModule` kanssa, jos ongelma on siinä. CCK asentaa työkaluketjun vain Windows- ja Linux-editoreissa. Jos ensimmäinen koonti jumittuu tai saat virheen `NETSDK1005`, katso [vianmäärityksen koontia käsittelevä osio](troubleshooting.md#build-time).

CCK kirjaa koonnin aikana yhden `[RewireUnityEvents]`-rivin jokaisesta skriptiin kohdistuvasta pysyvästä UnityEvent-kutsusta, esimerkiksi `Door.Open() -> TriggerScriptEvent`. Jos painike ei tee mitään, etsi sen kohde näiltä riveiltä. Jos rivi päättyy tekstiin `-> no-op (disabled)` tai lokissa on varoitus `Unhandled argument mode`, löydät siitä syyn. [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md) kuvaa, miten kytkennät vaihtuvat.

CCK:n testitilassa moduuli toimii editorissa ja `Debug.Log`-tulosteet näkyvät Unityn Console-ikkunassa. Näin voit tehdä nopeita tarkistuksia. Varmista silti toiminta pelissä, sillä omistajuus ja käyttöoikeustarkistukset toimivat siellä eri tavalla, etenkin avatarien skripteissä ([Käyttöoikeudet](permissions.md) kertoo miksi).

## Ajonaikainen virheenkorjaus pelissä

Kun sisältö on pelissä, isännän ja skriptisi ilmoitukset päätyvät Unityn pelilokiin. [Pelin lokit](/logs/) käsittelee lokia yleisesti. Tässä osiossa näet, mitä WASM-skriptit kirjoittavat lokiin.

### Lokitiedoston sijainti

Nykyinen pelin koontiversio kirjoittaa tiedoston `Player.log` Unityn pysyvien tietojen kansioon. ChilloutVR:ssä se on kansio `ChilloutVR\ChilloutVR` kansion `AppData\LocalLow` alla. Pelin omissa virheilmoituksissa polku näkyy muodossa `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Käyttöjärjestelmä | Kansio |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` siinä Steam-kirjastossa, johon peli on asennettu |

Unity luo uuden `Player.log`-tiedoston aina pelin käynnistyessä ja nimeää edellisen lokin uudelleen nimellä `Player-prev.log`. Ota siis loki talteen ennen uudelleenkäynnistystä. Jos käynnistit pelin jo kerran uudelleen, ongelman aikainen loki on tiedostossa `Player-prev.log`. Se katoaa seuraavalla käynnistyskerralla.

### Lokikansion avaaminen

Päävalikossa on painike lokikansion avaamiseen. Avaa Settings, valitse Support ja paina "Open Logs Folder". Windowsissa Resurssienhallinta avautuu ja `Player.log` on valittuna. Protonissa painike avaa Winen oman resurssienhallinnan, joten työpöytäsi tiedostonhallinta ei välttämättä avaudu. Avaa silloin yllä mainittu kansio suoraan.

### Miltä loki näyttää

Pelin omilla lokiriveillä näkyy aikaleima ja ilmoituksen kirjoittanut metodi, esimerkiksi `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Unityn `Debug`-luokan riveillä ei ole aikaleimaa, ja niiden perässä on usein muutama rivi pinonjälkeä.

Metodeilla `Debug.Log`, `Debug.LogWarning` ja `Debug.LogError` on sidonta kaikissa sisältötyypeissä. Ne välittävät tekstisi sellaisenaan Unityn metodeille `Debug.Log`, `LogWarning` ja `LogError`. Rivistä ei näe, mikä skripti sen kirjoitti, joten aloita jokainen viesti tunnisteella, jota voit hakea, esimerkiksi `[Door]`. Kirjaa lokiin myös skriptin kannalta olennaiset arvot, kuten omistajakonteksti, pelaajatunnisteet ja kutsun `WorldPermissions.CurrentPermissions` tulos. Pelkkä tieto siitä, että suoritus pääsi tiettyyn kohtaan, kertoo vähemmän.

Kun sidonta heittää poikkeuksen, isäntä kirjaa ilmoituksen `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` ja koko poikkeuksen. Sitten isäntä välittää poikkeuksen skriptiisi, jossa voit ottaa sen kiinni. Tuonnin nimi, esimerkiksi `FileStorage_fn_FileExists_1`, kertoo, mikä rajapinta epäonnistui. Jos skripti ei ota poikkeusta kiinni, ilmoitus tulostuu yleensä heti uudelleen ja rivin alussa on heksadesimaaliosoite.

### Lokista haettavat rivit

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

Osa ongelmista ei jätä jälkeä lokiin. Vain maailmoissa käytettävä kutsu ei tee mitään esineessä tai avatarissa. Yli 8113 tavun verkkoviesti tai viesti, joka ei mahdu 256 kilotavun jonoon, hylätään ilman lokimerkintää. UnityEvent ei kutsu kohdetta, jolta puuttuu `[ExternallyVisible]`. Näissä tapauksissa vikaa voi jäljittää tarkistimella ja omilla tunnisteilla varustetuilla `Debug.Log`-riveillä.

## Tekoälyavustajille

Jos kirjoitat tekoälyavustajana ChilloutVR-skriptejä käyttäjälle, tee joka kerta näin.

1. Kysy tai selvitä, tuleeko skripti maailmaan, esineeseen vai avatariin. Sisältötyyppi ratkaisee, mitkä rajapinnat toimivat.
2. Käytä skriptissä vain dokumentoituja rajapintoja. Tarkista jokainen CVR:n ja Unityn jäsen [Rajapinnan sidonnat](api/bindings-surface.mdx) -sivun selaimesta, [CVR:n isäntäfunktioista](api/cvr-bindings.md) tai tarkistimesta. Älä keksi rajapintoja, ylikuormituksia tai apumetodeja.
3. Jos saat yhteyden cvr.wikiin, tarkista skripti. Kutsu työkalua `validate_script` MCP-palvelimella `https://cvr.wiki/api/mcp` tai käytä pyyntöä `POST https://cvr.wiki/api/validate`. Nimeä pyyntöä lähettävä asiakas otsakkeessa `User-Agent` ja aseta kenttään `target` kyseinen sisältötyyppi. Lähetä toisiinsa viittaavat skriptit yhdessä kentässä `files`. Korjaa kaikki virhetason diagnostiikkailmoitukset ja tarkista skripti uudelleen, kunnes `success` on tosi. Jos `compiler` on `unavailable`, kerro, ettei C#-käännöstä voitu tarkistaa.
4. Jos et saa yhteyttä cvr.wikiin, älä yritä toistuvasti uudelleen. Monet tekoälyn hiekkalaatikot sallivat yhteydet vain ennalta määrättyihin sivustoihin, jolloin pyyntö epäonnistuu jo ennen kuin se lähtee ajoympäristöstäsi. Anna skripti käyttäjälle ja pyydä häntä liittämään se [skriptitarkistimeen](validator.mdx) ja lähettämään tarkistimen ilmoittamat virheet. Claude.ai:ssa käyttäjä voi myös lisätä osoitteen `cvr.wiki` asetuksissa sallittujen verkkotunnusten luetteloon tai lisätä osoitteen `https://cvr.wiki/api/mcp` mukautettuna liitäntänä.
5. Lue myös varoitukset. `CVR0101`, `CVR0102` ja `CVR0103` tarkoittavat, että skripti kääntyy, mutta jää toimettomaksi tai epäonnistuu jossakin sisältötyypissä. `CVR0018` ja `CVR0021` viittaavat puuttuvaan attribuuttiin `[ExternallyVisible]`.
6. Kerro käyttäjälle kentän `summary` perusteella, missä sisältötyypeissä skripti toimii ja mitä se vaatii Inspectorissa (UnityEvent-kytkennät, `includedScripts`, maailman käyttöoikeudet).

Kun käyttäjä kertoo, että skripti kääntyy mutta ei toimi pelissä, pyydä pelin loki.

1. Kysy, onko skripti maailmassa, esineessä vai avatarissa ja omistaako käyttäjä sisällön (toiko hän esineen maailmaan tai lähettikö hän maailman). Kysy myös, mitä käyttäjä odotti tapahtuvan ja mitä oikeasti tapahtui.
2. Anna käyttäjälle ohjeet lokin keräämiseen alla olevan viestin avulla.
3. Etsi lokista [yllä olevan taulukon](#log-lines-to-search-for) rivit, omien `Debug.Log`-viestiesi tunnisteet sekä luokkiesi ja metodiesi nimet.
4. Jos loki ei paljasta syytä, lisää ongelmakohdan ympärille tunnisteilla varustettuja `Debug.Log`-rivejä, tarkista skripti uudelleen ja pyydä uusi loki.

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

Tarkistin ei näe skeneä, Inspectorin kytkentöjä eikä muita pelaajia, joten pelkkä onnistunut käännös ei riitä osoittamaan, että skripti toimii. Suosittele vain rajapintoja, jotka löydät Rajapinnan sidonnat -sivun selaimesta tai tarkistimesta. Poimi käyttäjälle lokista vain asian kannalta olennaiset rivit.

## Katso myös

[Skriptitarkistin](validator.mdx) sisältää editorin ja sen rajapintaviitteen. [Vianmääritys](troubleshooting.md) ryhmittelee tavalliset ongelmat oireen mukaan. [Koontiprosessi](build-pipeline.md) kertoo, miten koonti toimii. Lokiriveihin liittyvät ajonaikaiset säännöt löydät sivuilta [Rajoitukset](limits.md), [Käyttöoikeudet](permissions.md), [Ajonaikainen elinkaari](runtime-lifecycle.md) ja [Verkkorajapinta](networking.md). [Skriptien kirjoittaminen tekoälyn avulla](ai-assisted-authoring.md) sisältää ohjeet tekoälytyökaluille.
