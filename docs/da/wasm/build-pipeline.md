---
title: WASM-buildforløb
description: CCK bygger C#-scripts til et .wasm-modul med NativeAOT fra .NET 10 SDK i preview, WASI SDK 25 og version 0.0.86 af CCK's WASM-modul.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Når CCK bygger en avatar, en prop eller en verden, samler `WasmBuildProcessor` alle `WasmBehaviour`-komponenter og alle scripts i `CCKWasmProjectDescriptor.includedScripts`. Buildprocessoren genererer derefter `WasmModule.csproj` og kører `dotnet publish` på projektet. Buildprocessoren knytter den færdige fil `Assets/WasmModule.wasm` til rodobjektets `WasmVMAnchor`. Første gang CCK skal bruge værktøjskæden, henter den .NET 10 SDK i preview, WASI SDK 25 og version 0.0.86 af sit WASM-modul til `ChilloutVR/CVRBuildTools/` i den lokale mappe til programdata.

## Faste værktøjsversioner [#pinned-tool-versions]

Konstanterne i `WasmBuildUtility` fastlægger, hvilke versioner buildet bruger.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Værktøj | Funktion |
|------|------|
| .NET SDK 10.0.100-preview | Indeholder NativeAOT-kompilatoren (ILC), som kompilerer til WASI/WASM. |
| WASI SDK 25.0 | Indeholder værktøjskæden med `clang` og `wasm-ld`. |
| CCK's WASM-modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | Leverer `WasmModule.props` og de adapterbiblioteker, som kompilatoren bruger, når den bygger scripts. |

## Værktøjernes installationsmappe [#tool-install-location]

CCK installerer værktøjerne i `ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData`. I Windows er det mappen `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` og `EnsureCCKWasmModuleInstalled` i `WasmBuildUtility` kontrollerer hver især, om den installerede version svarer til den faste version, og henter den, hvis den installerede version afviger. CCK henter .NET SDK med det officielle script `dotnet-install.ps1` eller `dotnet-install.sh` (x64), WASI SDK fra udgivelserne på `github.com/WebAssembly/wasi-sdk` og CCK's WASM-modul som `release-0.0.86.zip` fra `files.chilloutvr.net/wasm_module/`. Når editorindstillingen `UseDevWasmModule` er slået til, importerer csproj-filen `CCKWasmModule-dev`, og CCK springer hentningen af WASM-modulet over.

## Den genererede csproj-fil [#generated-csproj]

Når feltet `externalProjectPath` er tomt, følger CCK standardforløbet, hvor `WasmBuildUtility.GenerateCsproj` genererer projektfilen nedenfor.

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

Importen af `WasmModule.props` leverer det meste af konfigurationen, herunder målframework og RID for WASI/WASM, adapterbibliotekerne til Unitys typer og CVR's API-grænseflade, ILC-indstillingerne og stien til den færdige fil, `{WasmOutputPath}WasmModule.wasm`.

## Indsamling af scripts [#script-discovery]

Når `WasmBuildProcessor.BuildScripts` kaldes fra `OnPreProcess{Avatar|Spawnable|World}`, udfører buildprocessoren følgende trin.

1. Buildprocessoren gennemgår alle `WasmBehaviour`-komponenter i det aktuelle hierarki og føjer stien til hver komponents `MonoScript` til listen over filer, der skal kompileres. Den indsætter en `WasmRuntimeBehaviour` på den oprindelige komponents plads med `CCKCommonTools.AddComponentInPlace`, som kopierer `enabled` og de serialiserede feltdata. Først når referencerne og Unity-hændelserne er lagt om, fjerner buildprocessoren den oprindelige komponent.
2. Buildprocessoren gennemgår `CCKWasmProjectDescriptor.includedScripts` og tilføjer filstien for hvert `MonoScript`, så længe typen er konkret og nedarver fra `WasmBehaviour`.
3. Buildprocessoren undersøger hver af de indsamlede typer med refleksion. `ScanForUnityEvents` leder efter en metode for hvert flag i enumtypen `UnityEvents` og sætter den tilsvarende bit, når et metodenavn matcher flagets navn. `ScanForGameEvents` gør det samme for `GameEvents`, og buildprocessoren gemmer resultatet i `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Buildprocessoren sorterer klasserne efter `WasmBuildUtility.GetHash` (FNV-1a beregnet ud fra klassenavnet) og nummererer dem fra 0, så hver klasses indeks bliver dens `behaviourId`.
5. Buildprocessoren genererer `UnityEventRegister.cs` ud fra `UnityEventSerializationContext` og placerer filen ved siden af csproj-filen. Den genererede kode registrerer alle de faste hændelseslyttere, som buildprocessoren fandt i scenen.
6. Buildprocessoren kører `dotnet publish -c Release` og vælger `-c Debug` ved fejlfinding eller i Play Mode. For det genererede projekt tilføjer den argumentet `--source https://api.nuget.org/v3/index.json`. Den læser standardoutput og standardfejl linje for linje og skriver til loggen med `Debug.LogWarning` for linjer, der indeholder `: warning `, og `Debug.LogError` for linjer, der indeholder `: error `. Når detaljeret buildlogning er slået til, skriver den de øvrige linjer med `Debug.Log`. En fejllinje eller en afslutningskode forskellig fra nul afbryder buildet med `WasmCompilationException`.
7. Buildprocessoren importerer den færdige fil `Assets/WasmModule.wasm` og kaster `FileNotFoundException`, hvis filen mangler eller ikke kan importeres. Den tilføjer en `WasmVMAnchor` på rodobjektet, hvis der ikke allerede er en, og indstiller `moduleAsset`, `behaviourInfos`, alle spilhændelser, der er angivet i mindst ét af felterne `definedGameEvents`, samt `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, som er `1` i denne version).

Hvis buildprocessoren ikke har indsamlet nogen scriptstier, stopper den før kompilering, så indholdet udgives uden et modul.

## Projektmappe [#project-directory]

Når der ikke er angivet et eksternt projekt, placerer CCK det genererede projekt i `Library/CCKWasmBuilds/{localEditorIdentifier}/` i dit Unity-projekt. CCK skriver kun csproj-filen og `UnityEventRegister.cs` på ny, når indholdet ændrer sig, så efterfølgende builds kan genbruge tidligere arbejde, hvis filerne er uændrede.

## Moduler til props og avatarer [#prop-and-avatar-modules]

Præprocessorsymbolet `CVR_SCRIPTING_CONTEXT_*` er den eneste forskel på, hvordan modulerne bygges til de forskellige indholdstyper. Ved indlæsning bruger verdensmoduler verdenslinkeren, mens moduler til props og avatarer bruger proplinkeren. Et modul til en prop eller en avatar kan stadig bygges og indlæses, selv om det kalder et API, der kun er tilgængeligt i verdener. Kaldet har dog ingen virkning. [Afsnittet om de to linkere](architecture.md#two-linkers-world-and-prop) forklarer hvorfor.

## Sti til et eksternt projekt [#external-project-path]

Når `CCKWasmProjectDescriptor.externalProjectPath` er angivet, kører CCK `dotnet publish` på dit projekt uden at generere en csproj-fil. Brug et eksternt projekt, hvis du vil tilføje NuGet-pakker (tilføj selv linjerne med `<PackageReference>`), bestemme mappestrukturen eller bruge WASM-modulprojektet med værktøjer uden for Unity. CCK kører kommandoen på dit projekt uden argumentet `--source`, så NuGet henter pakker fra kilderne i din NuGet-konfiguration. Ved et genereret projekt henter NuGet altid pakker fra nuget.org.

Før CCK starter `dotnet`, fjerner den en eventuel miljøvariabel med navnet `MSBuildSDKsPath` fra det miljø, processen arver fra editoren. Dermed påvirker en SDK-sti, der er angivet et andet sted på maskinen, ikke buildet.

## Debug og Release [#debug-vs-release]

| Konfiguration | Betingelse | Kommando | Resultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` uden for Play Mode | `dotnet publish -c Release` | En mindre `.wasm`-fil, der kører hurtigere og ikke indeholder fejlfindingsdata. |
| Debug | `enableDebugging == true` eller Play Mode | `dotnet publish -c Debug` | En større `.wasm`-fil med DWARF-sektioner. Når Wasmtime konfigureres med `WithDebugInfo(true)` i `WasmManager`, kan staksporene bruges til fejlfinding. |

Når `CCKEditorPrefs.WasmVerboseBuild` er slået til, føjer CCK `-bl` til publish-kommandoen for at få en binær log og skriver hver linje fra kommandoen til loggen med `Debug.Log`.

## Refleksion [#reflection]

Som standard indeholder csproj-filen `<IlcDisableReflection>true</IlcDisableReflection>`, så ILC fjerner metadatatabellerne til refleksion. Det holder modulet lille, men kode, der bruger refleksion til at undersøge typer, fejler. Slå `CCKWasmProjectDescriptor.enableReflection` til for at fjerne egenskaben fra projektfilen og udgive modulet med fuld understøttelse af refleksion. Det gør filen væsentligt større.

## Omlægning af Unity-hændelser [#unity-event-rewiring]

Under `BuildScripts` gennemgår buildprocessoren også hver `SerializedProperty` af typen `PersistentCall`, som indeholder Unitys serialiserede data om en fast hændelseslytter. Hvis målet er en instans af `WasmBehaviour`, ændrer buildprocessoren det til den `WasmRuntimeBehaviour`, der erstatter den oprindelige komponent, og angiver metodenavnet som en streng. Det er beskrevet nærmere under [Omlægning af Unity-hændelser](unity-events-rewiring.md).

## Buildets filer og komponent [#output]

| Fil eller komponent | Beskrivelse |
|--------|-------------|
| `Assets/WasmModule.wasm` | CCK genererer modulets binærfil ved hvert build, så undlad at lægge filen i versionsstyring eller redigere den manuelt. |
| `WasmVMAnchor` på rodobjektet (et GameObject) | Henviser til modulet under kørsel og indeholder metadata om scriptkomponenterne. |
| `{projectDirectory}/UnityEventRegister.cs` | Registrerer faste lyttere til Unity-hændelser. CCK skriver kun filen på ny, når indholdet ændrer sig. |
| `{projectDirectory}/WasmModule.csproj` | CCK skriver kun filen på ny, når indholdet ændrer sig. |

## Fejlfinding [#common-issues]

Når statusbjælken bliver stående på 50 %, er det som regel, fordi CCK installerer .NET SDK eller WASI SDK for første gang. Hvis der står »Installing .NET SDK« ved statusbjælken, er CCK stadig ved at hente SDK'et.

`error CS0103` i klasser i `WasmModule` hænger sammen med, at csproj-filen bygges med `Microsoft.NET.Sdk` frem for Unitys kompilator. Typer som `UnityEngine.Object` leveres af de adapterbiblioteker, som `WasmModule.props` importerer. Hvis koden bruger et navnerum, som biblioteket ikke stiller til rådighed, fejler WASM-buildet, selv om Unity-editoren kunne kompilere koden.

Enkelte bindinger kaster stadig `NotImplementedException`. Det gælder blandt andet `Player.SetOriginPosition`, som står på listen over [CVR-værtsfunktioner](api/cvr-bindings.md). Hvis et kald kan kompileres, men ingen virkning har i en prop eller på en avatar, er det kun tilgængeligt i verdener. Det fremgår af [bindingskataloget](api/bindings-surface.mdx).

## Relaterede sider [#related]

[Udvikling af scripts](authoring.md) gennemgår, hvordan scripts skrives, og [Kørselsforløb](runtime-lifecycle.md) beskriver, hvad det færdige modul gør. [Grænser](limits.md) forklarer, hvad der sker, hvis et kald tager for lang tid.
