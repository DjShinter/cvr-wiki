---
title: Mga error sa pag-compile at pag-debug
description: Pagtukoy sa sanhi ng mga error sa ChilloutVR WASM script gamit ang mga ID ng validator, mga error sa pag-build sa Unity at mga mensahe sa log ng laro.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "6f0f56cc9bef"
---

Sa tatlong yugto maaaring mabigo ang isang WASM script. Iniuulat ng validator ng cvr.wiki ang mga ID mula sa C# compiler (`CS` at `WASM`) at mula sa ChilloutVR (`CVR`), ipinapakita ng Unity Console kung saan nabigo ang CCK sa pag-build ng module, at itinatala sa `Player.log` ng laro ang nangyayari sa runtime. Ayusin muna ang lahat ng error sa validator bago tingnan sa Unity Console ang mga error sa build. Kung nako-compile ang script pero hindi gumagana, kunin ang `Player.log` bago i-restart ang laro.

## Mga yugto ng pagsusuri [#where-errors-come-from]

Mula sa pag-validate ng script hanggang sa pagpapatakbo nito sa laro, sa magkakaibang lugar lumalabas ang resulta ng tatlong pagsusuri.

| Yugto | Lokasyon ng ulat | Mga ID o palatandaan | Mga problemang natutukoy |
| --- | --- | --- | --- |
| 1. Validator | [Validator ng Script](validator.mdx), `POST https://cvr.wiki/api/validate` o ang MCP tool na `validate_script` | `CS####` at `WASM####` (source na `roslyn`), pati `CVR####` (source na `cvr`) | Mga C# error mula sa aktuwal na pag-compile gamit ang CCK WASM module 0.0.86 at ang source generator nito. Sinusuri rin ang mga patakaran ng ChilloutVR para sa mga API na walang binding, mga tawag na para lamang sa world pero nasa prop o avatar, mga component na inaalis sa content, at mga deklarasyong kulang ng `partial` o `[ExternallyVisible]`. |
| 2. Pag-build gamit ang CCK sa Unity | Unity Console, na sinusundan ng dialog na "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Ang parehong mga error ng compiler, sa lahat ng script na kinokolekta para sa build, pati mga problema sa pag-download at pag-install ng toolchain. |
| 3. Runtime ng laro | `Player.log` sa data folder ng laro | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` at iba pa | Mga pagsusuri ng access, paglampas sa compute budget, mga guard, nawawalang module, mga pahintulot sa world at mga problema sa network. Nakatala rin dito ang output ng `Debug.Log` mula sa script. |

Suriin ang mga yugto ayon sa pagkakasunod na ito. Kapag bumagsak sa validator ang script, mabibigo rin ang pag-build nito sa CCK. Gayunman, maaaring walang epekto sa runtime kahit matagumpay ang build. Kung walang problema sa unang dalawang yugto, sa log na lamang ng laro makakahanap ng detalye.

## Mga pagsusuri ng ChilloutVR (mga CVR ID) [#chilloutvr-checks-cvr-ids]

May `source: "cvr"` ang mga ID na ito sa resulta ng validator, at pareho ang kahulugan ng bawat ID sa lahat ng mode. Sa auto mode, ang unang antas sa listahan ang ginagamit sa bawat pagsusuri. Kapag tinukoy ang uri ng content (`world`, `prop` o `avatar`), tumataas sa ikalawang antas ang mga diagnostic na nakabatay sa uri ng content (`CVR0101` hanggang `CVR0104`).

| ID | Antas | Kahulugan | Solusyon |
| --- | --- | --- | --- |
| `CVR0001` | Error | May `{`, `(` o `[` na walang katapat, o may string, interpolated string, char literal o block comment na hindi naisara. | Isara ang bracket o literal na tinutukoy ng mensahe. Madalas na nawawala rin ang mga kasunod na error kapag naayos na ito. |
| `CVR0002` | Error | May `using` para sa namespace na hindi available sa sandbox, gaya ng `System.IO`, `System.Net` o `System.Runtime.InteropServices`. | Alisin ang `using` pati ang code na nangangailangan nito. Nasa [Mga API na Hindi Available](api/not-exposed.md) ang mga alternatibo. |
| `CVR0003` | Error | Gumagamit ang script ng type na wala sa sandbox, gaya ng `UnityEngine.Application` o `System.IO.File`. | Pumili ng katumbas na type na may binding, gaya ng `FileStorage` bilang kapalit ng `File` sa isang world. |
| `CVR0004` | Error | May `[DllImport]` sa script kahit hindi makapag-load ang module ng mga native library. | Alisin ang attribute dahil walang suporta para sa native interop. |
| `CVR0005` | Warning | May reflection sa script, gaya ng `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` o `dynamic`. Nakatakda ang `IlcDisableReflection` sa default na build. | Gumamit ng `switch` o delegate table bilang kapalit, o i-enable ang `enableReflection` sa `CCKWasmProjectDescriptor` kung katanggap-tanggap na lumaki ang module. |
| `CVR0006` | Error | May class na nagmamana sa `MonoBehaviour`. | Gamitin ang `WasmScripting.WasmBehaviour` bilang base class. |
| `CVR0007` | Warning | Walang class sa file na nagmamana sa `WasmBehaviour`, kaya walang makitang patatakbuhin ang scanner ng build. | Katanggap-tanggap ito para sa helper file. Sa ibang file, gawing subclass ng `WasmBehaviour` ang class ng script. |
| `CVR0008` | Warning | May class na `WasmBehaviour` o type na may `[WasmSerialized]` na hindi `partial`. | Gamitin ang deklarasyong `public partial class`. Kung `WasmBehaviour` ang class, mabibigo rin ang pag-compile at lalabas ang `CS0260`. |
| `CVR0009` | Warning | May event ng Unity na hindi kailanman dini-dispatch ng WASM, gaya ng `OnGUI` o `OnApplicationQuit`. May stub itong walang ginagawa sa `WasmBehaviour`. | Ilipat ang logic sa event na dini-dispatch. Nasa [Mga Event](events.md) ang mga magagamit na event. |
| `CVR0010` | Info | Listahan ng mga event ng Unity na may katumbas na method sa script. | Suriin kung kumpleto ang mga inaasahang event. Kapag mali ang baybay ng pangalan, hindi ito lalabas sa listahan. Wala nang kailangang ayusin sa diagnostic mismo. |
| `CVR0011` | Info | Listahan ng mga event sa laro na sinusuportahan ng script. | Gaya ng sa `CVR0010`. |
| `CVR0012` | Error | Tumatawag ang script sa member ng isang type ng CVR API na wala sa mga stub ng CCK. Nakalista rin ang mga method na mayroon sa CCK, kasama ang pinakamalapit na tugma. | Pumili ng method sa listahan at huwag gumamit ng helper na wala sa API. |
| `CVR0013` | Warning | Gumagamit ang script ng member ng Unity type na may binding, pero hindi inilalantad ng binder ng laro ang member na iyon. Ipinapakita rin ang pinakamalapit na tugma. | Itama ang baybay o pumili ng member na may binding sa [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| `CVR0014` | Warning | May lokal na variable na ang type ay walang binding, wala sa CCK at hindi nakadeklara sa script. | Idagdag ang nawawalang `using` o suriin ang type kasama ng lahat ng script (tingnan ang `CS0246` sa ibaba). |
| `CVR0015` | Warning | Pareho ang problema, pero type ng field ang tinutukoy. | Gaya ng sa `CVR0014`. |
| `CVR0016` | Info | May private na field na walang `[WasmSerialized]`, kaya hindi napapanatili ang value nito sa serialization. | Idagdag ang `[WasmSerialized]` kung kailangang mapanatili ang value. Kung hindi ito kailangan, puwedeng balewalain ang diagnostic. Tingnan ang [Serialization](serialization.md). |
| `CVR0017` | Warning | May type ng UI na walang sariling binder, gaya ng `UnityEngine.UI.Button` o `TMP_InputField`. | Ikonekta ang UI sa script gamit ang mga persistent na UnityEvent sa Inspector, at huwag direktang tawagin mula sa script ang mga method ng UI. |
| `CVR0018` | Info | May public na `void` method na hindi static, hindi event, at may isa o walang argument. Kailangan nito ng `[ExternallyVisible]` kung tinatawag ito ng UnityEvent. | Lagyan ng `[ExternallyVisible]` ang bawat method na tinatawag ng button, toggle o `CVRInteractable`. |
| `CVR0019` | Warning | May `[ExternallyVisible]` ang isang method na hindi public. | Ideklara ang method bilang `public`. |
| `CVR0020` | Warning | May `[ExternallyVisible]` ang isang method na may higit sa isang argument, samantalang isa o walang argument lamang ang ipinapasa ng persistent call. | Gumamit ng iisang argument na `int`, `float`, `string`, `bool` o `Object`. |
| `CVR0021` | Warning | Hindi mahanap ayon sa pangalan ang method na tinutukoy sa `TriggerScriptEvent("Name")` o `SendCustomEvent("Name")` dahil wala itong `[ExternallyVisible]`. | Ilagay ang `[ExternallyVisible]` sa method. |
| `CVR0101` | Warning, Error | May tawag sa API na para lamang sa world mula sa prop o avatar. Naglo-load ang API, pero walang epekto ang tawag at mga default na value ang ibinabalik nito. | Ilagay ang tawag sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` o ilipat ang logic sa world. |
| `CVR0102` | Warning, Error | Inaalis ang ganitong type ng component sa uri ng content na ito, kaya walang makikitang ganoong component ang `GetComponent`. | Pumili ng component na pinapayagan sa ganitong uri ng content ayon sa allowlist. |
| `CVR0103` | Info, Error | Naglalabas ng exception ang API kapag tinawag mula sa ganitong uri ng content. Sa kasalukuyang build ng laro, nangyayari ito sa bawat member na may pagsusuri ng access kapag tinatawag mula sa avatar script. | Iwasan ang tawag sa ganitong uri ng content. Tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md). |
| `CVR0104` | Info, Warning | Sa lokal na kopya lamang ng sariling avatar ng manlalaro pinananatili ang component. | Asahang wala ang component sa mga kopyang nakikita ng ibang manlalaro. |
| `CVR0105` | Info, Warning | Iilang overload lamang ng member ang may binding para sa prop at avatar. Walang member na ganito ang pagkakahati ng binding sa kasalukuyang build ng laro, kaya hindi inaasahang lilitaw ang diagnostic na ito. | Gamitin ang overload na tinukoy sa pahina ng type o ilipat ang tawag sa script ng world. |

Nagiging false ang `success` sa response sa sandaling may diagnostic mula sa alinmang source na may antas na Error. Paisa-isang binabasa ng mga pagsusuri ng CVR ang mga file, kaya maaaring lumabas ang `CVR0014` o `CVR0015` para sa type na nakadeklara sa ibang script kung hindi sabay-sabay na ipinadala ang lahat ng file sa `files`.

## Mga error ng C# compiler [#c-compiler-errors]

Lumalabas ang mga diagnostic na `roslyn` sa pag-compile ng script gamit ang CCK WASM module. Ang mga ito rin ang mga error na ipinapakita ng Unity sa CCK build. Nasa ibaba ang mga error na pinakamadalas maranasan ng mga creator, kasama ang aktuwal na mensahe ng validator at ang sanhi ng bawat isa sa ChilloutVR.

| ID | Mensahe (pinaikli) | Sanhi sa ChilloutVR | Solusyon |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Gumagawa ang source generator ng CCK ng ikalawang `partial` na bahagi ng bawat `WasmBehaviour` para sa serialization at pag-dispatch ng mga event. | Gamitin ang `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | May typo o may member na wala sa mga shim assembly. Lumalabas din ang `CVR0013` kasama ang mungkahing member. | Gamitin ang iminungkahing member o tingnan ang [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Walang ganitong static na member ang type ng CVR API. Kasama ng error na ito ang `CVR0012`, na naglilista ng mga method na mayroon sa API. | Pumili ng method mula sa listahan. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | May nawawalang `using`, o nasa ibang script ang deklarasyon ng type at hindi naisama ang script na iyon sa pag-compile. | Idagdag ang `using`. Sa validator, ipadala ang lahat ng script sa `files`. Sa Unity, tiyaking nasa isang `WasmBehaviour` sa hierarchy ang kabilang script o nakalista ito sa `includedScripts` ng `CCKWasmProjectDescriptor`. Kailangang nakalista roon ang mga helper class na hindi behaviour. |
| `CS0103` | The name 'Application' does not exist in the current context | Walang deklarasyon ang variable, o wala sa shim ang type ng Unity. Tinatanggap ito kapag nagko-compile sa Unity Editor, pero nabibigo ang pag-compile para sa WASM. Kung type na wala sa sandbox ang sanhi, lumalabas din ang `CVR0003`. | Ideklara ang variable o palitan ang type ng isa na may binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Hindi tugma ang mga type, kadalasan dahil hinulaan ang return type ng isang method ng CVR. | Suriin ang signature sa [Mga Host Function ng CVR](api/cvr-bindings.md) at tahasang i-convert ang value. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Pangalan ng method sa `WasmBehaviour` ang batayan sa paghahanap ng mga event ng Unity, kaya hindi kailangang mag-override. | Alisin ang `override` at gamitin ang `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Nagmamana ang class sa `MonoBehaviour`, na walang constructor na walang parameter sa shim nito, kaya lumalabas din ang `CVR0006`. Lumalabas din ang error para sa type na may `[WasmSerialized]` kung may parameter ang tanging constructor nito, dahil tumatawag ang nabuong code sa `new T()`. | Gawing base class ang `WasmBehaviour` o magdagdag sa type na sine-serialize ng public na constructor na walang parameter. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Private ang constructor na walang parameter ng type na may `[WasmSerialized]`, kaya lumalabas din ang `WASM0001`. | Ideklara bilang public ang constructor. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Iniuulat ito ng source generator ng CCK kapag hindi ma-access ang constructor na walang parameter ng isang `WasmBehaviour` o type na may `[WasmSerialized]`. Gumagawa ang laro ng mga instance ng behaviour sa pamamagitan ng `new T()`. | Alisin ang constructor o gawin itong public. Ilagay sa `Awake` o `Start` ang code para sa setup sa halip na sa constructor. |

Hindi humihinto ang build dahil lamang sa warning gaya ng `CS0169` (may field na hindi ginagamit). Sa CCK WASM module 0.0.86, `WASM0001` lamang ang ID na dinefine ng source generator.

## Mga error sa pag-build sa Unity [#build-errors-in-unity]

Sa pag-build o pag-upload ng content, kinokolekta ng CCK ang mga script, ini-install ang toolchain kung kailangan, saka pinapatakbo ang `dotnet publish`. Inilalarawan sa [Build pipeline ng WASM](build-pipeline.md) ang mga hakbang at ang nabuong project. Nakatuon ang seksiyong ito sa mga mensaheng lumalabas kapag nabigo ang build.

Makikita sa progress bar kung aling hakbang ang isinasagawa. Minsanan lamang ang mga download na "Installing .NET SDK", "Installing WASI SDK" at "Installing CCK Wasm Module", at sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data inilalagay ang mga ito. Habang nagko-compile, nakasaad ang "Compiling Wasm" at "Compiling Scripts". Kapag "Importing Compiled Wasm Module" na ang nakasaad, tapos na ang pag-compile.

Binabasa ng `WasmBuildUtility` sa `Assembly-CSharp-Editor.dll` ang bawat linya ng standard output at standard error ng compiler. Itinatala bilang warning ang linyang may `: warning ` at bilang error ang may `: error `, anuman ang ID nito. Kaya binibilang na error ang `error CS` at `error NETSDK`, pati ang `error WASM0001` mula sa source generator. Nabibigo ang build kapag may linyang may error o kapag lumabas ang `dotnet publish` na may exit code na iba sa 0. Pagkatapos ay naglalabas ito ng `WasmCompilationException` na may exit code at lahat ng linya ng output maliban sa mga warning, saka ipinapakita ang dialog na "Script Compilation Failed" na may mensaheng "Check logs for more info." Nasa mga pulang linya at sa teksto ng exception ang sanhi, na hindi nakasaad sa dialog.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Hanapin ang ID sa mga talahanayan sa itaas o i-paste ang script sa validator para makita ang parehong error kasama ang linya at kolum nito.

Hindi ipinapakita sa Unity Console ang mga linya ng output na hindi warning o error maliban kung naka-enable ang "Verbose Wasm Build" sa tab na Settings ng CCK control panel. Kasama pa rin ang mga linyang iyon sa teksto ng exception kapag nabigo ang build. Kung matagumpay ang pag-compile pero nawawala pa rin ang `Assets/WasmModule.wasm` o hindi ito ma-import, humihinto ang build at naglalabas ng `FileNotFoundException` na tumutukoy sa file.

Bago ang CCK 4.0.3-Preview.2-WASM, mga linyang may `error CS` o `error NETSDK` lamang ang itinuturing na error ng CCK at binabalewala nito ang exit code. Kaya kahit may `WASM0001`, nagpapatuloy ang build gamit ang anumang `Assets/WasmModule.wasm` na naroon na. Posibleng luma ang module o wala itong module kapag lumang CCK ang ginamit sa pag-build ng content. Kung walang epekto sa laro ang pagbabago sa script o lumabas sa log ang `No WasmModuleAsset found`, mag-build ulit gamit ang kasalukuyang CCK.

Kapag may problema sa pag-download, makikita ang `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module`, kasunod ang exception (karaniwang error sa network habang nagda-download) at ang parehong dialog. Tiyaking naaabot ng editor ang `dot.net`, `github.com` at `files.chilloutvr.net` bago mag-build ulit. Sinusuri ng CCK ang exit code ng script na nag-i-install ng .NET at ng tawag sa `tar` na nag-e-extract ng WASI SDK. Kung mabigo ang alinman, kasama sa exception ang command, exit code at output nito. Kung may naiwang sirang folder mula sa pag-install, burahin ang folder na `local-dotnet` sa loob ng `CVRBuildTools` at mag-build ulit. Gawin din ito sa `wasi-sdk` o `CCKWasmModule` kung iyon ang sirang folder. Ini-install lamang ng CCK ang toolchain kapag nasa Windows o Linux ang Unity Editor. Kung natitigil ang unang build o lumalabas ang `NETSDK1005`, tingnan ang [mga problema sa pag-build sa Pag-aayos ng problema](troubleshooting.md#build-time).

Sa build, nagtatala rin ang CCK ng tig-isang linyang `[RewireUnityEvents]` para sa bawat persistent call ng UnityEvent na nakaturo sa script, gaya ng `Door.Open() -> TriggerScriptEvent`. Kung walang epekto ang pagpindot sa button, hanapin dito ang target nito. Malalaman ang dahilan sa linyang nagtatapos sa `-> no-op (disabled)` o sa warning na `Unhandled argument mode`. Nasa [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md) ang detalye ng prosesong ito.

Sa test mode ng CCK, sa loob ng editor tumatakbo ang module at sa Unity Console lumalabas ang output ng `Debug.Log`. Sapat ito para sa mabilisang pagsusuri, pero kumpirmahin din sa laro dahil magkaiba ang paghawak sa ownership at ang pagsusuri ng access doon, lalo na para sa mga avatar script. Ipinaliliwanag ang pagkakaibang ito sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md).

## Pag-debug sa runtime ng laro [#runtime-debugging-in-the-game]

Kapag nasa laro na ang content, sa log ng laro na isinusulat ng Unity napupunta ang lahat ng ulat ng host at ng script. Nasa [Mga log ng laro](/logs/) ang pangkalahatang gabay sa log. Nakatuon ang seksiyong ito sa mga linyang nagmumula sa mga WASM script.

### Lokasyon ng log [#where-the-log-is]

Isinusulat ng kasalukuyang build ng laro ang `Player.log` sa persistent data path ng Unity. Sa ChilloutVR, ito ang folder na `ChilloutVR\ChilloutVR` sa loob ng `AppData\LocalLow`. `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log` ang path na tinutukoy sa mga error message ng laro.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux gamit ang Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` sa Steam library na kinalalagyan ng laro |

Gumagawa ang Unity ng bagong `Player.log` sa tuwing binubuksan ang laro at pinapalitan ng `Player-prev.log` ang pangalan ng naunang log, kaya kunin ang log bago mag-restart. Kung isang beses nang na-restart ang laro, nasa `Player-prev.log` pa ang session na may problema. Mawawala ang log na iyon sa ikalawang pag-restart.

### Pagbubukas ng folder ng mga log [#opening-the-logs-folder]

Nasa main menu ang button para buksan ang folder. Buksan ang Settings, piliin ang kategoryang Support at pindutin ang "Open Logs Folder". Sa Windows, bubukas ang Explorer na napili na ang `Player.log`. Sa Proton, sariling Explorer ng Wine ang binubuksan ng button at maaaring hindi nito mabuksan ang file manager ng desktop, kaya mas madaling puntahan nang direkta ang folder sa itaas.

### Anyo ng mga linya sa log [#what-the-log-looks-like]

May timestamp at pangalan ng method na nag-ulat sa mga linyang mula sa sariling logger ng laro, gaya ng `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Walang timestamp ang mga linyang mula sa class na `Debug` ng Unity at madalas na may kasunod na ilang linya ng stack trace.

May binding ang `Debug.Log`, `Debug.LogWarning` at `Debug.LogError` sa lahat ng uri ng content, at ipinapasa ang mismong teksto ng script sa `Debug.Log`, `LogWarning` at `LogError` ng Unity. Dahil walang nakasaad sa linya kung aling script ang nagsulat nito, simulan ang bawat mensahe sa tag na madaling hanapin, gaya ng `[Door]`. Itala rin ang mismong mga value na ginagamit ng script, gaya ng context ng may-ari, mga ID ng manlalaro at resulta ng `WorldPermissions.CurrentPermissions`, sa halip na simpleng "umabot dito".

Kapag naglabas ng exception ang binding, itinatala ng host ang `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` kasama ang buong exception. Pagkatapos ay ipinapasa ito sa script, kung saan puwedeng i-catch ang exception. Makikita sa pangalan ng import (halimbawa, `FileStorage_fn_FileExists_1`) kung aling API ang nabigo. Kung hindi ito na-catch ng script, karaniwang inuulit agad ang mensahe na may hex address sa unahan.

### Mga linyang hahanapin sa log [#log-lines-to-search-for]

| Hahanapin | Kahulugan | Solusyon |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Isinasagawa ang pag-set up ng module ng world. | Kung wala ang linya kahit may mga script ang world, walang `WasmVMAnchor` ang world. Mag-build ulit. |
| `Registering wasm for` | Isinasagawa ang pag-set up ng prop o avatar na may module. | Kung hindi lumalabas ang linya, walang kasamang module noong i-upload ang prop o avatar. |
| `No WasmModuleAsset found on` | May `WasmVMAnchor` ang content pero walang module, kaya walang tatakbong script dito. | Mag-build ulit gamit ang kasalukuyang CCK at ayusin ang bawat error na iuulat nito (tingnan ang mga seksiyon sa itaas). |
| `World processing was done late, WASM will not be available for this world.` | Hindi itinuloy ng host ang pag-set up ng WASM sa buong world. | Muling sumali sa world. Nangyayari ito nang hiwalay sa script. |
| `requires Self scope, the target object is ExternalContent` | Lumabas ang `WasmAccessDeniedException` dahil may isinulat ang script sa isang object na nasa labas ng sarili nitong root ng content. | Baguhin lamang ang mga object na nasa ilalim ng root ng content ng script. Tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md). |
| `requires Self owner context, this script runs as Other` | Gumagana lamang ang tawag sa client ng may-ari, gaya ng client ng manlalarong nag-spawn ng prop. | Suriin muna ang `WasmUtils.GetOwnerContext()` o magpadala sa may-ari ng mensahe sa network. |
| `this script runs as None` | Dumaan sa pagsusuri ng access ang avatar script. Nabibigo ang lahat ng ganitong pagsusuri sa kasalukuyang build ng laro. | Limitahan ang logic ng avatar sa mga tawag na walang pagsusuri ng access o ilipat ang logic sa isang prop o world. |
| `File Storage API is currently not permitted.` | Tumawag ang world sa `FileStorage` bago ibinigay ng user ang pahintulot. | Humingi ng pahintulot gamit ang `WorldPermissions.Request` at maghintay hanggang matawag ang `OnWorldPermissionsChanged`. Tingnan ang [Mga pahintulot sa world](world-permissions.md). |
| `only https protocol is allowed in http api` | May address na hindi HTTPS sa kahilingan ng world para sa pahintulot. | Gumamit lamang ng mga address na may `https://`. |
| `WasmVM threw a trap exception:` | Nagkaroon ng trap habang gumagawa o naglo-load ng behaviour. Minamarkahang nag-crash ang VM kaya wala na itong matatanggap na event. | Suriin ang mensahe. Panatilihing maikli ang code sa `Awake`, `Start` at mga field initializer, at i-catch doon ang mga exception. |
| `TrapException` | Nagkaroon ng trap habang pinoproseso ang isang event dahil lumampas sa [compute budget](limits.md#compute-budget) ang tawag, may exception na hindi na-catch sa guest, o nagkaroon ng invalid na memory access. Patuloy na tumatakbo ang VM kaya nauulit ang trap. | Ipamahagi sa ilang frame ang mabibigat na gawain at i-catch ang mga inaasahang exception. |
| `WasmInvalidHandleException` na may `is stale` | Gumamit ang script ng object na na-destroy na. | Tawagin ang `obj.IsDestroyed()` para masuri ang naka-save na reference bago ito gamitin. |
| `InvalidOperationException` na may `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` o `Global shader properties must use an id` | May mga argument na tinanggihan ng guard. | Panatilihing pasok ang mga argument sa mga limitasyong itinakda ng [mga guard](limits.md#guards). |
| `NotImplementedException` | Nasa build ang binding pero wala itong implementation. | Humanap ng ibang paraan sa [Mga Host Function ng CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Tumawag ang script sa `WasmUtils.CrashVM()`. | Inaasahang lumabas ang mensahe kung sinadya ang tawag. |
| `No WasmBehaviour Exists With Id:` | Humiling ang content ng behaviour na wala sa module, karaniwan dahil mas luma ang module kaysa sa scene. | Mag-build ulit upang magtugma ang module at ang content. |
| `Destroying the wrapper.` | Nabigo ang paggawa ng instance ng object na may mga script kaya inalis ito ng host. | Suriin ang exception na kasunod ng mensahe. |
| `Failed to stub unresolved import` | Nag-import ang module ng function na hindi mapunan ng host. | Muling i-build ang content gamit ang kasalukuyang CCK. |
| `Failed to load cached Wasm module` o `Failed to cache Wasm module for asset` | Sa cache lamang ng module nagkaproblema, kaya kino-compile ang module mula sa bundle. | Walang masamang epekto kung ito lamang ang nangyari. |
| `[Outbound] Dropped` | Naglabas ng exception ang pagpapadala ng isang batch ng mga mensahe sa network, kaya nawala ang mga mensahe. | Bawasan ang mga mensaheng ipinapadala at tingnan ang [Networking](networking.md). |

May mga problemang walang naiiwang linya sa log. Walang epekto ang tawag na para lamang sa world kapag galing ito sa prop o avatar. Itinatapon din nang walang tala ang mensahe sa network kapag lumampas ito sa 8113 byte o lumampas sa kapasidad na 256 KB ng queue. Hindi rin kailanman tinatawag ang target ng UnityEvent na walang `[ExternallyVisible]`. Sa mga kasong ito, sa validator at sa mga linyang may tag mula sa `Debug.Log` ng script lamang makakakuha ng impormasyon.

## Mga tagubilin para sa mga AI assistant [#for-ai-assistants]

Sundin ang mga hakbang na ito sa tuwing sumusulat ang isang AI assistant ng ChilloutVR script para sa isang tao.

1. Itanong o tukuyin kung para sa world, prop o avatar ang script, dahil sa uri ng content nakadepende kung aling mga API ang gagana.
2. Isulat ang script gamit lamang ang mga nakadokumentong API. Suriin ang bawat member ng CVR at Unity sa tool sa paghahanap sa [Saklaw ng mga Binding](api/bindings-surface.mdx), sa [Mga Host Function ng CVR](api/cvr-bindings.md) o sa validator. Huwag magdagdag ng API, overload o helper na wala sa reperensiya.
3. Kung naaabot ang cvr.wiki, suriin ang script gamit ang tool na `validate_script` sa MCP server na `https://cvr.wiki/api/mcp` o sa pamamagitan ng `POST https://cvr.wiki/api/validate`. Sa POST request, tukuyin ang client sa `User-Agent` at itakda ang `target` sa uri ng content. Ipadala nang magkakasama sa `files` ang mga script na tumutukoy sa isa't isa. Ayusin ang lahat ng diagnostic na may antas na Error at ulitin ang pagsusuri hanggang maging true ang `success`. Kung ang value ng `compiler` ay `unavailable`, sabihin na hindi nasuri ang pag-compile ng C#.
4. Kung hindi naaabot ang cvr.wiki, huwag ulit-ulitin ang pagtatangka. Maraming AI sandbox ang nagpapahintulot lamang ng mga site na nasa nakatakdang listahan, kaya nabibigo ang request bago pa ito makalabas sa environment. Ibigay ang script sa taong humiling nito at ipakiusap na i-paste ang script sa [Validator ng Script](validator.mdx) at ipadala ang anumang error na lumabas. Sa claude.ai, maaari ding idagdag ng tao ang `cvr.wiki` sa mga pinapayagang domain sa mga setting o idagdag ang `https://cvr.wiki/api/mcp` bilang custom connector.
5. Basahin din ang mga warning. Ipinahihiwatig ng `CVR0101`, `CVR0102` at `CVR0103` na nako-compile ang script pero walang epekto o nabibigo ito sa ilang uri ng content. Tinutukoy naman ng `CVR0018` at `CVR0021` kung saan kailangan ang `[ExternallyVisible]`.
6. Batay sa `summary`, sabihin sa taong humiling ng script kung saang mga uri ng content ito gumagana at kung ano ang kailangang i-set up sa Inspector (mga koneksiyon ng UnityEvent, `includedScripts`, mga pahintulot sa world).

Kapag iniulat ng taong humiling ng script na nako-compile ito pero hindi gumagana sa laro, hingin ang log bago magbigay ng paliwanag sa sanhi.

1. Itanong kung nasa world, prop o avatar ang script, kung ang taong nag-ulat ang may-ari (siya ang nag-spawn ng prop o nag-upload ng world), at kung ano ang inaasahang mangyari at ang aktuwal na nangyari.
2. Ibigay ang mga hakbang para makuha ang log gamit ang mensahe sa ibaba.
3. Hanapin sa log ang mga linyang nasa [talahanayan sa itaas](#log-lines-to-search-for), ang mga tag ng mga mensaheng `Debug.Log` sa script at ang mga pangalan ng mga class at method sa script.
4. Kung walang makitang detalye sa log, maglagay ng mga linyang `Debug.Log` na may tag bago at pagkatapos ng bahaging nabibigo, i-validate ulit ang script at humingi ng panibagong log.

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

Dahil walang nakikitang scene, mga koneksiyon sa Inspector o ibang manlalaro ang validator, hindi sapat na batayan ang matagumpay na pag-compile para sabihing gumagana ang script. Irekomenda lamang ang mga API na nasa tool sa paghahanap sa Saklaw ng mga Binding o nasa validator. Sa pagsagot sa taong humiling ng script, sipiin lamang ang mga linyang may kinalaman sa problema sa halip na ipadala ang buong log.

## Mga kaugnay na pahina [#related]

Nasa [Validator ng Script](validator.mdx) ang editor at ang reperensiya ng API nito, at nakaayos ayon sa sintomas ang mga karaniwang problema sa [Pag-aayos ng problema](troubleshooting.md). Inilalarawan sa [Build pipeline ng WASM](build-pipeline.md) ang pag-build. Nasa [Mga limitasyon](limits.md), [Mga Pahintulot at Pagkontrol sa Access](permissions.md), [Lifecycle ng runtime](runtime-lifecycle.md) at [Networking](networking.md) ang mga patakaran sa runtime na kaugnay ng mga linya sa log. Nasa [Paggawa ng Script sa Tulong ng AI](ai-assisted-authoring.md) ang gabay para sa mga AI tool.
