---
title: Byggprocessen
description: Så bygger CCK dina C#-skript till en .wasm-modul med NativeAOT i förhandsversionen av .NET 10, WASI SDK 25 och CCK:s WASM-modul 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Varje gång du bygger en avatar, en prop eller en värld med CCK samlar `WasmBuildProcessor` in alla `WasmBehaviour` och alla skript i `CCKWasmProjectDescriptor.includedScripts`. Byggprocessorn genererar en `WasmModule.csproj` och kör `dotnet publish` på projektet. Den färdiga `Assets/WasmModule.wasm` sparas på rotobjektets `WasmVMAnchor`. Första gången verktygen behövs hämtas förhandsversionen av .NET 10 SDK, WASI SDK 25 och CCK:s WASM-modul 0.0.86 till `ChilloutVR/CVRBuildTools/` under mappen för lokala programdata.

## Fasta verktygsversioner

Versionerna anges som konstanter i `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Verktyg | Funktion |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT-kompilatorn (ILC) med WASI/WASM som mål. |
| WASI SDK 25.0 | Verktygskedjan med `clang` och `wasm-ld`. |
| CCK:s WASM-modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` och de adapterassemblyn som dina skript kompileras mot. |

## Verktygens installationsplats

Verktygen installeras i `ChilloutVR/CVRBuildTools/` under `Environment.SpecialFolder.LocalApplicationData`, som motsvarar `%LOCALAPPDATA%` i Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` och `EnsureCCKWasmModuleInstalled` i `WasmBuildUtility` kontrollerar var sin installerad version och hämtar den angivna versionen om den skiljer sig. .NET SDK hämtas via det officiella skriptet `dotnet-install.ps1` eller `dotnet-install.sh` (x64). WASI SDK hämtas från utgåvorna på `github.com/WebAssembly/wasi-sdk` och CCK:s WASM-modul som `release-0.0.86.zip` från `files.chilloutvr.net/wasm_module/`. Om redigerarinställningen `UseDevWasmModule` är aktiverad hoppar bygget över hämtningen av modulen och importerar `CCKWasmModule-dev` via csproj-filen.

## Genererad csproj-fil

När `externalProjectPath` är tomt följer bygget standardflödet. Då skriver `WasmBuildUtility.GenerateCsproj` den här projektfilen.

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

De flesta bygginställningarna kommer från den importerade filen `WasmModule.props`. Den anger målramverk och RID för WASI/WASM, adapterassemblyn för Unity-typerna och CVR:s API, ILC-alternativen och utdatasökvägen `{WasmOutputPath}WasmModule.wasm`.

## Så hittas skripten

`WasmBuildProcessor.BuildScripts` körs vid `OnPreProcess{Avatar|Spawnable|World}` och går igenom följande steg.

1. Gå igenom alla `WasmBehaviour`-komponenter i den aktuella hierarkin. Lägg till sökvägen till komponentens `MonoScript` bland filerna som ska kompileras. Lägg in en `WasmRuntimeBehaviour` på samma plats med `CCKCommonTools.AddComponentInPlace` och kopiera `enabled` och de serialiserade fältvärdena. Ta bort originalet när referenser och UnityEvents har kopplats om.
2. Gå igenom `CCKWasmProjectDescriptor.includedScripts` och lägg till sökvägen för varje `MonoScript`. Hoppa över abstrakta typer och typer som saknar `WasmBehaviour` som basklass.
3. Undersök varje insamlad typ med reflektion. `ScanForUnityEvents` letar efter en metod med motsvarande namn för varje flagga i uppräkningstypen `UnityEvents` och sätter flaggans bit om metoden finns. `ScanForGameEvents` gör samma sak för `GameEvents`. Resultatet sparas i `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sortera klasserna efter `WasmBuildUtility.GetHash` (FNV-1a av klassnamnet) och numrera dem från 0. Indexet blir `behaviourId`.
5. Generera `UnityEventRegister.cs` från `UnityEventSerializationContext` och lägg filen bredvid csproj-filen. Den registrerar varje beständig lyssnare som hittades i scenen.
6. Kör `dotnet publish -c Release`, eller `-c Debug` vid felsökning eller i Play Mode. Lägg till `--source https://api.nuget.org/v3/index.json` för det genererade projektet. Läs standardutdata och standardfel rad för rad. Använd `Debug.LogWarning` för rader med `: warning ` och `Debug.LogError` för rader med `: error `. Med utförlig byggloggning loggas övriga rader via `Debug.Log`. En felrad eller en slutkod som skiljer sig från noll avbryter bygget med `WasmCompilationException`.
7. Importera den färdiga filen `Assets/WasmModule.wasm`. Bygget kastar `FileNotFoundException` om filen saknas eller om importen misslyckas. Lägg till en `WasmVMAnchor` på rotobjektet om den saknas. Sätt sedan `moduleAsset`, `behaviourInfos`, unionen av alla `definedGameEvents` och `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, för närvarande `1`).

Om byggprocessorn inte hittar några skriptsökvägar hoppar den över kompileringen och innehållet levereras utan en modul.

## Projektmapp

Om du inte använder ett externt projekt hamnar det genererade projektet i `Library/CCKWasmBuilds/{localEditorIdentifier}/` i ditt Unity-projekt. Csproj-filen och `UnityEventRegister.cs` skrivs bara om när innehållet ändras. Därmed kan nästa bygge återanvända resultatet för delar som är oförändrade.

## Moduler för props och avatarer

Bortsett från preprocessorsymbolen `CVR_SCRIPTING_CONTEXT_*` går bygget till på samma sätt för alla innehållstyper. Skillnaden märks när modulen laddas. Världsmoduler använder världslänkaren, medan moduler för props och avatarer använder prop-länkaren. Du kan bygga och ladda en prop- eller avatarmodul som anropar API:er som bara fungerar i världar. Anropen har då ingen effekt. I [avsnittet om världslänkaren och prop-länkaren i Arkitektur](architecture.md#two-linkers-world-and-prop) kan du läsa hur det fungerar.

## Sökväg till externt projekt

Om du anger `CCKWasmProjectDescriptor.externalProjectPath` kör byggprocessorn `dotnet publish` direkt på ditt projekt och hoppar över genereringen av csproj-filen. Använd ett externt projekt om du vill ha NuGet-paket (du lägger själv till raderna med `<PackageReference>`), en egen mappstruktur eller ett WASM-modulprojekt som även andra verktyg än Unity kan använda. Ditt eget projekt publiceras utan argumentet `--source` och hämtar därför paket från källorna i din NuGet-konfiguration. Det genererade projektet hämtar alltid paket från nuget.org.

Innan CCK startar `dotnet` tar den bort eventuell `MSBuildSDKsPath` ur den miljö som processen ärver från redigeraren. Då kan en SDK-sökväg som du angett på annat håll på datorn inte styra om bygget.

## Debug och Release

| Konfiguration | När | Kommando | Resultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` utanför Play Mode | `dotnet publish -c Release` | Mindre, snabbare `.wasm` utan felsökningsinformation. |
| Debug | `enableDebugging == true` eller Play Mode | `dotnet publish -c Debug` | Större `.wasm` med DWARF-avsnitt. Wasmtimes `WithDebugInfo(true)` i konfigurationen för `WasmManager` gör stackspåren användbara. |

`CCKEditorPrefs.WasmVerboseBuild` lägger till `-bl` (binär logg) i publiceringskommandot och loggar varje utdatarad via `Debug.Log`.

## Reflektion

Som standard anger csproj-filen `<IlcDisableReflection>true</IlcDisableReflection>`, vilket får ILC att ta bort metadatatabellerna för reflektion. Modulen blir liten, men kod som undersöker typer med reflektion slutar fungera. Om du aktiverar `CCKWasmProjectDescriptor.enableReflection` tas den egenskapen bort och modulen publiceras med fullt stöd för reflektion. Filen blir då betydligt större.

## Omkoppling av Unity-händelser

Under `BuildScripts` söker byggprocessorn också igenom varje `SerializedProperty` av typen `PersistentCall` (Unitys serialiserade data om händelsehanterare). De som pekar på en `WasmBehaviour`-instans kopplas om till den ersättande `WasmRuntimeBehaviour`, med metodnamnet som sträng. Läs mer i [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Utdata

| Utdata | Beskrivning |
|--------|-------------|
| `Assets/WasmModule.wasm` | Modulens binärfil. Den genereras på nytt vid varje bygge, så checka inte in den och ändra den inte för hand. |
| `WasmVMAnchor` på rotobjektet av typen GameObject | Pekar på modulen vid körtid och innehåller metadata om skriptkomponenterna. |
| `{projectDirectory}/UnityEventRegister.cs` | Skrivs om när innehållet ändras och registrerar beständiga UnityEvent-lyssnare. |
| `{projectDirectory}/WasmModule.csproj` | Skrivs om när innehållet ändras. |

## Vanliga problem

Om bygget stannar på 50 % håller det oftast på att installera .NET SDK eller WASI SDK för första gången. Titta på förloppsindikatorn. Står det ”Installing .NET SDK” pågår hämtningen fortfarande.

Ett `error CS0103` i klasser i `WasmModule` hänger ihop med att csproj-filen byggs med `Microsoft.NET.Sdk` utanför Unitys kompilator. Typer som `UnityEngine.Object` kommer från adapterassemblyna i `WasmModule.props`. Om namnrymderna i koden skiljer sig från dem som adaptern exponerar kan WASM-bygget misslyckas även om koden gick att kompilera i Unity-redigeraren.

Vissa bindningar kastar fortfarande `NotImplementedException`, till exempel `Player.SetOriginPosition`. De listas i [CVR:s värdfunktioner](api/cvr-bindings.md). Om ett anrop går att kompilera men saknar effekt i en prop eller avatar fungerar det bara i världar. Det kan du kontrollera i [Bindningsöversikten](api/bindings-surface.mdx).

## Läs också

I [Arbeta med skript](authoring.md) kan du läsa hur du skriver skripten, i [Modulens livscykel](runtime-lifecycle.md) vad som händer efter bygget och i [Begränsningar](limits.md) vad som händer när ett anrop tar för lång tid.
