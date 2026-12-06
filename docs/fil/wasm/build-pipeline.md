---
title: Build pipeline ng WASM
description: Pagbuo ng .wasm module mula sa mga C# script sa CCK gamit ang NativeAOT ng .NET 10 preview, WASI SDK 25 at CCK WASM module 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Sa bawat pag-build ng avatar, prop o world sa CCK, tinitipon ng `WasmBuildProcessor` ang lahat ng `WasmBehaviour` at ang mga script na nakalista sa `CCKWasmProjectDescriptor.includedScripts`. Bumubuo ito ng `WasmModule.csproj` at pinapatakbo roon ang `dotnet publish`, saka iniimbak ang nabuong `Assets/WasmModule.wasm` sa `WasmVMAnchor` ng root. Sa unang pagkakataong kailangan ang toolchain (.NET 10 preview SDK, WASI SDK 25 at CCK WASM module 0.0.86), dina-download ito sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data.

## Mga nakatakdang bersiyon ng mga tool [#pinned-tool-versions]

Nakatala bilang mga constant sa `WasmBuildUtility` ang eksaktong bersiyon ng bawat tool.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Tool | Gampanin |
|------|------|
| .NET SDK 10.0.100-preview | NativeAOT compiler (ILC) para sa WASI/WASM. |
| WASI SDK 25.0 | Toolchain na binubuo ng `clang` at `wasm-ld`. |
| CCK WASM module 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` at mga shim assembly na pinagbabatayan sa pag-compile ng mga script. |

## Lokasyon ng pag-install ng mga tool [#tool-install-location]

Sa `ChilloutVR/CVRBuildTools/` ini-install ang mga tool, sa ilalim ng `Environment.SpecialFolder.LocalApplicationData` (`%LOCALAPPDATA%` sa Windows).

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Sa `EnsureDotnetInstalled`, `EnsureWasiInstalled` at `EnsureCCKWasmModuleInstalled`, sinusuri ng `WasmBuildUtility` ang bersiyon ng bawat naka-install na tool at dina-download ang nakatakdang bersiyon kung iba ang naka-install. Kinukuha ang .NET SDK gamit ang opisyal na script na `dotnet-install.ps1` o `dotnet-install.sh` (x64), ang WASI SDK mula sa mga release ng `github.com/WebAssembly/wasi-sdk`, at ang CCK WASM module bilang `release-0.0.86.zip` mula sa `files.chilloutvr.net/wasm_module/`. Kapag naka-enable ang setting na `UseDevWasmModule` sa editor, nilalaktawan ang pag-download ng module at `CCKWasmModule-dev` ang ini-import ng csproj.

## Nabuong csproj [#generated-csproj]

Kapag walang laman ang `externalProjectPath`, ito ang project file na isinusulat ng `WasmBuildUtility.GenerateCsproj` sa karaniwang daloy ng build.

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

Sa ini-import na `WasmModule.props` nagmumula ang karamihan ng configuration, kasama ang target framework at RID para sa WASI/WASM, ang mga shim assembly para sa mga type ng Unity at sa saklaw ng CVR API, ang mga opsyon ng ILC at ang output path na `{WasmOutputPath}WasmModule.wasm`.

## Pagtukoy sa mga script na iko-compile [#script-discovery]

Tumatakbo ang `WasmBuildProcessor.BuildScripts` sa `OnPreProcess{Avatar|Spawnable|World}` at isinasagawa ang sumusunod na mga hakbang.

1. Para sa bawat component na `WasmBehaviour` sa kasalukuyang hierarchy, idagdag ang path ng source na `MonoScript` sa listahan para sa pag-compile. Idagdag ang kapalit na `WasmRuntimeBehaviour` gamit ang `CCKCommonTools.AddComponentInPlace` at kopyahin dito ang `enabled` at ang data ng mga na-serialize na field. Alisin ang orihinal na component kapag nailipat na sa kapalit ang mga reference at UnityEvent.
2. Suriin ang `CCKWasmProjectDescriptor.includedScripts` at idagdag ang path ng file ng bawat `MonoScript`, maliban sa mga abstract na type at sa mga type na hindi nagmamana sa `WasmBehaviour`.
3. Suriin ang bawat nakolektang type gamit ang reflection. Naghahanap ang `ScanForUnityEvents` ng method na kapangalan ng bawat enum flag ng `UnityEvents` at itinatakda ang kaukulang bit kapag may tugma. Ganoon din ang ginagawa ng `ScanForGameEvents` para sa `GameEvents`, at iniimbak ang resulta sa `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Ayusin ang pagkakasunod-sunod ng mga class batay sa `WasmBuildUtility.GetHash` (FNV-1a ng pangalan ng class) at bilangin ang mga ito mula sa 0 upang makuha ang index na gagamiting `behaviourId`.
5. Bumuo ng `UnityEventRegister.cs` mula sa `UnityEventSerializationContext` at ilagay ito sa parehong folder ng csproj. Ang file na ito ang nagrerehistro sa bawat persistent na event listener na nakita sa scene.
6. Patakbuhin ang `dotnet publish -c Release`, o gamitin ang `-c Debug` kapag nagde-debug o nasa Play Mode. Para sa awtomatikong nabuong project, idagdag ang `--source https://api.nuget.org/v3/index.json`. Binabasa ang bawat linya ng standard output at standard error. Sa `Debug.LogWarning` ipinapadaan ang mga linyang may `: warning ` at sa `Debug.LogError` ang may `: error `. Kapag naka-enable ang verbose build, sa `Debug.Log` naman ipinapadaan ang iba pang linya. Nabibigo ang build at naglalabas ng `WasmCompilationException` kapag may linyang may error o kapag hindi 0 ang exit code.
7. I-import ang nabuong `Assets/WasmModule.wasm`. Naglalabas ang build ng `FileNotFoundException` kapag wala ang file o hindi ito ma-import. Kung wala pang `WasmVMAnchor` sa root, magdagdag nito, saka itakda ang `moduleAsset`, `behaviourInfos`, ang pinagsamang set ng lahat ng `definedGameEvents` at ang `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, na kasalukuyang `1`).

Kung walang nakolektang path ng script, humihinto ang build processor bago mag-compile, kaya walang kasamang module ang nabuong content.

## Folder ng project [#project-directory]

Kung walang external na project, nasa `Library/CCKWasmBuilds/{localEditorIdentifier}/` sa loob ng Unity project ang awtomatikong nabuong project. Isinusulat lang muli ang csproj at `UnityEventRegister.cs` kapag nagbago ang kani-kanilang laman, kaya incremental pa rin ang build kung walang pagbabago.

## Mga module ng prop at avatar [#prop-and-avatar-modules]

Iisa ang proseso ng pag-build para sa lahat ng uri ng content, maliban sa define na `CVR_SCRIPTING_CONTEXT_*`. Sa pag-load nagkakaiba ang mga ito. Kumokonekta ang mga module ng world sa world linker, samantalang sa prop linker kumokonekta ang mga module ng prop at avatar. Nabubuo at nalo-load pa rin ang module ng prop o avatar kahit tumawag ito sa mga API na para lamang sa world, ngunit walang epekto ang mga tawag na iyon. Ipinaliliwanag ang dahilan sa [seksiyon tungkol sa dalawang linker sa Arkitektura ng WASM](architecture.md#two-linkers-world-and-prop).

## Path ng external na project [#external-project-path]

Kapag nakatakda ang `CCKWasmProjectDescriptor.externalProjectPath`, nilalaktawan ng pipeline ang pagbuo ng csproj at sa external na project pinapatakbo ang `dotnet publish`. Magtakda ng external na project kung kailangan ng mga NuGet package (idagdag mismo sa project ang mga linyang `<PackageReference>`), sariling ayos ng mga folder o WASM module project na magagamit din ng mga tool sa labas ng Unity. Walang argument na `--source` sa pag-publish ng external na project, kaya sa mga source na nakatakda sa NuGet configuration nito kumukuha ng package ang restore. Kapag awtomatikong binuo ang project, sa nuget.org palaging kumukuha ng package ang restore.

Bago simulan ang `dotnet`, inaalis ng CCK ang `MSBuildSDKsPath`, kung mayroon, sa environment na minamana ng proseso mula sa editor. Sa gayon, hindi maililihis ang build sa SDK path na nakatakda sa ibang bahagi ng system.

## Mga configuration na Debug at Release [#debug-vs-release]

| Configuration | Kondisyon | Command | Resulta |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` at wala sa Play Mode | `dotnet publish -c Release` | Mas maliit at mas mabilis na `.wasm` na walang impormasyon para sa debugging. |
| Debug | `enableDebugging == true` o nasa Play Mode | `dotnet publish -c Debug` | Mas malaking `.wasm` na may mga seksiyon ng DWARF. Magagamit ang mga stack trace dahil sa `WithDebugInfo(true)` ng Wasmtime sa configuration ng `WasmManager`. |

Kapag naka-enable ang `CCKEditorPrefs.WasmVerboseBuild`, idinaragdag ang `-bl` (binary log) sa command para sa pag-publish at isinusulat sa log ang bawat linya ng output gamit ang `Debug.Log`.

## Reflection [#reflection]

Bilang default, itinatakda ng csproj ang `<IlcDisableReflection>true</IlcDisableReflection>` upang alisin ng ILC ang mga table ng metadata para sa reflection. Dahil dito, maliit ang module, pero hindi gagana ang anumang bahagi ng code na gumagamit ng reflection sa mga type. Kapag naka-enable ang `CCKWasmProjectDescriptor.enableReflection`, inaalis ang property na iyon upang ma-publish ang module na may buong suporta sa reflection, kapalit ng mas malaking file.

## Pag-redirect ng mga UnityEvent [#unity-event-rewiring]

Habang tumatakbo ang `BuildScripts`, sinusuri rin ng build processor ang bawat `SerializedProperty` na may type na `PersistentCall` (na-serialize na data ng event handler ng Unity). Kung isang instance ng `WasmBehaviour` ang target, itinuturo ng processor ang tawag sa kapalit na `WasmRuntimeBehaviour` at ipinapasa ang pangalan ng method bilang string. Nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) ang mga detalye.

## Mga output ng build [#output]

| Output | Paglalarawan |
|--------|-------------|
| `Assets/WasmModule.wasm` | Binary ng module na binubuo muli sa bawat build. Huwag itong i-commit o i-edit nang mano-mano. |
| `WasmVMAnchor` sa root na GameObject | Tinutukoy ang module sa runtime at naglalaman ng metadata ng mga behaviour. |
| `{projectDirectory}/UnityEventRegister.cs` | Nagrerehistro sa mga persistent na listener ng UnityEvent at isinusulat muli kapag nagbago ang laman nito. |
| `{projectDirectory}/WasmModule.csproj` | Isinusulat muli kapag nagbago ang laman ng file. |

## Mga karaniwang problema [#common-issues]

Kapag nananatili sa 50 % ang build, karaniwang ini-install pa ang .NET SDK o WASI SDK sa unang pagkakataon. Tingnan ang label ng progress bar. Kung “Installing .NET SDK” ang nakalagay, may dina-download pa.

Lumalabas ang `error CS0103` sa mga class ng `WasmModule` dahil `Microsoft.NET.Sdk` ang ginagamit ng csproj sa pag-build, hiwalay sa compiler ng Unity. Ang mga type gaya ng `UnityEngine.Object` ay mula sa mga shim assembly na tinutukoy ng `WasmModule.props`. Kapag hindi tugma ang mga namespace ng code sa mga namespace na inilalantad ng shim, mabibigo ang build kahit matagumpay na na-compile ang code sa Unity Editor.

Nakalista sa [Mga Host Function ng CVR](api/cvr-bindings.md) ang ilang binding na naglalabas pa rin ng `NotImplementedException`, gaya ng `Player.SetOriginPosition`. Kung nako-compile ang isang tawag pero walang epekto sa prop o avatar, para lamang ito sa world. Makukumpirma ang saklaw sa [Saklaw ng mga Binding](api/bindings-surface.mdx).

## Mga kaugnay na pahina [#related]

Para sa paggawa ng mga script, tingnan ang [Pagsulat ng WASM Script](authoring.md). Ipinaliliwanag sa [Lifecycle ng runtime](runtime-lifecycle.md) ang ginagawa ng module matapos itong ma-build, at sa [Mga Limitasyon](limits.md) ang nangyayari kapag masyadong matagal ang isang tawag.
