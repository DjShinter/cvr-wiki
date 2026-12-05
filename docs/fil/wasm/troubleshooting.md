---
title: Pag-aayos ng problema
description: Mga problemang madalas maranasan ng mga nagsusulat ng CVR WASM script habang nagbi-build o nagpapatakbo nito, at kung paano mo makikilala at maaayos ang mga ito.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Narito ang mga problemang karaniwang lumalabas kapag nagsusulat ka ng CVR WASM script. Makikita mo kung ano ang sintomas, bakit ito nangyayari, at ano ang dapat mong baguhin. Kasama rito ang mga problemang lumalabas habang nagbi-build (sa Unity at sa publish step ng CCK), habang tumatakbo sa CVR, at sa logic para sa mga pahintulot, serialization, networking at storage.

Tingnan ang [Mga Error sa Pag-compile at Pag-debug](errors-and-debugging.md) para sa lahat ng ID ng validator, mga error ng C# compiler at mga sanhi ng mga ito sa ChilloutVR, pati kung saan ang log ng laro at aling mga linya ang hahanapin mo.

## Habang nagbi-build

### Natitigil ang unang CCK build sa "Installing..."

Sa una mong build, ilang minuto na ang lumipas pero nasa "Installing .NET SDK" o "Installing WASI SDK" pa rin ang progress bar. Dina-download sa unang build ang .NET SDK, WASI SDK at CCK WASM module sa `ChilloutVR/CVRBuildTools/` na nasa lokal mong application data folder, kaya normal lang na maghintay. Hayaan mo itong matapos sa unang beses para magamit ng mga susunod na build ang cache. Kung talagang hindi na umuusad ang download, burahin ang mga folder na `local-dotnet/` / `wasi-sdk/` na hindi pa kumpleto at subukan ulit. Ida-download ulit ng `WasmBuildUtility.EnsureDotnetInstalled` ang mga iyon.

### `error CS0103` sa isang subclass ng WasmBehaviour

Lumalabas sa Console ng Unity ang `The name 'Foo' does not exist in the current context` para sa isang type na na-import mo na. Sa pag-publish ng WASM, ginagamit ng `Microsoft.NET.Sdk` ang mga shim assembly ng CCK WASM module. Kaya pumapalya sa dotnet publish step ang mga type na nasa buong `UnityEngine` DLL pero wala sa shim (halimbawa, `UnityEngine.Application`), kahit pumasa sila sa pag-compile sa Unity editor. Alisin ang paggamit sa type o palitan ito ng alternatibong may binding. Nakalista ang mga kulang sa [Mga API na Hindi Available](api/not-exposed.md).

### `error NETSDK1005`: No matching frameworks

Kapag nagreklamo ang dotnet publish tungkol sa target framework, iba ang naka-install na bersiyon ng dotnet sa nakatakda sa `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` sa kasalukuyang CCK). Burahin ang folder na `local-dotnet` sa loob ng `CVRBuildTools` at hayaang i-install ng build ang eksaktong bersiyon.

### `WasmCompilationException: Failed To Compile Wasm`

Pumapalya ang CCK build at lumalabas ang exception na ito. May isa o higit pang linyang may `error` sa itaas nito, karaniwang `error CS*`. Nasa mismong text ng exception ang exit code ng `dotnet publish` at inuulit din nito ang lahat ng linya ng output maliban sa mga warning. May error sa pag-compile ng script mo sa WASM, kaya mag-scroll pataas sa Console ng Unity at ayusin ang mga error doon. Karaniwang sanhi nito ang API na walang binding (tingnan sa itaas), generic method na nangangailangan ng reflection para ma-resolve kahit naka-set ang `IlcDisableReflection=true`, o mga method na `async void` na nagbabalik ng `Task` sa labas ng saklaw ng `Update` / event handler.

### Nagrereklamo ang ILC tungkol sa reflection

Lumalabas ang mga warning na `IL2026` / `IL3050` / `IL3002` tungkol sa "Using dynamic code" at tinatrato silang mga error. May bahagi ng code mo na nangangailangan ng reflection sa runtime, at may `<IlcDisableReflection>true</IlcDisableReflection>` sa default na csproj. Mas mabuting alisin ang reflection dahil bihira itong kailanganin sa mga binding ng Unity. Puwede mo ring i-set ang `CCKWasmProjectDescriptor.enableReflection = true`, pero lalaki nang husto ang module.

## Runtime at mga error sa log ng CVR

Nila-log din ng host ang bawat exception na ipinapasa ng binding sa script mo bilang `<import> threw <Type>, dispatching to the wasm module to handle.` Makikita mo sa log ng CVR ang pangalan ng import, gaya ng `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Sinubukan mong magsulat sa object na nasa labas ng root ng content mo, gaya ng avatar ng ibang manlalaro o object sa world na ina-access mula sa prop. Puwede kang magbasa sa mga external na object, pero para magsulat, kailangan mo ng reference sa isang child ng sarili mong root. Kung `None` ang saklaw ng target, bahagi ng prefab asset ang object. Gumamit ng instance nito sa scene.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Gumagana lang ang tawag sa client na may-ari ng content. Sa prop, iyon ang client ng nag-spawn. Isang halimbawa ang `Prop.Destroy`. Suriin muna ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, o magpadala ng mensahe sa network para ang may-ari ang gumawa ng tawag.

### Nagti-throw ng exception ang bawat tawag sa Unity sa avatar script

Nagti-throw ang avatar script ng `WasmAccessDeniedException` na may "this script runs as None", kahit sa mga getter gaya ng `transform.position`. Gumagana naman ang parehong script sa test mode ng CCK at sa mga prop. Itinatakda ng client sa `None` ang context ng object at ng may-ari para sa mga root ng avatar, at walang access mask na tumatanggap ng `None` (tingnan ang [Mga Pahintulot](permissions.md#layer-2-the-script-context)). Walang magagawa ang script para ayusin ito sa build na ito. Gamitin lang sa avatar ang mga tawag na walang pagsusuri ng access, o ilipat ang logic sa prop o world.

### Walang ginagawa ang script at walang error

Walang epekto ang tawag at walang lumalabas sa log. Ito ang karaniwang mga sanhi at kung paano mo masusuri ang mga ito.

| Sanhi | Suriin |
| --- | --- |
| Para lang sa world ang function, pero prop o avatar ang gamit mo. Wala ito sa prop linker, kaya walang laman na stub ang inilagay sa import. | [Saklaw ng mga Binding](api/bindings-surface.mdx) at [Arkitektura ng WASM](architecture.md#what-only-the-world-linker-has). |
| Walang binding para sa function sa client na ito. | Hanapin ang binder ng type sa laro (halimbawa, `WasmScripting.Bindings.UnityEngine.TransformLinks`) o ang mga binder class ng CVR (`PlayerBindings` at mga katulad nito). |
| Ilang overload lang ang may binding para sa mga prop at avatar, at ibang overload ang tinawag mo (wala pang miyembrong ganito sa kasalukuyang build ng laro, kaya magiging mahalaga lang ito kung magkaroon sa susunod na build). | Makikita sa badge ng miyembro sa page nito sa [Reperensiya ng mga Type](api/types/) kung aling overload ang gumagana. |
| Dinedeklara ng CCK module ang API pero walang binding para rito sa laro (`CVR.CVRClone`). | [Mga API na Hindi Available](api/not-exposed.md#in-the-module-but-not-callable). |
| Nagbalik ng object ang tawag na dumaan sa stub. Handle na `0` ang ibinabalik ng stub, kaya pumapasa ito sa null check mo at ang susunod na tawag dito ay pumapalya o may ibang object na naaapektuhan. | Suriin ang uri ng content bago gawin ang tawag. |
| Hindi eksaktong tugma ang pangalan ng event method sa `UnityEvents` o `GameEvents`. | Gamitin ang `OnWorldPermissionsChanged` kapalit ng `OnPermissionsResult`. |
| Hindi na-redirect ang isang persistent call ng UnityEvent. | Siguraduhing subclass ng `WasmBehaviour` ang target at mag-build ulit. |
| Nilimitahan ng guard ang value sa isang range. Halimbawa, inaalis ng `Light.cullingMask` ang mga layer na 13 hanggang 15 at nililimitahan din ang shadow distance. | [Mga Limitasyon](limits.md#guards). |

Itugma ang mga pangalan ng event mo sa mga enum na `WasmScripting.Enums.UnityEvents` at `GameEvents`. Ihambing ang mga tawag mo sa mga listahan ng binding at ilagay sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` ang code na para lang sa world.

### `TrapException` sa log

Lumampas ang tawag sa compute budget nito o nagkaroon ng trap sa guest (access sa labas ng memory bounds, unreachable na code, o guest exception na hindi nahawakan). Depende sa kung kailan naganap ang trap ang kasunod na mangyayari. Kung habang naglo-load o gumagawa ng behaviour, mamarkahang nag-crash ang VM at wala nang tatakbong event. Kung sa isang event pagkatapos nito, lalabas ang trap sa log at patuloy na tatakbo ang VM. Kaya kung lumalampas sa budget ang `Update`, mauulit ito sa bawat frame.

Hatiin sa ilang frame ang mabigat na trabaho, iwasan ang mahahabang loop sa mga manlalaro o object sa scene, at i-catch sa loob ng mga handler ang mga exception na inaasahan mo. Hanggang 50 ms ng compute bawat tawag at 50 ms bawat segundo ang para sa mga prop at avatar. Para sa mga world, 200 ms bawat tawag at 200 ms bawat segundo (tingnan ang [Mga Limitasyon](limits.md#compute-budget)).

### `InvalidOperationException` mula sa tawag sa texture, shader o physics

Tinanggihan ng guard ang mga argument. Tinatanggihan ng mga guard ang mga texture na lampas sa 16384 pixel o 1 GiB, mga texture na hindi pa na-initialize, mga global na shader property na walang prefix na `_CCK`, `_AudioTexture` o `_Udon`, gravity na lampas sa 1000, at mga value na hindi finite. Sundin ang mga limitasyong nasa [Mga Limitasyon](limits.md#guards).

### Hindi tumatakbo ang `OnWorldPermissionsChanged`

Nag-toggle ang user ng pahintulot sa UI ng CVR pero walang reaksyon ang script mo. Posibleng hindi eksaktong tugma sa enum ang pangalan ng method, static ang method, o may mga parameter ito. Puwedeng private ang method dahil `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` ang gamit sa pag-scan, pero walang parameter ang inaasahan ng event na ito. Tiyaking eksaktong `void OnWorldPermissionsChanged()` ang signature.

## Mga pagbabago sa runtime pagkatapos mag-build ulit

### Nag-reset ang public na field pagkatapos mag-build ulit

Bumabalik sa default ang value na nilagay mo sa Inspector ng Unity pagkatapos ng CCK build. `public` ang field pero hindi suportado ang type nito, o walang `[WasmSerialized]` ang class na naglalaman nito. Gumamit ng suportadong type (tingnan ang [Serialization](serialization.md)), o idagdag ang `[WasmSerialized]` sa class kung custom type ito.

### Nagre-reset ang private na field sa tuwing naglo-load

Bumabalik sa 0 ang private na counter o cache na dapat sana ay nananatili kahit mag-reload ang script. Bilang default, hindi isinasama sa serialization ang mga private na field. Idagdag ang `[WasmSerialized]` sa field.

### Nananatili ang value ng public na field kahit dapat mag-reset ito

Hindi nagre-reset ang state ng UI o ang counter para sa pag-debug dahil kasama sa serialization ang mga public na field bilang default. Idagdag ang `[NonWasmSerialized]` sa field.

## Networking

### Walang epekto ang `Networking.SendMessage` at walang error

Tinawag mo ang `Networking.SendMessage(...)` pero walang remote na client na nakatanggap. Posibleng lampas 8113 byte ang payload o lampas 256 KB ang queue. Sa parehong kaso, true ang ibinabalik ng `Networking.WillMessageBeDropped(size)`. Puwede ring ubos na ang burst budget. Makikita mo ito sa `Networking.NetworkCloggedPercentage()`. Bawasan ang pagpapadala habang mataas ito. Posible ring mga ID ng umalis na manlalaro o sarili mong ID lang ang nasa `playerIds`. Kung inaasahan mong matanggap ang sarili mong broadcast, kailangan mo ng `loopback: true`.

Depende sa sanhi, hatiin ang payload, dalangan ang pagpapadala, o i-refresh ang listahan ng mga manlalaro. Nasa [Networking](networking.md) ang lahat ng tuntunin kung kailan dini-drop ang mensahe.

### Sa maling client tumatakbo ang mga handler

Ang logic na para sana sa iisang client ay tumatakbo sa lahat ng client o wala ni isang nagpapatakbo nito. Parehong script ang tumatakbo sa bawat client at code mo ang nagpapasya kung sino ang may awtoridad. Kung `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` ang kondisyon mo, walang client na magpapatakbo ng logic. Sa kasalukuyang build ng laro, placeholder ang `GetInstanceOwner()` at wala itong ibinabalik na totoong manlalaro, kaya false ang paghahambing sa bawat client.

Ikaw ang magtakda kung paano pipiliin ang may awtoridad. Sa bawat client, kunin ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Pareho ang mapipili ng lahat ng client. Mag-return agad kung hindi `LocalPlayer.PlayerObject` ang napili. Kapag tumatanggap ng mensahe, tanggapin lang ang state mula sa manlalarong iyon. Nasa [Networking](networking.md#authority-patterns) ang helper at ang paraan ng paghawak sa pagsali at pag-alis ng mga manlalaro. Sa prop, gamitin ang kondisyong `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para ang nag-spawn ang may awtoridad.

## Storage ng file

### Nagti-throw ng exception o walang epekto ang mga tawag sa `FileStorage`

Sa prop o avatar, walang laman ang mga stub na pumapalit sa mga function na ito, kaya wala silang epekto at walang exception. Sa world, nagti-throw ang mga ito ng exception na may mensaheng "File Storage API is currently not permitted." hanggang aprubahan ng user ang `FileStorageApiAllowed`.

Kung nasa avatar o prop script ang code para sa storage ng file, ilipat ito sa world script at doon piliin kung aling client ang magse-save. Sa world script, tawagin nang isang beses ang `WorldPermissions.Request(...)` sa `Start` at gamitin lang ang `FileStorage` kapag pinapayagan ng `CurrentPermissions.FileStorageApiAllowed`.

### Nagti-throw ng `ArgumentNullException` sa unang pag-save

Nagbigay na ng pahintulot ang user para sa storage ng file, pero nagti-throw ng `ArgumentNullException` kapag nagsusulat ka ng file na wala pa. Ganito rin ang `ReadFile`, `GetFileSize` at `DeleteFile` kapag walang file na may ganoong pangalan. Sa kasalukuyang build ng laro, walang ibinabalik ang paghahanap sa pangalang walang katumbas na file maliban kung pinayagan din ang `FileStorageReadRawFiles`. Hilingin ang `FileStorageReadRawFiles = true` kasama ng `FileStorageApiAllowed`, at suriin ang `FileExists` bago magbasa. Hindi lumalabas ang problemang ito sa test mode ng CCK sa editor dahil mas bago ang code para sa storage sa CCK 4.0.3-Preview.2-WASM kaysa sa build ng laro. Nasa [Storage ng File](file-storage.md#differences-in-the-current-game-build) ang lahat ng pagkakaiba.

### Lumampas sa quota

Nagsisimulang pumalya ang pagsusulat kapag malapit nang maubos ang quota ng world. Kapag isinulat mo ang file, lalampas ang kabuuang byte sa folder na `LocalStorage` ng world sa `FileStorageStorageLimit`, o may 1000 file na ang world. Magbura ng mga file bago magsulat, o humiling ng mas mataas na quota sa pamamagitan ng pagtawag ulit sa `WorldPermissions.Request` na may mas malaking `FileStorageStorageLimit`.

## Pag-redirect ng mga event ng Unity

### Hindi nakakarating sa script ang persistent call

Nati-trigger ang Unity button, pero hindi tumatakbo ang method sa loob ng WASM. Karaniwang isa rito ang dahilan.

| Sanhi | Ayusin |
| --- | --- |
| Ang target ng persistent call ay `WasmBehaviour` pa rin. Tingnan ang Inspector pagkatapos mag-build. Dapat `WasmRuntimeBehaviour` na ang target sa runtime. | Mag-build ulit sa CCK para maulit ang pag-redirect. |
| Hindi `public` ang method sa script. Sa pag-redirect, ipinapalagay ng code na public ang mga method. | Gawing public ang method. |
| Mahigit isa ang parameter ng method. Mga method lang na may iisang argument (o void) ang puwedeng i-redirect. | Ilagay sa struct ang mga argument at ipasa ito gamit ang iisang string o bytes na argument. |

## Paghingi ng tulong

Kapag nag-report ka ng problema, isama ang mga bersiyon ng CCK at Unity, ang mga toggle na ginamit mo sa `CCKWasmProjectDescriptor`, at ang eksaktong linya ng error mula sa Console ng Unity para sa problema sa build o mula sa `Player.log` para sa problema sa runtime. Nasa [Mga Error sa Pag-compile at Pag-debug](errors-and-debugging.md#where-the-log-is) kung saan mo makikita ang log. Malaking tulong ang maliit na script na nagpapakita ng problema. Kung kaya, ipakita ang diff nito mula sa isa sa [Mga Halimbawa](/wasm/examples/).

## Mga kaugnay na page

Tinalakay sa [Mga Pahintulot](permissions.md) ang pagkakaiba ng mga linker at ang pagsusuri ng access. Nasa [Mga Pahintulot sa World](world-permissions.md) ang proseso ng paghiling at pag-apruba, at nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) kung paano nire-redirect ang mga persistent call.
