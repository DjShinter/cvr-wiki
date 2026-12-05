---
title: "Mga log ng laro"
description: "Alamin kung saan sine-save ng ChilloutVR ang log nito, paano mo ito mabubuksan mula sa laro, ano ang laman nito at saan makikita ang log ng Unity editor para sa mga CCK build."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Kapag may problema sa laro, gaya ng naka-block na avatar, world na ayaw mag-load o script na iba ang ginagawa sa inaasahan mo, madalas nasa log ng laro ang sagot. Isinusulat ng ChilloutVR ang lahat sa karaniwang player log ng Unity na `Player.log`. Ito ang unang hihingin ng tutulong sa iyo.

## Saan makikita ang log

Sine-save ng laro ang `Player.log` sa persistent data path ng Unity. Para sa ChilloutVR, ito ang folder na `ChilloutVR\ChilloutVR` sa loob ng `AppData\LocalLow`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux gamit ang Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` sa loob ng Steam library kung saan naka-install ang laro |

Sa Windows, puwede mong i-paste ang `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` diretso sa address bar ng Explorer o sa Run dialog (Win+R).

Tuwing binubuksan mo ang laro, gumagawa ito ng bagong `Player.log` at pinapalitan ng `Player-prev.log` ang pangalan ng nauna. Kunin ang log bago mo i-restart ang laro. Kung na-restart mo na nang isang beses, nasa `Player-prev.log` pa ang session na kailangan mo. Mawawala ito sa ikalawang restart.

## Pagbukas ng log mula sa laro

Buksan ang main menu, pumunta sa Settings, piliin ang kategoryang Support at pindutin ang "Open Logs Folder". Sa Windows, bubukas ang Explorer na naka-select na ang `Player.log`. Kung wala pa ang file, folder lang ang bubukas. Sa Proton, sariling Explorer ng Wine ang bubuksan ng button, kaya mas mabilis buksan ang folder gamit ang path sa table sa itaas.

## Ano ang laman ng log

Nasa mga unang linya ang bersyon ng laro, ang Steam branch at build ID na ginagamit nito, at ang mga data path na ginamit nito sa pag-start. Isama ang mga iyon kapag nag-report ka ng problema dahil madalas magkaiba ang takbo ng public branch at ng mga branch na kailangan mong salihan, gaya ng public-nightly.

May timestamp at pangalan ng method ang mga linyang isinulat ng sariling logger ng laro, gaya ng `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Walang timestamp ang mga linyang galing mismo sa Unity, at madalas may kasunod na ilang linya ng stack trace. Unahin ang mga error at exception. Para makita agad ang mga iyon, hanapin ang `Exception` o `Error` sa file.

Gamitin ang mga prefix na ito para mahanap ang kailangan mo.

| Hanapin | Ipinapakita nito |
| --- | --- |
| `[AssetFilter]` | Content na sinusuri habang naglo-load. Makikita mo kung kailan nagsimulang i-filter ang isang avatar, prop o world (`AF0000`), gaano katagal ang pag-filter (`AF0002`), aling mga component ang hindi maalis (`AF0004`) at kung kailan sinubukang i-recover ang mga shader ng lumang content (`AF0010`). |
| `[Lua]` | Output at mga error mula sa mga Lua script, kasunod ang path ng object na kinalalagyan ng script at ang pangalan ng script. |
| `threw` | Nag-throw ng exception sa loob ng script ang isang WASM host function. Ipinaliliwanag ang mga linyang ito sa [Mga compiler error at pag-debug](/wasm/errors-and-debugging/). |

Sa iisang file napupunta ang `Debug.Log`, `Debug.LogWarning` at `Debug.LogError` mula sa mga WASM script, pati ang `print` mula sa mga Lua script. Walang sariling tag ang mga mensahe mula sa WASM, kaya simulan ang mga mensahe mo sa isang tag na madaling hanapin, gaya ng `[Door]`.

## Pag-share ng log

Plain text ang log, kaya puwede mo itong buksan sa kahit anong text editor at i-attach agad sa bug report o support post. Maaaring kasama rito ang username mo, ang mga ID ng mga world at content na na-load mo at ang mga path ng user folder mo sa Windows. Silipin muna ang laman bago mo i-post sa publiko.

## Log ng Unity editor para sa mga CCK build

Sa Unity Console lumalabas ang mga problemang nararanasan mo habang nagbi-build o nag-a-upload gamit ang CCK. Isinusulat din ng Unity ang mga ito sa log ng editor. Wala ang mga ito sa `Player.log`.

| System | Log ng editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Gaya ng player log, itinatabi ng Unity ang nakaraang session sa parehong folder bilang `Editor-prev.log`. Nasa log din ng editor ang mga detalye ng crash na hindi na naipakita ng Console.

## Mga kaugnay na page

Kung naka-Linux ka, nasa [ChilloutVR sa Linux](/linux/) ang mga solusyon sa karaniwang problema sa Proton. Kung script ang may problema, saklaw ng [Mga compiler error at pag-debug](/wasm/errors-and-debugging/) ang mga WASM error mula sa pag-build hanggang sa pagpapatakbo sa laro. Para sa pag-script gamit ang Lua, tingnan ang [seksyon ng Lua](/lua/).
