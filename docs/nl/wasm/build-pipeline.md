---
title: Buildproces
description: Hoe de CCK je C#-scripts omzet in een .wasm-module met NativeAOT uit de .NET 10-preview, WASI SDK 25 en CCK WASM-module 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Telkens als je met de CCK een avatar, prop of wereld bouwt, verzamelt `WasmBuildProcessor` alle `WasmBehaviour`-componenten en alle scripts in `CCKWasmProjectDescriptor.includedScripts`. De processor genereert een `WasmModule.csproj` en voert daarop `dotnet publish` uit. Het resulterende bestand `Assets/WasmModule.wasm` wordt opgeslagen op de `WasmVMAnchor` van het hoofdobject. De toolchain (de .NET 10 preview SDK, WASI SDK 25 en CCK WASM-module 0.0.86) wordt bij het eerste gebruik gedownload naar `ChilloutVR/CVRBuildTools/` in de map voor lokale toepassingsgegevens.

## Vaste versies van de tools

De versies staan als constanten in `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Functie |
|------|------|
| .NET SDK 10.0.100-preview | De NativeAOT-compiler (ILC) voor WASI/WASM. |
| WASI SDK 25.0 | De toolchain met `clang` en `wasm-ld`. |
| CCK WASM-module 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` en de shimassemblies waartegen je scripts worden gecompileerd. |

## Installatielocatie van de tools

De tools komen in `ChilloutVR/CVRBuildTools/` onder `Environment.SpecialFolder.LocalApplicationData`. Op Windows is dat `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` en `EnsureCCKWasmModuleInstalled` in `WasmBuildUtility` controleren elk de geïnstalleerde versie. Als die afwijkt, downloaden ze de vastgelegde versie. De .NET SDK komt van het officiële script `dotnet-install.ps1` of `dotnet-install.sh` (x64), de WASI SDK komt uit de releases op `github.com/WebAssembly/wasi-sdk` en de CCK WASM-module wordt als `release-0.0.86.zip` opgehaald van `files.chilloutvr.net/wasm_module/`. Als je de editorinstelling `UseDevWasmModule` aanzet, slaat de CCK die download over en importeert het csproj-bestand `CCKWasmModule-dev`.

## Gegenereerd csproj-bestand

Als `externalProjectPath` leeg is, schrijft `WasmBuildUtility.GenerateCsproj` het volgende projectbestand.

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

De meeste instellingen komen uit het geïmporteerde bestand `WasmModule.props`. Daarin staan het doelframework en de RID voor WASI/WASM, de shimassemblies voor de Unity-typen en de beschikbare CVR-API, de ILC-opties en het uitvoerpad `{WasmOutputPath}WasmModule.wasm`.

## Scripts verzamelen

`WasmBuildProcessor.BuildScripts` draait bij `OnPreProcess{Avatar|Spawnable|World}` en doorloopt de volgende stappen.

1. Doorloop alle `WasmBehaviour`-componenten in de huidige hiërarchie. Voeg het bestandspad van het bijbehorende `MonoScript` toe aan de lijst met te compileren scripts. Plaats een `WasmRuntimeBehaviour` op dezelfde plek met `CCKCommonTools.AddComponentInPlace` en neem `enabled` en de geserialiseerde veldgegevens over. Verwijder de oorspronkelijke component zodra de referenties zijn aangepast en de UnityEvents zijn omgeleid.
2. Doorloop `CCKWasmProjectDescriptor.includedScripts` en voeg het bestandspad van elk `MonoScript` toe. Sla abstracte typen en typen die niet van `WasmBehaviour` afstammen over.
3. Inspecteer elk verzameld type met reflectie. `ScanForUnityEvents` zoekt voor elke enumvlag in `UnityEvents` naar een methode met dezelfde naam en zet bij een match het bijbehorende bit. `ScanForGameEvents` doet hetzelfde voor `GameEvents`. Sla het resultaat op in `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sorteer de klassen op `WasmBuildUtility.GetHash` (de FNV-1a-hash van de klassenaam) en nummer ze vanaf 0. Die index is de `behaviourId`.
5. Genereer `UnityEventRegister.cs` uit de `UnityEventSerializationContext` en zet het naast het csproj-bestand. Het registreert alle permanente listeners voor gebeurtenissen die in de scène zijn gevonden.
6. Voer `dotnet publish -c Release` uit, of gebruik `-c Debug` tijdens het debuggen of in Play Mode. Voeg voor het gegenereerde project `--source https://api.nuget.org/v3/index.json` toe. Lees de standaarduitvoer en standaardfoutuitvoer regel voor regel en log ze via `Debug.LogWarning` (regels met `: warning `), `Debug.LogError` (regels met `: error `) of, als uitgebreide buildlogboeken aanstaan, via `Debug.Log`. Bij een foutregel of een afsluitcode anders dan nul mislukt de build met een `WasmCompilationException`.
7. Importeer het resulterende bestand `Assets/WasmModule.wasm`. Als het ontbreekt of de import mislukt, werpt de build een `FileNotFoundException` op. Voeg een `WasmVMAnchor` toe aan het hoofdobject als dat er nog geen heeft. Stel `moduleAsset`, `behaviourInfos`, de verzameling van alle `definedGameEvents` en `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, momenteel `1`) in.

Als er geen scriptpaden zijn verzameld, stopt de processor vóór het compileren en wordt de content zonder module opgeleverd.

## Projectmap

Zonder extern project staat het gegenereerde project in `Library/CCKWasmBuilds/{localEditorIdentifier}/` binnen je Unity-project. De CCK schrijft het csproj-bestand en `UnityEventRegister.cs` alleen opnieuw als hun inhoud verandert. Daardoor blijven opeenvolgende builds zonder wijzigingen incrementeel.

## Modules voor props en avatars

Afgezien van het definitiesymbool `CVR_SCRIPTING_CONTEXT_*` verloopt het bouwen voor elk contenttype hetzelfde. Het verschil zit in het laden. Wereldmodules gebruiken dan de wereldlinker en modules voor props en avatars de proplinker. Een module voor een prop of avatar die API's aanroept die alleen voor werelden bedoeld zijn, kan gewoon worden gebouwd en geladen. Die aanroepen hebben geen effect. In [Architectuur, onder de twee linkers](architecture.md#two-linkers-world-and-prop), lees je hoe dat werkt.

## Pad naar een extern project

Als je `CCKWasmProjectDescriptor.externalProjectPath` instelt, slaat de CCK het genereren van het csproj-bestand over en voert het `dotnet publish` uit op je eigen project. Gebruik dit als je NuGet-pakketten nodig hebt (voeg zelf de regels met `<PackageReference>` toe), zelf je mappen wilt indelen of je WASM-module ook met tools buiten Unity wilt kunnen gebruiken. De CCK publiceert je eigen project zonder het argument `--source`. De pakketten worden dan opgehaald uit de bronnen in je NuGet-configuratie. Het gegenereerde project haalt ze altijd op van nuget.org.

Voordat de CCK `dotnet` start, verwijdert het `MSBuildSDKsPath` uit de omgevingsvariabelen die het proces van de editor krijgt. Zo kan een elders op je computer ingesteld SDK-pad de build niet omleiden.

## Debug en Release

| Configuratie | Wanneer | Opdracht | Resultaat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, buiten Play Mode | `dotnet publish -c Release` | Een kleiner, sneller `.wasm`-bestand zonder debuginformatie. |
| Debug | `enableDebugging == true` of in Play Mode | `dotnet publish -c Debug` | Een groter `.wasm`-bestand met DWARF-secties. De Wasmtime-optie `WithDebugInfo(true)` in de configuratie van `WasmManager` maakt de stacktraces bruikbaar. |

`CCKEditorPrefs.WasmVerboseBuild` voegt `-bl` (binair logbestand) toe aan de publicatieopdracht en logt elke uitvoerregel via `Debug.Log`.

## Reflectie

Standaard bevat het csproj-bestand `<IlcDisableReflection>true</IlcDisableReflection>`. Die instelling laat ILC de metadatatabellen voor reflectie weglaten. Dat houdt de module klein, maar code die typen via reflectie inspecteert werkt dan niet. Zet `CCKWasmProjectDescriptor.enableReflection` aan om die instelling weg te laten en een module met volledige reflectie te publiceren. Het bestand wordt daardoor een stuk groter.

## Unity-gebeurtenissen omleiden

Tijdens `BuildScripts` scant de processor ook elke `SerializedProperty` van het type `PersistentCall`, waarin Unity de gegevens van geserialiseerde gebeurtenisafhandelaars bewaart. Verwijst zo'n eigenschap naar een instantie van `WasmBehaviour`, dan laat de processor die naar de vervangende `WasmRuntimeBehaviour` wijzen, met de methodenaam als tekenreeks. Lees meer in [Unity-gebeurtenissen omleiden](unity-events-rewiring.md).

## Uitvoer

| Uitvoer | Beschrijving |
|--------|-------------|
| `Assets/WasmModule.wasm` | Het binaire modulebestand. Elke build genereert het opnieuw, dus neem het niet op in versiebeheer en bewerk het niet met de hand. |
| `WasmVMAnchor` op het hoofdobject | Verwijst tijdens het uitvoeren naar de module en bevat de metadata van de behaviours. |
| `{projectDirectory}/UnityEventRegister.cs` | Wordt opnieuw geschreven als de inhoud verandert. Registreert permanente UnityEvent-listeners. |
| `{projectDirectory}/WasmModule.csproj` | Wordt opnieuw geschreven als de inhoud verandert. |

## Veelvoorkomende problemen

Blijft een build op 50 % staan, dan wordt meestal de .NET SDK of WASI SDK voor het eerst geïnstalleerd. Kijk naar de tekst bij de voortgangsbalk. Staat er "Installing .NET SDK", dan loopt de download nog.

Een `error CS0103` in klassen van `WasmModule` ontstaat doordat het csproj-bestand met `Microsoft.NET.Sdk` wordt gebouwd, buiten de compiler van Unity om. Typen als `UnityEngine.Object` komen uit de shimassemblies van `WasmModule.props`. Als de naamruimten in je code afwijken van wat de shim aanbiedt, mislukt deze build ook als Unity de code in de editor wel kon compileren.

Sommige bindings werpen nog een `NotImplementedException` op, bijvoorbeeld `Player.SetOriginPosition`. Je vindt ze bij [CVR-hostfuncties](api/cvr-bindings.md). Als een aanroep compileert maar in een prop of avatar niets doet, is die alleen voor werelden beschikbaar. Dat kun je controleren bij [Beschikbare bindings](api/bindings-surface.mdx).

## Zie ook

In [Een WASM-script schrijven](authoring.md) lees je hoe je de scripts schrijft. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft wat de module doet na de build. Bij [Limieten](limits.md) lees je wat er gebeurt als een aanroep te lang duurt.
