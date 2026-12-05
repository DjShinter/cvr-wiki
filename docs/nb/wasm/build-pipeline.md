---
title: Byggeprosessen
description: Slik gjør CCK C#-skriptene dine om til en .wasm-modul med NativeAOT fra forhåndsversjonen av .NET 10, WASI SDK 25 og CCKs WASM-modul 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Hver gang du bygger en avatar, en rekvisitt eller en verden med CCK, samler `WasmBuildProcessor` inn alle `WasmBehaviour`-komponentene og alle skriptene i `CCKWasmProjectDescriptor.includedScripts`. Den genererer `WasmModule.csproj` og kjører `dotnet publish` på prosjektfilen. Den ferdige modulen, `Assets/WasmModule.wasm`, lagres på rotobjektets `WasmVMAnchor`. Første gang verktøyene trengs, lastes forhåndsversjonen av .NET 10 SDK, WASI SDK 25 og CCKs WASM-modul 0.0.86 ned til `ChilloutVR/CVRBuildTools/` i den lokale mappen for programdata.

## Fastlåste verktøyversjoner

Versjonene er angitt som konstanter i `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Verktøy | Oppgave |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT-kompilatoren (ILC), med WASI/WASM som mål. |
| WASI SDK 25.0 | Verktøykjeden med `clang` og `wasm-ld`. |
| CCKs WASM-modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` og mellomlagene som skriptene dine kompileres mot. |

## Hvor verktøyene installeres

Verktøyene installeres i `ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData`, som på Windows er `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` og `EnsureCCKWasmModuleInstalled` i `WasmBuildUtility` sjekker hver sin installerte versjon og laster ned den fastlåste versjonen hvis den avviker. .NET SDK installeres med det offisielle skriptet `dotnet-install.ps1` eller `dotnet-install.sh` (x64). WASI SDK hentes fra utgivelsene på `github.com/WebAssembly/wasi-sdk`, og CCKs WASM-modul hentes som `release-0.0.86.zip` fra `files.chilloutvr.net/wasm_module/`. Hvis editorinnstillingen `UseDevWasmModule` er aktivert, hopper byggeprosessen over nedlastingen av modulen og importerer `CCKWasmModule-dev` i prosjektfilen.

## Generert prosjektfil

Når `externalProjectPath` er tom, skriver `WasmBuildUtility.GenerateCsproj` denne prosjektfilen.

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

Det meste av oppsettet kommer fra den importerte filen `WasmModule.props`. Den angir målrammeverket og RID for WASI/WASM, mellomlagene for Unity-typene og CVR-API-et, ILC-innstillingene og utdatastien `{WasmOutputPath}WasmModule.wasm`.

## Slik finner CCK skriptene

`WasmBuildProcessor.BuildScripts` kjøres ved `OnPreProcess{Avatar|Spawnable|World}` og går gjennom disse stegene.

1. Gå gjennom alle `WasmBehaviour`-komponentene i det gjeldende hierarkiet. Legg filstien til komponentens `MonoScript` til i samlingen av filer som skal kompileres. Sett inn en `WasmRuntimeBehaviour` på samme plass med `CCKCommonTools.AddComponentInPlace`, og kopier `enabled` og de serialiserte feltdataene. Fjern originalen når referanser og Unity-hendelser er koblet om.
2. Gå gjennom `CCKWasmProjectDescriptor.includedScripts` og legg til filstien til hvert `MonoScript`. Hopp over abstrakte typer og typer som ikke arver fra `WasmBehaviour`.
3. Undersøk hver av typene ved hjelp av refleksjon. `ScanForUnityEvents` ser etter en metode med samme navn som hvert flagg i enumen `UnityEvents` og setter den tilsvarende biten når metoden finnes. `ScanForGameEvents` gjør det samme for `GameEvents`. Resultatet lagres i `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sorter klassene etter `WasmBuildUtility.GetHash` (FNV-1a av klassenavnet) og nummerer dem fra 0. Bruk indeksen som `behaviourId`.
5. Generer `UnityEventRegister.cs` fra `UnityEventSerializationContext` og legg filen ved siden av prosjektfilen. Den registrerer alle vedvarende hendelseslyttere som ble funnet i scenen.
6. Kjør `dotnet publish -c Release`, eller `-c Debug` ved feilsøking eller i Play Mode. Legg til `--source https://api.nuget.org/v3/index.json` for det genererte prosjektet. Les standardutdata og standardfeil linje for linje. Bruk `Debug.LogWarning` for linjer som inneholder `: warning `, og `Debug.LogError` for linjer som inneholder `: error `. Når detaljert byggelogging er på, logges øvrige linjer med `Debug.Log`. En feillinje eller en avslutningskode ulik null avbryter byggingen med `WasmCompilationException`.
7. Importer den ferdige filen `Assets/WasmModule.wasm`. Hvis filen mangler eller importen mislykkes, kaster byggeprosessen `FileNotFoundException`. Legg til en `WasmVMAnchor` på rotobjektet hvis det mangler en. Sett `moduleAsset`, `behaviourInfos`, unionen av alle `definedGameEvents` og `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, som for øyeblikket er `1`).

Hvis ingen skriptstier ble samlet inn, stopper byggeprosessen før kompilering og innholdet leveres uten en modul.

## Prosjektmappe

Når du bygger uten et eksternt prosjekt, ligger det genererte prosjektet i `Library/CCKWasmBuilds/{localEditorIdentifier}/` i Unity-prosjektet ditt. Prosjektfilen og `UnityEventRegister.cs` skrives bare på nytt når innholdet endres, slik at senere bygg kan gjenbruke det som allerede er kompilert.

## Moduler for rekvisitter og avatarer

Med unntak av det betingede kompileringssymbolet `CVR_SCRIPTING_CONTEXT_*` er byggeprosessen lik for alle innholdstyper. Forskjellen viser seg når modulen lastes inn. Verdensmoduler kobles til verdenslenkeren, mens moduler for rekvisitter og avatarer kobles til rekvisittlenkeren. Du kan bygge og laste inn en modul for en rekvisitt eller en avatar selv om den kaller API-er som bare er tilgjengelige for verdener. Slike kall har ingen virkning. [Avsnittet om de to lenkerne på siden om arkitektur](architecture.md#two-linkers-world-and-prop) forklarer hvorfor.

## Sti til et eksternt prosjekt

Hvis du angir `CCKWasmProjectDescriptor.externalProjectPath`, hopper byggeprosessen over genereringen av prosjektfilen og kjører `dotnet publish` på prosjektet ditt. Bruk denne løsningen når du trenger NuGet-pakker (du legger selv til `<PackageReference>`-linjene), din egen mappestruktur eller et WASM-modulprosjekt som også kan brukes av verktøy utenfor Unity. CCK publiserer prosjektet ditt uten argumentet `--source`, så NuGet henter pakkene fra kildene i konfigurasjonen din. For det genererte prosjektet hentes pakkene alltid fra nuget.org.

Før CCK starter `dotnet`, fjerner den en eventuell `MSBuildSDKsPath` fra miljøet prosessen arver fra editoren. Dermed kan en SDK-sti som er angitt et annet sted på maskinen, ikke styre byggeprosessen til en annen SDK.

## Debug og Release

| Konfigurasjon | Når | Kommando | Resultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, utenfor Play Mode | `dotnet publish -c Release` | Mindre og raskere `.wasm` uten feilsøkingsdata. |
| Debug | `enableDebugging == true` eller Play Mode | `dotnet publish -c Debug` | Større `.wasm` med DWARF-seksjoner. Wasmtime-innstillingen `WithDebugInfo(true)` i oppsettet til `WasmManager` gjør stakksporene brukbare. |

`CCKEditorPrefs.WasmVerboseBuild` legger til `-bl` (binærlogg) i publiseringskommandoen og logger alle utdatalinjer med `Debug.Log`.

## Refleksjon

Som standard setter prosjektfilen `<IlcDisableReflection>true</IlcDisableReflection>`, slik at ILC fjerner metadatatabellene for refleksjon. Modulen blir liten, men kode som bruker refleksjon til å undersøke typer, vil feile. Aktiver `CCKWasmProjectDescriptor.enableReflection` for å fjerne denne egenskapen og publisere en modul med full støtte for refleksjon. Filen blir da betydelig større.

## Omkobling av Unity-hendelser

Under `BuildScripts` går byggeprosessoren også gjennom alle `SerializedProperty`-oppføringer av typen `PersistentCall`, som er Unitys serialiserte data om hendelsesbehandlere. Oppføringer som peker på en `WasmBehaviour`-instans, skrives om til å peke på den nye `WasmRuntimeBehaviour`-instansen, med metodenavnet som tekststreng. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md) for detaljer.

## Byggeresultater

| Resultat | Beskrivelse |
|--------|-------------|
| `Assets/WasmModule.wasm` | Modulens binærfil. Den genereres på nytt ved hvert bygg, så hold den utenfor versjonskontroll og la byggeprosessen skrive filen. |
| `WasmVMAnchor` på rotobjektet (GameObject) | Peker på modulen under kjøring og inneholder metadata om skriptkomponentene. |
| `{projectDirectory}/UnityEventRegister.cs` | Skrives på nytt når innholdet endres. Registrerer vedvarende lyttere for UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | Skrives på nytt når innholdet endres. |

## Vanlige problemer

Når fremdriften blir stående på 50 %, installeres vanligvis .NET SDK eller WASI SDK for første gang. Se på teksten ved fremdriftsindikatoren. Hvis det står «Installing .NET SDK», pågår nedlastingen fortsatt.

`error CS0103` i `WasmModule`-klasser kan oppstå fordi prosjektfilen bruker `Microsoft.NET.Sdk` til å bygge og henter typer som `UnityEngine.Object` fra mellomlagene i `WasmModule.props`. Hvis navnerommene i koden ikke samsvarer med dem mellomlagene eksponerer, feiler denne kompileringen selv om koden kompileres i Unity-editoren.

Noen bindinger kaster fremdeles `NotImplementedException`, blant annet `Player.SetOriginPosition`. Du finner dem under [Vertsfunksjoner i CVR](api/cvr-bindings.md). Hvis et kall kompilerer uten å ha noen virkning i en rekvisitt eller en avatar, kan du sjekke i [Bindingsoversikten](api/bindings-surface.mdx) om det bare er tilgjengelig i verdener.

## Se også

[Skriv et WASM-skript](authoring.md) forklarer hvordan du skriver skript, [Livsløp ved kjøring](runtime-lifecycle.md) beskriver hva modulen gjør når den er bygget, og [Begrensninger](limits.md) forklarer hva som skjer når et kall tar for lang tid.
