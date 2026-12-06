---
title: Byggeprosess for WASM
description: CCK kompilerer C#-skript til en .wasm-modul med NativeAOT fra forhåndsversjonen av .NET 10, WASI SDK 25 og versjon 0.0.86 av WASM-modulen for CCK.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Når du bygger en avatar, en prop eller en verden med CCK, samler `WasmBuildProcessor` inn alle `WasmBehaviour`-komponentene og alle skriptene som står i `CCKWasmProjectDescriptor.includedScripts`. Deretter oppretter byggeprosessoren `WasmModule.csproj` og kjører `dotnet publish` med den prosjektfilen. CCK lagrer den ferdige modulen `Assets/WasmModule.wasm` på rotobjektets `WasmVMAnchor`-komponent. Første gang CCK trenger verktøykjeden, laster den ned forhåndsversjonen av .NET 10 SDK, WASI SDK 25 og versjon 0.0.86 av WASM-modulen for CCK til `ChilloutVR/CVRBuildTools/` i den lokale programdatamappen.

## Faste verktøyversjoner [#pinned-tool-versions]

`WasmBuildUtility` angir versjonene som konstanter.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Verktøy | Funksjon |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT-kompilatoren (ILC) med WASI/WASM som målplattform. |
| WASI SDK 25.0 | Verktøykjeden som består av `clang` og `wasm-ld`. |
| WASM-modul 0.0.86 for CCK (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` og mellomlagene som kompilatoren bruker når den bygger skriptene. |

## Installasjonsmappe for verktøyene [#tool-install-location]

CCK installerer verktøyene i `ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData`. På Windows tilsvarer den overordnede mappen `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Metodene `EnsureDotnetInstalled`, `EnsureWasiInstalled` og `EnsureCCKWasmModuleInstalled` i `WasmBuildUtility` sjekker hver sin installerte versjon og laster ned den fastsatte versjonen hvis den installerte avviker. CCK bruker det offisielle skriptet `dotnet-install.ps1` eller `dotnet-install.sh` (x64) for å installere .NET SDK, henter WASI SDK fra utgivelsene på `github.com/WebAssembly/wasi-sdk` og laster ned WASM-modulen for CCK som `release-0.0.86.zip` fra `files.chilloutvr.net/wasm_module/`. Når editorinnstillingen `UseDevWasmModule` er slått på, hopper CCK over nedlastingen av modulen, og prosjektfilen importerer `CCKWasmModule-dev` i stedet.

## Generert prosjektfil [#generated-csproj]

Når `externalProjectPath` står tomt, følger CCK standardprosessen og lar `WasmBuildUtility.GenerateCsproj` opprette denne prosjektfilen.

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

Det meste av oppsettet ligger i den importerte filen `WasmModule.props`. Det omfatter målrammeverk og RID for WASI/WASM, mellomlagene for Unity-typene og det tilgjengelige CVR-API-et, ILC-innstillingene og stien `{WasmOutputPath}WasmModule.wasm` til den ferdige modulen.

## Innsamling og behandling av skript [#script-discovery]

Byggeprosessoren kjører `WasmBuildProcessor.BuildScripts` ved `OnPreProcess{Avatar|Spawnable|World}` og følger trinnene nedenfor.

1. Gå gjennom alle `WasmBehaviour`-komponentene i det gjeldende hierarkiet, og ta med filstien til hver komponents `MonoScript` i kompileringen. Sett inn en `WasmRuntimeBehaviour` på samme plass med `CCKCommonTools.AddComponentInPlace`, og kopier verdien til `enabled` og de serialiserte feltdataene til den nye komponenten. Fjern originalen først når referansene og Unity-hendelsene er koblet om.
2. Gå gjennom `CCKWasmProjectDescriptor.includedScripts` og ta med filstien for hvert `MonoScript`, bortsett fra dem som tilhører abstrakte typer eller typer som ikke arver fra `WasmBehaviour`.
3. Undersøk hver av typene med refleksjon. `ScanForUnityEvents` ser etter metoder som har samme navn som flaggene i enumen `UnityEvents`, og setter biten for hvert flagg som har en tilsvarende metode. `ScanForGameEvents` gjør det samme for `GameEvents`. Byggeprosessoren lagrer resultatet i `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sorter klassene etter verdien fra `WasmBuildUtility.GetHash`, som beregner en FNV-1a-hash av klassenavnet. Nummerer dem fra 0 og bruk indeksen som `behaviourId`.
5. Generer `UnityEventRegister.cs` fra `UnityEventSerializationContext` og legg filen ved siden av prosjektfilen. Den genererte filen registrerer alle lagrede UnityEvent-lyttere som byggeprosessoren fant i scenen.
6. Kjør `dotnet publish -c Release`, eller bruk `-c Debug` ved feilsøking eller i Play Mode. For det genererte prosjektet legges `--source https://api.nuget.org/v3/index.json` til kommandoen. Byggeprosessoren leser standardutdata og standardfeil linje for linje og bruker `Debug.LogWarning` for linjer som inneholder `: warning `, og `Debug.LogError` for linjer som inneholder `: error `. Når detaljert byggelogging er slått på, bruker den `Debug.Log` for øvrige linjer. En feillinje eller en avslutningskode ulik null avbryter byggingen med `WasmCompilationException`.
7. Importer den ferdige modulen `Assets/WasmModule.wasm`. Byggeprosessoren kaster `FileNotFoundException` hvis filen mangler eller importen mislykkes. Legg til en `WasmVMAnchor` på rotobjektet hvis det mangler en, og sett `moduleAsset`, `behaviourInfos`, unionen av alle `definedGameEvents` og `bindingVersion` (verdien fra `WasmBuildProcessor.CurrentBindingInterfaceVersion`, for tiden `1`).

Hvis byggeprosessoren ikke finner noen skriptstier, stopper den før kompileringen, og innholdet leveres uten WASM-modul.

## Prosjektmappe [#project-directory]

Uten et eksternt prosjekt oppretter CCK prosjektet i `Library/CCKWasmBuilds/{localEditorIdentifier}/` i Unity-prosjektet. CCK skriver bare om prosjektfilen og `UnityEventRegister.cs` hvis innholdet i dem endres. Dermed kan en ny build uten endringer gjenbruke resultatene fra forrige kompilering.

## Moduler for propper og avatarer [#prop-and-avatar-modules]

Bortsett fra det betingede kompileringssymbolet `CVR_SCRIPTING_CONTEXT_*` er byggeprosessen den samme for alle innholdstyper. Forskjellen ligger i innlastingen, der spillet kobler verdensmoduler til verdenslenkeren og moduler for propper og avatarer til proplenkeren. En modul for en prop eller avatar kan bygges og lastes inn selv om den kaller API-er som bare virker i verdener. I slike moduler har kallene ingen virkning, som forklart i [avsnittet om de to lenkerne](architecture.md#two-linkers-world-and-prop).

## Sti til eksternt prosjekt [#external-project-path]

Når du angir `CCKWasmProjectDescriptor.externalProjectPath`, kjører CCK `dotnet publish` direkte på det eksterne prosjektet uten å generere en prosjektfil. Bruk et eksternt prosjekt hvis du trenger NuGet-pakker (legg til `<PackageReference>`-linjene selv), vil bestemme mappestrukturen eller trenger et WASM-prosjekt som også kan brukes av verktøy utenfor Unity. CCK publiserer det eksterne prosjektet uten `--source`, slik at pakkegjenopprettingen bruker kildene fra NuGet-konfigurasjonen din. For det genererte prosjektet hentes pakkene alltid fra nuget.org.

Før CCK starter `dotnet`, fjerner den miljøvariabelen `MSBuildSDKsPath` hvis den finnes blant variablene prosessen arver fra Unity-editoren. Det hindrer at en SDK-sti som er satt et annet sted på maskinen, får byggeprosessen til å bruke en annen SDK.

## Konfigurasjonene Debug og Release [#debug-vs-release]

| Konfigurasjon | Vilkår | Kommando | Resultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, utenfor Play Mode | `dotnet publish -c Release` | En mindre og raskere `.wasm`-fil uten feilsøkingsinformasjon. |
| Debug | `enableDebugging == true` eller Play Mode | `dotnet publish -c Debug` | En større `.wasm`-fil med DWARF-seksjoner. Wasmtime bruker `WithDebugInfo(true)` fra konfigurasjonen i `WasmManager`, slik at stakksporene kan brukes til feilsøking. |

Innstillingen `CCKEditorPrefs.WasmVerboseBuild` legger `-bl` til publiseringskommandoen for å få en binærlogg og skriver hver linje fra prosessen til loggen med `Debug.Log`.

## Refleksjon [#reflection]

Som standard bruker prosjektfilen `<IlcDisableReflection>true</IlcDisableReflection>`, slik at ILC fjerner metadatatabellene som refleksjon trenger. Da holder modulen seg liten, men kode som bruker refleksjon over typer, slutter å virke. Slår du på `CCKWasmProjectDescriptor.enableReflection`, utelater CCK egenskapen fra prosjektfilen og publiserer en modul med full støtte for refleksjon. Det gir en betydelig større fil.

## Omkobling av Unity-hendelser [#unity-event-rewiring]

Under `BuildScripts` undersøker byggeprosessoren også hver `SerializedProperty` av typen `PersistentCall`, som inneholder Unitys serialiserte data om hendelsesbehandlere. Hvis en oppføring peker på en forekomst av `WasmBehaviour`, skriver byggeprosessoren den om slik at den peker på den nye `WasmRuntimeBehaviour`-komponenten og angir metodenavnet som en tekststreng. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md) for detaljer.

## Filer og komponenter fra byggeprosessen [#output]

| Resultat | Funksjon |
|--------|-------------|
| `Assets/WasmModule.wasm` | Modulens binærfil. CCK genererer filen på nytt ved hver build, så la den ligge utenfor versjonskontrollen og unngå å redigere den for hånd. |
| `WasmVMAnchor` på rotobjektet | Peker på modulen under kjøring og inneholder metadata om skriptkomponentene. |
| `{projectDirectory}/UnityEventRegister.cs` | Registrerer lagrede UnityEvent-lyttere. CCK skriver filen på nytt når innholdet endres. |
| `{projectDirectory}/WasmModule.csproj` | CCK skriver prosjektfilen på nytt når innholdet endres. |

## Feilsøking [#common-issues]

Når fremdriften blir stående på 50 %, skyldes det som regel at CCK installerer .NET SDK eller WASI SDK for første gang. Se på teksten ved fremdriftsindikatoren. Står det «Installing .NET SDK», pågår nedlastingen fortsatt.

Hvis `error CS0103` oppstår i en av klassene i `WasmModule`, skyldes det at prosjektfilen bygger med `Microsoft.NET.Sdk` i stedet for Unitys kompilator, og at typer som `UnityEngine.Object` kommer fra mellomlagene som `WasmModule.props` gjør tilgjengelige. Kode med navnerom som ikke samsvarer med dem mellomlagene tilbyr, feiler derfor her selv om den kompilerer i Unity-editoren.

Enkelte bindinger kaster fortsatt `NotImplementedException`, blant annet `Player.SetOriginPosition`. De er oppført under [Vertsfunksjoner i CVR](api/cvr-bindings.md). Hvis et kall kompilerer, men ikke har noen virkning i en prop eller avatar, er kallet bare tilgjengelig i verdener. Det kan du sjekke i [bindingsoversikten](api/bindings-surface.mdx).

## Relatert dokumentasjon [#related]

[WASM-skript fra bunnen av](authoring.md) viser hvordan du skriver skriptene. [Livssyklusen til skript](runtime-lifecycle.md) beskriver hva modulen gjør etter at den er bygget, mens [Grenser](limits.md) forklarer hva som skjer når et kall tar for lang tid.
