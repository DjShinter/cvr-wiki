---
title: Pag-build
description: "Mga nangyayari sa mga WASM script ng ChilloutVR kapag pinindot ang Build & Test o Build & Upload, mga tool na ini-install sa unang build, lokasyon at pagbasa ng mga error sa build, mga build na Debug at Release, at ang CCK Wasm Project Descriptor."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "d00b8bed260a"
---

Kino-compile ang mga script sa tuwing nagbi-build ng world, prop o avatar gamit ang CCK, sa Build & Test man o Build & Upload sa control panel ng CCK. Ipinaliliwanag dito kung ano ang ginagawa ng build sa mga script, ano ang ini-install sa unang build, paano basahin ang mga error kapag nabigo ang build at ano ang mga setting sa CCK Wasm Project Descriptor.

## Proseso ng pag-build [#what-happens-when-you-build]

Sa kopya ng content ginagawa ng CCK ang build, kaya napapanatili ang mga script at setting sa scene.

1. Tinitipon nito ang lahat ng script component sa content, nasa active man o inactive na object, pati ang mga script na nakalista sa Included Scripts ng project descriptor.
2. Sine-save nito ang mga value sa Inspector ng bawat script (tingnan ang [Serialization](serialization.md)) at nire-redirect ang mga tawag ng UnityEvent na nakatuon sa mga script (tingnan ang [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md)).
3. Ini-install nito ang mga tool sa pag-build kung wala pa ang mga ito o luma na ang bersiyon.
4. Sabay-sabay nitong kino-compile sa iisang module ang lahat ng nakolektang script file. Ipinapakita ng progress bar ang "Compiling Wasm" at "Compiling Scripts".
5. Ini-import nito ang resulta bilang `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") at isinasama ito sa package ng content.

Nilalaktawan ang pag-compile kapag walang script ang content. Pagkatapos ng matagumpay na build, lokal na binubuksan ng Build & Test ang ChilloutVR kasama ang content, samantalang nagpapatuloy sa pag-upload ang Build & Upload.

## Unang build [#the-first-build]

Sa unang build sa isang computer, dina-download ang tatlong tool sa folder na CVRBuildTools. Ginagamit ulit ang mga ito sa bawat susunod na build:

| Folder | Nilalaman | Pinagmumulan ng download |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, ang compiler | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, ang toolchain ng WebAssembly | `github.com` |
| `CCKWasmModule` | CCK WASM module 0.0.86, ang API ng Unity at CVR na pinagbabatayan sa pag-compile ng mga script | `files.chilloutvr.net` |

Nasa `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` ang folder sa Windows at nasa `~/.local/share/ChilloutVR/CVRBuildTools` naman sa Linux. Ipinapakita ng progress bar ang "Installing .NET SDK", "Installing WASI SDK" at "Installing CCK Wasm Module" habang nagda-download. Sa unang pag-compile, dina-download din ang mga package ng compiler: ang WebAssembly compiler mula sa feed ng Microsoft na `dotnet-experimental` sa `pkgs.dev.azure.com`, at ang iba pa mula sa `nuget.org`. Kaya umaabot nang ilang minuto ang unang build at kailangan ng koneksiyon sa internet na may access sa parehong site. Kapag nagtakda ng mas bagong mga bersiyon ang update ng CCK, ida-download ulit ang mga tool sa susunod na build. Sa mga editor ng Windows at Linux lamang ini-install ng CCK ang mga tool.

Kapag nabigo ang pag-install, ipinapakita sa Console ang `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module` kasama ang dahilan. Tiyaking may access ang editor sa mga host sa itaas, burahin ang folder na may problemang installation sa loob ng CVRBuildTools at mag-build ulit. Kung nabigo ang unang pag-compile habang nire-restore ang mga package, tiyaking may access din ang editor sa `pkgs.dev.azure.com` at `nuget.org`.

## Lokasyon ng mga error sa build [#where-build-errors-appear]

Lumilitaw bilang mga pulang linya sa Unity Console ang mga error ng compiler, tig-isang linya bawat problema, sa ganitong anyo:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Ang bahagi bago ang `: error` ay ang file kasama ang numero ng linya at kolum, na sinusundan ng ID ng error at mensahe. Pagkatapos ay humihinto ang build na may `WasmCompilationException`, na inuulit ang output ng compiler, at may dialog na "Script Compilation Failed" na "Check logs for more info" lang ang nakasulat. Kaya palaging mag-scroll pataas hanggang makita ang mga pulang linya. Hindi napapahinto ng mga dilaw na linya ng warning ang build.

Kino-compile rin ng Unity ang mga script, pero batay sa buong API ng Unity. Mas maliit ang CCK WASM module na pinagbabatayan ng pag-compile para sa WASM, kaya puwedeng mabigo rito ang code na tinatanggap ng Unity. Kadalasan, `CS0103` o `CS0246` ang error kapag wala sa sandbox ang isang type o member. May mga error na tumutukoy sa mga file na binuo ng build, gaya ng `Door.WasmBehaviour.g.cs`. Galing ang mga ito sa mga deklarasyon sa script, halimbawa, sa `public readonly` na field (`CS0192`) o `private` na method ng event sa base class (`CS0122`). Ipinaliliwanag sa [Mga error sa pag-compile at pag-debug](errors-and-debugging.md) ang mga karaniwang ID ng error, at iniuulat ng [Validator ng Script](validator.mdx) ang parehong mga error kahit walang build sa Unity.

Kung matagumpay ang pag-compile pero hindi ma-import ang module, humihinto ang build na may `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Mga build na Debug at Release [#debug-and-release-builds]

| Build | Kailan ginagamit | Resulta |
| --- | --- | --- |
| Release | Build & Test at Build & Upload, maliban kung naka-on ang Enable Debugging | Mas maliit at mas mabilis na module. Walang stack trace ang mensahe ng exception. |
| Debug | Kapag naka-on ang Enable Debugging sa project descriptor, at palagi sa test mode ng CCK sa loob ng editor | Mas malaki at mas mabagal na module. Kapag nag-log ng exception ang mga script, nakalista ang bawat method na dinaanan nito, kasama ang file at numero ng linya, at nakasipi ang statement na tumatakbo roon. |

May isang pagbabago sa pag-andar na mapapansin sa Debug build. Bawat exception na inilalabas sa loob ng `try` block ay nakakarating sa mga clause na `catch` na nakabalot sa isa pang exception, na ang orihinal na exception ay nasa `InnerException`. Kaya hindi kailanman tutugma ang clause na may tiyak na type gaya ng `catch (FormatException)` sa Debug build, at iba ang `Message` ng wrapper sa orihinal na mensahe. Saluhin ang `Exception` at basahin ang `e.GetBaseException()`, na nagbibigay ng parehong exception sa dalawang build (tingnan ang [Pagpapatakbo ng mga script](architecture.md#when-your-script-throws)).

I-on ang Enable Debugging habang tinutukoy ang sanhi ng exception at i-off ulit bago mag-upload.

## Reflection [#reflection]

Inaalis ang metadata ng reflection sa pag-build ng module upang manatili itong maliit, kaya hindi gumagana ang `Type.GetType`, `GetMethod`, `Activator.CreateInstance` at mga katulad na tawag. Pinapanatili ng Enable Reflection sa project descriptor ang metadata, kapalit ng mas malaking module.

## Project descriptor [#project-descriptor]

Opsyonal ang CCK Wasm Project Descriptor. Kapag kailangan ang isa sa mga setting nito, idagdag ito sa root ng content, ang object na may CVR World, CVR Spawnable o CVR Avatar, gamit ang Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. Nananatili ito sa editor at hindi ina-upload.

| Field | Gamit |
| --- | --- |
| Enable Debugging | Nagbi-build ng Debug module (tingnan sa itaas). |
| Enable Reflection | Pinapanatili ang metadata ng reflection sa module. |
| Included Scripts | Mga script file na kino-compile sa module kahit walang object sa content na may nakakabit na ganitong script. May checkbox ang bawat entry para i-off ito. |
| Project Defines | Mga dagdag na define ng compiler para sa `#if`, na may checkbox bawat isa. |
| External Project Path | Folder ng sariling C# project na gagamitin sa build kapalit ng awtomatikong binubuong project (tingnan sa ibaba). |

Gamitin ang Included Scripts para sa mga helper class na hindi component. Naglalabas ng exception sa kasalukuyang build ng laro ang pagdagdag ng sariling script class sa runtime gamit ang `AddComponent<T>()`, kaya ikabit na ang mga naturang script sa mga object. Para mabilis na magdagdag ng mga script, piliin ang mga ito sa Project window at gamitin ang Assets > ChilloutVR > Add To Wasm Project Descriptor, saka piliin ang content. Idaragdag ng CCK ang descriptor kung wala pa nito.

Nililinis ang Project Defines upang mga letra, digit at underscore na lang ang matira. Simulan ang bawat define sa letra o underscore. Kapag kailangang alisin ng CCK ang mga character sa simula, inaalis din ng kasalukuyang CCK ang parehong dami ng character sa dulo. Nakalista sa [Mga define sa pag-compile](authoring.md#compile-defines) ang mga define para sa uri ng content na awtomatikong idinaragdag ng build.

## Path ng external na project [#external-project-path]

Itakda ang External Project Path kung kailangan ng mga NuGet package o sariling ayos ng project. Sa folder na iyon patatakbuhin ng CCK ang `dotnet publish` sa halip na bumuo ng project. Hindi nito idinaragdag sa project na iyon ang mga script ng scene. Sa pag-restore, ginagamit ang sariling mga setting ng NuGet at ang dalawang feed na idinaragdag ng `WasmModule.props`, ang `nuget.org` at ang feed na `dotnet-experimental` sa `pkgs.dev.azure.com`. Bago ang bawat build, isinusulat ng CCK ang `UnityEventRegister.cs` sa folder, at pagkatapos nito, inaasahang nasa `Assets/WasmModule.wasm` sa Unity project ang module.

Samakatuwid, kailangang i-import ng project ang `WasmModule.props` ng CCK WASM module, panatilihin ang pangalan ng assembly na `WasmModule`, itakda ang `WasmOutputPath` sa folder na `Assets` ng Unity project, itakda mismo ang define para sa uri ng content at i-compile ang `UnityEventRegister.cs` kasama ang mismong mga script class na ginagamit ng content. Binibigyan ng numero ng build ang mga script class batay sa pangalan, kaya kapag may ekstrang `WasmBehaviour` class sa project na hindi ginagamit ng content, maling mga script ang gagawin ng laro.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Humihingi ang Generate Project button ng folder at nagsusulat doon ng panimulang `WasmModule.csproj` na nakatakda na ang output path at import, naka-on pa ang reflection, at walang define para sa uri ng content o listahan ng mga script. Kino-compile ng project na walang listahan ng mga script ang bawat `.cs` file sa folder nito, kabilang ang `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

May toggle na Verbose Wasm Build sa tab na Settings ng control panel ng CCK. Kapag naka-on ito, napupunta sa Console ang bawat linya ng output ng compiler, at nagsusulat ang compiler ng binary na log ng build (`msbuild.binlog`) sa folder ng project. Nasa `Library/CCKWasmBuilds/` sa loob ng Unity project ang binuong project, sa isang folder na ipinangalan sa ID na ibinibigay ng CCK sa bawat content.

## Mga output ng build [#build-output]

| Output | Mga tala |
| --- | --- |
| `Assets/WasmModule.wasm` | Module ng huling content na binuo. Pinapatungan ito sa bawat build, kaya huwag itong i-edit o itago sa version control. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Binuong project. Isinusulat muli kapag nagbago lamang ang laman nito. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Binubuo mula sa mga field na UnityEvent ng mga script. Isinusulat muli kapag nagbago lamang ito. |

## Mga kaugnay na pahina [#related]

Saklaw ng [Paggawa ng WASM script](authoring.md) ang pagsulat ng mga script, ng [Mga error sa pag-compile at pag-debug](errors-and-debugging.md) ang bawat ID ng error at ang log ng laro, at ng [Pag-aayos ng problema](troubleshooting.md) ang mga karaniwang problema sa unang build.
