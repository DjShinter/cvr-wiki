---
title: Build Pipeline
description: Paano ginagawang .wasm module ng CCK ang mga C# script mo gamit ang .NET 10 preview NativeAOT, WASI SDK 25 at CCK WASM module 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Tuwing nagbi-build ka ng avatar, prop o world gamit ang CCK, kinokolekta ng `WasmBuildProcessor` ang bawat `WasmBehaviour` at lahat ng script sa `CCKWasmProjectDescriptor.includedScripts`. Gumagawa ito ng `WasmModule.csproj` at pinapatakbo rito ang `dotnet publish`. Inilalagay ang nabuong `Assets/WasmModule.wasm` sa `WasmVMAnchor` ng root. Sa unang beses na kailangan ang toolchain (.NET 10 preview SDK, WASI SDK 25 at CCK WASM module 0.0.86), dina-download ito sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na application data folder.

## Mga nakatakdang bersiyon ng tool

Mga constant sa `WasmBuildUtility` ang mga bersiyong ito.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Gamit |
|------|------|
| .NET SDK 10.0.100-preview | Ang NativeAOT compiler (ILC) na nagta-target sa WASI/WASM. |
| WASI SDK 25.0 | Ang toolchain na `clang`/`wasm-ld`. |
| CCK WASM module 0.0.86 (CCK 4.0.3-Preview.2-WASM) | Ang `WasmModule.props` at mga shim assembly na ginagamit sa pag-compile ng mga script mo. |

## Lokasyon ng mga naka-install na tool

Ini-install ang mga tool sa `ChilloutVR/CVRBuildTools/` sa loob ng `Environment.SpecialFolder.LocalApplicationData`, na `%LOCALAPPDATA%` sa Windows.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Sinusuri ng `EnsureDotnetInstalled`, `EnsureWasiInstalled` at `EnsureCCKWasmModuleInstalled` sa `WasmBuildUtility` ang naka-install na bersiyon ng bawat tool. Kapag iba ito, dina-download ang nakatakdang bersiyon. Galing ang .NET SDK sa opisyal na script na `dotnet-install.ps1` o `dotnet-install.sh` (x64), ang WASI SDK sa mga release ng `github.com/WebAssembly/wasi-sdk`, at ang CCK WASM module sa `release-0.0.86.zip` mula sa `files.chilloutvr.net/wasm_module/`. Kapag naka-enable sa editor ang `UseDevWasmModule`, diretsong ini-import ng csproj ang `CCKWasmModule-dev` at nilalaktawan ang pag-download ng module.

## Awtomatikong ginagawang csproj

Sa karaniwang proseso, walang laman ang `externalProjectPath` at isinusulat ng `WasmBuildUtility.GenerateCsproj` ang project file na ito.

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

Karamihan ng configuration ay galing sa ini-import na `WasmModule.props`. Nandoon ang target framework at RID para sa WASI/WASM, ang mga shim assembly para sa mga type ng Unity at sa saklaw ng CVR API, ang mga option ng ILC, at ang output path na `{WasmOutputPath}WasmModule.wasm`.

## Paghahanap ng mga script

Tumatakbo ang `WasmBuildProcessor.BuildScripts` sa `OnPreProcess{Avatar|Spawnable|World}` at sinusunod ang mga hakbang na ito.

1. Suriin ang bawat `WasmBehaviour` component sa kasalukuyang hierarchy. Isama sa mga iko-compile ang path ng source na `MonoScript`. Maglagay ng kapalit na `WasmRuntimeBehaviour` gamit ang `CCKCommonTools.AddComponentInPlace` at kopyahin ang `enabled` at data ng mga na-serialize na field. Alisin ang orihinal kapag nailipat na ang mga reference at UnityEvents.
2. Suriin ang `CCKWasmProjectDescriptor.includedScripts` at idagdag ang path ng file ng bawat `MonoScript`. Laktawan ang mga abstract na type at anumang hindi nagmana mula sa `WasmBehaviour`.
3. Gamitin ang reflection sa bawat nakolektang type. Naghahanap ang `ScanForUnityEvents` ng method na kapangalan ng bawat enum flag ng `UnityEvents` at sine-set ang katumbas na bit kapag may nahanap. Ganito rin ang ginagawa ng `ScanForGameEvents` para sa `GameEvents`. Sine-save ang resulta sa `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. I-sort ang mga class ayon sa `WasmBuildUtility.GetHash` (FNV-1a ng pangalan ng class) at lagyan ng numero simula sa 0. Ang index na iyon ang `behaviourId`.
5. Bumuo ng `UnityEventRegister.cs` mula sa `UnityEventSerializationContext` at ilagay ito sa tabi ng csproj. Nirerehistro nito ang bawat persistent na event listener na nakita sa scene.
6. Patakbuhin ang `dotnet publish -c Release`, o `-c Debug` kapag nagde-debug o nasa Play Mode. Idagdag ang `--source https://api.nuget.org/v3/index.json` para sa awtomatikong ginawang project. Binabasa ang bawat linya ng standard output at standard error at nila-log gamit ang `Debug.LogWarning` para sa may `: warning `, `Debug.LogError` para sa may `: error `, o `Debug.Log` para sa ibang linya kung naka-on ang verbose build. Kapag may linyang may error o hindi zero ang exit code, bigo ang build at nagta-throw ito ng `WasmCompilationException`.
7. I-import ang nabuong `Assets/WasmModule.wasm` (magta-throw ang build ng `FileNotFoundException` kung wala ang file o hindi ito ma-import). Magdagdag ng `WasmVMAnchor` sa root kung wala pa ito, at i-set ang `moduleAsset`, `behaviourInfos`, ang pinagsamang set ng lahat ng `definedGameEvents`, at ang `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, na `1` sa ngayon).

Kapag walang nakolektang path ng script, humihinto ang build processor bago mag-compile at isinasama sa build ang content nang walang module.

## Directory ng project

Kapag wala kang external na project, inilalagay ang awtomatikong ginawang project sa `Library/CCKWasmBuilds/{localEditorIdentifier}/` sa loob ng Unity project mo. Isinusulat lang ulit ang csproj at `UnityEventRegister.cs` kapag nagbago ang laman ng mga ito, kaya incremental pa rin ang build kapag walang nagbago.

## Mga module ng prop at avatar

Maliban sa define na `CVR_SCRIPTING_CONTEXT_*`, pareho ang build sa lahat ng uri ng content. Sa pag-load lumalabas ang pagkakaiba. Nagli-link ang mga world module sa world linker, at ang mga prop at avatar module sa prop linker. Mabi-build at malo-load pa rin ang prop o avatar module na tumatawag sa mga API na para lang sa world. Walang epekto ang mga tawag na iyon. Nasa [seksyon tungkol sa dalawang linker sa Arkitektura](architecture.md#two-linkers-world-and-prop) ang paliwanag kung bakit.

## Path ng external na project

Kapag naka-set ang `CCKWasmProjectDescriptor.externalProjectPath`, nilalaktawan ng pipeline ang paggawa ng csproj at pinapatakbo ang `dotnet publish` sa sarili mong project. Gamitin ito kung kailangan mo ng mga NuGet package (ikaw ang magdadagdag ng mga linyang `<PackageReference>`), sarili mong ayos ng mga folder, o WASM module project na magagamit din ng mga tool sa labas ng Unity. Pinu-publish ang sarili mong project nang walang argument na `--source`, kaya ginagamit ng restore ang mga package source sa NuGet configuration mo. Palaging sa nuget.org kumukuha ang restore ng awtomatikong ginawang project.

Bago patakbuhin ang `dotnet`, inaalis ng CCK ang anumang `MSBuildSDKsPath` na variable sa environment na minamana ng proseso mula sa editor. Sa ganitong paraan, hindi nagagamit sa build ang SDK path na naka-set sa ibang bahagi ng computer mo.

## Debug at Release

| Configuration | Kailan | Command | Resulta |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` at wala sa Play Mode | `dotnet publish -c Release` | Mas maliit at mas mabilis na `.wasm` na walang debug info. |
| Debug | `enableDebugging == true` o nasa Play Mode | `dotnet publish -c Debug` | Mas malaking `.wasm` na may mga DWARF section. Nagagamit mo ang mga stack trace dahil sa `WithDebugInfo(true)` ng Wasmtime sa configuration ng `WasmManager`. |

Idinadagdag ng `CCKEditorPrefs.WasmVerboseBuild` ang `-bl` (binary log) sa publish command at nila-log ang bawat linya ng output gamit ang `Debug.Log`.

## Reflection

Bilang default, sine-set ng csproj ang `<IlcDisableReflection>true</IlcDisableReflection>` para alisin ng ILC ang mga table ng reflection metadata. Nananatiling maliit ang module, pero pumapalya ang anumang code na gumagamit ng reflection sa mga type. Kapag in-enable mo ang `CCKWasmProjectDescriptor.enableReflection`, inaalis ang property na iyon at pinu-publish ang module na may buong suporta sa reflection. Mas malaki ang magiging file.

## Pag-redirect ng mga event ng Unity

Habang tumatakbo ang `BuildScripts`, sini-scan din ng build processor ang bawat `SerializedProperty` na may type na `PersistentCall` (ang na-serialize na data ng event handler ng Unity). Kapag `WasmBehaviour` instance ang target, binabago ang target para tumuro sa kapalit na `WasmRuntimeBehaviour`, at ipinapasa ang pangalan ng method bilang string. Nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) ang mga detalye.

## Output

| Output | Paglalarawan |
|--------|-------------|
| `Assets/WasmModule.wasm` | Ang binary ng module. Ginagawa ito ulit sa bawat build, kaya huwag mo itong i-commit o i-edit nang mano-mano. |
| `WasmVMAnchor` sa root na GameObject | Tumuturo sa module sa runtime at naglalaman ng metadata ng mga behaviour. |
| `{projectDirectory}/UnityEventRegister.cs` | Isinusulat ulit kapag nagbago ang laman nito. Nirerehistro nito ang mga persistent na listener ng UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | Isinusulat ulit kapag nagbago ang laman nito. |

## Mga karaniwang problema

Kapag natigil sa 50 % ang build, karaniwang ini-install pa sa unang pagkakataon ang .NET SDK o WASI SDK. Tingnan ang label ng progress bar. Kung nakalagay ang "Installing .NET SDK", may dina-download pa.

Lumalabas ang `error CS0103` sa mga class ng `WasmModule` dahil gamit ng csproj ang `Microsoft.NET.Sdk` sa pag-build. Ang mga type gaya ng `UnityEngine.Object` ay galing sa mga shim assembly ng `WasmModule.props`. Kapag hindi tugma ang mga namespace sa code mo sa mga inilalabas ng shim, papalya ang build na ito kahit nag-compile ang code sa Unity editor.

May ilang binding na nagta-throw pa rin ng `NotImplementedException`, gaya ng `Player.SetOriginPosition`. Nakalista ang mga iyon sa [Mga Host Function ng CVR](api/cvr-bindings.md). Kapag nako-compile ang isang tawag pero walang epekto sa prop o avatar, para lang ito sa world. Puwede mo itong kumpirmahin sa [Saklaw ng mga Binding](api/bindings-surface.mdx).

## Mga kaugnay na pahina

Nasa [Pagsulat ng mga Script](authoring.md) kung paano sumulat ng mga script, nasa [Lifecycle sa Runtime](runtime-lifecycle.md) kung ano ang ginagawa ng module pagkatapos ng build, at nasa [Mga Limitasyon](limits.md) kung ano ang nangyayari kapag masyadong matagal ang isang tawag.
