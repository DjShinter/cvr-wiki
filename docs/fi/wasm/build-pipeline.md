---
title: Koontiprosessi
description: Näin CCK kokoaa C#-skriptisi .wasm-moduuliksi .NET 10:n esiversion NativeAOT-kääntäjällä, WASI SDK 25:llä ja CCK:n WASM-moduulilla 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Kun kokoat avatarin, esineen tai maailman CCK:lla, `WasmBuildProcessor` kerää kaikki `WasmBehaviour`-komponentit ja `CCKWasmProjectDescriptor.includedScripts`-luettelon skriptit. Se luo `WasmModule.csproj`-projektitiedoston ja ajaa sille komennon `dotnet publish`. Tuloksena syntyvä `Assets/WasmModule.wasm` tallennetaan juuriobjektin `WasmVMAnchor`-komponenttiin. Ensimmäisellä käyttökerralla työkaluketju (.NET 10:n SDK:n esiversio, WASI SDK 25 ja CCK:n WASM-moduuli 0.0.86) ladataan paikallisten sovellustietojen kansion alle polkuun `ChilloutVR/CVRBuildTools/`.

## Kiinnitetyt työkaluversiot

Versiot on määritelty vakioina luokassa `WasmBuildUtility`.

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

## Työkalujen asennuskansio

Työkalut asennetaan polkuun `ChilloutVR/CVRBuildTools/` kansion `Environment.SpecialFolder.LocalApplicationData` alle. Windowsissa tämä kansio on `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Luokan `WasmBuildUtility` metodit `EnsureDotnetInstalled`, `EnsureWasiInstalled` ja `EnsureCCKWasmModuleInstalled` tarkistavat kukin asennetun version ja lataavat kiinnitetyn version, jos se poikkeaa asennetusta. .NET SDK asennetaan virallisella `dotnet-install.ps1`- tai `dotnet-install.sh`-skriptillä (x64), ja WASI SDK ladataan osoitteen `github.com/WebAssembly/wasi-sdk` julkaisuista. CCK:n WASM-moduuli ladataan tiedostona `release-0.0.86.zip` osoitteesta `files.chilloutvr.net/wasm_module/`. Jos editorin asetus `UseDevWasmModule` on päällä, moduulin lataus ohitetaan ja csproj-tiedosto käyttää `CCKWasmModule-dev`-kansiota.

## Luotu csproj-tiedosto

Kun `externalProjectPath` on tyhjä, `WasmBuildUtility.GenerateCsproj` luo seuraavan projektitiedoston.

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

Suurin osa asetuksista tuodaan tiedostosta `WasmModule.props`. Siinä määritellään WASI/WASM-kohdekehys ja RID-tunniste, Unityn tyyppejä ja CVR:n rajapintaa vastaavat sovitekokoonpanot, ILC:n asetukset sekä tulospolku `{WasmOutputPath}WasmModule.wasm`.

## Skriptien kerääminen

`WasmBuildProcessor.BuildScripts` ajetaan takaisinkutsun `OnPreProcess{Avatar|Spawnable|World}` yhteydessä. Se käy läpi seuraavat vaiheet.

1. Käy läpi nykyisen hierarkian kaikki `WasmBehaviour`-komponentit. Lisää käännettäviin tiedostoihin komponentin lähteenä olevan `MonoScript`-resurssin polku. Lisää tilalle `WasmRuntimeBehaviour` metodilla `CCKCommonTools.AddComponentInPlace` ja kopioi samalla `enabled` sekä serialisoitujen kenttien tiedot. Tuhoa alkuperäinen komponentti, kun viittaukset ja UnityEvents-tapahtumat on kytketty uudelleen.
2. Käy läpi `CCKWasmProjectDescriptor.includedScripts` ja lisää jokaisen `MonoScript`-resurssin tiedostopolku. Ohita abstraktit tyypit ja tyypit, jotka eivät peri luokkaa `WasmBehaviour`.
3. Tutki jokainen näin saatu tyyppi reflektiolla. `ScanForUnityEvents` etsii kutakin `UnityEvents`-luettelotyypin lippua vastaavan nimisen metodin ja asettaa bitin, jos metodi löytyy. `ScanForGameEvents` tekee saman `GameEvents`-luettelotyypille. Tulos tallennetaan rakenteeseen `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Järjestä luokat metodin `WasmBuildUtility.GetHash` palauttaman tiivisteen mukaan (luokan nimen FNV-1a-tiiviste) ja numeroi ne nollasta alkaen. Indeksi on `behaviourId`.
5. Luo `UnityEventRegister.cs` käyttäen `UnityEventSerializationContext`-kontekstia ja sijoita se csproj-tiedoston viereen. Tiedosto rekisteröi kaikki skenessä olevat pysyvät tapahtumakuuntelijat.
6. Aja `dotnet publish -c Release` tai käytä asetusta `-c Debug` virheenkorjauksessa tai Play Modessa. Lisää luodulle projektille `--source https://api.nuget.org/v3/index.json`. Lue vakiotuloste ja virhetuloste rivi kerrallaan. Kirjaa merkkijonon `: warning ` sisältävät rivit metodilla `Debug.LogWarning` ja merkkijonon `: error ` sisältävät rivit metodilla `Debug.LogError`. Kun yksityiskohtainen koontiloki on käytössä, kirjaa muutkin rivit metodilla `Debug.Log`. Virherivi tai nollasta poikkeava paluukoodi keskeyttää koonnin poikkeukseen `WasmCompilationException`.
7. Tuo syntynyt `Assets/WasmModule.wasm`. Jos tiedosto puuttuu tai tuonti epäonnistuu, koonti aiheuttaa poikkeuksen `FileNotFoundException`. Lisää juuriobjektiin tarvittaessa `WasmVMAnchor` ja aseta `moduleAsset`, `behaviourInfos`, kaikkien `definedGameEvents`-arvojen yhdiste sekä `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, tällä hetkellä `1`).

Jos skriptipolkuja ei löytynyt, koonti päättyy ennen käännöstä ja sisältö julkaistaan ilman moduulia.

## Projektikansio

Jos et käytä ulkoista projektia, luotu projekti sijaitsee Unity-projektisi kansiossa `Library/CCKWasmBuilds/{localEditorIdentifier}/`. Csproj-tiedosto ja `UnityEventRegister.cs` kirjoitetaan uudelleen vain, jos niiden sisältö muuttuu. Näin muuttumattomia osia ei tarvitse koota uudelleen.

## Esineiden ja avatarien moduulit

Koonti toimii kaikille sisältötyypeille samalla tavalla lukuun ottamatta esikääntäjän määrittelyä `CVR_SCRIPTING_CONTEXT_*`. Ero näkyy latauksessa. Maailman moduuli käyttää maailman linkittäjää, kun taas esineiden ja avatarien moduulit käyttävät esineen linkittäjää. Esineen tai avatarin moduuli voidaan koota ja ladata, vaikka se kutsuisi vain maailmoissa käytettäviä rajapintoja. Tällaisilla kutsuilla ei ole vaikutusta. Katso [Arkkitehtuuri-sivun kohta kahdesta linkittäjästä](architecture.md#two-linkers-world-and-prop).

## Ulkoisen projektin polku

Jos `CCKWasmProjectDescriptor.externalProjectPath` on asetettu, CCK ohittaa csproj-tiedoston luonnin ja ajaa komennon `dotnet publish` omalle projektillesi. Käytä ulkoista projektia, jos haluat käyttää NuGet-paketteja (lisää `<PackageReference>`-rivit itse), järjestää kansiot haluamallasi tavalla tai käyttää WASM-moduuliprojektia myös Unityn ulkopuolisilla työkaluilla. Oman projektin julkaisukomennosta jätetään pois argumentti `--source`, joten paketit palautetaan NuGet-asetustesi mukaisista lähteistä. Luotu projekti hakee paketit aina osoitteesta nuget.org.

Ennen kuin CCK käynnistää `dotnet`-prosessin, se poistaa ympäristömuuttujan `MSBuildSDKsPath` editorilta periytyvästä ympäristöstä. Näin koneella muualla määritetty SDK-polku ei vaikuta koontiin.

## Debug- ja Release-kokoonpanot

| Kokoonpano | Milloin | Komento | Tulos |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` ja Play Mode pois käytöstä | `dotnet publish -c Release` | Pienempi ja nopeampi `.wasm` ilman virheenkorjaustietoja. |
| Debug | `enableDebugging == true` tai Play Mode käytössä | `dotnet publish -c Debug` | Suurempi `.wasm`, jossa on DWARF-osioita. Wasmtimen `WithDebugInfo(true)` tekee pinonjäljistä käyttökelpoisia, kun se on `WasmManager`-asetuksissa. |

`CCKEditorPrefs.WasmVerboseBuild` lisää julkaisukomentoon argumentin `-bl` (binääriloki) ja kirjaa kaikki tulosterivit metodilla `Debug.Log`.

## Reflektio

Csproj-tiedosto asettaa oletuksena `<IlcDisableReflection>true</IlcDisableReflection>`, jolloin ILC jättää reflektion metatietotaulukot pois. Moduuli pysyy pienenä, mutta tyyppejä reflektiolla tutkiva koodi lakkaa toimimasta. Kun otat käyttöön asetuksen `CCKWasmProjectDescriptor.enableReflection`, ominaisuus poistetaan projektitiedostosta ja moduuli julkaistaan täydellä reflektiotuella. Tiedostosta tulee tällöin paljon suurempi.

## Unity-tapahtumien uudelleenkytkentä

`BuildScripts` käy läpi myös kaikki `SerializedProperty`-arvot, joiden tyyppi on `PersistentCall` (Unityn serialisoidut tapahtumankäsittelijän tiedot). Jos kohteena on `WasmBehaviour`-instanssi, kutsu ohjataan sen tilalle lisättyyn `WasmRuntimeBehaviour`-komponenttiin ja metodin nimi annetaan merkkijonona. Katso [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Koontitulokset

| Tulos | Kuvaus |
|--------|-------------|
| `Assets/WasmModule.wasm` | Moduulin binääritiedosto. Jokainen koonti luo sen uudelleen, joten älä lisää sitä versionhallintaan tai muokkaa sitä käsin. |
| `WasmVMAnchor` juuren GameObjectissa | Viittaa moduuliin ajon aikana ja sisältää käyttäytymiskomponenttien metatiedot. |
| `{projectDirectory}/UnityEventRegister.cs` | Kirjoitetaan uudelleen, kun sisältö muuttuu. Rekisteröi pysyvät UnityEvent-kuuntelijat. |
| `{projectDirectory}/WasmModule.csproj` | Kirjoitetaan uudelleen, kun sisältö muuttuu. |

## Yleiset ongelmat

Jos koonti näyttää pysähtyneen 50 prosenttiin, kyse on yleensä .NET SDK:n tai WASI SDK:n ensimmäisestä asennuksesta. Katso edistymispalkin tekstiä. Jos siinä lukee "Installing .NET SDK", lataus on vielä käynnissä.

`WasmModule`-luokissa näkyvä `error CS0103` johtuu siitä, että csproj-tiedosto käyttää käännökseen `Microsoft.NET.Sdk`-kehityspakettia Unityn kääntäjän sijaan. Esimerkiksi `UnityEngine.Object` tulee tiedoston `WasmModule.props` määrittämistä sovitekokoonpanoista. Jos koodin nimiavaruus ei vastaa sovitteen tarjoamaa nimiavaruutta, tämä käännös epäonnistuu, vaikka koodi kääntyisi Unityn editorissa.

Muutama sidonta aiheuttaa edelleen poikkeuksen `NotImplementedException`. Yksi niistä on `Player.SetOriginPosition`. Katso luettelo sivulta [CVR:n isäntäfunktiot](api/cvr-bindings.md). Jos kutsu kääntyy mutta ei tee mitään esineessä tai avatarissa, se on käytettävissä vain maailmoissa. Voit tarkistaa asian sivulta [Rajapinnan sidonnat](api/bindings-surface.mdx).

## Aiheeseen liittyvää

[Skriptien kirjoittaminen](authoring.md) neuvoo, miten kirjoitat skriptejä. [Moduulin elinkaari](runtime-lifecycle.md) kuvaa, mitä moduuli tekee koonnin jälkeen. [Rajoitukset](limits.md) kertoo, mitä tapahtuu, kun kutsu kestää liian kauan.
