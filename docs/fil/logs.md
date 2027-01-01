---
title: "Mga log ng laro"
description: "Lokasyon at laman ng log file (Player.log) ng ChilloutVR, pagbubukas nito mula sa laro, at log ng Unity Editor para sa mga CCK build."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

Kapag naka-block ang isang avatar, hindi naglo-load ang isang world o may script na pumapalya sa laro, karaniwang nasa log ng laro ang paliwanag. Isinusulat ng ChilloutVR ang lahat sa `Player.log`, ang karaniwang log ng Unity para sa laro. Ito ang unang hihingin ng sinumang tutulong sa pag-aayos ng problema.

## Lokasyon ng log [#where-the-log-is]

Isinusulat ng laro ang `Player.log` sa path ng Unity para sa data na pinananatili sa pagitan ng mga session, na sa ChilloutVR ay ang folder na `ChilloutVR\ChilloutVR` sa loob ng `AppData\LocalLow`.

| Sistema | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux na may Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` sa Steam library kung saan naka-install ang laro |

Sa Windows, direktang i-paste ang `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` sa address bar ng Explorer o sa Run dialog (Win+R).

Sa bawat pagbukas ng laro, gumagawa ito ng bagong `Player.log` at pinapangalanang `Player-prev.log` ang naunang log. Kunin ang log bago i-restart ang laro. Kung isang beses nang nag-restart, nasa `Player-prev.log` pa ang log ng kinakailangang session. Mawawala na ito pagkatapos ng ikalawang restart.

## Pagbubukas ng log mula sa laro [#opening-it-from-the-game]

Buksan ang Main Menu, pumunta sa Settings, piliin ang kategoryang Support at pindutin ang "Open Logs Folder". Sa Windows, bubukas ang Explorer na nakapili na ang `Player.log` (folder lamang kung wala pa ang file). Sa Proton, sariling Explorer ng Wine ang bubuksan ng button sa halip na file manager ng desktop, kaya mas mabilis buksan ang folder gamit ang path sa talahanayan sa itaas.

## Laman ng log [#what-is-in-it]

Nasa mga unang linya ang bersiyon ng laro, ang Steam branch at build ID na ginagamit nito, at ang mga path ng data noong sinimulan ang laro. Isama ang mga detalyeng ito sa pag-uulat ng problema dahil madalas magkaiba ang takbo ng laro sa public branch at sa mga branch na kailangang tahasang piliin, gaya ng public-nightly.

May timestamp at pangalan ng method sa mga linyang isinulat ng sariling logger ng laro, gaya ng `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Walang timestamp ang mga linyang direktang mula sa Unity at madalas may kasunod na ilang linya ng stack trace. Unahing hanapin ang mga error at exception. Mabilis itong gawin sa paghahanap ng `Exception` o `Error` sa file.

Makatutulong ang ilang prefix sa paghahanap ng partikular na impormasyon:

| Hahanaping teksto | Ipinapakita |
| --- | --- |
| `[AssetFilter]` | Pagsusuri ng content habang naglo-load: pagsisimula ng pag-filter ng avatar, prop o world (`AF0000`), tagal ng pag-filter (`AF0002`), at mga component na hindi maalis (`AF0004`). |
| `[Lua]` | Output at mga error ng mga Lua script, kasunod ang path ng object na kinalalagyan ng script at ang pangalan ng script. |
| `threw` | Naglabas ng exception sa loob ng script ang isang WASM host function. May paliwanag sa mga linyang ito sa [Mga Error sa Pag-compile at Pag-debug](/wasm/errors-and-debugging/). |

Sa iisang file napupunta ang mga mensahe mula sa `Debug.Log`, `Debug.LogWarning` at `Debug.LogError` ng mga WASM script, pati ang mula sa `print` ng mga Lua script. Walang sariling tag ang mga mensahe ng WASM, kaya lagyan ng madaling hanaping pananda ang unahan ng mga mensahe, gaya ng `[Door]`.

## Pagbabahagi ng log [#sharing-a-log]

Plain text ang log, kaya puwedeng buksan sa anumang editor at direktang ilakip sa bug report o post para humingi ng suporta. Maaaring kasama rito ang username ng manlalaro, mga ID ng mga world at content na na-load, at mga path ng user folder sa Windows, kaya suriin muna ang log bago i-post sa publiko.

## Log ng Unity Editor (mga CCK build) [#the-unity-editor-log-cck-builds]

Wala sa `Player.log` ang mga problemang nagaganap habang nagbi-build o nag-a-upload gamit ang CCK. Lumilitaw ang mga ito sa Unity Console at isinusulat din ng Unity sa log ng editor:

| Sistema | Log ng editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Gaya ng log ng laro, itinatabi ng Unity ang log ng nakaraang session sa parehong folder bilang `Editor-prev.log`. Nasa log din ng editor ang mga detalye ng pag-crash ng editor na hindi na naipapakita ng Unity Console.

## Mga kaugnay na pahina [#related]

Nasa [ChilloutVR sa Linux](/linux/) ang mga solusyon sa karaniwang problema sa Proton sa Linux. Para sa mga problema sa script, tinatalakay sa [Mga Error sa Pag-compile at Pag-debug](/wasm/errors-and-debugging/) ang mga error sa WASM mula sa pag-build hanggang sa pagpapatakbo sa laro. Saklaw naman ng [seksiyon ng Lua](/lua/) ang pag-script sa Lua.
