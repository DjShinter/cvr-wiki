---
title: Pag-aayos ng problema
description: Mga karaniwang problema sa pag-build at pagpapatakbo ng mga CVR WASM script, kasama ang mga sintomas, sanhi at solusyon.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Saklaw ng pahinang ito ang mga karaniwang problemang nararanasan sa pagsulat ng mga CVR WASM script. Sa bawat kaso, inilalarawan ang sintomas, sanhi at kailangang baguhin. Nakaayos ang mga problema ayon sa kung kailan o saan lumilitaw ang mga ito. Kabilang dito ang pag-build sa Unity at pag-publish sa CCK, pagpapatakbo sa CVR, at mga problema sa logic ng script na may kinalaman sa mga pahintulot, serialization, networking at storage.

Nasa [Mga error ng compiler at pag-debug ng mga script](errors-and-debugging.md) ang kumpletong listahan ng mga ID ng validator at paliwanag sa mga error ng C# compiler at mga sanhi ng mga ito sa ChilloutVR. Nakasaad din doon kung nasaan ang log ng laro at aling mga linya ang dapat hanapin.

## Mga problema sa pag-build [#build-time]

### Bakit natitigil sa "Installing..." ang unang CCK build? [#first-cck-build-hangs-at-installing]

Makalipas ang ilang minuto ng unang build, maaari pa ring nasa "Installing .NET SDK" o "Installing WASI SDK" ang progress bar. Karaniwan ito dahil dina-download pa ang .NET SDK, ang WASI SDK at ang CCK WASM module sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder para sa application data. Hayaang matapos ang unang build upang magamit ang na-cache na mga file sa mga susunod na build. Kung talagang tumigil na ang download, burahin ang mga folder na `local-dotnet/` / `wasi-sdk/` na hindi pa kumpleto at subukang muli. Ida-download muli ng `WasmBuildUtility.EnsureDotnetInstalled` ang mga kailangan.

### Bakit lumalabas ang `error CS0103` sa isang subclass ng WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

Ipinapakita ng Unity Console ang `The name 'Foo' does not exist in the current context` kahit na-import na ang type. Sa pag-publish ng WASM, ang mga shim assembly ng CCK WASM module ang ginagamit ng `Microsoft.NET.Sdk` kapalit ng buong `UnityEngine` DLL. Kaya kahit pumasa sa pag-compile sa loob ng Unity Editor, nabibigo ang dotnet publish kapag may type na wala sa shim, gaya ng `UnityEngine.Application`. Alisin ang paggamit sa type o palitan ito ng may binding. Nakalista sa [Mga API na Hindi Available](api/not-exposed.md) ang mga API na walang binding.

### Bakit lumalabas ang `error NETSDK1005` na may mensaheng "No matching frameworks"? [#error-netsdk1005-no-matching-frameworks]

Kapag nag-ulat ang dotnet publish ng error sa target framework, hindi tugma ang naka-install na bersiyon ng dotnet sa eksaktong bersiyong nakatakda sa `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` sa kasalukuyang CCK). Burahin ang folder na `local-dotnet` sa loob ng `CVRBuildTools` upang muling ma-install ng build ang eksaktong bersiyon.

### Bakit lumalabas ang `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Kapag nabigo ang CCK build at lumabas ang exception na ito, may isa o higit pang linyang may `error` sa itaas mismo nito, karaniwang may `error CS*`. Nasa mensahe ng exception ang exit code ng `dotnet publish`, kasama ang kopya ng bawat linya ng output maliban sa mga warning. May error sa pag-compile ng script para sa WASM, kaya balikan ang mga linya ng error sa itaas sa Unity Console at itama ang tinutukoy ng mga ito. Karaniwang sanhi ang API na walang binding (tingnan sa itaas), generic method na hindi ma-resolve dahil kailangan nito ng reflection habang nakatakda ang `IlcDisableReflection=true`, o mga method na `async void` na nagbabalik ng `Task` sa labas ng saklaw ng `Update` / event handler.

### Bakit naglalabas ang ILC ng mga error tungkol sa reflection? [#ilc-complains-about-reflection]

Itinuturing na error ang mga warning na `IL2026` / `IL3050` / `IL3002` tungkol sa "Using dynamic code" kapag may code na nangangailangan ng reflection sa runtime at nakatakda ang `<IlcDisableReflection>true</IlcDisableReflection>` sa default na csproj. Mas mainam na alisin ang reflection dahil halos hindi ito kailangan ng mga binding ng Unity. Puwede ring itakda ang `CCKWasmProjectDescriptor.enableReflection = true`, ngunit lalaki nang husto ang module.

## Mga error sa runtime na nakikita sa log ng CVR [#runtime-errors-visible-in-the-cvr-log]

Sa tuwing nagpapasa ang binding ng exception sa script, itinatala rin iyon ng host bilang `<import> threw <Type>, dispatching to the wasm module to handle.` Kasama sa tala sa log ng CVR ang pangalan ng import, gaya ng `Transform_set_position_1`.

### Bakit lumalabas ang `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Lumalabas ang error kapag sumubok ang script na magsulat sa object na nasa labas ng root ng content nito, gaya ng avatar ng ibang manlalaro o ng object sa world na ina-access mula sa prop. Puwedeng magbasa mula sa mga external na object, ngunit kailangan ng reference sa child ng root ng mismong content upang makapagsulat. Kung `None` ang saklaw ng target, bahagi ng prefab asset ang object, kaya gumamit ng instance nito sa scene.

### Bakit lumalabas ang `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Sa client lamang ng may-ari ng content puwedeng gawin ang ganitong tawag, gaya ng `Prop.Destroy`. Para sa prop, iyon ang client ng manlalarong nag-spawn nito. Suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` bago tumawag, o magpadala ng mensahe sa network upang ang client ng may-ari ang tumawag.

### Bakit naglalabas ng exception ang bawat tawag sa Unity mula sa avatar script? [#every-unity-call-throws-in-an-avatar-script]

Kahit gumagana ang parehong script sa test mode ng CCK at sa mga prop, naglalabas ang avatar script ng `WasmAccessDeniedException` na may mensaheng "this script runs as None", pati sa mga getter gaya ng `transform.position`. Itinatakda kasi ng client sa `None` ang context ng object at ng may-ari para sa mga root ng avatar, at walang access mask na tumatanggap ng `None` (tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md#layer-2-the-script-context)). Sa build na ito, hindi maaayos ng script mismo ang problema. Sa logic ng avatar, gumamit lamang ng mga tawag na walang pagsusuri ng access, o ilipat ang logic sa prop o world.

### Bakit walang epekto ang tawag ng script at walang lumalabas sa log? [#the-script-silently-does-nothing]

Kapag walang epekto ang tawag at wala ring tala sa log, suriin ang mga karaniwang sanhi sa talahanayan.

| Sanhi | Dapat suriin |
| --- | --- |
| Para lamang sa world ang function, ngunit nasa prop o avatar ang script. Wala ang function sa prop linker, kaya stub na walang ginagawa ang pumalit sa import. | [Saklaw ng mga Binding](api/bindings-surface.mdx) at [Arkitektura ng WASM](architecture.md#what-only-the-world-linker-has). |
| Walang binding ang function sa client na ito. | Hanapin sa laro ang binder ng type (halimbawa, `WasmScripting.Bindings.UnityEngine.TransformLinks`), ang binder para sa compatibility na `WasmScripting.Bindings.Legacy2022.Legacy2022Links` o ang mga binder class ng CVR (gaya ng `PlayerBindings`). |
| Walang binding ang tinawag na overload dahil piling overload lamang ang may binding para sa mga prop at avatar. Sa kasalukuyang build ng laro, ganito ang `new Texture2D(...)` at `Graphics.DrawMeshInstanced`. Para sa bawat isa, tanging ang overload na idinaragdag ng mga import para sa compatibility sa Unity 2022 ang may binding sa prop. | Nakasaad sa badge ng member sa [Reperensiya ng mga type](api/types/) kung aling overload ang gumagana. |
| Idinedeklara ng CCK WASM module ang API, ngunit walang binding para rito sa laro (`CVR.CVRClone`). | [Mga API na Hindi Available](api/not-exposed.md#in-the-module-but-not-callable). |
| Nagbalik ng object ang tawag na dumaan sa stub. Handle na `0` ang ibinabalik ng stub at hindi ito null, kaya lumalampas ang object sa pagsusuri para sa null. Maaaring mabigo ang susunod na tawag sa object o may ibang object itong maapektuhan. | Suriin muna ang uri ng content bago tumawag. Sa ganitong kaso, hindi sapat na suriin ang resulta pagkatapos tumawag. |
| Hindi eksaktong tugma ang pangalan ng method ng event sa `UnityEvents` o `GameEvents`. | Gamitin ang `OnWorldPermissionsChanged` kapalit ng `OnPermissionsResult`. |
| Hindi na-redirect ang persistent call ng isang UnityEvent. | Tiyaking subclass ng `WasmBehaviour` ang target at saka mag-build ulit. |
| Nilimitahan ng guard ang value. Halimbawa, inaalis ng `Light.cullingMask` ang mga layer 13 hanggang 15, at nililimitahan din ang shadow distance. | [Mga limitasyon](limits.md#guards). |

Itugma ang mga pangalan ng event sa mga enum na `WasmScripting.Enums.UnityEvents` at `GameEvents`, suriin ang mga tawag ayon sa mga listahan ng binding, at ilagay sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` ang code na para lamang sa world.

### Bakit may `TrapException` sa log? [#trapexception-in-the-log]

Lumampas sa compute budget ang tawag o nagkaroon ng trap sa guest, gaya ng pag-access sa labas ng saklaw ng memory, pag-abot sa code na dapat ay hindi mararating, o exception na hindi nahawakan sa guest. Kung nangyari ang trap habang naglo-load o habang gumagawa ng behaviour, mamarkahang nag-crash ang VM at wala nang tatakbong event. Kung sa isa sa mga susunod na event ito nangyari, itatala ang trap sa log at patuloy na tatakbo ang VM, kaya mauulit sa bawat frame ang paglampas sa budget sa `Update`.

Ikalat sa ilang frame ang mabigat na trabaho, iwasan ang mahahabang loop sa mga manlalaro o object sa scene, at saluhin sa loob ng mga handler ang mga inaasahang exception. Hanggang 50 ms bawat tawag at 50 ms bawat segundo ang compute budget para sa mga prop at avatar, samantalang 200 ms bawat tawag at 200 ms bawat segundo ang para sa mga world (tingnan ang [Mga limitasyon](limits.md#compute-budget)).

### Bakit naglalabas ng `InvalidOperationException` ang tawag na may kinalaman sa texture, shader o physics? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

Nangangahulugan ang exception na tinanggihan ng guard ang mga argument. Kabilang sa tinatanggihan ang mga texture na lampas sa 16384 pixel o 1 GiB, mga texture na hindi pa na-initialize, mga global na shader property na walang prefix na `_CCK`, `_AudioTexture` o `_Udon`, gravity na higit sa 1000, at mga value na hindi finite. Sundin ang mga numerong nakasaad sa [Mga limitasyon](limits.md#guards).

### Bakit hindi tinatawag ang `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Kapag binago ng user ang isang pahintulot sa UI ng CVR ngunit walang tugon ang script, maaaring hindi eksaktong tugma sa enum ang pangalan ng method, static ang method, o mayroon itong mga parameter. Puwedeng private ang method dahil `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` ang ginagamit sa paghahanap, ngunit kailangang wala itong parameter. Tiyaking eksaktong `void OnWorldPermissionsChanged()` ang signature.

## Mga pagbabago sa runtime na walang abiso matapos mag-build ulit [#runtime-silent-behaviour-changes-after-rebuild]

### Bakit bumabalik sa default ang public na field matapos mag-build ulit? [#public-field-reset-after-rebuild]

Bumabalik sa default ang value na itinakda sa Inspector ng Unity pagkatapos ng CCK build kapag `public` ang field ngunit hindi suportado ang type nito, o kapag walang `[WasmSerialized]` ang class na naglalaman nito. Gumamit ng suportadong type (tingnan ang [Serialization](serialization.md)), o idagdag ang `[WasmSerialized]` sa class kung custom type ito.

### Bakit bumabalik sa 0 ang private na field sa tuwing naglo-load? [#private-field-resets-on-every-load]

Kung bumabalik sa 0 ang isang private na counter o cache na dapat manatili sa pagitan ng mga pag-reload ng script, hindi ito naisama sa serialization. Bilang default, hindi isinasama ang mga private na field. Idagdag ang `[WasmSerialized]` sa field.

### Bakit nananatili ang value ng public na field kahit dapat itong mag-reset? [#public-field-unexpectedly-persists]

Sa kabaligtarang kaso, nananatili ang state ng UI o ang value ng counter para sa pag-debug dahil awtomatikong isinasama sa serialization ang mga public na field. Idagdag ang `[NonWasmSerialized]` sa field.

## Networking [#networking]

### Bakit hindi nakararating ang mensaheng ipinadala ng `Networking.SendMessage` kahit walang error? [#networkingsendmessage-silently-fails]

Kapag walang remote na client na nakatanggap ng mensahe mula sa `Networking.SendMessage(...)`, suriin kung lampas 8113 byte ang payload o lampas 256 KB ang queue. Sa parehong kaso, true ang ibinabalik ng `Networking.WillMessageBeDropped(size)`. Posible ring ubos na ang burst budget. Suriin ang `Networking.NetworkCloggedPercentage()` at bawasan ang dalas ng pagpapadala habang mataas ang ibinabalik na porsiyento. Posible ring puro ID ng mga manlalarong umalis na ang laman ng `playerIds`, o ID lamang ng mismong nagpadala. Kailangan ang `loopback: true` para matanggap ng client ang sarili nitong broadcast.

Depende sa sanhi, hatiin ang payload sa mas maliliit na bahagi, bawasan ang dalas ng pagpapadala, o i-refresh ang listahan ng mga manlalaro. Nasa [Networking](networking.md) ang kumpletong mga tuntunin kung kailan itinatapon ang mensahe.

### Bakit sa maling client tumatakbo ang mga handler? [#handlers-fire-on-the-wrong-client]

Ang logic na para sana sa iisang client lamang ay maaaring tumakbo sa lahat ng client o hindi tumakbo sa alinman. Parehong script ang tumatakbo sa bawat client, kaya sa script mismo itinatakda kung sino ang may awtoridad. Kung `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` ang kondisyon, walang client na magpapatakbo ng logic dahil placeholder ang `GetInstanceOwner()` sa kasalukuyang build ng laro. Wala itong ibinabalik na aktuwal na manlalaro, kaya false ang paghahambing sa bawat client.

Itakda sa script kung paano pipiliin ang may awtoridad. Sa bawat client, piliin ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()` upang iisang manlalaro ang mapili sa lahat ng client, at mag-return agad kung hindi `LocalPlayer.PlayerObject` ang napili. Sa pagtanggap ng mensahe, tanggapin lamang ang state mula sa manlalarong iyon. Nasa [Networking](networking.md#authority-patterns) ang helper at ang paraan ng paghawak sa pagsali at pag-alis ng mga manlalaro. Para sa prop, gamitin ang kondisyong `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` upang ang nag-spawn ang magkaroon ng awtoridad.

## Storage ng file [#file-storage]

### Bakit naglalabas ng exception o walang epekto ang mga tawag sa `FileStorage`? [#filestorage-calls-throw-or-do-nothing]

Sa prop o avatar, walang ganitong mga function, kaya stub na walang ginagawa ang tinatawag at walang lumalabas na exception. Sa world, naglalabas ang mga tawag ng exception na may mensaheng "File Storage API is currently not permitted." hangga't hindi inaaprubahan ng user ang `FileStorageApiAllowed`.

Kung nasa avatar o prop script ang code para sa storage ng file, ilipat ito sa world script upang doon mapili kung aling client ang magse-save. Sa world script, tawagin nang isang beses ang `WorldPermissions.Request(...)` sa `Start` at tumawag lamang sa `FileStorage` kung pinapayagan ng `CurrentPermissions.FileStorageApiAllowed`.

### Bakit lumalabas ang `ArgumentNullException` sa unang pag-save? [#the-first-save-throws-argumentnullexception]

Kahit aprubado na ng user ang paggamit ng storage ng file, lumalabas ang `ArgumentNullException` kapag sumusulat ng file na wala pa. Ganito rin ang resulta ng `ReadFile`, `GetFileSize` at `DeleteFile` kapag walang file na may ganoong pangalan. Sa kasalukuyang build ng laro, walang resulta ang paghahanap ayon sa pangalan kung wala pa ang file, maliban kung pinayagan din ang `FileStorageReadRawFiles`. Hilingin ang `FileStorageReadRawFiles = true` kasabay ng `FileStorageApiAllowed` at suriin ang `FileExists` bago magbasa. Sa test mode ng CCK sa editor, hindi lumilitaw ang problema dahil mas bago ang code para sa storage na kasama sa CCK 4.0.3-Preview.2-WASM kaysa sa code na nasa build ng laro. Nakalista ang lahat ng pagkakaiba sa [Storage ng file](file-storage.md#differences-in-the-current-game-build).

### Bakit nabibigo ang pagsusulat kapag malapit nang maubos ang quota? [#quota-exceeded]

Nagsisimulang mabigo ang pagsusulat kapag halos sagad na ang quota ng world. Sa folder na `LocalStorage` ng world, maaaring lumampas sa `FileStorageStorageLimit` ang kabuuang bilang ng byte kapag isinulat ang file. Maaari ring may 1000 file na ang world. Magbura ng mga file bago magsulat, o humiling ng mas mataas na quota sa panibagong tawag sa `WorldPermissions.Request` na may mas malaking `FileStorageStorageLimit`.

## Pag-redirect ng mga UnityEvent [#unityevent-rewiring]

### Bakit hindi nakararating sa script ang persistent call? [#persistent-call-doesnt-reach-the-script]

Nati-trigger ang event ng button sa Unity ngunit hindi tumatakbo ang method sa WASM. Karaniwang isa sa mga sumusunod ang sanhi.

| Sanhi | Solusyon |
| --- | --- |
| `WasmBehaviour` pa rin ang target ng persistent call kahit napalitan na dapat ang type para sa runtime. Suriin sa Inspector pagkatapos mag-build kung `WasmRuntimeBehaviour` na ang nakalagay na target. | Mag-build ulit sa CCK upang maulit ang pag-redirect. |
| Hindi `public` ang method sa script, ngunit ipinapalagay ng code sa pag-redirect na public ang mga method. | Gawing public ang method. |
| Mahigit isa ang parameter ng method. Mga method lamang na may iisang argument (o void) ang puwedeng i-redirect. | Ilagay sa isang struct ang mga argument at ipasa ang struct gamit ang iisang argument na string o bytes. |

## Paghingi ng tulong [#asking-for-help]

Sa pag-uulat ng problema, isama ang mga bersiyon ng CCK at Unity, ang mga toggle na ginamit sa `CCKWasmProjectDescriptor`, at ang eksaktong linya ng error. Kunin ang linya sa Unity Console kung sa build lumitaw ang problema, o sa `Player.log` kung sa runtime ito lumitaw. Nasa [Mga error ng compiler at pag-debug ng mga script](errors-and-debugging.md#where-the-log-is) ang lokasyon ng log. Malaking tulong ang pinakamaikling script na nagpapakita pa rin ng problema, lalo na kung may diff na nagpapakita ng kaibahan nito sa isa sa [Mga halimbawa ng WASM](/wasm/examples/).

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang pagkakahati ng mga linker at ang mga pagsusuri ng access. Nasa [Mga Pahintulot ng World](world-permissions.md) ang proseso ng paghiling at pag-apruba ng pahintulot, at nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) ang paliwanag kung paano nire-redirect ang mga persistent call.
