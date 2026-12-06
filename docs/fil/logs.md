---
title: "Mga log ng laro"
description: "Lokasyon at laman ng log ng ChilloutVR, pagbubukas nito mula sa laro, at lokasyon ng log ng Unity Editor para sa mga CCK build."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Karaniwang nasa log ng laro ang paliwanag kapag may naka-block na avatar, may world na hindi naglo-load o may script na hindi gumagana gaya ng inaasahan. Isinusulat ng ChilloutVR ang lahat sa karaniwang log ng Unity para sa laro, ang `Player.log`, kaya iyon ang unang hihingin ng sinumang tutulong sa pagsusuri ng problema.

## Lokasyon ng log [#where-the-log-is]

Isinusulat ng laro ang `Player.log` sa folder na ginagamit ng Unity para sa data na kailangang manatili sa pagitan ng mga session. Para sa ChilloutVR, ito ang `ChilloutVR\ChilloutVR` sa loob ng `AppData\LocalLow`.

| Sistema | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux na may Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` sa Steam library kung saan naka-install ang laro |

Sa Windows, puwedeng direktang i-paste ang `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` sa address bar ng Explorer o sa Run dialog (Win+R).

Sa bawat pagsisimula, gumagawa ang laro ng bagong `Player.log` at pinapalitan ng `Player-prev.log` ang pangalan ng naunang log. Kunin ang log bago i-restart ang laro. Kung minsan nang na-restart ang laro, nasa `Player-prev.log` pa ang log ng nakaraang session, pero mawawala ito sa ikalawang restart.

## Pagbubukas ng log mula sa laro [#opening-it-from-the-game]

Sa Main Menu, buksan ang Settings, piliin ang kategoryang Support at pindutin ang "Open Logs Folder". Sa Windows, bubukas ang Explorer at nakapili na ang `Player.log` (ang folder lamang ang bubukas kung wala pa ang file). Sa Proton, Explorer ng Wine ang binubuksan ng button sa halip na file manager ng desktop, kaya mas mabilis buksan ang folder gamit ang path sa talahanayan sa itaas.

## Laman ng log [#what-is-in-it]

Nakatala sa mga unang linya ang bersiyon ng laro, ang Steam branch at build ID na ginagamit nito, at ang mga path ng data na ginamit sa pagsisimula ng laro. Isama ang mga detalyeng ito sa pag-uulat ng problema dahil madalas magkaiba ang takbo ng laro sa public branch at sa mga branch na kailangang piliin muna, gaya ng public-nightly.

May timestamp at pangalan ng method na sumulat sa bawat linyang mula sa sariling logger ng laro, gaya ng `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Walang timestamp ang mga linyang direktang mula sa Unity, at madalas ay may kasunod na ilang linya ng stack trace. Unahin ang mga error at exception, na madaling makita kung hahanapin ang `Exception` o `Error` sa file.

Makatutulong ang mga prefix na ito sa paghahanap ng partikular na impormasyon.

| Hahanaping teksto | Kahulugan |
| --- | --- |
| `[AssetFilter]` | Pagsusuri ng content habang naglo-load. Makikita kung kailan sinimulang i-filter ang isang avatar, prop o world (`AF0000`), gaano katagal ang pag-filter (`AF0002`), at aling mga component ang hindi maalis (`AF0004`). Nakatala rin ang mga pagtatangkang maibalik hangga't maaari ang mga shader ng lumang content (`AF0010`). |
| `[Lua]` | Output at mga error ng mga Lua script, na sinusundan ng path ng object na kinalalagyan ng script at ng pangalan ng script. |
| `threw` | Naglabas ng exception sa loob ng script ang isang WASM host function. Ipinaliliwanag ang mga linyang ito sa [Mga Error sa Pag-compile at Pag-debug](/wasm/errors-and-debugging/). |

Sa iisang file isinusulat ang mga mensahe mula sa `Debug.Log`, `Debug.LogWarning` at `Debug.LogError` ng mga WASM script at sa `print` ng mga Lua script. Walang sariling tag ang mga mensahe mula sa WASM, kaya lagyan ng madaling hanaping pananda ang unahan ng mensahe, gaya ng `[Door]`.

## Pagbabahagi ng log [#sharing-a-log]

Plain text ang format ng log, kaya mabubuksan ito sa anumang text editor at puwedeng ilakip sa bug report o post para humingi ng suporta nang walang pagbabago sa file. Maaaring nakalagay rito ang username ng manlalaro, mga ID ng mga world at iba pang content na na-load, at mga path ng user folder ng manlalaro sa Windows, kaya suriin muna ang laman ng log bago ito i-post sa publiko.

## Log ng Unity Editor para sa mga CCK build [#the-unity-editor-log-cck-builds]

Wala sa `Player.log` ang mga problemang lumilitaw habang nagbi-build o nag-a-upload gamit ang CCK. Makikita ang mga ito sa Unity Console at isinusulat din ng Unity sa log ng editor.

| Sistema | Log ng editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Gaya ng log ng laro, itinatabi ng Unity ang log ng nakaraang session sa parehong folder bilang `Editor-prev.log`. Nakatala rin sa log ng editor ang mga detalye kapag nag-crash ang editor at hindi na maipakita ng Unity Console ang mga ito.

## Mga kaugnay na pahina [#related]

Nasa [ChilloutVR sa Linux](/linux/) ang mga solusyon sa karaniwang problema sa Proton. Para sa mga problema sa script, tinatalakay sa [Mga Error sa Pag-compile at Pag-debug](/wasm/errors-and-debugging/) ang mga error sa WASM mula sa pag-build hanggang sa pagpapatakbo sa laro. Saklaw naman ng [seksiyon ng Lua](/lua/) ang pag-script sa Lua.
