---
title: Buildproces
description: Compilatie van C#-scripts tot een .wasm-module met de CCK, de NativeAOT-compiler uit de .NET 10-preview, WASI SDK 25 en CCK WASM-module 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Bij elke CCK-build van een avatar, prop of wereld verzamelt `WasmBuildProcessor` alle `WasmBehaviour`-componenten en de scripts uit `CCKWasmProjectDescriptor.includedScripts`. De processor genereert `WasmModule.csproj`, voert daarvoor `dotnet publish` uit en koppelt het resulterende bestand `Assets/WasmModule.wasm` aan de `WasmVMAnchor` op het hoofdobject. Bij het eerste gebruik downloadt de CCK de toolchain (de previewversie van de .NET 10 SDK, WASI SDK 25 en CCK WASM-module 0.0.86) naar `ChilloutVR/CVRBuildTools/` in de map voor lokale toepassingsgegevens.

## Vaste versies van de tools [#pinned-tool-versions]

`WasmBuildUtility` legt de versies vast in constanten.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Hulpmiddel | Functie |
|------|------|
| .NET SDK 10.0.100-preview | Levert de NativeAOT-compiler (ILC) om naar WASI/WASM te compileren. |
| WASI SDK 25.0 | Levert de toolchain met `clang` en `wasm-ld`. |
| CCK WASM-module 0.0.86 (CCK 4.0.3-Preview.2-WASM) | Levert `WasmModule.props` en de shimassemblies die bij het compileren van de scripts als referentie dienen. |

## Installatielocatie van de tools [#tool-install-location]

De CCK installeert de tools in `ChilloutVR/CVRBuildTools/`, een submap van `Environment.SpecialFolder.LocalApplicationData`, op Windows aangeduid als `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

De methoden `EnsureDotnetInstalled`, `EnsureWasiInstalled` en `EnsureCCKWasmModuleInstalled` in `WasmBuildUtility` controleren elk of de geïnstalleerde versie overeenkomt met de vastgelegde versie. Bij een afwijking downloaden ze de vastgelegde versie. De CCK haalt de .NET SDK op met het officiële installatiescript `dotnet-install.ps1` of `dotnet-install.sh` (x64) en gebruikt voor de WASI SDK de releases op `github.com/WebAssembly/wasi-sdk`. De CCK WASM-module is als `release-0.0.86.zip` afkomstig van `files.chilloutvr.net/wasm_module/`. Staat de editorinstelling `UseDevWasmModule` aan, dan slaat de CCK de download van de module over en importeert het csproj-bestand `CCKWasmModule-dev`.

## Opbouw van het gegenereerde csproj-bestand [#generated-csproj]

In het standaardbuildproces blijft `externalProjectPath` leeg en maakt `WasmBuildUtility.GenerateCsproj` het onderstaande projectbestand aan.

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

Het geïmporteerde bestand `WasmModule.props` bepaalt het grootste deel van de configuratie, waaronder het doelframework en de RID voor WASI/WASM, de shimassemblies voor de Unity-typen en de beschikbare CVR-API, de ILC-opties en het uitvoerpad `{WasmOutputPath}WasmModule.wasm`.

## Verzameling en verwerking van scripts [#script-discovery]

`WasmBuildProcessor.BuildScripts` wordt aangeroepen tijdens `OnPreProcess{Avatar|Spawnable|World}` en verwerkt de scripts in de onderstaande volgorde.

1. Verzamel voor elke `WasmBehaviour`-component in de huidige hiërarchie het bestandspad van het bijbehorende `MonoScript` voor de compilatie. Plaats op dezelfde positie een `WasmRuntimeBehaviour` met `CCKCommonTools.AddComponentInPlace` en neem daarbij `enabled` en de geserialiseerde veldgegevens over. Verwijder de oorspronkelijke component zodra de referenties zijn aangepast en de UnityEvent-aanroepen zijn omgeleid.
2. Voeg uit `CCKWasmProjectDescriptor.includedScripts` het bestandspad van elk `MonoScript` toe, behalve bij abstracte typen of typen die niet van `WasmBehaviour` erven.
3. Onderzoek de verzamelde typen met reflectie. `ScanForUnityEvents` zoekt voor elke vlag in de enum `UnityEvents` naar een gelijknamige methode en zet het bijbehorende bit als die methode bestaat. `ScanForGameEvents` doet hetzelfde voor `GameEvents`. Leg het resultaat vast in `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Sorteer de klassen op `WasmBuildUtility.GetHash` (de FNV-1a-hash van de klassenaam) en nummer ze vanaf 0 om de `behaviourId` van elke klasse te bepalen.
5. Genereer `UnityEventRegister.cs` op basis van `UnityEventSerializationContext` en plaats het naast het csproj-bestand. De gegenereerde code registreert alle opgeslagen listeners die in de scène zijn aangetroffen.
6. Voer `dotnet publish -c Release` uit, met `-c Debug` als alternatief bij foutopsporing of in Play Mode. Voeg bij een gegenereerd project `--source https://api.nuget.org/v3/index.json` toe. Verwerk de standaarduitvoer en de standaardfoutuitvoer regel voor regel. Schrijf waarschuwingen via `Debug.LogWarning` (regels met `: warning `), fouten via `Debug.LogError` (regels met `: error `) en gewone uitvoer via `Debug.Log` als uitgebreide buildlogging is ingeschakeld. Een foutregel of een afsluitcode ongelijk aan nul breekt de build af met een `WasmCompilationException`.
7. Importeer het gegenereerde bestand `Assets/WasmModule.wasm`. Een ontbrekend bestand of een mislukte import leidt tot een `FileNotFoundException`. Voeg zo nodig een `WasmVMAnchor` toe aan het hoofdobject en vul daarop `moduleAsset`, `behaviourInfos`, de samenvoeging van alle `definedGameEvents` en `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, momenteel `1`) in.

Zonder verzamelde scriptpaden slaat de processor de compilatie over en levert de build content zonder module op.

## Projectmap [#project-directory]

Als er geen extern project is ingesteld, bewaart de CCK het gegenereerde project in `Library/CCKWasmBuilds/{localEditorIdentifier}/` binnen het Unity-project. Opeenvolgende builds blijven incrementeel zolang de inhoud gelijk blijft, omdat de CCK het csproj-bestand en `UnityEventRegister.cs` alleen bij inhoudelijke wijzigingen opnieuw schrijft.

## Modules voor props en avatars [#prop-and-avatar-modules]

Het preprocessorsymbool `CVR_SCRIPTING_CONTEXT_*` is het enige verschil tussen de contenttypen tijdens de build. Bij het laden gebruikt een wereldmodule de wereldlinker en een module voor een prop of avatar de proplinker. Ook een prop- of avatarmodule die API's voor werelden aanroept, kan worden gebouwd en geladen, maar die aanroepen hebben daar geen effect. De paragraaf over [de wereldlinker en de proplinker](architecture.md#two-linkers-world-and-prop) in Architectuur licht dit toe.

## Pad naar een extern project [#external-project-path]

Met een pad in `CCKWasmProjectDescriptor.externalProjectPath` voert de CCK `dotnet publish` uit op het opgegeven project, zonder een csproj-bestand te genereren. Gebruik een extern project voor NuGet-pakketten (voeg de regels met `<PackageReference>` zelf toe), een eigen mapindeling of een WASM-moduleproject dat ook bruikbaar is met tools buiten Unity. Bij het publiceren van een extern project laat de CCK `--source` weg, zodat NuGet de pakketbronnen uit de eigen configuratie gebruikt. Voor een gegenereerd project haalt NuGet de pakketten altijd op van nuget.org.

Vóór het starten van `dotnet` haalt de CCK een eventuele variabele `MSBuildSDKsPath` uit de omgevingsvariabelen die het proces van de editor overneemt. Zo kan een SDK-pad dat elders op de computer is ingesteld de build niet naar een andere SDK omleiden.

## Debug en Release [#debug-vs-release]

| Configuratie | Wanneer | Opdracht | Resultaat |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` en Play Mode is niet actief | `dotnet publish -c Release` | Een kleiner `.wasm`-bestand zonder debuginformatie, met snellere uitvoering. |
| Debug | `enableDebugging == true` of Play Mode is actief | `dotnet publish -c Debug` | Een groter `.wasm`-bestand met DWARF-secties. Wasmtime levert bruikbare stacktraces als `WithDebugInfo(true)` is opgenomen in de configuratie van `WasmManager`. |

Als `CCKEditorPrefs.WasmVerboseBuild` is ingeschakeld, voegt de CCK `-bl` toe aan de publicatieopdracht voor een binair logbestand en schrijft elke uitvoerregel via `Debug.Log`.

## Reflectie [#reflection]

Met de standaardinstelling `<IlcDisableReflection>true</IlcDisableReflection>` in het csproj-bestand laat ILC de metadatatabellen voor reflectie weg. De module blijft daardoor klein, maar code die typen via reflectie inspecteert werkt niet meer. Schakel `CCKWasmProjectDescriptor.enableReflection` in om die instelling uit het projectbestand te laten en de module met volledige reflectie te publiceren. Het modulebestand wordt daardoor aanzienlijk groter.

## Omleiding van UnityEvent-aanroepen [#unity-event-rewiring]

Tijdens `BuildScripts` doorzoekt de processor ook alle velden waarin Unity geserialiseerde gegevens van afhandelingsfuncties bewaart, herkenbaar aan een `SerializedProperty` van het type `PersistentCall`. Als zo'n opgeslagen aanroep een instantie van `WasmBehaviour` als doel heeft, past de processor deze aan zodat de aanroep naar de vervangende `WasmRuntimeBehaviour` verwijst en de methodenaam als tekenreeks wordt opgeslagen. De pagina [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) beschrijft hoe dit werkt.

## Uitvoer [#output]

| Uitvoer | Beschrijving |
|--------|-------------|
| `Assets/WasmModule.wasm` | Het binaire modulebestand. Laat het buiten versiebeheer en bewerk het niet handmatig, want de CCK genereert het bij elke build opnieuw. |
| `WasmVMAnchor` op het hoofdobject | Bevat de metadata van de scriptinstanties en verwijst tijdens het uitvoeren naar de module. |
| `{projectDirectory}/UnityEventRegister.cs` | Registreert opgeslagen UnityEvent-listeners. De CCK schrijft dit bestand alleen opnieuw als de inhoud verandert. |
| `{projectDirectory}/WasmModule.csproj` | De CCK schrijft dit projectbestand alleen opnieuw als de inhoud verandert. |

## Veelvoorkomende problemen [#common-issues]

Als de voortgang op 50 % blijft staan, installeert de CCK meestal voor het eerst de .NET SDK of de WASI SDK. Controleer de tekst bij de voortgangsbalk. Bij ‘Installing .NET SDK’ is de download nog bezig.

Een `error CS0103` in klassen van `WasmModule` hangt samen met de keuze van compiler. Het csproj-bestand gebruikt `Microsoft.NET.Sdk` buiten de compiler van Unity om en haalt typen zoals `UnityEngine.Object` uit de shimassemblies die `WasmModule.props` aanwijst. Komen de naamruimten in de code niet overeen met die van de shim, dan mislukt de build ook als Unity de code in de editor wel kan compileren.

Enkele bindings geven nog een `NotImplementedException`, waaronder `Player.SetOriginPosition`. De pagina [CVR-hostfuncties](api/cvr-bindings.md) vermeldt om welke bindings het gaat. Als een aanroep wel compileert maar in een prop of avatar geen effect heeft, is die alleen voor werelden beschikbaar. Controleer dit in [Beschikbare bindings](api/bindings-surface.mdx).

## Verwante onderwerpen [#related]

De pagina [Ontwikkeling van WASM-scripts](authoring.md) behandelt het schrijven van scripts. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft wat de module na de build doet en [Limieten](limits.md) legt uit wat er gebeurt als een aanroep te lang duurt.
