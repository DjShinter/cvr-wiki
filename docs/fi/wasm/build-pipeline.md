---
title: WASM-koontiprosessi
description: "WASM-skriptien Build & Test- ja Build & Upload -toiminnot, ensimmäisen koonnin asennukset, koontivirheiden lukeminen sekä Debug- ja Release-buildit."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

CCK kääntää skriptit joka kerta, kun maailma, prop tai avatar kootaan CCK:n ohjauspaneelin Build & Test- tai Build & Upload -painikkeella. Tällä sivulla kuvataan skriptien käsittely koonnissa, ensimmäisellä kerralla asennettavat työkalut, epäonnistuneen koonnin virheilmoitusten lukeminen ja CCK Wasm Project Descriptor -komponentin asetukset.

## Koonnin vaiheet [#what-happens-when-you-build]

CCK käsittelee sisällön kopiota, joten skenen skriptit ja asetukset säilyvät.

1. CCK kerää kaikki sisällön skriptikomponentit aktiivisista ja epäaktiivisista objekteista sekä projektikuvaajan Included Scripts -luetteloon lisätyt skriptit.
2. CCK tallentaa kunkin skriptin Inspectorissa määritetyt arvot (katso [Serialisointi](serialization.md)) ja kytkee skripteihin kohdistuvat UnityEvent-kutsut uudelleen (katso [Skriptien kutsuminen Unity-tapahtumista](unity-events-rewiring.md)).
3. CCK asentaa koontityökalut, jos ne puuttuvat tai ovat vanhentuneet.
4. CCK kääntää kaikki kerätyt skriptitiedostot yhdessä yhdeksi moduuliksi. Edistymispalkissa näkyvät tekstit "Compiling Wasm" ja "Compiling Scripts".
5. CCK tuo tuloksen tiedostona `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") ja liittää sen sisältöpakettiin.

Jos sisältö ei sisällä skriptejä, käännös ohitetaan. Onnistuneen koonnin jälkeen Build & Test käynnistää ChilloutVRin paikallista sisältötestiä varten, ja Build & Upload siirtyy sisällön lähetykseen.

## Ensimmäinen koonti [#the-first-build]

Ensimmäinen koonti tietokoneella lataa kolme työkalua CVRBuildTools-kansioon. Seuraavat koonnit käyttävät samoja työkaluja.

| Kansio | Sisältö | Latauslähde |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, kääntäjä | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, WebAssemblyn työkaluketju | `github.com` |
| `CCKWasmModule` | CCK:n WASM-moduuli 0.0.86, jonka Unity- ja CVR-rajapintaa vasten skriptit käännetään | `files.chilloutvr.net` |

Kansion polku on Windowsissa `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` ja Linuxissa `~/.local/share/ChilloutVR/CVRBuildTools`. Latauksen aikana edistymispalkissa näkyvät tekstit "Installing .NET SDK", "Installing WASI SDK" ja "Installing CCK Wasm Module". Ensimmäinen käännös lataa myös kääntäjän tarvitsemat paketit. WebAssembly-kääntäjä ladataan Microsoftin `dotnet-experimental`-pakettilähteestä palvelimelta `pkgs.dev.azure.com` ja muut paketit palvelimelta `nuget.org`. Ensimmäinen koonti kestää siksi muutaman minuutin ja edellyttää internetyhteyttä molempiin palvelimiin. Kun CCK-päivitys määrittää uudet työkaluversiot, seuraava koonti lataa ne uudelleen. CCK asentaa työkalut vain Windows- ja Linux-editoreissa.

Jos asennus epäonnistuu, Console-ikkunassa näkyy virheilmoitus `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` tai `Failed to install latest CCK Wasm Module` sekä virheen syy. Tarkista, että editori saa yhteyden edellä mainittuihin palvelimiin, poista epäonnistuneen asennuksen kansio CVRBuildTools-kansiosta ja käynnistä koonti uudelleen. Jos ensimmäinen käännös epäonnistuu pakettien palautuksen aikana, tarkista myös yhteys palvelimiin `pkgs.dev.azure.com` ja `nuget.org`.

## Koontivirheiden sijainti [#where-build-errors-appear]

Kääntäjän virheet näkyvät Unityn Console-ikkunassa punaisina riveinä, yksi rivi kutakin ongelmaa kohden, seuraavassa muodossa.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Merkkijonoa `: error` edeltävä osa kertoo tiedoston, rivin ja sarakkeen. Sen jälkeen näkyvät virhetunniste ja virheilmoitus. Koonti keskeytyy poikkeukseen `WasmCompilationException`, joka toistaa käännöstuloksen. Lisäksi avautuu "Script Compilation Failed" -valintaikkuna, jossa lukee vain "Check logs for more info". Selaa siis aina ylöspäin punaisille riveille. Keltaiset varoitusrivit eivät keskeytä koontia.

Myös Unity kääntää skriptit, mutta käyttää koko Unity-rajapintaa. WASM-käännös käyttää suppeampaa CCK:n WASM-moduulia, joten Unityn hyväksymä koodi voi epäonnistua tässä vaiheessa. Tavallisimpia ovat virheet `CS0103` ja `CS0246`, kun tyyppiä tai jäsentä ei ole hiekkalaatikossa. Osa virheilmoituksista osoittaa koonnin luomiin tiedostoihin, kuten `Door.WasmBehaviour.g.cs`. Ne johtuvat skriptin omista määrittelyistä, esimerkiksi `public readonly` -kentästä (`CS0192`) tai kantaluokan `private`-tapahtumametodista (`CS0122`). [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) selittää yleiset virhetunnisteet, ja [skriptien tarkistin](validator.mdx) ilmoittaa samoista virheistä jo ennen Unityn koontia.

Jos käännös onnistuu mutta moduulin tuonti epäonnistuu, koonti keskeytyy virheeseen `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Debug- ja Release-buildit [#debug-and-release-builds]

| Build | Milloin käytössä | Tulos |
| --- | --- | --- |
| Release | Build & Test ja Build & Upload, kun Enable Debugging ei ole käytössä | Pienempi ja nopeampi moduuli. Poikkeustekstissä ei ole kutsupinon tulostetta. |
| Debug | Kun projektikuvaajassa on käytössä Enable Debugging sekä aina editorin CCK-testitilassa | Suurempi ja hitaampi moduuli. Skriptien lokiin kirjaama poikkeus luettelee kutsupinon metodit, tiedostot ja rivinumerot sekä kussakin kohdassa suoritetun lauseen. |

Debug-buildissa on yksi skriptin toimintaan vaikuttava ero. Jokainen `try`-lohkon sisältä heitetty poikkeus saapuu `catch`-lauseisiin toisen poikkeuksen sisään käärittynä, ja alkuperäinen poikkeus löytyy sen `InnerException`-ominaisuudesta. Tietylle poikkeustyypille määritetty lause, kuten `catch (FormatException)`, ei siis koskaan täsmää Debug-buildissa, ja kääreen `Message` poikkeaa alkuperäisestä virheilmoituksesta. Käsittele `Exception` ja lue alkuperäinen poikkeus metodilla `e.GetBaseException()`, joka palauttaa saman poikkeuksen kummassakin buildissa (katso [Skriptien suoritus](architecture.md#when-your-script-throws)).

Ota Enable Debugging käyttöön poikkeuksen syytä selvitettäessä ja poista se käytöstä ennen sisällön lähettämistä.

## Reflektio [#reflection]

Moduuli kootaan ilman reflektiometatietoja, mikä pitää sen koon pienenä. Siksi `Type.GetType`, `GetMethod`, `Activator.CreateInstance` ja vastaavat kutsut eivät toimi. Projektikuvaajan Enable Reflection -asetus säilyttää metatiedot, mutta kasvattaa moduulin kokoa huomattavasti.

## Projektikuvaaja [#project-descriptor]

CCK Wasm Project Descriptor on valinnainen. Jos sen asetuksia tarvitaan, lisää komponentti sisällön juuriobjektiin, jossa on CVR World, CVR Spawnable tai CVR Avatar, valitsemalla Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. Komponentti jää editoriin eikä sitä lähetetä sisällön mukana.

| Kenttä | Käyttötarkoitus |
| --- | --- |
| Enable Debugging | Kokoaa Debug-moduulin (katso edellä). |
| Enable Reflection | Säilyttää reflektiometatiedot moduulissa. |
| Included Scripts | Skriptitiedostot, jotka käännetään moduuliin, vaikka niitä ei olisi liitetty komponentteina sisällön objekteihin. Kunkin merkinnän voi poistaa käytöstä valintaruudulla. |
| Project Defines | Kääntäjän lisämäärittelyt `#if`-ehtoja varten, jokaisella oma valintaruutu. |
| External Project Path | Kansio, jossa sijaitseva oma C#-projekti kootaan automaattisesti luodun projektin tilalla (katso jäljempänä). |

Lisää Included Scripts -luetteloon apuluokat, jotka eivät ole komponentteja. Omien skriptiluokkien lisääminen ajon aikana metodilla `AddComponent<T>()` aiheuttaa nykyisessä peliversiossa poikkeuksen, joten liitä tällaiset skriptit valmiiksi objekteihin. Skriptejä voi lisätä luetteloon nopeasti valitsemalla ne Project-ikkunassa, valitsemalla Assets > ChilloutVR > Add To Wasm Project Descriptor ja valitsemalla sitten sisällön. CCK lisää projektikuvaajan, jos se puuttuu.

Project Defines -määrittelyistä poistetaan muut merkit kuin kirjaimet, numerot ja alaviivat. Aloita kukin määrittely kirjaimella tai alaviivalla. Jos nykyinen CCK joutuu poistamaan merkkejä alusta, se poistaa saman määrän merkkejä myös lopusta. Koonnin automaattisesti lisäämät sisältötyyppien määrittelyt on lueteltu osiossa [Käännösaikaiset määrittelyt](authoring.md#compile-defines).

## Ulkoisen projektin polku [#external-project-path]

Määritä External Project Path, jos koonnissa tarvitaan NuGet-paketteja tai omaa projektirakennetta. CCK ajaa tällöin komennon `dotnet publish` kyseisessä kansiossa ja jättää projektin luomatta. Skenen skriptejä ei lisätä ulkoiseen projektiin automaattisesti. Pakettien palautus käyttää projektin omia NuGet-asetuksia ja kahta tiedoston `WasmModule.props` lisäämää pakettilähdettä, `nuget.org` ja `dotnet-experimental`-lähdettä palvelimella `pkgs.dev.azure.com`. Ennen jokaista koontia CCK kirjoittaa kansioon tiedoston `UnityEventRegister.cs`. Koonnin jälkeen moduulin on löydyttävä Unity-projektin polusta `Assets/WasmModule.wasm`.

Ulkoisen projektin on siis tuotava CCK:n WASM-moduulin `WasmModule.props`, säilytettävä kokoonpanon nimenä `WasmModule`, asetettava `WasmOutputPath` osoittamaan Unity-projektin `Assets`-kansioon, määritettävä itse sisältötyypin symboli ja käännettävä `UnityEventRegister.cs` yhdessä täsmälleen niiden skriptiluokkien kanssa, joita sisältö käyttää. Koonti numeroi skriptiluokat nimien perusteella, joten projektiin lisätty ylimääräinen `WasmBehaviour`-luokka, jota sisältö ei käytä, saa pelin luomaan väärät skriptit.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Generate Project -painike pyytää valitsemaan kansion ja kirjoittaa sinne pohjaksi tiedoston `WasmModule.csproj`, jossa tulospolku ja tuonti ovat valmiina ja reflektio on käytössä. Sisältötyypin määrittelyä tai skriptiluetteloa ei ole. Projekti, jossa ei ole skriptiluetteloa, kääntää kaikki kansionsa `.cs`-tiedostot, myös tiedoston `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

CCK:n ohjauspaneelin Settings-välilehdellä on Verbose Wasm Build -asetus. Kun se on käytössä, kaikki kääntäjän tulostamat rivit näkyvät Console-ikkunassa ja kääntäjä kirjoittaa binäärimuotoisen koontilokin (`msbuild.binlog`) projektikansioon. CCK:n luoma projekti sijaitsee Unity-projektin kansiossa `Library/CCKWasmBuilds/`, kullekin sisällölle CCK:n antaman tunnisteen mukaan nimetyssä alikansiossa.

## Koonnin tulokset [#build-output]

| Tulos | Kuvaus |
| --- | --- |
| `Assets/WasmModule.wasm` | Viimeksi kootun sisällön moduuli. Jokainen koonti korvaa tiedoston, joten älä muokkaa sitä tai lisää sitä versionhallintaan. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Koonnin luoma projekti. Kirjoitetaan uudelleen vain, jos sisältö muuttuu. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Luodaan skriptien UnityEvent-kenttien perusteella. Kirjoitetaan uudelleen vain, jos sisältö muuttuu. |

## Aiheesta lisää [#related]

[Skriptien kirjoittaminen](authoring.md) käsittelee skriptien laatimista, [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) kaikkia virhetunnisteita ja pelin lokia ja [Vianmääritys](troubleshooting.md) ensimmäisen koonnin tavallisia ongelmia.
