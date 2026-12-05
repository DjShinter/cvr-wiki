---
title: Mga Error sa Pag-compile at Pag-debug
description: Paano hanapin ang sanhi ng mga error sa ChilloutVR WASM script gamit ang mga ID ng validator, mga error sa pag-build sa Unity at mga linya sa log ng laro.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

May tatlong yugto kung saan puwedeng pumalya ang WASM script. Sa validator ng cvr.wiki mo makikita ang mga ID ng C# compiler (`CS` at `WASM`) at ng ChilloutVR (`CVR`). Sa Unity Console makikita ang mga problema habang binibi-build ng CCK ang module, at sa `Player.log` ng laro makikita ang nangyayari sa runtime. Ayusin muna ang lahat ng error sa validator, saka tingnan ang Unity Console kung pumalya ang build. Kung nagko-compile ang script mo pero hindi gumagana, kunin ang `Player.log` bago mo i-restart ang laro.

## Saan nanggagaling ang mga error

Dumadaan ang script sa tatlong pagsusuri bago ito tumakbo sa laro. Magkakaiba ang lugar kung saan mo makikita ang mga problemang natukoy sa bawat yugto.

| Yugto | Saan mo makikita | Mga ID o palatandaan | Mga problemang natutukoy |
| --- | --- | --- | --- |
| 1. Validator | [Validator ng Script](validator.mdx), `POST https://cvr.wiki/api/validate`, o ang MCP tool na `validate_script` | `CS####`, `WASM####` (source na `roslyn`) at `CVR####` (source na `cvr`) | Mga error sa aktuwal na pag-compile ng C# gamit ang CCK WASM module 0.0.86 at ang source generator nito. Sinusuri rin ang mga patakaran ng ChilloutVR, gaya ng mga API na walang binding, mga tawag na para lang sa world pero nasa prop o avatar, mga component na inaalis, at kulang na `partial` o `[ExternallyVisible]`. |
| 2. Pag-build ng CCK sa Unity | Unity Console, tapos ang dialog na "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Parehong mga error ng compiler, pero sinusuri ang lahat ng script na kinokolekta para sa build. Kasama rin ang mga problema sa pag-download at pag-install ng toolchain. |
| 3. Runtime ng laro | `Player.log` sa data folder ng laro | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` at iba pa | Mga problema sa pagsusuri ng access, paglampas sa compute budget, mga guard, nawawalang module, mga pahintulot ng world at problema sa network. Dito rin lumalabas ang output ng sarili mong `Debug.Log`. |

Sundan ang pagkakasunod na iyan. Kung pumalya ang script sa validator, papalya rin ang build ng CCK. Kahit ma-build ang script, posible pa ring wala itong gawin sa runtime. Kapag pasado na sa unang dalawang yugto, sa log ng laro ka na lang makakahanap ng sanhi.

## Mga pagsusuri ng ChilloutVR (mga CVR ID)

Inilalabas ng validator ang mga ID na ito na may `source: "cvr"`, at pareho lagi ang ibig sabihin ng bawat ID. Sa auto mode, ang unang nakalistang antas ng diagnostic ang ginagamit sa bawat pagsusuri. Kapag pumili ka ng uri ng content (`world`, `prop` o `avatar`), tumataas sa ikalawang antas ang mga pagsusuri sa uri ng content (`CVR0101` hanggang `CVR0104`).

| ID | Antas | Ibig sabihin | Paano ayusin |
| --- | --- | --- | --- |
| `CVR0001` | Error | May hindi magkatugmang `{` `(` `[`, o may string, interpolated string, char literal o block comment na hindi naisara. | Isara ang bracket o literal na tinutukoy ng mensahe. Madalas nawawala rin ang mga kasunod na error. |
| `CVR0002` | Error | May `using` para sa namespace na wala sa sandbox, gaya ng `System.IO`, `System.Net` o `System.Runtime.InteropServices`. | Alisin ang `using` at ang code na nangangailangan nito. Tingnan ang [Mga API na Hindi Available](api/not-exposed.md) para sa mga puwedeng ipalit. |
| `CVR0003` | Error | May type na wala sa sandbox, gaya ng `UnityEngine.Application` o `System.IO.File`. | Gumamit ng type na may binding. Halimbawa, sa world, gamitin ang `FileStorage` bilang kapalit ng `File`. |
| `CVR0004` | Error | May `[DllImport]`. Hindi kayang mag-load ng module ng native library. | Alisin ito dahil walang native interop. |
| `CVR0005` | Warning | Gumagamit ng reflection, gaya ng `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` o `dynamic`. Itinatakda ng default na build ang `IlcDisableReflection`. | Palitan ito ng `switch` o delegate table, o i-enable ang `enableReflection` sa `CCKWasmProjectDescriptor` kung ayos lang sa iyo na lumaki ang module. |
| `CVR0006` | Error | May class na nagmana sa `MonoBehaviour`. | Gawing base class ang `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Warning | Walang class sa file na nagmana sa `WasmBehaviour`, kaya walang mahanap na patatakbuhin ang scanner ng build. | Ayos lang ito para sa helper file. Kung script na tatakbo ito, gawing `WasmBehaviour` ang class nito. |
| `CVR0008` | Warning | May class na `WasmBehaviour` o type na may `[WasmSerialized]` na hindi `partial`. | I-declare ito bilang `public partial class`. Kung `WasmBehaviour` ito, papalya rin ang pag-compile at lalabas ang `CS0260`. |
| `CVR0009` | Warning | May event ng Unity na hindi dini-dispatch ng WASM, gaya ng `OnGUI` o `OnApplicationQuit`. Stub lang ito na walang laman sa `WasmBehaviour`. | Ilipat ang logic sa event na dini-dispatch. Tingnan ang [Mga Event](events.md). |
| `CVR0010` | Info | Inililista ang mga event ng Unity na ini-implement ng script. | Walang kailangang ayusin. Tiyaking nakalista ang lahat ng event na inaasahan mo. Kapag may typo sa pangalan, hindi ito lalabas dito. |
| `CVR0011` | Info | Inililista ang mga event sa laro na ini-implement ng script. | Gaya ng sa `CVR0010`. |
| `CVR0012` | Error | Tumatawag ang script sa miyembro ng isang CVR API type na wala sa mga stub ng CCK. Ipinapakita rin kung aling mga method ang available at kung alin ang pinakamalapit na tugma. | Gamitin ang isa sa mga nakalistang method. Huwag mag-imbento ng helper. |
| `CVR0013` | Warning | May binding ang Unity type, pero hindi ginagawang available ng binder ng laro ang miyembrong ginamit. Ipinapakita rin ang pinakamalapit na tugma. | Ayusin ang typo o pumili ng miyembrong may binding sa [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| `CVR0014` | Warning | May lokal na variable na ang type ay walang binding, wala sa CCK at hindi naka-declare sa script. | Idagdag ang kulang na `using`, o suriin ang type kasama ng lahat ng script mo (tingnan ang `CS0246` sa ibaba). |
| `CVR0015` | Warning | Parehong problema, pero nasa field. | Gaya ng sa `CVR0014`. |
| `CVR0016` | Info | May private field na walang `[WasmSerialized]`. Hindi napapanatili ang value nito sa serialization. | Idagdag ang `[WasmSerialized]` kung kailangang mapanatili ang value. Kung hindi, puwede mo itong balewalain. Tingnan ang [Serialization](serialization.md). |
| `CVR0017` | Warning | May UI type na walang sariling binder, gaya ng `UnityEngine.UI.Button` o `TMP_InputField`. | Ikabit ang UI sa script gamit ang mga persistent na UnityEvent sa Inspector. Huwag tawagin ang mga method ng UI mula sa script. |
| `CVR0018` | Info | May public na `void` method na hindi static, hindi event at may hanggang isang argument. Kung tinatawag ito ng UnityEvent, kailangan nito ng `[ExternallyVisible]`. | Lagyan ng `[ExternallyVisible]` ang bawat method na tinatawag ng button, toggle o `CVRInteractable`. |
| `CVR0019` | Warning | May `[ExternallyVisible]` sa method na hindi public. | Gawin itong `public`. |
| `CVR0020` | Warning | May `[ExternallyVisible]` sa method na may higit sa isang argument. Hanggang isang argument lang ang ipinapasa ng persistent na tawag. | Gumamit ng iisang argument na `int`, `float`, `string`, `bool` o `Object`. |
| `CVR0021` | Warning | Ang method na pinangalanan sa `TriggerScriptEvent("Name")` o `SendCustomEvent("Name")` ay walang `[ExternallyVisible]`, kaya hindi ito mahanap kapag tinawag gamit ang pangalan. | Idagdag ang `[ExternallyVisible]`. |
| `CVR0101` | Warning, Error | May API na para lang sa world na ginamit sa prop o avatar. Naglo-load ito pero walang ginagawa at mga default na value ang ibinabalik. | Ibalot ito sa `#if CVR_SCRIPTING_CONTEXT_WORLD` o ilipat ang logic sa world. |
| `CVR0102` | Warning, Error | Inaalis ang ganitong type ng component sa uri ng content na ito, kaya walang mahahanap ang `GetComponent`. | Gumamit ng component na nasa allowlist ng uri ng content. |
| `CVR0103` | Info, Error | Nagti-throw ng exception ang API sa uri ng content na ito. Sa kasalukuyang build ng laro, nangyayari ito sa bawat miyembrong may pagsusuri ng access sa avatar script. | Iwasang tawagin ito sa ganitong uri ng content. Tingnan ang [Mga Pahintulot](permissions.md). |
| `CVR0104` | Info, Warning | Sa sarili mong avatar lang iniiwan ang component na ito. | Asahang wala ito sa mga kopya ng avatar mo na nakikita ng ibang manlalaro. |
| `CVR0105` | Info, Warning | Ilang overload lang ng miyembro ang may binding para sa prop at avatar. Walang ganitong miyembro sa kasalukuyang build ng laro, kaya wala ka pang makikitang ganitong diagnostic. | Gamitin ang overload na tinutukoy sa page ng type, o ilipat ang tawag sa world script. |

Nagiging false ang `success` sa response kapag may kahit isang diagnostic na may antas na Error mula sa alinmang source. Paisa-isa kung magbasa ng file ang mga pagsusuri ng CVR. Kaya kung sa ibang script mo naka-declare ang isang type, lalabas ang `CVR0014` o `CVR0015` maliban kung sabay mong ipapadala ang lahat ng file sa `files`.

## Mga error ng C# compiler

Galing sa pag-compile ng script gamit ang CCK WASM module ang mga diagnostic mula sa `roslyn`. Kaya pareho ang mga ito sa mga error na ipinapakita ng Unity habang nagbi-build ang CCK. Nasa ibaba ang mga error na madalas makita ng mga creator, kasama ang mga aktuwal na mensahe mula sa validator at ang sanhi ng bawat isa sa ChilloutVR.

| ID | Mensahe (pinaikli) | Sanhi sa ChilloutVR | Paano ayusin |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Nagdaragdag ang source generator ng CCK ng isa pang `partial` na bahagi sa bawat `WasmBehaviour` para sa serialization at pag-dispatch ng mga event. | Isulat ang `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | May typo o may miyembrong wala sa mga shim assembly. Kasama nitong lumalabas ang `CVR0013` at ang mungkahing miyembro. | Gamitin ang iminungkahing miyembro o tingnan ang [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Walang ganitong static na miyembro ang CVR API type. Kasama nitong lumalabas ang `CVR0012`, na naglilista ng mga available na method. | Pumili ng nakalistang method. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | May kulang na `using`, o sa isa pa sa mga script mo naka-declare ang type at hindi naisama ang file na iyon sa pag-compile. | Idagdag ang `using`. Sa validator, ipadala ang lahat ng script sa `files`. Sa Unity, tiyaking nasa isang `WasmBehaviour` sa hierarchy ang kabilang script o nakalista sa `includedScripts` ng `CCKWasmProjectDescriptor`. Kailangang nakalista roon ang mga helper class na hindi behaviour. |
| `CS0103` | The name 'Application' does not exist in the current context | May variable na hindi naka-declare o Unity type na wala sa shim. Tinatanggap ito ng compiler ng Unity editor, pero pumapalya ang pag-compile para sa WASM. Kung type na wala sa sandbox ang problema, kasama nitong lumalabas ang `CVR0003`. | I-declare ang variable o gumamit ng type na may binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Hindi tugma ang mga type. Madalas itong nangyayari kapag hinulaan lang ang return type ng isang CVR method. | Tingnan ang signature sa [Mga Host Function ng CVR](api/cvr-bindings.md) at tahasang i-convert ang value. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Hinahanap ang mga event ng Unity sa `WasmBehaviour` ayon sa pangalan ng method. | Alisin ang `override` at isulat ang `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Nagmana ang class sa `MonoBehaviour`, na walang constructor na walang parameter sa shim nito. Kasama nitong lumalabas ang `CVR0006`. Lumalabas din ito kung may type na may `[WasmSerialized]` at nangangailangan ng mga parameter ang tanging constructor nito, dahil tumatawag ang nabuong code ng `new T()`. | Gawing base class ang `WasmBehaviour`, o magdagdag ng public na constructor na walang parameter sa type na sine-serialize. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Private ang constructor na walang parameter sa type na may `[WasmSerialized]`. Kasama nitong lumalabas ang `WASM0001`. | Gawing public ang constructor. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Inilalabas ito ng source generator ng CCK kapag hindi ma-access ang constructor na walang parameter sa isang `WasmBehaviour` o type na may `[WasmSerialized]`. Gumagawa ang laro ng mga behaviour gamit ang `new T()`. | Alisin ang constructor o gawin itong public. Ilagay ang code para sa setup sa `Awake` o `Start`. |

Tuloy pa rin ang build kapag warning lang ang lumabas, gaya ng `CS0169` (may field na hindi ginagamit). `WASM0001` lang ang ID na dine-define ng CCK WASM module 0.0.86 para sa generator.

## Mga error sa pag-build sa Unity [#build-errors-in-unity]

Kapag nagbi-build o nag-a-upload ka ng content, kinokolekta ng CCK ang mga script, ini-install ang toolchain kung kailangan at pinapatakbo ang `dotnet publish`. Nasa [Build Pipeline](build-pipeline.md) ang mga hakbang at detalye ng nabuong project. Dito mo makikita kung paano basahin ang mga error kapag may pumalya.

Makikita sa progress bar kung nasaang hakbang na ang build. Isang beses lang nagda-download ang mga hakbang na "Installing .NET SDK", "Installing WASI SDK" at "Installing CCK Wasm Module", at sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na application data folder mo inilalagay ang mga file. Kapag "Compiling Wasm" at "Compiling Scripts" ang nakalagay, nagko-compile na ang mga script. Kapag "Importing Compiled Wasm Module" na ang nakalagay, tapos na ang pag-compile.

Binabasa ng `WasmBuildUtility` sa `Assembly-CSharp-Editor.dll` ang standard output at standard error ng compiler nang paisa-isang linya. Nila-log bilang warning ang linyang may `: warning `. Nila-log bilang error ang linyang may `: error ` anuman ang ID, kaya kasama rito ang `error CS`, `error NETSDK` at `error WASM0001` mula sa source generator. Pumapalya ang build kapag may linya ng error o kapag hindi 0 ang exit code ng `dotnet publish`. Magti-throw ito ng `WasmCompilationException` na may exit code at lahat ng linya ng output maliban sa mga warning. Pagkatapos ay lalabas ang dialog na "Script Compilation Failed" na may mensaheng "Check logs for more info." Makikita mo ang sanhi sa mga pulang linya at sa mismong text ng exception.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Hanapin ang ID sa mga table sa itaas, o i-paste ang script sa validator para makita ang parehong error at kung saang linya at column ito nanggaling.

Hindi lumalabas sa Console ang mga linya ng output na hindi warning o error maliban kung i-enable mo ang "Verbose Wasm Build" sa tab na Settings ng CCK control panel. Kasama pa rin ang mga ito sa text ng exception kapag pumalya ang build. Kung nag-compile pero wala pa rin ang `Assets/WasmModule.wasm` o hindi ito ma-import, hihinto ang build at magti-throw ng `FileNotFoundException` na nagbabanggit sa file.

Bago ang CCK 4.0.3-Preview.2-WASM, ang mga linyang may `error CS` at `error NETSDK` lang ang tinuturing na error ng CCK at binabalewala nito ang exit code. Kapag may `WASM0001`, tuloy pa rin ang build gamit ang anumang `Assets/WasmModule.wasm` na naroon na. Kaya kung lumang CCK ang ginamit sa pag-build ng content, posibleng lumang module ang kasama nito o wala itong module. Kung walang epekto sa laro ang binago mo sa script o lumabas sa log ang `No WasmModuleAsset found`, i-build ulit gamit ang kasalukuyang CCK.

Lumalabas ang problema sa pag-download bilang `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module`. Kasunod nito ang exception (karaniwang error sa network habang nagda-download) at ang parehong dialog. Tiyaking naaabot ng editor ang `dot.net`, `github.com` at `files.chilloutvr.net`, saka mag-build ulit. Sinusuri ng CCK ang exit code ng install script ng .NET at ng tawag sa `tar` na nag-e-extract ng WASI SDK. Kapag pumalya ang alinman, magti-throw ito ng exception na may command, exit code at output. Kung may sira pa ring folder pagkatapos ng install, burahin ang folder na `local-dotnet` sa loob ng `CVRBuildTools`, saka mag-build ulit. Gawin din ito sa `wasi-sdk` o `CCKWasmModule` kung iyon ang sira. Sa editor lang sa Windows at Linux nag-i-install ng toolchain ang CCK. Kung natigil ang unang build o lumabas ang `NETSDK1005`, tingnan ang [seksyon tungkol sa pag-build sa Pag-aayos ng Problema](troubleshooting.md#build-time).

Habang nagbi-build, nagla-log din ang CCK ng isang linyang may `[RewireUnityEvents]` para sa bawat persistent na tawag ng UnityEvent na naka-target sa isang script, gaya ng `Door.Open() -> TriggerScriptEvent`. Kung walang ginagawa ang isang button, hanapin dito ang target nito. Makikita ang dahilan sa linyang nagtatapos sa `-> no-op (disabled)` o sa warning na `Unhandled argument mode`. Tingnan ang [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) para sa detalye kung paano inililipat ang mga tawag.

Sa test mode ng CCK, tumatakbo ang module sa editor at lumalabas sa Unity Console ang output ng `Debug.Log` nito. Puwede ito sa mabilisang pagsubok, pero kumpirmahin din sa laro dahil iba roon ang pagtukoy sa may-ari at ang mga pagsusuri ng access, lalo na sa mga avatar script (tingnan ang paliwanag sa [Mga Pahintulot](permissions.md)).

## Pag-debug habang tumatakbo ang script sa laro

Kapag nasa laro na ang content, sa player log ng Unity napupunta ang lahat ng iniuulat ng host at ng script mo. Tingnan ang [Mga Log ng Laro](/logs/) para sa pangkalahatang gamit ng log. Dito mo makikita kung anong mga linya ang iniiwan ng mga WASM script.

### Saan makikita ang log [#where-the-log-is]

Sa kasalukuyang build ng laro, isinusulat ang `Player.log` sa path ng persistent data ng Unity. Para sa ChilloutVR, ito ang folder na `ChilloutVR\ChilloutVR` sa loob ng `AppData\LocalLow`. Sa mga error message ng laro, nakasulat ang path bilang `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux na may Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` sa loob ng Steam library kung saan naka-install ang laro |

Gumagawa ang Unity ng bagong `Player.log` sa bawat pagbukas ng laro at pinapalitan ang pangalan ng naunang log ng `Player-prev.log`. Kunin ang log bago ka mag-restart. Kung isang beses ka nang nag-restart, nasa `Player-prev.log` ang session na nagkaproblema. Mawawala iyon sa ikalawang restart.

### Pagbukas ng folder ng mga log

May button para rito sa main menu. Buksan ang Settings, piliin ang kategoryang Support at pindutin ang "Open Logs Folder". Sa Windows, magbubukas ang Explorer na napili na ang `Player.log`. Sa Proton, sariling Explorer ng Wine ang pinapatakbo ng button at baka hindi nito mabuksan ang file manager ng desktop mo. Mas madaling buksan nang diretso ang folder sa itaas.

### Ano ang hitsura ng log

May timestamp at pangalan ng method na nag-report sa mga linyang galing sa sariling logger ng laro, gaya ng `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Walang timestamp ang mga linyang mula sa class na `Debug` ng Unity at madalas may kasunod na ilang linya ng stack trace.

May binding sa bawat uri ng content ang `Debug.Log`, `Debug.LogWarning` at `Debug.LogError`. Ipinapasa ng mga ito ang text mo nang walang pagbabago sa `Debug.Log`, `LogWarning` at `LogError` ng Unity. Walang nakalagay sa linya kung aling script ang nagsulat nito, kaya simulan ang bawat mensahe sa tag na madali mong hanapin, gaya ng `[Door]`. Mas madaling mag-debug kung ila-log mo ang mga value na ginagamit ng script (context ng may-ari, mga ID ng manlalaro at resulta ng `WorldPermissions.CurrentPermissions`) kaysa simpleng "got here" lang ang ilagay mo.

Kapag nag-throw ng exception ang isang binding, nila-log ng host ang `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` kasama ang buong exception. Pagkatapos, ipinapasa ng host ang exception sa script mo, kung saan puwede mo itong i-catch. Malalaman mo sa pangalan ng import (halimbawa, `FileStorage_fn_FileExists_1`) kung aling API ang pumalya. Kung hindi ito na-catch ng script, karaniwang lumalabas agad ulit ang mensahe na may hex address sa unahan.

### Mga linyang hahanapin sa log [#log-lines-to-search-for]

| Hanapin | Ibig sabihin | Ang gagawin mo |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Sine-set up ang module ng world. | Kung may mga script ang world pero wala ang linyang ito, walang `WasmVMAnchor` ang world. I-build ulit. |
| `Registering wasm for` | Sine-set up ang prop o avatar na may module. | Kung wala ang linyang ito, na-upload nang walang module ang prop o avatar. |
| `No WasmModuleAsset found on` | May `WasmVMAnchor` ang content pero walang module. Walang script na tatakbo rito. | I-build ulit gamit ang kasalukuyang CCK at ayusin ang lahat ng error na ilalabas nito (tingnan sa itaas). |
| `World processing was done late, WASM will not be available for this world.` | Nilaktawan ng host ang pag-set up ng WASM para sa buong world. | Walang problema sa script na nagdulot nito. Pumasok ulit sa world. |
| `requires Self scope, the target object is ExternalContent` | Nag-throw ng `WasmAccessDeniedException` dahil sumulat ang script sa object na nasa labas ng sarili nitong root ng content. | Baguhin lang ang mga object sa ilalim ng sarili mong root. Tingnan ang [Mga Pahintulot](permissions.md). |
| `requires Self owner context, this script runs as Other` | Sa client lang ng may-ari gumagana ang tawag, gaya ng client ng nag-spawn ng prop. | Suriin muna ang `WasmUtils.GetOwnerContext()` o magpadala ng mensahe sa network sa may-ari. |
| `this script runs as None` | Dumaan sa pagsusuri ng access ang avatar script. Pumapalya ang lahat ng ganitong pagsusuri sa kasalukuyang build ng laro. | Gumamit lang ng mga tawag na walang pagsusuri ng access sa avatar, o ilipat ang logic sa prop o world. |
| `File Storage API is currently not permitted.` | Tumawag ang world sa `FileStorage` bago ito pinayagan ng user. | Humingi ng pahintulot gamit ang `WorldPermissions.Request` at hintayin ang `OnWorldPermissionsChanged`. Tingnan ang [Mga Pahintulot ng World](world-permissions.md). |
| `only https protocol is allowed in http api` | May address na hindi HTTPS sa kahilingan ng world para sa pahintulot. | Gumamit lang ng mga address na nagsisimula sa `https://`. |
| `WasmVM threw a trap exception:` | Nagkaroon ng trap habang gumagawa o naglo-load ng behaviour. Minamarkahang nag-crash ang VM at wala na itong matatanggap na mga event. | Basahin ang mensahe. Panatilihing maikli ang `Awake`, `Start` at mga field initializer, at i-catch ang mga exception doon. |
| `TrapException` | Nagkaroon ng trap habang pinoproseso ang event. Lumampas sa [compute budget](limits.md#compute-budget) ang tawag, may exception na hindi nahawakan ng guest, o may invalid na memory access. Tuloy pa rin ang VM, kaya nauulit ang error. | Hatiin sa ilang frame ang mabigat na trabaho at i-catch ang mga inaasahang exception. |
| `WasmInvalidHandleException` na may `is stale` | Gumamit ang script ng object na na-destroy na. | Suriin ang `obj.IsDestroyed()` bago gamitin ang naka-save na reference. |
| `InvalidOperationException` na may `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` o `Global shader properties must use an id` | Tinanggihan ng guard ang mga argument. | Gumamit ng mga argument na pasok sa mga limitasyon ng [mga guard](limits.md#guards). |
| `NotImplementedException` | May binding pero hindi pa ito gumagana sa build na ito dahil wala pa ang implementation. | Gumamit ng ibang paraan. Tingnan ang [Mga Host Function ng CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Tinawag ng script ang `WasmUtils.CrashVM()`. | Inaasahan ito kung sinadya mo. |
| `No WasmBehaviour Exists With Id:` | Humingi ang content ng behaviour na wala sa module, karaniwan dahil mas luma ang module kaysa sa scene. | I-build ulit para magtugma ang module at ang content. |
| `Destroying the wrapper.` | Pumalya ang paggawa ng instance ng object na may mga script at inalis ito ng host. | Basahin ang kasunod na exception. |
| `Failed to stub unresolved import` | Nag-i-import ang module ng function na hindi naibigay ng host. | I-build ulit gamit ang kasalukuyang CCK. |
| `Failed to load cached Wasm module` o `Failed to cache Wasm module for asset` | Cache lang ng module ang pumalya. Kino-compile ang module mula sa bundle. | Ayos lang ito kung ito lang ang lumabas. |
| `[Outbound] Dropped` | Nag-throw ng exception habang nagpapadala ng isang batch ng mga mensahe sa network, kaya nawala ang mga mensahe. | Bawasan ang ipinapadala mo at tingnan ang [Networking](networking.md). |

May mga problemang walang bakas sa log. Walang ginagawa ang tawag na para lang sa world kapag nasa prop o avatar. Dini-drop nang walang log ang mga mensahe sa network na lampas sa 8113 byte o hindi na kasya sa 256 KB na queue. Hindi rin matatawag ang target ng UnityEvent na walang `[ExternallyVisible]`. Sa mga ganitong kaso, sa validator at sa sarili mong mga linyang may tag sa `Debug.Log` ka lang makakahanap ng palatandaan.

## Para sa mga AI assistant

Kung AI assistant ka na gumagawa ng mga ChilloutVR script para sa isang tao, sundin lagi ang mga hakbang na ito.

1. Itanong o alamin kung para saang uri ng content ang script, kung world, prop o avatar. Dito nakadepende kung aling mga API ang gagana.
2. Isulat ang script gamit lang ang mga nakadokumentong API. Suriin ang bawat miyembro ng CVR at Unity sa explorer ng [Saklaw ng mga Binding](api/bindings-surface.mdx), sa [Mga Host Function ng CVR](api/cvr-bindings.md) o sa validator. Huwag mag-imbento ng API, overload o helper.
3. Kung naaabot mo ang cvr.wiki, suriin ang script. Tawagin ang tool na `validate_script` sa MCP server sa `https://cvr.wiki/api/mcp`, o gamitin ang `POST https://cvr.wiki/api/validate` na may `User-Agent` na tumutukoy sa client mo. Itakda ang `target` sa uri ng content. Ipadala nang sabay sa `files` ang mga script na tumutukoy sa isa't isa. Ayusin ang lahat ng diagnostic na may antas na Error at suriin ulit hanggang maging true ang `success`. Kung ang value ng `compiler` ay `unavailable`, sabihin na hindi nasuri kung nagko-compile ang C#.
4. Kung hindi mo maabot ang cvr.wiki, huwag subukan nang paulit-ulit. Maraming AI sandbox ang may nakatakdang listahan ng mga site na puwedeng maabot, kaya pumapalya ang request bago pa ito makalabas sa environment mo. Ibigay ang script sa kausap mo at ipakiusap na i-paste niya ito sa [Validator ng Script](validator.mdx) at ipadala sa iyo ang anumang error na lalabas. Sa claude.ai, puwede rin niyang idagdag ang `cvr.wiki` sa mga pinapayagang domain sa settings niya, o idagdag ang `https://cvr.wiki/api/mcp` bilang custom connector.
5. Basahin din ang mga warning. Ibig sabihin ng `CVR0101`, `CVR0102` at `CVR0103` ay nagko-compile ang script pero walang ginagawa o pumapalya sa isang uri ng content. Tinutukoy naman ng `CVR0018` at `CVR0021` kung saan kulang ang `[ExternallyVisible]`.
6. Gamit ang `summary`, sabihin sa kausap mo kung saang mga uri ng content gagana ang script at kung ano ang kailangan nitong i-set up sa Inspector (mga koneksiyon ng UnityEvent, `includedScripts`, mga pahintulot ng world).

Kapag sinabi ng kausap mo na nagko-compile ang script pero hindi gumagana sa laro, hingin ang log para matukoy ang sanhi.

1. Itanong kung anong uri ng content ang kinalalagyan ng script (world, prop o avatar), kung siya ang may-ari (siya ang nag-spawn ng prop o nag-upload ng world), kung ano ang inasahan niya at kung ano ang nangyari.
2. Ibigay ang mga hakbang sa pagkuha ng log gamit ang mensahe sa ibaba.
3. Hanapin sa log ang mga linyang nasa [table sa itaas](#log-lines-to-search-for), ang mga tag ng sarili mong mensahe sa `Debug.Log` at ang mga pangalan ng mga class at method mo.
4. Kung walang makita sa log, magdagdag ng mga linyang `Debug.Log` na may tag bago at pagkatapos ng bahaging pumapalya, i-validate ulit ang script at humingi ng bagong log.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Hindi nakikita ng validator ang scene, ang mga koneksiyon sa Inspector o ang ibang manlalaro. Kaya huwag sabihing gumagana ang script dahil lang nagko-compile ito. Irekomenda lang ang mga API na nakita mo sa explorer ng Saklaw ng mga Binding o sa validator. Kapag sasagot ka sa kausap mo, sipiin lang ang mga linyang may kinalaman sa problema.

## Mga kaugnay na page

Nasa [Validator ng Script](validator.mdx) ang editor at ang reperensiya ng API nito. Nakaayos ayon sa sintomas ang mga karaniwang problema sa [Pag-aayos ng Problema](troubleshooting.md). Ipinaliliwanag sa [Build Pipeline](build-pipeline.md) kung paano nagaganap ang build. Nasa [Mga Limitasyon](limits.md), [Mga Pahintulot](permissions.md), [Lifecycle sa Runtime](runtime-lifecycle.md) at [Networking](networking.md) ang mga patakaran sa runtime na nagpapaliwanag sa mga linya ng log. Nasa [Paggawa ng Script sa Tulong ng AI](ai-assisted-authoring.md) naman ang gabay para sa mga AI tool.
