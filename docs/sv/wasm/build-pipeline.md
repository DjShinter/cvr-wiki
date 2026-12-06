---
title: Byggprocessen
description: Så kompilerar CCK C#-skript till .wasm med NativeAOT från förhandsversionen av .NET 10, WASI SDK 25 och CCK:s WASM-modul 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

När CCK bygger en avatar, en prop eller en värld samlar `WasmBuildProcessor` in alla `WasmBehaviour`-komponenter och samtliga skript i `CCKWasmProjectDescriptor.includedScripts`. Byggprocessorn skapar sedan projektfilen `WasmModule.csproj` och kör `dotnet publish` för projektet. En referens till den färdiga modulen `Assets/WasmModule.wasm` sparas i rotobjektets `WasmVMAnchor`. Första gången verktygskedjan behövs hämtas förhandsversionen av .NET 10 SDK, WASI SDK 25 och CCK:s WASM-modul 0.0.86 till `ChilloutVR/CVRBuildTools/` i mappen för lokala programdata.

## Verktygsversioner [#pinned-tool-versions]

Konstanterna i `WasmBuildUtility` anger exakt vilka versioner som används.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Verktyg | Funktion i byggprocessen |
|------|------|
| .NET SDK 10.0.100-preview | Tillhandahåller NativeAOT-kompilatorn (ILC) som kompilerar för WASI/WASM. |
| WASI SDK 25.0 | Tillhandahåller verktygskedjan med `clang` och `wasm-ld`. |
| CCK:s WASM-modul 0.0.86 (CCK 4.0.3-Preview.2-WASM) | Innehåller `WasmModule.props` och de assemblyn med adaptrar som skripten kompileras mot. |

## Verktygens installationsplats [#tool-install-location]

Verktygens mapp `ChilloutVR/CVRBuildTools/` ligger under `Environment.SpecialFolder.LocalApplicationData`, vilket i Windows motsvarar `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` och `EnsureCCKWasmModuleInstalled` i `WasmBuildUtility` kontrollerar versionen för respektive verktyg och hämtar den föreskrivna versionen om den installerade versionen avviker. För .NET SDK (x64) används det officiella skriptet `dotnet-install.ps1` eller `dotnet-install.sh`. WASI SDK hämtas bland utgåvorna på `github.com/WebAssembly/wasi-sdk`, medan CCK:s WASM-modul hämtas som `release-0.0.86.zip` från `files.chilloutvr.net/wasm_module/`. Med redigerarinställningen `UseDevWasmModule` aktiverad uteblir modulhämtningen och csproj-filen importerar i stället `CCKWasmModule-dev`.

## Den genererade csproj-filen [#generated-csproj]

I standardflödet är `externalProjectPath` tomt och `WasmBuildUtility.GenerateCsproj` skriver följande projektfil.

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

De flesta bygginställningarna hämtas från `WasmModule.props`, som anger målramverk och RID för WASI/WASM, vilka assemblyn som tillhandahåller adaptrar för Unity-typerna och CVR:s API samt ILC-alternativen och utdatasökvägen `{WasmOutputPath}WasmModule.wasm`.

## Insamling och kompilering av skript [#script-discovery]

`WasmBuildProcessor.BuildScripts` körs vid `OnPreProcess{Avatar|Spawnable|World}` och bearbetar skripten enligt följande steg.

1. Gå igenom alla `WasmBehaviour`-komponenter i den aktuella hierarkin och samla sökvägarna till deras `MonoScript`-filer för kompilering. Lägg till en `WasmRuntimeBehaviour` på originalets plats med `CCKCommonTools.AddComponentInPlace` och kopiera `enabled` samt de serialiserade fältvärdena. Ta bort originalet när referenserna och Unity-händelserna har kopplats om.
2. Gå igenom `CCKWasmProjectDescriptor.includedScripts` och ta med sökvägen till varje `MonoScript` vars typ är konkret och ärver från `WasmBehaviour`.
3. Undersök varje insamlad typ med reflektion. Låt `ScanForUnityEvents` söka efter en metod med samma namn som respektive flagga i uppräkningstypen `UnityEvents` och sätta motsvarande bit när metoden finns. `ScanForGameEvents` gör samma kontroll för `GameEvents`. Spara resultatet i `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sortera klasserna efter hashvärdet från `WasmBuildUtility.GetHash` (FNV-1a beräknat på klassnamnet) och tilldela varje klass ett index, med början på 0. Använd indexet som `behaviourId`.
5. Generera `UnityEventRegister.cs` utifrån `UnityEventSerializationContext` och spara filen i samma mapp som csproj-filen. Den genererade koden registrerar alla beständiga lyssnare som hittades i scenen.
6. Kör `dotnet publish -c Release` som standard och använd `-c Debug` om felsökning är aktiverad eller om Unity är i Play Mode. Lägg till `--source https://api.nuget.org/v3/index.json` om projektet är genererat. Läs standardutdata och standardfel rad för rad och logga via `Debug.LogWarning` om raden innehåller `: warning ` eller via `Debug.LogError` om den innehåller `: error `. Om utförlig byggloggning är aktiverad loggas övriga rader via `Debug.Log`. Byggprocessen avbryts med `WasmCompilationException` om en felrad skrivs ut eller om avslutskoden avviker från noll.
7. Importera den färdiga modulfilen `Assets/WasmModule.wasm`. Byggprocessorn kastar `FileNotFoundException` om filen saknas eller inte kan importeras. Lägg till en `WasmVMAnchor` på rotobjektet om det saknar en sådan. Sätt sedan `moduleAsset` och `behaviourInfos`, slå ihop samtliga `definedGameEvents` och sätt `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, för närvarande `1`).

Om byggprocessorn inte samlar in några sökvägar till skript avslutas byggprocessen före kompileringen och innehållet levereras utan en modul.

## Projektmapp [#project-directory]

Utan ett externt projekt placeras det genererade projektet i `Library/CCKWasmBuilds/{localEditorIdentifier}/` i Unity-projektet. Eftersom csproj-filen och `UnityEventRegister.cs` bara skrivs om när innehållet ändras kan nästa build återanvända resultatet för oförändrade delar.

## Moduler för props och avatarer [#prop-and-avatar-modules]

Byggprocessen är densamma för alla innehållstyper, med undantag för preprocessorsymbolen `CVR_SCRIPTING_CONTEXT_*`. Först när modulerna läses in skiljer de sig åt. Världsmoduler kopplas till världslänkaren, medan moduler för props och avatarer kopplas till proplänkaren. En prop- eller avatarmodul som använder API:er avsedda enbart för världar går fortfarande att bygga och läsa in, men anropen får ingen effekt. [Arkitekturavsnittet om världslänkaren och proplänkaren](architecture.md#two-linkers-world-and-prop) förklarar varför.

## Sökväg till externt projekt [#external-project-path]

När `CCKWasmProjectDescriptor.externalProjectPath` har ett värde kör byggprocessorn `dotnet publish` direkt för det externa projektet utan att skapa en csproj-fil. Ett externt projekt passar när modulen behöver NuGet-paket (raderna med `<PackageReference>` läggs då till manuellt) eller en egen mappstruktur, eller när andra verktyg än Unity också behöver komma åt modulprojektet. Vid publiceringen får det externa projektet inget `--source`-argument och hämtar därför paketen från källorna i NuGet-konfigurationen. Det genererade projektet hämtar alltid paketen från nuget.org.

Inför starten av `dotnet` tar CCK bort `MSBuildSDKsPath` om variabeln finns i miljön som processen ärver från Unity-redigeraren. Därmed kan en SDK-sökväg från en annan inställning på datorn inte styra om kompileringen.

## Byggkonfigurationerna Debug och Release [#debug-vs-release]

| Konfiguration | Villkor | Kommando | Resultat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` och Unity är utanför Play Mode | `dotnet publish -c Release` | En mindre och snabbare `.wasm`-modul utan felsökningsinformation. |
| Debug | `enableDebugging == true` eller Unity är i Play Mode | `dotnet publish -c Debug` | En större `.wasm`-modul med DWARF-avsnitt. Wasmtime använder `WithDebugInfo(true)` i konfigurationen för `WasmManager`, så att stackspårningarna blir användbara. |

När `CCKEditorPrefs.WasmVerboseBuild` är aktiverat får publiceringskommandot flaggan `-bl` för binär loggning och varje utdatarad loggas via `Debug.Log`.

## Reflektion [#reflection]

Csproj-filen innehåller som standard `<IlcDisableReflection>true</IlcDisableReflection>`, vilket får ILC att utelämna metadatatabellerna för reflektion. Det håller modulen liten, men gör att kod som undersöker typer med reflektion slutar fungera. När `CCKWasmProjectDescriptor.enableReflection` aktiveras utelämnas egenskapen från projektfilen, så att modulen publiceras med fullt stöd för reflektion och filen blir betydligt större.

## Omkoppling av Unity-händelser [#unity-event-rewiring]

I `BuildScripts` går byggprocessorn även igenom alla `SerializedProperty` av typen `PersistentCall`, där Unity lagrar serialiserade uppgifter om händelsehanterare. När en sådan post pekar på en `WasmBehaviour`-instans kopplas den om till den `WasmRuntimeBehaviour` som ersätter den ursprungliga komponenten, med metodnamnet som sträng. Förloppet beskrivs närmare i [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Utdata [#output]

| Utdata | Innehåll och funktion |
|--------|-------------|
| `Assets/WasmModule.wasm` | Modulens binärfil skapas på nytt vid varje build och ska därför varken versionshanteras eller redigeras för hand. |
| `WasmVMAnchor` på rotobjektet av typen GameObject | Innehåller metadata om skriptkomponenterna och pekar på modulen vid körning. |
| `{projectDirectory}/UnityEventRegister.cs` | Registrerar beständiga lyssnare för Unity-händelser och skrivs om när innehållet ändras. |
| `{projectDirectory}/WasmModule.csproj` | Projektfilen skrivs om när innehållet ändras. |

## Vanliga byggproblem [#common-issues]

När förloppsindikatorn står kvar på 50 % beror det oftast på att .NET SDK eller WASI SDK installeras för första gången. Texten vid indikatorn visar vad som pågår. Om den visar ”Installing .NET SDK” har hämtningen ännu inte slutförts.

Felmeddelandet `error CS0103` i klasser i `WasmModule` beror på att csproj-filen byggs med `Microsoft.NET.Sdk` i stället för Unitys kompilator och att typer som `UnityEngine.Object` kommer från de assemblyn med adaptrar som anges i `WasmModule.props`. Om kodens namnrymder inte stämmer överens med dem som adaptrarna tillhandahåller misslyckas WASM-kompileringen, även om samma kod går att kompilera i Unity-redigeraren.

De bindningar som fortfarande kastar `NotImplementedException`, som `Player.SetOriginPosition`, finns listade i [CVR:s värdfunktioner](api/cvr-bindings.md). Ett anrop som går att kompilera men saknar effekt i en prop eller avatar fungerar bara i världar, vilket framgår av [Bindningsöversikten](api/bindings-surface.mdx).

## Vidare läsning [#related]

[Skriptarbete i WASM](authoring.md) beskriver hur skripten skrivs, [Modulens livscykel](runtime-lifecycle.md) förklarar vad modulen gör efter kompileringen och [Begränsningar](limits.md) tar upp vad som händer när ett anrop tar för lång tid.
