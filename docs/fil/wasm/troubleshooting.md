---
title: Pag-aayos ng problema
description: "Kapag hindi gumagana ang script: mga karaniwang problema sa build at runtime ng mga CVR WASM script, mga sintomas at paraan ng pag-aayos."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Narito ang mga problemang aktuwal na nararanasan sa paggawa ng mga CVR WASM script, kasama ang mga sintomas, sanhi at kailangang baguhin. Nakapangkat ang mga problema ayon sa kung kailan lumilitaw ang mga ito. May mga problema sa pag-build sa Unity, mga problema sa runtime na may error sa log o walang tala sa log, at mga problema sa mga pahintulot, storage, networking at UnityEvent.

Nasa [Mga error ng compiler at pag-debug](errors-and-debugging.md) ang lahat ng ID ng validator, ang mga error ng C# compiler at mga sanhi ng mga ito sa ChilloutVR, pati ang lokasyon ng log ng laro at mga linyang dapat hanapin dito.

## Mga problema sa pag-build [#build-time]

### Bakit natitigil sa "Installing..." ang unang CCK build? [#first-cck-build-hangs-at-installing]

Sa unang build, maaaring lumipas ang ilang minuto na nasa "Installing .NET SDK" o "Installing WASI SDK" pa rin ang progress bar. Normal ang paghihintay dahil sa unang build pa lang dina-download ang .NET SDK, ang WASI SDK at ang CCK WASM module sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data. Hayaang matapos ang unang build upang magamit muli ang mga na-download sa mga susunod na build. Kung talagang tumigil ang download, burahin ang hindi pa kumpletong folder na `local-dotnet` o `wasi-sdk` at mag-build ulit. Muling ida-download ng susunod na build ang laman nito.

### Bakit lumalabas ang `error CS0103` kahit na-import na ang type? [#error-cs0103-for-a-type-that-is-clearly-imported]

Ipinapakita ng Unity Console ang `The name 'Foo' does not exist in the current context` kahit matagumpay na na-compile ng Unity ang script. Sa CCK, muling kino-compile ang mga script gamit ang CCK WASM module, na naglalaman lamang ng mga bahagi ng Unity na puwedeng gamitin ng mga script. Kaya nabibigo ang pag-compile kapag gumamit ng type na wala rito (halimbawa, `UnityEngine.Application`). Alisin ang paggamit sa type o palitan ito ng alternatibong available. Nakalista sa [Mga API na Hindi Available](api/not-exposed.md) ang mga API na hindi maaaring gamitin.

### Bakit lumalabas ang `error CS0104`: 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

Sa pag-compile ng CCK, idinaragdag ang `using System;` at ilan pang namespace sa bawat script, kaya maaaring tumukoy ang `Object` sa `System.Object` o sa `UnityEngine.Object`. Isulat ang buong pangalan na `UnityEngine.Object`.

### Bakit lumalabas ang `error NETSDK1005`: No matching frameworks? [#error-netsdk1005-no-matching-frameworks]

Hindi tugma ang naka-install na .NET SDK sa eksaktong bersiyong itinakda ng CCK (`10.0.100-preview.5.25277.114` sa kasalukuyang CCK). Burahin ang folder na `local-dotnet` sa loob ng `CVRBuildTools` upang muling ma-install ng build ang eksaktong bersiyon.

### Bakit lumalabas ang `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Nabibigo ang CCK build at lumalabas ang exception na ito na may isa o higit pang linyang may `error` sa itaas mismo nito, karaniwang `error CS`. Nakasaad din sa mensahe ng exception ang exit code ng `dotnet publish` at inuulit ang bawat linya ng output maliban sa mga warning. Hanapin sa itaas ng Unity Console ang mga linya ng error at itama ang mga problemang tinutukoy ng mga ito. Karaniwang sanhi ang member na hindi maaaring gamitin ng script, code na nangangailangan ng reflection habang naka-disable ito (ang default), at nawawalang `partial` sa isang `WasmBehaviour` (`CS0260`).

### Bakit may mga warning o error tungkol sa reflection? [#reflection-warnings-or-errors]

Lumalabas ang `IL2026`, `IL3050` o `IL3002` tungkol sa reflection o "Using dynamic code" kapag may bahagi ng code na nangangailangan ng reflection sa runtime, na naka-disable sa default na build. Mas mainam na alisin ang reflection dahil bihira itong kailanganin ng mga script. Puwede ring i-enable ang `enableReflection` sa `CCKWasmProjectDescriptor`, pero lalaki nang husto ang module.

## Mga error sa log sa runtime [#runtime-an-error-in-the-log]

Kapag tinanggihan ng laro ang isang tawag, kasama sa log ang pangalan ng tawag at ang type ng exception. Tumatanggap din ang script ng exception na may parehong mensahe (tingnan ang [Mga exception sa script](errors-and-debugging.md#exceptions-in-your-script)).

### Bakit hindi tumatakbo ang `catch` para sa partikular na type ng exception o bakit hindi ito nako-compile? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Sa Release build (ang default sa Build & Test at pag-upload), dumarating sa script ang bawat exception na inilalabas ng laro bilang `WasmScripting.WasmRemoteException`, anuman ang type na nakalagay sa log. Sa Debug build (test mode ng CCK o Enable Debugging sa `CCKWasmProjectDescriptor`), nakabalot na sa isa pang exception ang bawat exception bago ito matanggap ng `catch`. Hindi rin gumagana ang direktang pagtukoy sa mga type dahil wala ang `WasmRemoteException` sa kopya ng CCK na ginagamit ng Unity sa pag-compile ng mga script, at nabibigo ang CCK build sa `catch (WasmAccessDeniedException)` na may `CS0246`. Saluhin ang `Exception` at basahin ang `e.GetBaseException().Message` (tingnan ang [Mga exception sa script](errors-and-debugging.md#exceptions-in-your-script)).

### Bakit lumalabas ang `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

Sinubukan ng script na magsulat sa object sa labas ng sarili nitong content, gaya ng avatar ng ibang manlalaro, o sa object ng world mula sa isang prop. Puwedeng magbasa mula sa ibang content, pero kailangan ng object sa loob ng sariling world, prop o avatar upang makapagsulat. Kung `None` ang nakasaad na saklaw ng target, prefab asset ang object at kailangang gumamit ng instance nito sa scene.

### Bakit lumalabas ang `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

Gumagana lamang ang tawag sa client na may-ari ng content, na para sa prop ay ang client ng manlalarong nag-spawn nito. Isang halimbawa ang `Prop.Destroy`. Suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` bago tumawag, o magpadala ng mensahe sa network upang ang client ng nag-spawn ang tumawag.

### Bakit naglalabas ng exception ang bawat tawag sa Unity mula sa avatar script? [#every-unity-call-throws-in-an-avatar-script]

Naglalabas ang avatar script ng exception na may mensaheng "this script runs as None" pati sa mga getter gaya ng `transform.position`, kahit gumagana ang parehong script sa test mode ng CCK at sa mga prop. Sa kasalukuyang build ng laro, walang may-ari ang mga avatar script, kaya tinatanggihan ang bawat tawag na sumusuri kung aling mga object ang maaaring gamitin ng script. Walang paraan para ayusin ito mula sa script (tingnan ang [Mga object na maaaring gamitin ng script](permissions.md#avatar-scripts)). Limitahan ang logic ng avatar sa mga tawag na gumagana rito (mga getter ng CVR, `Networking`, `Debug.Log`), o ilipat ang logic sa prop o world.

### Bakit may `TrapException` sa log? [#trapexception-in-the-log]

Itinigil ng laro ang isang tawag dahil lumampas ito sa compute budget o nagkaroon ng fatal error sa script. Kapag itinigil ang tawag habang ginagawa ang mga behaviour ng content, mamarkahang nag-crash ang mga script nito at wala nang tatakbo pagkatapos nito. Ganoon din ang epekto kapag itinigil ng laro ang tawag sa kalagitnaan ng code ng isang susunod na event dahil sa paglampas sa budget. Patuloy na tumatawag ang laro, pero agad na nabibigo ang lahat ng susunod na tawag sa content na iyon, kaya may `TrapException` sa log sa bawat frame at walang tatakbong script ng content hanggang sa muli itong i-load. Kapag may exception na hindi nasalo sa loob ng `OnWorldPermissionsChanged`, lumalabas din ang `TrapException` sa log, pero patuloy na tumatakbo ang mga script sa kasong iyon.

Hatiin sa ilang frame ang mabigat na trabaho at iwasan ang mahahabang loop sa mga manlalaro o object sa scene. Hanggang 50 ms bawat tawag at humigit-kumulang 50 ms bawat segundo ang compute budget ng mga prop at avatar. Para sa mga world, 200 ms bawat tawag at humigit-kumulang 200 ms bawat segundo (tingnan ang [Mga limitasyon](limits.md#compute-budget)).

### Bakit naglalabas ng exception ang tawag na may kinalaman sa texture, shader o physics? [#an-exception-from-a-texture-shader-or-physics-call]

Tinanggihan ng guard ang mga argument. Tinatanggihan ng mga guard ang texture na lampas sa 16384 pixel sa alinmang gilid o 1 GiB, ang texture na hindi pa na-initialize, ang global na shader property na walang prefix na `_CCK`, `_AudioTexture` o `_Udon`, ang gravity na higit sa 1000, at ang mga value na hindi finite na numero. Sundin ang mga numerong nakasaad sa [Mga limitasyon](limits.md#guards).

### Bakit napipigilan ng error sa isang script ang `Update` ng ibang script? [#one-scripts-error-stops-other-scripts-update]

Tinatawag ang `Update` (at iba pang event na tumatakbo sa bawat frame) ng bawat naka-enable na behaviour sa isang content nang sunod-sunod sa iisang pass. Walang kontrol ang script sa pagkakasunod-sunod ng mga tawag (walang epekto ang `[DefaultExecutionOrder]`, tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)). Kapag may exception na hindi nasalo sa loob ng `Update` ng isang behaviour, natitigil ang pass para sa frame na iyon. Kaya hindi rin natatawag ang `Update` ng mga behaviour na hindi pa natatawag at lumalabas ang exception sa log sa bawat frame. Ayusin ang sanhi ng exception o saluhin ito sa loob ng `Update` na nabibigo.

## Mga problema sa runtime na walang tala sa log [#runtime-nothing-in-the-log]

### Bakit walang epekto ang script at walang lumalabas sa log? [#the-script-silently-does-nothing]

Walang epekto ang isang tawag at wala ring tala sa log. Narito ang mga karaniwang sanhi.

| Sanhi | Dapat suriin |
| --- | --- |
| Para lamang sa world ang tawag at nasa prop o avatar ang script, kung saan nako-compile ang tawag pero wala itong epekto. | Ang badge ng member sa pahina nito sa [Reperensiya ng mga type](api/types/), o ang [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| Nasa CCK module ang API pero walang ginagawa ang laro kapag tinawag ito (`CVR.CVRClone`). | [Mga API na Hindi Available](api/not-exposed.md#in-the-module-but-not-callable). |
| Nagbalik ng object ang tawag na para lamang sa world. Hindi `null` ang object, kaya pumapasa ito sa null check at ang susunod na tawag dito ay nabibigo o may epekto sa ibang object na walang kaugnayan sa tawag. | Suriin ang uri ng content bago tumawag. Hindi sapat na suriin ang resulta pagkatapos tumawag. |
| Mali ang baybay ng pangalan ng method ng event, kaya hindi ito tinatawag ng laro. | Ihambing ang pangalan sa [Mga Event](events.md). `OnWorldPermissionsChanged` ang event para sa mga pahintulot. Nabanggit pa rin sa mga comment ng CCK ang lumang pangalang `OnPermissionsResult`, na hindi na tinatawag kailanman. |
| Walang `[ExternallyVisible]` ang target na method ng UnityEvent. | Tingnan ang [Bakit hindi nakararating sa script ang mga tawag ng UnityEvent?](#unityevent-calls-do-not-reach-the-script). |
| Nilimitahan ng guard ang value sa pinapayagang range. Halimbawa, inaalis ng `Light.cullingMask` ang mga layer 13 hanggang 15 at nililimitahan din ang shadow distance. | [Mga limitasyon](limits.md#guards). |
| Tumatakbo ang code sa kopyang maagang nagre-return dahil sa pagsusuri kung sino ang may-ari. | Isulat sa log ang `WasmUtils.GetOwnerContext()` sa bawat client. |

Ilagay sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` ang code na para lamang sa world upang hindi maisama sa build ng prop o avatar ang mga tawag na walang epekto.

### Bakit tumitigil sa pagtugon ang prop kapag umalis ang nag-spawn nito? [#a-prop-stops-responding-after-its-spawner-leaves]

Nakatakda na ang may-ari ng prop sa pag-load ng bawat kopya nito. Kung naroon pa rin ang prop pagkaalis ng nag-spawn, tumatakbo bilang `Other` ang lahat ng natitirang kopya. Kaya walang kopyang nagpapatakbo ng code na nangangailangan ng `Self`, at kapag inihambing ang `Prop.GetCurrentProp().GetSpawner()` sa `null`, magkatumbas ang mga ito. Pangasiwaan ang `OnPlayerLeft` para sa nag-spawn at patigilin ang prop, gaya ng halimbawa sa [Gabay sa pag-script para sa mga prop](prop-scripting.md#when-the-spawner-leaves).

## Serialization pagkatapos mag-build ulit [#serialization-after-a-rebuild]

### Bakit bumabalik sa default ang public na field matapos mag-build ulit? [#public-field-reset-after-rebuild]

Bumabalik sa default ang value na itinakda sa Inspector ng Unity matapos ang CCK build. Maaaring `public` ang field pero hindi suportado ang type nito, o custom na class o struct ito na may field na hindi suportado. Sapat na ang isang private na field na walang `[SerializeField]`, isang auto-property o isang field na hindi suportado ang type upang malaktawan ang buong type. Gumamit ng suportadong type, lagyan ang custom na type ng `[Serializable]` at `partial`, at ayusin ang mga field nito (tingnan ang [Serialization](serialization.md#your-own-classes-and-structs)).

### Bakit nawawala ang value mula sa Inspector ng private na field? [#private-field-loses-its-inspector-value]

Nagsisimula ang private na field sa default na value nito sa laro sa halip na sa value na itinakda sa Inspector. Lagyan ito ng `[SerializeField]` gaya sa Unity upang lumitaw ang field sa Inspector at maisama ang value nito sa build. Kapag `[WasmSerialized]` lang ang ginamit, hindi lumilitaw ang field sa Inspector. Isinasama lang nito sa build ang kasalukuyang value ng field sa editor. Walang attribute sa dalawang ito na nagse-save ng mga value na binago ng script habang tumatakbo ito. Bumabalik ang field sa value mula sa build tuwing naglo-load ang content, kaya gamitin ang [Storage ng file](file-storage.md) para sa data na kailangang manatili hanggang sa susunod na pagbisita.

### Bakit nananatili ang value ng public na field kahit dapat itong mag-reset? [#public-field-unexpectedly-keeps-a-value]

Nananatili sa isang public na field na inilaan para sa state sa runtime ang value nito sa editor, dahil awtomatikong sini-serialize ang mga public na field. Idagdag ang `[NonWasmSerialized]` sa field.

## Mga pahintulot sa world [#world-permissions]

### Bakit hindi lumilitaw ang prompt para sa pahintulot? [#the-permission-prompt-never-appears]

Hanggang isang beses lang nagpapakita ng prompt ang laro sa bawat pag-load ng world, at walang prompt kung tugma ang kahilingan sa na-save nang pasya ng manlalaro para sa world na iyon. Suriin ang mga sumusunod nang sunod-sunod.

1. Tiyaking script ng world ang humihiling. Walang epekto ang `WorldPermissions.Request` sa prop o avatar.
2. Tiyaking tumatakbo ang kahilingan sa `Start` o sa mas huling bahagi ng lifecycle. Maaaring balewalain ang kahilingan mula sa `Awake` o sa tawag sa `OnWorldPermissionsChanged` na natatanggap ng world habang naglo-load.
3. Tiyaking walang naunang kahilingan mula sa ibang code sa parehong pagbisita. Tanging ang unang kahilingang nagbubukas ng prompt ang binibilang.
4. Tiyaking hindi pa nakasagot ang manlalaro nang eksaktong tugma sa kahilingan. Burahin ang `WasmPermissions.json` sa folder ng data ng world upang subukan muli ang prompt (nasa [Mga pahintulot sa world](world-permissions.md#testing) ang lokasyon nito).
5. Tiyaking walang exception na inilabas ang `Request`. Kapag may domain sa `HttpAllowedDomains` na hindi nagsisimula sa `https://`, lumalabas ang `only https protocol is allowed in http api`.

### Bakit lumilitaw ang prompt sa bawat pagbisita? [#the-prompt-appears-on-every-visit]

Naiiba ang na-save na sagot ng manlalaro sa kahilingan, kaya inuulit ang pagtatanong sa bawat pagbisita. Maaaring may opsyong in-off ang manlalaro o hindi kabilang ang `FileStorageStorageLimit` sa mga value na mapipili sa slider, kaya imposibleng tumugma ang na-save na value. Humiling ng isa sa mga value ng slider, gaya ng 64 KB, 1 MB o 4 MB, at tingnan ang [Mga pahintulot sa world](world-permissions.md#asking) para sa paraan ng paghiling nang isang beses lamang.

### Bakit hindi tinatawag ang `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Maaaring mali ang baybay ng pangalan ng method (dapat ay `OnWorldPermissionsChanged`), o nasa prop o nasa kopya ng avatar sa client ng ibang manlalaro ang script, kung saan hindi ito tinatawag. Natatanggap naman ng kopya sa client ng gumagamit ng avatar ang event ng world (tingnan ang [Mga pahintulot sa world](world-permissions.md#props-and-avatars)). Hindi rin ito tinatawag kapag pinindot ng manlalaro ang Ignore sa prompt. Parehong gumagana ang `void OnWorldPermissionsChanged()` at `void OnWorldPermissionsChanged(WorldPermissions granted)`, private man o public, at tinatawag ang method nang isang beses habang naglo-load ang world kahit walang hininging pahintulot. Gumamit ng method na walang parameter o may iisang parameter na `WorldPermissions`. Sa anumang ibang type ng parameter, matagumpay pa rin ang build pero nabibigo ang tawag dahil sa invalid cast sa tuwing dumarating ang event.

### Bakit nagbabalik ang `Player.GetUserId()` ng `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Hindi pa pinapayagan ng manlalaro ang User Identity para sa world na ito, o binasa ang ID sa loob ng tawag sa `OnWorldPermissionsChanged` matapos pindutin ng manlalaro ang Apply, kung saan ang naunang pasya pa rin ang nasusunod. Basahin ang ID sa susunod na frame.

## Storage ng file [#file-storage]

### Bakit naglalabas ng exception o walang epekto ang mga tawag sa `FileStorage`? [#filestorage-calls-throw-or-do-nothing]

Sa prop o avatar, walang epekto ang mga tawag at walang laman ang mga ibinabalik na value, nang walang error. Sa world, naglalabas ang mga tawag ng exception na may mensaheng "File Storage API is currently not permitted." hanggang sa payagan ng manlalaro ang File Storage.

Ilipat ang code para sa storage sa script ng world at hayaang ang script na iyon ang magpasya kung aling client ang magse-save. Sa script ng world, tawagin ang `WorldPermissions.Request(...)` sa `Start` at gamitin lamang ang `FileStorage` kapag iniulat na ng `OnWorldPermissionsChanged` na pinapayagan ang `FileStorageApiAllowed`.

### Bakit lumalabas ang `ArgumentNullException` sa unang pag-save? [#the-first-save-throws-argumentnullexception]

Pinayagan na ng manlalaro ang File Storage, pero lumalabas ang `ArgumentNullException` kapag sumusulat sa file na wala pa. Ganito rin ang resulta ng `ReadFile`, `GetFileSize` at `DeleteFile` kapag walang file na may tinukoy na pangalan. Sa kasalukuyang build ng laro, nangyayari ito kung hindi rin pinapayagan ang Read User Files (`FileStorageReadRawFiles`). Hilingin ang parehong pahintulot at tawagin ang `FileExists` bago magbasa. Hindi lumilitaw ang problema sa test mode ng CCK sa editor dahil mas bago ang code para sa storage na kasama sa CCK 4.0.3-Preview.2-WASM kaysa sa nasa laro. Nakalista sa [Storage ng file](file-storage.md#differences-in-the-current-game-build) ang lahat ng pagkakaiba.

### Bakit nabibigo na ang pag-save matapos ang ilang sandali? [#saves-stop-working-after-a-while]

Naglalabas ang pagsusulat ng exception na may mensaheng "The directory size limit was reach..." o "The max file limit was reached...". Kapag isinulat ang file, maaaring lumampas sa quota na pinili ng manlalaro ang kabuuang laki ng mga na-save na file ng world, mga header ng mga ito at sariling index file ng laro. Maaari ring mayroon nang 1000 file ang world. Patungan ng mas kaunting data ang mga file na hindi na kailangan at gamitin muli ang mga pangalan sa halip na gumawa ng mga bagong file (ang diperensiya lamang sa laki ang binibilang sa pagpatong sa file, at hindi kayang magtanggal ng na-save na file ang `DeleteFile` sa kasalukuyang build ng laro). Panatilihing maliit ang data o humiling ng mas mataas na quota gamit ang `WorldPermissions.Request`. Posible ring binawasan ng manlalaro ang quota sa pahina ng Permissions ng world.

### Bakit hindi na mahanap ang na-save na file? [#a-saved-file-cannot-be-found-again]

Maaaring may character sa pangalan na wala sa ASCII, na nase-save naman sa kasalukuyang build ng laro pero hindi na mahahanap muli. Maaari ring magkaiba lamang ang dalawang pangalan sa mga character na hindi pinapayagan ng Windows sa pangalan ng file (gaya ng `/`). Inaalis ang mga character na iyon, kaya iisang file ang tinutukoy ng dalawang pangalan. Panatilihing maikli ang mga pangalan ng file at gumamit lamang ng mga character ng ASCII.

## Networking [#networking]

### Bakit walang error ang `Networking.SendMessage` kahit hindi nakararating ang mensahe? [#networkingsendmessage-silently-fails]

Walang ibang client na nakatatanggap ng ipinadalang mensahe. Maaaring lampas sa 8113 byte ang payload o lampas sa 256 KB ang queue, at true ang ibinabalik ng `Networking.WillMessageBeDropped(size)` sa parehong kaso (sukatin gamit ang `BufferWriter.Position`, hindi ang `Length`). Posibleng naghihintay ang mga mensahe dahil ubos na ang budget para sa burst, na ipinapakita ng `Networking.NetworkCloggedPercentage()`. Maaaring lahat ng ID sa `playerIds` ay sa mga manlalarong umalis na, o ID lang ng mismong nagpadala ang naroon. Posible ring inaasahang matatanggap ng client ang sarili nitong mensahe, na nangangailangan ng `loopback: true`. O baka hindi pa naka-load ang kopya ng content sa client ng tatanggap nang dumating ang mensahe.

Depende sa sanhi, hatiin sa maliliit na bahagi ang payload, bawasan ang dalas ng pagpapadala, i-refresh ang listahan ng mga manlalaro, o hayaang humingi ng state ang mga kopyang nahuling mag-load. Nasa [Networking](networking.md) ang kumpletong mga tuntunin.

### Bakit hindi nakararating ang mga mensahe mula sa avatar? [#messages-from-an-avatar-never-arrive]

Sa kasalukuyang build ng laro, hindi makapagpalitan ng mensahe ang kopya ng avatar sa client ng gumagamit nito at ang iba pang kopya dahil iba ang network address ng kopya ng gumagamit. Ilagay sa prop na sini-spawn ng avatar ang logic na gumagamit ng networking. Ipinaliliwanag sa [Networking](networking.md#avatar-scripts) ang dahilan.

### Bakit sa maling client tumatakbo ang mga handler? [#handlers-run-on-the-wrong-client]

Ang logic na inilaan para sa iisang client ay tumatakbo sa lahat ng client o hindi tumatakbo sa alinman. Parehong script ang tumatakbo sa bawat client at sa code mismo nakasalalay kung sino ang may awtoridad. Kapag ginamit ang kondisyong `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, hindi tatakbo saanman ang logic. Sa kasalukuyang build ng laro, nagbabalik ang `GetInstanceOwner()` ng object na hindi aktuwal na manlalaro, kaya false ang paghahambing sa bawat client.

Itakda sa script kung sino ang may awtoridad. Pinipili ng bawat client ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`, kaya iisang manlalaro ang napipili sa lahat ng client. Mag-return agad kung hindi `LocalPlayer.PlayerObject` ang napiling manlalaro. Sa pagtanggap ng mensahe, tanggapin lamang ang state mula sa manlalarong iyon. Nasa [Networking](networking.md#authority-patterns) ang helper function at ang paraan ng paghawak sa pagsali at pag-alis ng mga manlalaro. Sa prop, gamitin ang kondisyong `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` upang ang nag-spawn ang magkaroon ng awtoridad.

## Mga UnityEvent [#unityevents]

### Bakit hindi nakararating sa script ang mga tawag ng UnityEvent? [#unityevent-calls-do-not-reach-the-script]

Nati-trigger ang event ng button pero hindi tumatakbo ang method sa script. Karaniwang isa sa mga sumusunod ang sanhi.

| Sanhi | Solusyon |
| --- | --- |
| Walang `[ExternallyVisible]` ang method. | Idagdag ang attribute. Kung wala ito, nire-redirect pa rin ng build ang tawag pero hindi kailanman mahahanap ng script ang method. |
| Hindi `public` ang method. | Gawing public ang method. |
| Mahigit isa ang parameter ng method. Walang ipinapasang argument ang mga persistent call o iisa lamang. | Gumamit ng method na may isang argument na `int`, `float`, `string`, `bool` o `Object`, o walang argument. |
| Hindi na-redirect ang tawag habang nagbi-build. | Mag-build ulit gamit ang CCK at hanapin ang target sa mga linyang may `[RewireUnityEvents]` sa console. |

Ipinaliliwanag sa [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md) ang proseso ng pag-redirect at ang kahulugan ng mga linya sa console.

## Paghingi ng tulong [#asking-for-help]

Sa pag-uulat ng problema, isama ang mga bersiyon ng CCK at Unity, ang mga binagong opsyon ng `CCKWasmProjectDescriptor` at ang eksaktong linya ng error mula sa Unity Console (para sa mga problema sa build) o `Player.log` (para sa mga problema sa runtime, tingnan ang lokasyon nito sa [Mga error ng compiler at pag-debug](errors-and-debugging.md#where-the-log-is)). Malaking tulong ang pinakasimpleng script na nagpapakita pa rin ng problema, lalo na kung naihambing ito sa isa sa [Mga halimbawa ng WASM](/wasm/examples/).

## Mga kaugnay na pahina [#related]

Saklaw ng [Mga object na maaaring gamitin ng script](permissions.md) ang mga object na maaaring gamitin ng script, ng [Mga pahintulot sa world](world-permissions.md) ang prompt at mga sagot dito, ng [Storage ng file](file-storage.md) ang mga kakaibang kilos ng storage, at ng [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md) ang paraan kung paano nakararating sa script ang mga persistent call.
