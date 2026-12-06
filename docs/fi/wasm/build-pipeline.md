---
title: WASM-koontiprosessi
description: CCK kokoaa C#-skriptit .wasm-moduuliksi .NET 10:n esiversion NativeAOT-kääntäjällä, WASI SDK 25:llä ja CCK:n WASM-moduulilla 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Aina kun CCK kokoaa avatarin, propin tai maailman, `WasmBuildProcessor` kerää kaikki `WasmBehaviour`-komponentit sekä luettelossa `CCKWasmProjectDescriptor.includedScripts` olevat skriptit. Koontikäsittelijä luo projektitiedoston `WasmModule.csproj` ja ajaa sille komennon `dotnet publish`. Tuloksena syntyvä moduuli `Assets/WasmModule.wasm` tallennetaan juuriobjektin `WasmVMAnchor`-komponenttiin. Kun koonti tarvitsee työkaluketjua ensimmäisen kerran, CCK lataa .NET 10 SDK:n esiversion, WASI SDK 25:n ja CCK:n WASM-moduulin 0.0.86 paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`.

## Kiinnitetyt työkaluversiot [#pinned-tool-versions]

`WasmBuildUtility` määrittelee työkaluversiot vakioina.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Työkalu | Tehtävä |
|------|------|
| .NET SDK 10.0.100-preview | WASI/WASM-kohteelle kääntävä NativeAOT-kääntäjä (ILC). |
| WASI SDK 25.0 | Työkaluketju, johon kuuluvat `clang` ja `wasm-ld`. |
| CCK:n WASM-moduuli 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` ja sovitekokoonpanot, joita vasten skriptisi käännetään. |

## Työkalujen asennuskansio [#tool-install-location]

CCK asentaa työkalut alikansioon `ChilloutVR/CVRBuildTools/` kohdassa `Environment.SpecialFolder.LocalApplicationData`, joka Windowsissa vastaa kansiota `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`WasmBuildUtility`-luokan metodit `EnsureDotnetInstalled`, `EnsureWasiInstalled` ja `EnsureCCKWasmModuleInstalled` tarkistavat kukin oman työkalunsa version. Jos asennettu versio poikkeaa kiinnitetystä, metodi lataa kiinnitetyn version. .NET SDK:n x64-versio asennetaan virallisella skriptillä `dotnet-install.ps1` tai `dotnet-install.sh`, ja WASI SDK haetaan osoitteessa `github.com/WebAssembly/wasi-sdk` julkaistuista versioista. CCK:n WASM-moduuli ladataan tiedostona `release-0.0.86.zip` osoitteesta `files.chilloutvr.net/wasm_module/`. Kun editorin asetus `UseDevWasmModule` on käytössä, CCK ohittaa moduulin latauksen ja csproj-tiedosto tuo asetukset kansiosta `CCKWasmModule-dev`.

## CCK:n luoma projektitiedosto [#generated-csproj]

Tavallisessa koonnissa `externalProjectPath` on tyhjä, jolloin `WasmBuildUtility.GenerateCsproj` kirjoittaa seuraavan projektitiedoston.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

Valtaosa asetuksista tulee tuodusta `WasmModule.props`-tiedostosta. Se määrittelee WASI/WASM-kohdekehyksen ja RID-tunnisteen, Unityn tyyppejä ja CVR:n rajapintaa vastaavat sovitekokoonpanot, ILC:n asetukset sekä tulostiedoston polun `{WasmOutputPath}WasmModule.wasm`.

## Skriptien käsittely koonnissa [#script-discovery]

`WasmBuildProcessor.BuildScripts` suoritetaan takaisinkutsun `OnPreProcess{Avatar|Spawnable|World}` yhteydessä. Metodi käsittelee skriptit seuraavassa järjestyksessä.

1. CCK käy läpi käsiteltävän hierarkian kaikki `WasmBehaviour`-komponentit ja lisää käännettävien tiedostojen joukkoon kunkin komponentin lähteenä olevan `MonoScript`-resurssin polun. CCK lisää tilalle `WasmRuntimeBehaviour`-komponentin metodilla `CCKCommonTools.AddComponentInPlace` ja kopioi siihen `enabled`-arvon sekä serialisoitujen kenttien tiedot. CCK tuhoaa alkuperäisen komponentin vasta, kun viitteet on kohdistettu korvaavaan komponenttiin ja Unity-tapahtumat on kytketty siihen uudelleen.
2. CCK käy läpi luettelon `CCKWasmProjectDescriptor.includedScripts` ja lisää kunkin `MonoScript`-resurssin tiedostopolun. Abstraktit tyypit ja tyypit, jotka eivät peri `WasmBehaviour`-luokkaa, jäävät pois.
3. CCK tutkii reflektiolla kaikki näin kerätyt tyypit. `ScanForUnityEvents` etsii kutakin `UnityEvents`-luettelotyypin lippua vastaavan nimisen metodin ja asettaa lipun bitin, jos metodi löytyy. `ScanForGameEvents` käy samalla tavalla läpi `GameEvents`-luettelotyypin liput. CCK tallentaa tuloksen rakenteeseen `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. CCK järjestää luokat metodin `WasmBuildUtility.GetHash` palauttaman arvon eli luokan nimestä lasketun FNV-1a-tiivisteen mukaan ja numeroi ne nollasta alkaen. Luokan indeksi toimii sen `behaviourId`-tunnisteena.
5. CCK luo `UnityEventRegister.cs`-tiedoston `UnityEventSerializationContext`-kontekstin tietojen perusteella ja tallentaa sen samaan kansioon csproj-tiedoston kanssa. Luotu tiedosto rekisteröi kaikki skenestä löytyneet pysyvät tapahtumakuuntelijat.
6. CCK ajaa komennon `dotnet publish -c Release` ja valitsee asetuksen `-c Debug`, kun virheenkorjaus on käytössä tai editori on Play Mode -tilassa. CCK lisää luotua projektia varten argumentin `--source https://api.nuget.org/v3/index.json`. Se lukee vakiotulosteen ja virhetulosteen rivi kerrallaan ja kirjaa merkkijonon `: warning ` sisältävät rivit metodilla `Debug.LogWarning` ja merkkijonon `: error ` sisältävät rivit metodilla `Debug.LogError`. Kun yksityiskohtainen koontiloki on käytössä, CCK kirjaa muutkin rivit metodilla `Debug.Log`. Jos tulosteessa on virherivi tai komennon paluukoodi poikkeaa nollasta, koonti keskeytyy poikkeukseen `WasmCompilationException`.
7. CCK tuo moduulin `Assets/WasmModule.wasm`. Jos moduulitiedosto puuttuu tai tuonti epäonnistuu, koonti keskeytyy poikkeukseen `FileNotFoundException`. Onnistuneen tuonnin jälkeen CCK lisää juuriobjektiin tarvittaessa `WasmVMAnchor`-komponentin ja asettaa siihen arvot `moduleAsset` ja `behaviourInfos`, kaikkien `definedGameEvents`-arvojen yhdisteen sekä arvon `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, tällä hetkellä `1`).

Jos koontikäsittelijä ei löydä yhtään skriptipolkua, se lopettaa käsittelyn ennen käännöstä ja sisältö julkaistaan ilman moduulia.

## Projektikansio [#project-directory]

Kun ulkoista projektia ei ole määritetty, CCK luo projektin Unity-projektin alikansioon `Library/CCKWasmBuilds/{localEditorIdentifier}/`. Se kirjoittaa csproj-tiedoston ja tiedoston `UnityEventRegister.cs` uudelleen vain, jos niiden sisältö muuttuu. Näin seuraavassa koonnissa voi hyödyntää edellisen koonnin tuloksia siltä osin kuin tiedostot pysyvät samoina.

## Propien ja avatarien moduulit [#prop-and-avatar-modules]

Koonti etenee kaikilla sisältötyypeillä samoin, ja ainoa ero on esikääntäjän määrittely `CVR_SCRIPTING_CONTEXT_*`. Sisältötyyppi vaikuttaa linkitykseen vasta latausvaiheessa, jolloin maailman moduuli käyttää maailman linkittäjää ja propin tai avatarin moduuli propin linkittäjää. Propin tai avatarin moduuli kääntyy ja latautuu, vaikka se kutsuisi vain maailmoille tarkoitettua rajapintaa. Tällainen kutsu jää kuitenkin vaille vaikutusta. Syyn selittää [Arkkitehtuuri-sivun kohta kahdesta linkittäjästä](architecture.md#two-linkers-world-and-prop).

## Ulkoisen projektin polku [#external-project-path]

Kun `CCKWasmProjectDescriptor.externalProjectPath` on asetettu, CCK jättää csproj-tiedoston luomatta ja ajaa komennon `dotnet publish` ulkoiselle projektille. Käytä ulkoista projektia, kun tarvitaan NuGet-paketteja, oma kansiorakenne tai WASM-moduuliprojekti, jota voi käyttää myös Unityn ulkopuolisilla työkaluilla. Lisää ulkoiseen projektiin tarvittavat `<PackageReference>`-rivit itse. CCK julkaisee ulkoisen projektin ilman argumenttia `--source`, joten pakettien palautus käyttää NuGet-asetuksissa määritettyjä lähteitä. CCK:n luoma projekti hakee paketit aina osoitteesta nuget.org.

Ennen kuin CCK käynnistää `dotnet`-prosessin, se poistaa muuttujan `MSBuildSDKsPath` prosessille välitettävästä editorin ympäristöstä. Näin muualla koneella määritetty SDK-polku ei ohjaa koontia käyttämään toista SDK:ta.

## Debug- ja Release-kokoonpanot [#debug-vs-release]

| Kokoonpano | Milloin | Komento | Tulos |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` ja Play Mode pois käytöstä | `dotnet publish -c Release` | Pienempi ja nopeampi `.wasm` ilman virheenkorjaustietoja. |
| Debug | `enableDebugging == true` tai Play Mode käytössä | `dotnet publish -c Debug` | Suurempi `.wasm`, jossa on DWARF-osioita. Wasmtimen `WithDebugInfo(true)` tekee pinonjäljistä käyttökelpoisia, kun se on `WasmManager`-asetuksissa. |

Kun `CCKEditorPrefs.WasmVerboseBuild` on käytössä, CCK lisää julkaisukomentoon binäärilokin tuottavan argumentin `-bl` ja kirjaa jokaisen tulosterivin metodilla `Debug.Log`.

## Reflektio [#reflection]

Projektitiedoston oletusasetus `<IlcDisableReflection>true</IlcDisableReflection>` ohjaa ILC:n jättämään reflektion metatietotaulukot pois. Se pitää moduulin pienenä, mutta tyyppejä reflektion avulla tutkiva koodi ei toimi. Ota tarvittaessa käyttöön asetus `CCKWasmProjectDescriptor.enableReflection`, jolloin CCK poistaa kyseisen ominaisuuden projektitiedostosta ja julkaisee moduulin täydellä reflektiotuella. Moduulitiedosto kasvaa tällöin huomattavasti.

## Unity-tapahtumien uudelleenkytkentä [#unity-event-rewiring]

`BuildScripts` käy läpi myös kaikki `SerializedProperty`-arvot, joiden tyyppi on `PersistentCall` eli Unityn serialisoitu tapahtumankäsittelijän tieto. Jos tallennetun kutsun kohde on `WasmBehaviour`-instanssi, koontikäsittelijä vaihtaa kohteeksi sen tilalle lisätyn `WasmRuntimeBehaviour`-komponentin ja tallentaa metodin nimen merkkijonona. Tarkempi kuvaus on sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Koonnin tulokset [#output]

| Tulos | Kuvaus |
|--------|-------------|
| `Assets/WasmModule.wasm` | Moduulin binääritiedosto. Jokainen koonti luo sen uudelleen, joten älä lisää sitä versionhallintaan tai muokkaa sitä käsin. |
| `WasmVMAnchor` juuren GameObjectissa | Viittaa moduuliin ajon aikana ja sisältää käyttäytymiskomponenttien metatiedot. |
| `{projectDirectory}/UnityEventRegister.cs` | Kirjoitetaan uudelleen, kun sisältö muuttuu. Rekisteröi pysyvät UnityEvent-kuuntelijat. |
| `{projectDirectory}/WasmModule.csproj` | Kirjoitetaan uudelleen, kun sisältö muuttuu. |

## Vianmääritys [#common-issues]

Jos koonti näyttää pysähtyneen 50 prosenttiin, CCK asentaa yleensä .NET SDK:ta tai WASI SDK:ta ensimmäistä kertaa. Tarkista edistymispalkin teksti. Jos siinä lukee "Installing .NET SDK", lataus on yhä käynnissä.

Jos `WasmModule`-luokissa ilmenee virhe `error CS0103`, tarkista koodin nimiavaruudet. Moduuli käännetään csproj-tiedoston perusteella käyttäen SDK:ta `Microsoft.NET.Sdk`, kun taas editorissa käännöksestä vastaa Unityn oma kääntäjä. Esimerkiksi `UnityEngine.Object` tulee moduulin käännökseen tiedoston `WasmModule.props` määrittämistä sovitekokoonpanoista. Jos sovitekokoonpanon tarjoama nimiavaruus poikkeaa koodin käyttämästä nimiavaruudesta, moduulin käännös epäonnistuu, vaikka koodi kääntyisi editorissa.

Osa sidonnoista aiheuttaa edelleen poikkeuksen `NotImplementedException`. Näihin kuuluu esimerkiksi `Player.SetOriginPosition`. Ne on lueteltu sivulla [CVR:n isäntäfunktiot](api/cvr-bindings.md). Jos kutsu kääntyy mutta jää propissa tai avatarissa vaille vaikutusta, kyseessä on vain maailmoissa käytettävä rajapinta. Tarkista sen saatavuus sivulta [Rajapinnan sidonnat](api/bindings-surface.mdx).

## Aiheesta lisää [#related]

[Skriptien kirjoittaminen](authoring.md) käsittelee skriptien laatimista, [Moduulin elinkaari](runtime-lifecycle.md) kuvaa moduulin toimintaa koonnin jälkeen ja [Rajoitukset](limits.md) selittää, mitä tapahtuu kutsun kestäessä liian kauan.
