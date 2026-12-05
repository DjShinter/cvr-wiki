---
title: Buildforløb
description: Sådan bygger CCK dine C#-scripts til et .wasm-modul med NativeAOT i preview-versionen af .NET 10, WASI SDK 25 og CCK's WASM-modul 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Hver gang du bygger en avatar, en prop eller en verden med CCK, samler `WasmBuildProcessor` alle `WasmBehaviour`-komponenter og alle scripts i `CCKWasmProjectDescriptor.includedScripts`, genererer `WasmModule.csproj` og kører `dotnet publish` på projektet. Den resulterende fil `Assets/WasmModule.wasm` gemmes på rodobjektets `WasmVMAnchor`. Værktøjskæden (preview-versionen af .NET 10 SDK, WASI SDK 25 og CCK's WASM-modul 0.0.86) hentes første gang, den skal bruges, til `ChilloutVR/CVRBuildTools/` i din lokale mappe til programdata.

## Fastlåste værktøjsversioner

Versionerne er defineret som konstanter i `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Værktøj | Funktion |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT-kompileren (ILC) med WASI/WASM som målplatform. |
| WASI SDK 25.0 | Værktøjskæden med `clang` og `wasm-ld`. |
| CCK's WASM-modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` og de adapterbiblioteker, dine scripts kompileres imod. |

## Hvor værktøjerne installeres

Værktøjerne installeres i `ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData`, som på Windows er `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` og `EnsureCCKWasmModuleInstalled` i `WasmBuildUtility` kontrollerer hver især den installerede version og henter den fastlåste version, hvis den afviger. .NET SDK hentes med det officielle script `dotnet-install.ps1` eller `dotnet-install.sh` (x64), WASI SDK hentes fra udgivelserne på `github.com/WebAssembly/wasi-sdk`, og CCK's WASM-modul hentes som `release-0.0.86.zip` fra `files.chilloutvr.net/wasm_module/`. Hvis editorindstillingen `UseDevWasmModule` er slået til, springer CCK over at hente modulet, og csproj-filen importerer `CCKWasmModule-dev` i stedet.

## Den genererede csproj-fil

Når `externalProjectPath` er tom, bruger CCK standardforløbet, hvor `WasmBuildUtility.GenerateCsproj` skriver følgende projektfil.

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

Det meste af konfigurationen kommer fra importen af `WasmModule.props`. Den angiver målframework og RID for WASI/WASM, adapterbibliotekerne til Unity-typerne og CVR's API-grænseflade, ILC-indstillingerne og outputstien `{WasmOutputPath}WasmModule.wasm`.

## Sådan finder CCK scripts

`WasmBuildProcessor.BuildScripts` kører ved `OnPreProcess{Avatar|Spawnable|World}` og gennemgår følgende trin.

1. Gennemgår alle `WasmBehaviour`-komponenter i det aktuelle hierarki. Stien til komponentens `MonoScript` føjes til de filer, der skal kompileres. En `WasmRuntimeBehaviour` indsættes på samme plads med `CCKCommonTools.AddComponentInPlace`, som kopierer `enabled` og de serialiserede feltdata. Den oprindelige komponent fjernes, når referencer og UnityEvents er omlagt.
2. Gennemgår `CCKWasmProjectDescriptor.includedScripts` og tilføjer filstien for hvert `MonoScript`. Abstrakte typer og typer, der ikke nedarver fra `WasmBehaviour`, springes over.
3. Undersøger hver af de fundne typer med refleksion. `ScanForUnityEvents` leder efter en metode med samme navn som hvert flag i enumtypen `UnityEvents` og sætter de bits, der har en tilsvarende metode. `ScanForGameEvents` gør det samme for `GameEvents`. Resultatet gemmes i `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sorterer klasserne efter `WasmBuildUtility.GetHash` (FNV-1a af klassenavnet) og nummererer dem fra 0. Indekset bliver klassens `behaviourId`.
5. Genererer `UnityEventRegister.cs` ud fra `UnityEventSerializationContext` og lægger filen ved siden af csproj-filen. Den registrerer alle faste hændelseslyttere, der blev fundet i scenen.
6. Kører `dotnet publish -c Release` eller `-c Debug` under fejlfinding eller i Play Mode. For det genererede projekt tilføjes `--source https://api.nuget.org/v3/index.json`. Standardoutput og standardfejl læses linje for linje. Processen bruger `Debug.LogWarning` til linjer med `: warning ` og `Debug.LogError` til linjer med `: error `. Med detaljeret buildlogning slået til logges de øvrige linjer med `Debug.Log`. En fejllinje eller en afslutningskode forskellig fra nul får buildet til at fejle med `WasmCompilationException`.
7. Importerer den genererede `Assets/WasmModule.wasm` (buildet kaster `FileNotFoundException`, hvis filen mangler eller ikke kan importeres), tilføjer en `WasmVMAnchor` på rodobjektet, hvis den mangler, og sætter `moduleAsset`, `behaviourInfos`, foreningen af alle `definedGameEvents` samt `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, som her er `1`).

Hvis CCK ikke finder nogen scriptstier, stopper processen før kompileringen, og indholdet udgives uden et modul.

## Projektmappe

Uden et eksternt projekt ligger det genererede projekt i `Library/CCKWasmBuilds/{localEditorIdentifier}/` i dit Unity-projekt. Csproj-filen og `UnityEventRegister.cs` skrives kun på ny, når deres indhold ændres. Dermed kan buildet genbruge tidligere arbejde, når filerne er uændrede.

## Moduler til props og avatarer

Bortset fra præprocessorsymbolet `CVR_SCRIPTING_CONTEXT_*` foregår buildet ens for alle indholdstyper. Forskellen viser sig, når modulet indlæses. Verdensmoduler bruger linkeren til verdener, mens moduler til props og avatarer bruger linkeren til props. Et modul til en prop eller avatar kan godt bygges og indlæses, selv om det kalder API'er, der kun er tilgængelige for verdener. Kaldene har ingen virkning. [Afsnittet om de to linkere på siden Arkitektur](architecture.md#two-linkers-world-and-prop) forklarer hvorfor.

## Sti til et eksternt projekt

Hvis `CCKWasmProjectDescriptor.externalProjectPath` er angivet, springer CCK genereringen af csproj-filen over og kører `dotnet publish` på dit eget projekt. Brug den mulighed, hvis du vil bruge NuGet-pakker (du tilføjer selv linjerne med `<PackageReference>`), organisere mapperne på din egen måde eller have et WASM-modulprojekt, som værktøjer uden for Unity også kan bruge. Dit eget projekt udgives uden argumentet `--source`, så det henter pakker fra kilderne i din NuGet-konfiguration. Det genererede projekt henter altid pakker fra nuget.org.

Inden CCK starter `dotnet`, fjerner det en eventuel `MSBuildSDKsPath` fra det miljø, processen arver fra editoren. Så kan en SDK-sti, du har angivet et andet sted på maskinen, ikke ændre, hvilken SDK buildet bruger.

## Debug og Release

| Konfiguration | Hvornår | Kommando | Resultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` og uden for Play Mode | `dotnet publish -c Release` | En mindre og hurtigere `.wasm`-fil uden fejlfindingsdata. |
| Debug | `enableDebugging == true` eller i Play Mode | `dotnet publish -c Debug` | En større `.wasm`-fil med DWARF-sektioner. Wasmtimes `WithDebugInfo(true)` i konfigurationen af `WasmManager` gør staksporene brugbare. |

`CCKEditorPrefs.WasmVerboseBuild` tilføjer `-bl` (binær log) til publish-kommandoen og logger hver outputlinje med `Debug.Log`.

## Refleksion

Som standard sætter csproj-filen `<IlcDisableReflection>true</IlcDisableReflection>`, så ILC fjerner metadatatabellerne til refleksion. Det holder modulet lille, men kode, der undersøger typer med refleksion, vil fejle. Slår du `CCKWasmProjectDescriptor.enableReflection` til, fjernes egenskaben, og modulet udgives med fuld understøttelse af refleksion. Filen bliver til gengæld væsentligt større.

## Omlægning af Unity-hændelser

Under `BuildScripts` gennemgår processen også alle `SerializedProperty`-egenskaber af typen `PersistentCall`, som rummer Unitys serialiserede data om hændelseslyttere. Når en egenskab peger på en `WasmBehaviour`-instans, ændres målet til den nye `WasmRuntimeBehaviour`, og metodenavnet angives som en streng. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md) for detaljer.

## Det genererede output

| Output | Beskrivelse |
|--------|-------------|
| `Assets/WasmModule.wasm` | Modulets binærfil. Den genereres ved hvert build, så undlad at lægge den i versionsstyring eller redigere den i hånden. |
| `WasmVMAnchor` på det GameObject, der er rodobjekt | Peger på modulet under kørsel og indeholder scriptkomponenternes metadata. |
| `{projectDirectory}/UnityEventRegister.cs` | Skrives på ny, når indholdet ændres. Registrerer faste UnityEvent-lyttere. |
| `{projectDirectory}/WasmModule.csproj` | Skrives på ny, når indholdet ændres. |

## Almindelige problemer

Hvis et build bliver stående ved 50 %, er det som regel, fordi .NET SDK eller WASI SDK installeres for første gang. Kig på teksten ved statusbjælken. Hvis der står "Installing .NET SDK", er overførslen stadig i gang.

Hvis du får `error CS0103` i klasser i `WasmModule`, skyldes det, at csproj-filen bygger med `Microsoft.NET.Sdk`. Typer som `UnityEngine.Object` kommer fra adapterbibliotekerne i `WasmModule.props`. Kode med navnerum, som adapteren ikke stiller til rådighed, fejler her, selv om den kunne kompileres i Unity-editoren.

Nogle få bindinger kaster stadig `NotImplementedException`, f.eks. `Player.SetOriginPosition`. Du finder dem under [CVR-værtsfunktioner](api/cvr-bindings.md). Hvis et kald kompilerer, men ikke har nogen virkning i en prop eller avatar, kan det kun bruges i verdener. Det kan du slå op i [Bindingskataloget](api/bindings-surface.mdx).

## Relaterede sider

På siden [Skriv et WASM-script](authoring.md) kan du se, hvordan du skriver scripts. [Livscyklus under kørsel](runtime-lifecycle.md) beskriver, hvad modulet gør, når det er bygget, og [Grænser](limits.md) forklarer, hvad der sker, når et kald tager for lang tid.
