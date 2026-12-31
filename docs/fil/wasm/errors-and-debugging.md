---
title: Mga error ng compiler at pag-debug
description: "Mga error sa WASM script sa ChilloutVR, mula sa mga ID ng validator hanggang sa bigong Unity build at mga linya ng log ng laro, at pagtukoy sa sanhi."
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Sa tatlong yugto maaaring magkaproblema ang WASM script. Iniuulat ng validator ng cvr.wiki ang mga ID ng C# compiler (`CS` at `WASM`) at mga ID ng ChilloutVR (`CVR`). Ipinapakita ng Unity Console ang problema habang bina-build ng CCK ang module, at itinatala sa `Player.log` ng laro ang mga nangyayari sa runtime. Ayusin muna ang lahat ng error sa validator, pagkatapos ay suriin sa Unity Console ang mga nabigong build. Kung nako-compile ang script pero hindi gumagana, kunin ang `Player.log` bago muling buksan ang laro.

## Mga pinagmumulan ng error [#where-errors-come-from]

Dumaraan ang isang script sa tatlong pagsusuri bago at habang tumatakbo ito sa laro. Magkakaiba ang lugar kung saan iniuulat ang mga problema sa bawat yugto.

| Yugto | Saan makikita | Mga ID o palatandaan | Mga problemang natutukoy |
| --- | --- | --- | --- |
| 1. Validator | [Validator ng Script](validator.mdx), `POST https://cvr.wiki/api/validate`, o ang MCP tool na `validate_script` | `CS####`, `WASM####` (source na `roslyn`) at `CVR####` (source na `cvr`) | Mga error sa aktuwal na pag-compile ng C# gamit ang CCK WASM module 0.0.86 at ang source generator nito, pati ang mga patakaran ng ChilloutVR: mga API na walang binding, mga tawag na para lamang sa world pero ginagamit sa prop o avatar, mga component na inaalis, at nawawalang `partial` o `[ExternallyVisible]`. |
| 2. CCK build sa Unity | Unity Console, kasunod ang dialog na "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Parehong mga error ng compiler sa lahat ng script na kinokolekta sa build, pati mga problema sa pag-download at pag-install ng toolchain. |
| 3. Runtime ng laro | `Player.log` sa folder ng data ng laro | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` at iba pa | Mga tawag na tinatanggihan ng laro, paglampas sa compute budget, mga guard, nawawalang module, mga pahintulot sa world, problema sa network at output ng `Debug.Log` ng script. |

Suriin ang mga ito ayon sa pagkakasunod-sunod. Kapag nag-ulat ang validator ng error na `CS` o `WASM`, mabibigo rin ang CCK build dahil pareho ang proseso ng pag-compile (maliban kung may script na kailangan ng ibang script pero hindi isinama, tingnan ang `CS0246` sa ibaba). Mas mahigpit ang mga pagsusuri ng `CVR` kaysa sa build. Nako-compile ang tawag na para lamang sa world kapag sinuri bilang prop, pero walang epekto ito. Naglalabas naman ng `CVR0003` para sa `System.IO.Path` kahit matagumpay ang build. Posibleng walang epekto sa runtime ang isang script na matagumpay na na-build, kaya sa log ng laro na lamang makapaghahanap ng sanhi kung walang problema sa unang dalawang yugto.

## Mga pagsusuri ng ChilloutVR (mga CVR ID) [#chilloutvr-checks-cvr-ids]

Iniuulat ng validator ang mga ID na ito na may `source: "cvr"`, at hindi nagbabago ang kahulugan ng bawat ID. Sa auto mode, ang unang nakalistang antas ang ginagamit sa bawat pagsusuri. Kapag pumili ng uri ng content (`world`, `prop` o `avatar`), itinataas sa ikalawang antas ang mga pagsusuri para sa uri ng content (`CVR0101` hanggang `CVR0104`).

| ID | Antas | Kahulugan | Solusyon |
| --- | --- | --- | --- |
| `CVR0001` | Error | Hindi magkatugma ang mga `{` `(` `[`, o walang pangwakas na pananda ang isang string, interpolated string, char literal o block comment. | Isara ang bracket o literal na tinutukoy ng mensahe. Madalas na nawawala rin ang mga kasunod na error. |
| `CVR0002` | Error | May `using` para sa namespace na wala sa sandbox, gaya ng `System.IO`, `System.Net` o `System.Runtime.InteropServices`. | Alisin ang `using` at ang code na nangangailangan nito. Tingnan ang [Mga API na Hindi Available](api/not-exposed.md) para sa mga alternatibo. |
| `CVR0003` | Error | Gumagamit ng type na wala sa sandbox, gaya ng `UnityEngine.Application` o `System.IO.File`. | Gumamit ng alternatibong may binding, gaya ng `FileStorage` sa isang world bilang pamalit sa `File`. |
| `CVR0004` | Error | May `[DllImport]`. Hindi makapag-load ang module ng native library. | Alisin ito. Walang native interop. |
| `CVR0005` | Warning | Gumagamit ng reflection: `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` o `dynamic`. Itinatakda ng default na build ang `IlcDisableReflection`. | Palitan ng `switch` o delegate table, o i-on ang `enableReflection` sa `CCKWasmProjectDescriptor` kung ayos lang na lumaki ang module. |
| `CVR0006` | Error | Nagmamana ang isang class sa `MonoBehaviour`. | Gawing base class ang `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Warning | Walang class sa file na nagmamana sa `WasmBehaviour`, kaya walang makitang script na patatakbuhin ang scanner sa build. | Ayos lang ito para sa helper file. Kung hindi, gawing `WasmBehaviour` ang class ng script. |
| `CVR0008` | Warning | Hindi `partial` ang isang class na `WasmBehaviour` o type na may `[WasmSerialized]`. | Ideklara bilang `public partial class`. Kung `WasmBehaviour` ito, mabibigo rin ang pag-compile at lalabas ang `CS0260`. |
| `CVR0009` | Warning | May event ng Unity na hindi kailanman dini-dispatch ng WASM, gaya ng `OnGUI` o `OnApplicationQuit`. Isa itong stub na walang ginagawa sa `WasmBehaviour`. | Ilipat ang logic sa event na dini-dispatch. Tingnan ang [Mga Event](events.md). |
| `CVR0010` | Info | Nakalista ang mga event ng Unity na ini-implement ng script. | Walang kailangang ayusin. Tiyaking nakalista ang lahat ng inaasahang event. Hindi lumalabas dito ang event na mali ang baybay ng pangalan. |
| `CVR0011` | Info | Nakalista ang mga event ng laro na ini-implement ng script. | Katulad ng `CVR0010`. |
| `CVR0012` | Error | May tawag sa member ng isang type ng CVR API na wala sa mga stub ng CCK. Kasama sa mensahe ang mga method na mayroon at ang pinakamalapit na tugma. | Gumamit ng isa sa mga nakalistang method. Huwag mag-imbento ng helper. |
| `CVR0013` | Warning | Tinukoy ang isang member na hindi available sa laro, kahit puwedeng gamitin sa script ang type ng Unity na kinabibilangan nito. Ipinapakita ang pinakamalapit na tugma. | Itama ang maling baybay o pumili ng member na may binding sa [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| `CVR0014` | Warning | May local variable na ang type ay walang binding, wala sa CCK at hindi nakadeklara sa script. | Idagdag ang nawawalang `using`, o suriin ang type nang kasama ang lahat ng kaugnay na script (tingnan ang `CS0246` sa ibaba). |
| `CVR0015` | Warning | Parehong problema sa isang field. | Katulad ng `CVR0014`. |
| `CVR0016` | Info | May private na field na walang `[SerializeField]` o `[WasmSerialized]`, kaya walang value mula sa editor na naipapasa rito. Sa laro, ang initializer ang nagtatakda ng unang value nito. | Para maitakda ang value sa Inspector, idagdag ang `[SerializeField]`. Walang kailangang idagdag para sa state sa runtime. Tingnan ang [Serialization](serialization.md). |
| `CVR0017` | Warning | Tinutukoy ng script ang `UnityEngine.UI.Button`. Walang type na `Button` sa CCK WASM module, kaya mabibigo rin ang CCK build na may `CS0246` kung may field o variable na `Button` ang type. | Ikonekta ang On Click ng button sa isang method na may `[ExternallyVisible]` sa Inspector. Para baguhin ang `interactable` mula sa script, ideklara ang field bilang `Selectable` at i-drag ang button papunta rito. |
| `CVR0018` | Info | May public na method na non-static, may return type na `void`, hanggang isang argument at hindi isang event. Kung tatawagin ito ng UnityEvent, kailangan nito ng `[ExternallyVisible]`. | Idagdag ang `[ExternallyVisible]` sa bawat method na tinatawag ng button, toggle o `CVRInteractable`. |
| `CVR0019` | Warning | May `[ExternallyVisible]` ang method na hindi public. | Gawin itong `public`. |
| `CVR0020` | Warning | May `[ExternallyVisible]` ang method na may higit sa isang argument. Wala o isa lamang ang argument na ipinapasa ng mga persistent call. | Tumanggap ng isang argument na `int`, `float`, `string`, `bool` o `Object`. |
| `CVR0021` | Warning | Walang `[ExternallyVisible]` ang method na pinangalanan sa `TriggerScriptEvent("Name")` o `SendCustomEvent("Name")`, kaya hindi ito mahanap kapag tinatawag ayon sa pangalan. | Idagdag ang `[ExternallyVisible]`. |
| `CVR0101` | Warning, Error | Ginagamit sa prop o avatar ang API na para lamang sa world. Nalo-load ito pero walang epekto at nagbabalik lamang ng mga default na value. | Ilagay ito sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD` o ilipat ang logic sa isang world. |
| `CVR0102` | Warning, Error | Inaalis sa ganitong uri ng content ang type ng component, kaya walang makikita ang `GetComponent`. | Gumamit ng component na nasa allowlist para sa uri ng content. |
| `CVR0103` | Info, Error | Naglalabas ng exception ang API sa ganitong uri ng content. Sa kasalukuyang build ng laro, nangyayari ito sa bawat member na may pagsusuri ng access kapag tinawag mula sa avatar script. | Iwasan ang tawag sa ganitong uri ng content. Tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md). |
| `CVR0104` | Info, Warning | Bahagi lamang ng API ang gumagana sa ganitong uri ng content. Maaaring pinapanatili lang ang component sa sariling avatar ng lokal na manlalaro, o ilan lamang sa mga overload ng member ang gumagana sa prop at avatar (sa prop, ang constructor na `new Texture2D(...)` na may walong argument lamang ang gumagana). | Gamitin ang overload na tinukoy sa mensahe, o asahang wala ang component sa mga kopya ng ibang manlalaro. |

Nagiging false ang `success` ng response kapag may kahit isang diagnostic mula sa alinmang source na may antas na error. Paisa-isang file ang binabasa sa mga pagsusuri ng CVR, kaya maaaring lumabas ang `CVR0014` o `CVR0015` para sa type na nakadeklara sa ibang script kung hindi ipinadala nang magkakasama ang lahat ng file sa `files`.

## Mga error ng C# compiler [#c-compiler-errors]

Ang mga diagnostic na `roslyn` ay mula sa pag-compile ng script gamit ang CCK WASM module, kaya pareho ang mga ito sa mga error na ipinapakita ng Unity habang nagbi-build ang CCK. Narito ang mga error na pinakamadalas makita ng mga creator, kasama ang aktuwal na mensahe mula sa validator at ang sanhi ng bawat isa sa ChilloutVR.

| ID | Mensahe (pinaikli) | Sanhi sa ChilloutVR | Solusyon |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Nagdaragdag ang source generator ng CCK ng ikalawang bahagi na `partial` sa bawat `WasmBehaviour` para sa serialization at pag-dispatch ng mga event. | Isulat ang `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Maling baybay o member na wala sa CCK WASM module. Lumalabas kasabay ng `CVR0013` at mungkahing member. | Gamitin ang iminungkahing member o suriin ang [Saklaw ng mga Binding](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Static na member na wala sa type ng CVR API. Kasabay na lumalabas ang `CVR0012` na naglilista ng mga aktuwal na method. | Pumili sa mga nakalistang method. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Nawawalang `using` o type na nakadeklara sa ibang script na hindi isinama sa pag-compile. | Idagdag ang `using`. Sa validator, ipadala ang lahat ng script sa `files`. Sa Unity, tiyaking nasa isang `WasmBehaviour` sa hierarchy ang ibang script o nakalista ito sa `includedScripts` sa `CCKWasmProjectDescriptor`. Kailangang nakalista roon ang mga helper class na hindi mga behaviour. |
| `CS0103` | The name 'Application' does not exist in the current context | Variable na walang deklarasyon o type ng Unity na wala sa shim. Tinatanggap ito sa sariling pag-compile ng Unity Editor pero tinatanggihan sa pag-compile ng WASM. Lumalabas kasabay ng `CVR0003` para sa mga type sa sandbox. | Ideklara ang variable o palitan ang type ng may binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Karaniwang error sa type, madalas dahil mali ang inakalang return type ng isang CVR method. | Suriin ang signature sa pahina ng [API ng CVR](api/cvr-bindings.md) at gumamit ng explicit na conversion. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Ayon sa pangalan hinahanap ang mga Unity event sa `WasmBehaviour`, kaya hindi gumagamit ng override. | Alisin ang `override` at isulat ang `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Nagmamana ang class sa `MonoBehaviour`, na walang constructor na walang parameter sa shim nito. Lumalabas kasabay ng `CVR0006`. Lumalabas din para sa type na may `[WasmSerialized]` kapag may parameter ang nag-iisang constructor nito, dahil tumatawag ang nabuong code sa `new T()`. | Magmana sa `WasmBehaviour` o magdagdag ng public na constructor na walang parameter sa type na sine-serialize. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Private ang constructor na walang parameter ng isang type na may `[WasmSerialized]`. Lumalabas kasabay ng `WASM0001`. | Gawing public ang constructor. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | Iniuulat ng source generator ng CCK kapag hindi ma-access ang constructor na walang parameter ng isang `WasmBehaviour` o type na may `[WasmSerialized]`. Gumagawa ang laro ng mga behaviour gamit ang `new T()`. | Alisin ang constructor o gawin itong public. Ilagay ang code para sa pag-set up sa `Awake` o `Start` sa halip na sa constructor. |

Hindi nakapipigil sa build ang mga warning gaya ng `CS0169` (may field na hindi kailanman ginagamit). `WASM0001` lamang ang ID na itinakda ng source generator sa CCK WASM module 0.0.86.

## Mga error sa pag-build sa Unity [#build-errors-in-unity]

Kapag nagbi-build o nag-a-upload ng content, kinokolekta ng CCK ang mga script, ini-install ang toolchain kung kailangan at pinapatakbo ang `dotnet publish`. Nasa [Pag-build](build-pipeline.md) ang mga hakbang at paglalarawan ng nabuong project. Nakatuon ang seksiyong ito sa mga mensaheng makikita kapag may problema.

Nakalagay sa progress bar ang kasalukuyang hakbang. Isang beses lamang nagda-download ang "Installing .NET SDK", "Installing WASI SDK" at "Installing CCK Wasm Module" papunta sa `ChilloutVR/CVRBuildTools/` sa loob ng lokal na folder ng application data. Isinasagawa ang pag-compile kapag nakalagay ang "Compiling Wasm" kasama ang "Compiling Scripts". Kapag "Importing Compiled Wasm Module" na ang nakalagay, tapos na ang pag-compile.

Binabasa ng CCK nang paisa-isang linya ang output ng compiler, kapwa ang standard output at standard error. Itinatala bilang warning ang linyang naglalaman ng `: warning `. Itinatala naman bilang error ang may `: error ` anuman ang ID, kaya kasama rito ang `error CS`, `error NETSDK` at `error WASM0001` mula sa source generator. Nabibigo ang build kapag may nakitang linyang may error o kapag natapos ang `dotnet publish` na may exit code na iba sa 0. Naglalabas ang CCK ng `WasmCompilationException` na may exit code at lahat ng linya ng output na hindi warning. Kasunod nito ang dialog na "Script Compilation Failed" na may mensaheng "Check logs for more info." Nasa mga pulang linya at sa teksto ng exception ang sanhi, na hindi kailanman ipinapakita sa dialog.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Hanapin ang ID sa mga talahanayan sa itaas o i-paste ang script sa validator upang makita ang parehong error kasama ang linya at kolum nito.

Hindi lumalabas sa Unity Console ang mga linya ng output na hindi warning o error maliban kung naka-on ang "Verbose Wasm Build" sa tab na Settings ng CCK control panel. Kasama pa rin ang mga linyang iyon sa teksto ng exception kapag nabigo ang build. Kung matagumpay ang pag-compile pero wala pa rin ang `Assets/WasmModule.wasm` o hindi ito ma-import, humihinto ang build at naglalabas ng `FileNotFoundException` na tumutukoy sa file.

Bago ang CCK 4.0.3-Preview.2-WASM, mga linyang may `error CS` o `error NETSDK` lamang ang itinuturing na error ng CCK at hindi nito pinapansin ang exit code. Noon, kahit may error na `WASM0001`, nagpapatuloy ang build gamit ang naunang `Assets/WasmModule.wasm` kung mayroon nito. Kaya maaaring luma ang kasamang module ng content na na-build gamit ang lumang CCK, o wala itong module. Kung walang epekto sa laro ang pagbabago sa script o nakatala ang `No WasmModuleAsset found` sa log, mag-build ulit gamit ang kasalukuyang CCK.

Makikita ang mga problema sa pag-download sa mga mensaheng `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module`, na sinusundan ng exception (karaniwang error sa network mula sa pag-download) at ng parehong dialog. Tiyaking nakakakonekta ang editor sa `dot.net`, `github.com` at `files.chilloutvr.net`, pagkatapos ay mag-build ulit. Sinusuri ng CCK ang exit code ng script na nag-i-install ng .NET at ng tawag sa `tar` na nag-e-extract ng WASI SDK. Kung nabigo ang alinman, naglalabas ito ng exception na may mismong command, exit code at output. Kung may naiwan pa ring sirang folder mula sa pag-install, burahin ang folder na `local-dotnet` sa loob ng `CVRBuildTools` at mag-build ulit. Gawin din ito sa `wasi-sdk` o `CCKWasmModule` kung iyon ang sirang folder. Sa Unity Editor sa Windows at Linux lamang ini-install ng CCK ang toolchain. Kung natitigil ang unang build o lumalabas ang `NETSDK1005`, tingnan ang [seksiyon tungkol sa pag-build sa Pag-aayos ng problema](troubleshooting.md#build-time).

Sa build, nagtatala rin ang CCK ng isang linyang `[RewireUnityEvents]` para sa bawat persistent call ng UnityEvent na nakaturo sa script, gaya ng `Door.Open() -> TriggerScriptEvent`. Kung walang epekto ang button, hanapin dito ang target nito. Makikita ang dahilan sa linyang nagtatapos sa `-> no-op (disabled)` o sa warning na `Unhandled argument mode`. Ipinaliliwanag sa [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md) ang mismong pag-redirect.

Sa test mode ng CCK, tumatakbo ang module sa loob ng editor at lumalabas sa Unity Console ang output ng `Debug.Log` nito. Sapat ito para sa mabilisang pagsusuri, pero kumpirmahin din sa laro dahil iba roon ang paghawak sa ownership at pagsusuri ng access, lalo na sa mga avatar script (ipinaliliwanag ang dahilan sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md)). Mas bagong code rin ang ginagamit ng storage ng file sa editor kaysa sa laro ([Storage ng file](file-storage.md#differences-in-the-current-game-build)).

## Pag-debug sa runtime ng laro [#runtime-debugging-in-the-game]

Kapag nasa laro na ang content, napupunta sa log ng laro ng Unity ang lahat ng ulat ng laro at ng script. Nasa [Mga log ng laro](/logs/) ang pangkalahatang gabay sa log, habang nakatuon ang seksiyong ito sa mga tala mula sa mga WASM script.

### Lokasyon ng log [#where-the-log-is]

Isinusulat ng kasalukuyang build ng laro ang `Player.log` sa persistent data path ng Unity. Para sa ChilloutVR, ito ang folder na `ChilloutVR\ChilloutVR` sa ilalim ng `AppData\LocalLow`. Tinutukoy ito sa mga error message ng laro bilang `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux gamit ang Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` sa Steam library na kinalalagyan ng laro |

Gumagawa ang Unity ng bagong `Player.log` sa bawat pagbukas ng laro at pinapalitan ng `Player-prev.log` ang pangalan ng nauna, kaya kunin ang log bago mag-restart. Kung isang beses nang na-restart ang laro, nasa `Player-prev.log` ang session na nagkaproblema. Mawawala na ito sa ikalawang pag-restart.

### Pagbubukas ng folder ng mga log [#opening-the-logs-folder]

May button para rito sa main menu. Buksan ang Settings, piliin ang kategoryang Support at pindutin ang "Open Logs Folder". Sa Windows, bubukas ang Explorer na napili na ang `Player.log`. Sa Proton, ang sariling Explorer ng Wine ang pinapatakbo ng button at maaaring hindi nito mabuksan ang file manager ng desktop, kaya mas madaling puntahan nang direkta ang folder sa itaas.

### Anyo ng log [#what-the-log-looks-like]

May timestamp at pangalan ng method na nag-ulat sa mga linyang mula sa sariling logger ng laro, gaya ng `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Walang timestamp ang mga linyang mula sa class na `Debug` ng Unity at madalas na may ilang kasunod na linya ng stack trace.

May binding sa bawat uri ng content ang `Debug.Log`, `Debug.LogWarning` at `Debug.LogError`, at ipinapasa ng mga ito ang mismong teksto sa `Debug.Log`, `LogWarning` at `LogError` ng Unity. Walang nakasaad sa linya kung aling script ang nagsulat nito, kaya simulan ang bawat mensahe sa tag na madaling hanapin, gaya ng `[Door]`. Makabubuti ring itala ang mga value na kailangan ng script (context ng may-ari, mga ID ng manlalaro, resulta ng `WorldPermissions.CurrentPermissions`) sa halip na magtala lang ng "got here".

Kapag tinanggihan ng laro ang isang tawag o nabigo ito, nagtatala ang laro ng linyang `threw ... dispatching to the wasm module to handle.` at ipinapasa ang exception sa script. Ipinapakita sa [Mga exception sa script](#exceptions-in-your-script) ang anyo nito at kung paano ito i-catch.

### Mga exception sa script [#exceptions-in-your-script]

Kapag tinanggihan ng laro ang isang tawag sa Unity o CVR o nabigo ang tawag, nagdaragdag ito sa log ng isang linya na tumutukoy sa tawag at sa type ng exception, kasunod ang mismong exception. Ang nakasaad ay ang internal na pangalan ng tawag sa laro. Ang `FileStorage_fn_FileExists_1` ay `FileStorage.FileExists`, at ang `Transform_set_position_1` ay ang setter ng `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Pagkatapos, naglalabas ng exception ang tawag sa script. Depende sa paraan ng pag-build ng CCK sa module ang matatanggap ng `catch`:

| Build | Matatanggap ng `catch` |
| --- | --- |
| Release: Build & Test at mga upload, maliban kung naka-on ang Enable Debugging | Para sa anumang exception mula sa laro, isang `WasmScripting.WasmRemoteException` na naglalaman ng mensahe ng laro, anuman ang type na nakasaad sa log. Nananatili ang mga type ng exception na galing sa sariling code ng script. |
| Debug: test mode ng CCK sa Unity, o Enable Debugging sa `CCKWasmProjectDescriptor` | Isang wrapper para sa bawat exception na inilabas sa loob ng code ng script, na naglalaman ng aktuwal na exception sa `InnerException`. Walang kapaki-pakinabang na detalye sa sariling `Message` ng wrapper, at hindi kailanman tutugma ang `catch` para sa isang partikular na type. |

Kaya i-catch ang `Exception` at basahin ang `e.GetBaseException()`, na siyang aktuwal na exception sa parehong uri ng build:

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

Huwag tukuyin ang `WasmRemoteException` o `WasmAccessDeniedException` sa isang `catch`. Kino-compile rin ng Unity ang mga script gamit ang sariling kopya ng API ng CCK. Wala roon ang `WasmRemoteException` kaya nabibigo ang pag-compile sa Unity. Sa WASM build naman, wala sa namespace na `WasmScripting` ang `WasmAccessDeniedException`, kaya mabibigo ang CCK build at lalabas ang `CS0246`.

Nakakatulong din ang Debug build kapag may exception na hindi na-catch. Tinutukoy sa error na itinatala nito ang orihinal na exception at nakalista ang mga statement ng code na dinaanan nito, kasama ang file at linya ng bawat isa. I-on ang Enable Debugging habang hinahanap ang sanhi ng bug, at i-off ulit bago mag-upload dahil hindi optimized ang Debug build at may dagdag itong ginagawa sa bawat statement.

Kung walang code sa script na nag-catch sa exception, kino-catch ito ng runtime ng script sa dulo ng event at itinatala bilang error. Patuloy na tumatakbo ang content. Para sa mga event na tumatakbo sa bawat frame, maaaring higit sa isang behaviour ang maapektuhan. Tinatawag ang `Update` ng bawat naka-enable na behaviour (gayundin ang `LateUpdate`, `FixedUpdate` at mga kasunod na phase) nang magkakasunod sa iisang pass, sa pagkakasunod-sunod na hindi makokontrol ng creator (tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)). Kaya kapag naglabas ng exception ang isa, natatapos ang pass at hindi na natatawag sa frame na iyon ang mga behaviour na hindi pa nagkakaroon ng pagkakataong tumakbo. I-catch ang mga exception sa code na tumatakbo sa bawat frame at tumatawag sa mga API ng laro. May dalawang pagbubukod. Hindi awtomatikong kino-catch ang exception mula sa `OnWorldPermissionsChanged`, kaya humihinto ang event na iyon sa script na naglabas ng exception at `TrapException` ang lumalabas sa log sa halip na ang mismong exception (tingnan ang [Mga pahintulot sa world](world-permissions.md#when-your-script-learns-the-answer)). Humihinto naman ang buong module kapag may exception sa `OnAfterDeserialize`, constructor o field initializer (tingnan ang [Pagpapatakbo ng mga script](architecture.md#when-your-script-throws)).

### Mga linyang hahanapin sa log [#log-lines-to-search-for]

| Hahanapin | Kahulugan | Solusyon |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Itinatala sa bawat world habang nilo-load ito, bago magsimula ang mga script. | Kung `World processing was done late` ang lumabas, tingnan ang hanay para rito. |
| `Registering wasm for` | Isinasagawa ang pag-set up ng isang prop o avatar na may mga script. | Kung wala ito, in-upload ang prop o avatar nang walang mga script. |
| `No WasmModuleAsset found on` | Na-build ang content na may mga script pero walang na-compile na module, kaya walang tumatakbong script nito. | Mag-build ulit gamit ang kasalukuyang CCK at ayusin ang bawat error na iuulat nito (tingnan sa itaas). |
| `World processing was done late, WASM will not be available for this world.` | Nilaktawan ng laro ang pag-set up ng mga script sa buong world. | Hiwalay ito sa script. Muling sumali sa world. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: May isinulat ang script sa object na nasa labas ng sarili nitong world, prop o avatar. | Baguhin lamang ang mga object sa loob ng content ng script. Tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md). |
| `requires Self owner context, this script runs as Other` | Gumagana lamang ang tawag sa client ng may-ari, gaya ng client ng nag-spawn ng prop. | Suriin muna ang `WasmUtils.GetOwnerContext()` o magpadala ng mensahe sa network sa may-ari. |
| `this script runs as None` | Dumaan sa pagsusuri ng access ang avatar script. Sa kasalukuyang build ng laro, nabibigo ang lahat ng ganitong pagsusuri. | Limitahan ang logic ng avatar sa mga tawag na walang pagsusuri ng access, o ilipat ito sa prop o world. |
| `File Storage API is currently not permitted.` | Tumawag ang world sa `FileStorage` bago ibigay ng user ang pahintulot. | Humingi ng pahintulot gamit ang `WorldPermissions.Request` at maghintay hanggang matawag ang `OnWorldPermissionsChanged`. Tingnan ang [Mga pahintulot sa world](world-permissions.md). |
| `only https protocol is allowed in http api` | May address na hindi HTTPS sa kahilingan ng world para sa pahintulot. | Gumamit lamang ng mga address na may `https://`. |
| `WasmVM threw a trap exception:` | Pinahinto ang isang tawag habang ginagawa ang mga behaviour ng content at ibinabalik ang mga value ng field ng mga ito. Minamarkahang nag-crash ang mga script ng content at wala nang matatanggap na event. | Suriin ang mensahe. Panatilihing maikli ang mga constructor at field initializer. |
| `TrapException` | Pinahinto ang isang tawag dahil lumampas ito sa [compute budget](limits.md#compute-budget), nagkaroon ng fatal error ang script o may exception na nakalabas sa `OnWorldPermissionsChanged`. Hindi na makababalik sa normal na pagtakbo kapag pinahinto ang code sa gitna ng pagpapatakbo dahil sa budget. Magtatala ng isa pang trap ang bawat kasunod na tawag sa content na iyon hanggang ma-load itong muli. | Ipamahagi sa ilang frame ang mabibigat na gawain at i-catch ang mga exception sa `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Tumawag ang script sa member ng object na na-destroy na. | Suriin ang `obj == null` (o `obj.IsDestroyed()`) bago gamitin ang naka-save na reference. |
| `InvalidOperationException` na may `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` o `Global shader properties must use an id` | Tinanggihan ng guard ang mga argument. | Panatilihing pasok ang mga argument sa mga limitasyon ng [mga guard](limits.md#guards). |
| `NotImplementedException` | May ganitong tawag pero hindi pa ito naka-implement sa build na ito, gaya ng `World.Name` o `Player.SetOriginPosition`. | Gumamit ng ibang paraan. Tingnan ang [API ng CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Tumawag ang script sa `CVRUtils.CrashVM()`, na nagpapahinto sa mga script ng content. | Inaasahan ito kung sinadya ang tawag. |
| `No WasmBehaviour Exists With Id:` | Humiling ang content ng behaviour na wala sa module, karaniwan dahil mas luma ang module kaysa sa scene. | Mag-build ulit upang magtugma ang module at ang content. |
| `Destroying the wrapper.` | Nabigo ang paggawa ng instance ng object na may mga script, kaya inalis ito ng laro. | Basahin ang kasunod na exception. |
| `Failed to stub unresolved import` | Hindi naihanda ng laro ang isa sa mga tawag na ginagamit ng module. | Mag-build ulit gamit ang kasalukuyang CCK. |
| `Failed to load cached Wasm module` o `Failed to cache Wasm module for asset` | Sa cache lamang ng module nagkaproblema. Sa halip, kino-compile ang module mula sa bundle. | Walang masamang epekto kung ito lamang ang nangyari. |
| `[Outbound] Dropped` | Naglabas ng exception ang pagpapadala ng batch ng mga mensahe sa network, kaya nawala ang mga mensahe. | Bawasan ang ipinapadala at tingnan ang [Networking](networking.md). |

May mga problemang walang naiiwang tala sa log. Walang epekto ang tawag na para lamang sa world kapag ginamit sa prop o avatar. Itinatapon nang walang tala ang mensahe sa network na lampas sa 8113 byte o sa 256 KB na kapasidad ng queue. Hindi kailanman tinatawag ang target ng UnityEvent na walang `[ExternallyVisible]`, at hindi iniuulat kahit saan kapag binalewala ng manlalaro ang prompt para sa pahintulot. Sa mga kasong iyon, ang validator at mga sariling linyang may tag mula sa `Debug.Log` ng script lamang ang mapagkukunan ng impormasyon.

## Mga tagubilin para sa mga AI assistant [#for-ai-assistants]

Sa tuwing sumusulat ang isang AI assistant ng mga ChilloutVR script para sa isang tao, sundin ang mga hakbang na ito.

1. Itanong o tukuyin kung para sa world, prop o avatar ang script. Nakadepende rito kung aling mga API ang gagana.
2. Isulat ang script gamit lamang ang mga nakadokumentong API. Suriin ang bawat member ng CVR at Unity sa tool sa paghahanap sa [Saklaw ng mga Binding](api/bindings-surface.mdx), sa [API ng CVR](api/cvr-bindings.md) o sa validator. Huwag mag-imbento ng API, overload o helper.
3. Kung naaabot ang cvr.wiki, suriin ang script gamit ang tool na `validate_script` sa MCP server na `https://cvr.wiki/api/mcp`, o gamitin ang `POST https://cvr.wiki/api/validate` na may `User-Agent` na tumutukoy sa client at `target` na nakatakda sa uri ng content. Ipadala sa `files` nang magkakasama ang mga script na tumutukoy sa isa't isa. Ayusin ang lahat ng diagnostic na may antas na error at suriin ulit hanggang maging true ang `success`. Kung `compiler` ay `unavailable`, sabihin na hindi nasuri ang pag-compile ng C#.
4. Kung hindi naaabot ang cvr.wiki, huwag ulit-ulitin ang pagtatangka. Maraming AI sandbox ang nagpapahintulot lamang ng mga site na nasa nakatakdang listahan, kaya nabibigo ang request bago pa ito makalabas sa environment. Ibigay ang script sa taong humiling nito at hilinging i-paste ang script sa [Validator ng Script](validator.mdx) at ipadala ang anumang nakalistang error. Sa claude.ai, maaari ring idagdag ng taong iyon ang `cvr.wiki` sa mga pinapayagang domain sa mga setting, o idagdag ang `https://cvr.wiki/api/mcp` bilang custom connector.
5. Basahin pati ang mga warning. Ang `CVR0101`, `CVR0102` at `CVR0103` ay nangangahulugang nako-compile ang script pero walang epekto o nabibigo ito sa ilang uri ng content. Tinutukoy naman ng `CVR0018` at `CVR0021` ang nawawalang `[ExternallyVisible]`.
6. Batay sa `summary`, ipaalam sa taong humiling ng script kung saang mga uri ng content ito gumagana at kung ano ang kailangan sa Inspector (mga koneksiyon ng UnityEvent, `includedScripts`, mga pahintulot sa world).

Kapag iniulat ng taong humiling ng script na nako-compile ito pero hindi gumagana sa laro, hingin ang log sa halip na hulaan ang sanhi.

1. Itanong kung nasa world, prop o avatar ang script, kung ang taong nag-ulat ang may-ari (nag-spawn ng prop o nag-upload ng world), ano ang inaasahang mangyari at ano ang aktuwal na nangyari.
2. Ibigay ang mga hakbang sa pagkuha ng log gamit ang mensahe sa ibaba.
3. Hanapin sa log ang mga linya sa [talahanayan sa itaas](#log-lines-to-search-for), ang mga tag ng mga mensaheng `Debug.Log` na nasa script at ang mga pangalan ng mga class at method ng script.
4. Kung walang makitang detalye sa log, magdagdag ng mga linyang `Debug.Log` na may tag bago at pagkatapos ng bahaging nabibigo, i-validate ulit ang script at humingi ng bagong log.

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

Hindi nakikita ng validator ang scene, mga koneksiyon sa Inspector o ibang manlalaro, kaya hindi sapat na batayan ang matagumpay na pag-compile para sabihing gumagana ang script. Irekomenda lamang ang mga API na nahanap sa tool sa paghahanap sa Saklaw ng mga Binding o sa validator. Sa pagsagot sa taong humiling ng script, sipiin lamang ang mga linyang may kaugnayan sa problema sa halip na i-paste pabalik ang buong log.

## Mga kaugnay na pahina [#related]

Nasa pahina ng [Validator ng Script](validator.mdx) ang editor at reperensiya ng API nito, at nakaayos ayon sa sintomas ang mga karaniwang problema sa [Pag-aayos ng problema](troubleshooting.md). Ipinaliliwanag sa [Pag-build](build-pipeline.md) ang proseso ng pag-build. Nasa [Mga limitasyon](limits.md), [Mga Pahintulot at Pagkontrol sa Access](permissions.md), [Lifecycle ng runtime](runtime-lifecycle.md) at [Networking](networking.md) ang mga patakaran sa runtime na nauugnay sa mga linya sa log, at nasa [Pagsulat ng Script sa Tulong ng AI](ai-assisted-authoring.md) ang gabay para sa mga AI tool.
