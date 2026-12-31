---
title: Mga halimbawa ng WASM
description: Anim na magkakaugnay na halimbawa ng WASM, mula sa pag-log hanggang sa state na naka-sync sa network, kasama ang mga pangkat ng halimbawa para sa avatar, prop at world at mga port mula sa UdonSharp.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Saklaw ng anim na kumpletong script na ito ang mga karaniwang gamit ng CVR WASM, mula sa simpleng pag-log hanggang sa state na pinagsasaluhan ng lahat sa isang instance. Kasama rin dito ang mga pangkat ng halimbawa para sa avatar, prop at world, pati ang [mga port mula sa UdonSharp](/wasm/examples/ports/) para sa mga creator na galing sa VRChat. Para sa CCK 4.0.3-Preview.2-WASM ang bawat halimbawa at nasuri ang mga ito sa build ng laro na public-scripting 27800895.

## Paggamit ng halimbawa [#how-to-use-an-example]

1. I-import ang CCK kasama ang package na `CVR.CCK.Wasm` sa Unity project.
2. Kopyahin ang script ng halimbawa sa folder na `Assets/` ng project. Makukuha rin ang bawat script sa ilalim ng `/assets/examples/` kaya puwede itong i-download mula sa link sa pahina nito.
3. Idagdag ang component sa isang GameObject sa loob ng world, prop o avatar, ayon sa pag-set up ng scene na inilarawan sa pahina.
4. Punan ang mga field sa Inspector (mga label, button, transform at array ng checkpoint) at ikonekta ang mga button sa mga method ng script.
5. I-build gamit ang CCK at subukan sa laro ayon sa seksiyon ng pagsubok sa pahina.

Hindi kailangan ng `CCK Wasm Project Descriptor` para sa mga halimbawang ito. Kapag nag-build, kino-compile ng CCK sa iisang module ang lahat ng `WasmBehaviour` na matagpuan nito sa content. Idagdag lamang ang descriptor sa root ng content kung kailangang mag-compile ng karagdagang script file, magtakda ng mga define ng project, o i-on ang Enable Debugging o Enable Reflection.

## Mga halimbawa [#the-examples]

May idinadagdag na konsepto ang bawat halimbawa sa nauna rito, kaya makabubuting sundan ang pagkakasunod-sunod kung nagsisimula pa lamang sa pag-script gamit ang WASM.

| # | Halimbawa | Uri ng content | Ipinapakita |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | world, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Counter para sa mga pag-click](/wasm/examples/02-click-counter/) | world | Pagtawag sa mga method ng script mula sa button sa UI, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animasyon ayon sa oras](/wasm/examples/03-timed-animator/) | world, prop | Animation ng transform gamit ang `Update`, mga method na maaaring tawagin mula sa mga button, pagbabago ng mga object sa loob ng sariling content |
| 04 | [Sistema ng karerang may mga lap](/wasm/examples/04-racing-system/) | world | Pagtutulungan ng dalawang script, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validation ng lap, HUD |
| 05 | [Notepad na may storage ng file](/wasm/examples/05-file-storage-notepad/) | world | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, pagpapatuloy kapag tumanggi ang manlalaro |
| 06 | [Counter na naka-sync sa network](/wasm/examples/06-networked-counter/) | world | `Networking.SendMessage` at `OnReceiveMessage`, `BufferWriter` at `BufferReader`, pagpili ng iisang manlalarong may awtoridad batay sa pinakamababang network ID, paglipat ng awtoridad sa `OnPlayerJoined` at `OnPlayerLeft` |

## Mga pangkat ng halimbawa ayon sa context [#context-packs]

Maliliit na script ang mga halimbawang ito, na nakapangkat ayon sa uri ng content kung saan tumatakbo ang mga ito: [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) at [World](/wasm/examples/world/).

## Mga port mula sa UdonSharp [#udonsharp-ports]

Para sa paglilipat ng project mula sa VRChat, tinatalakay sa [talaan ng mga port](/wasm/examples/ports/) ang limang package mula sa komunidad (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) at [anim na snippet mula sa dokumentasyon ng VRChat](/wasm/examples/ports/snippets/) na ini-port sa CVR WASM, kasama ang mga paliwanag kung ano ang nailipat at kung ano ang hindi.

## Mga dapat malaman bago mag-build [#before-you-build]

Sa unang pag-build sa isang computer, dina-download ang mga build tool sa `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, kaya medyo matagal ito. Gagamitin muli ang mga ito sa mga susunod na build.

Nakadepende sa uri ng content kung aling mga tawag ang magagamit ng script. Pinakamarami ang magagamit sa mga script sa world. Para lamang sa world ang `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, ang paggawa ng mga object (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) at mga type ng Unity na para lamang sa world gaya ng `Graphics`, `ComputeShader` at `Input`. Nako-compile pa rin ang mga tawag na iyon sa prop o avatar, ngunit wala itong ginagawa at default na mga value ang ibinabalik, kaya puwedeng hindi mapansin ang isang bug. Mas marami pang limitasyon sa avatar sa kasalukuyang build ng laro. Nasa [Mga halimbawa sa context ng avatar](/wasm/examples/avatar/) ang mga detalye.

Sa mga object lamang sa loob ng sariling content gumagana ang pagsulat. Mababago ng script sa world ang mga object sa scene ng world, at ng script sa prop ang mga object sa ilalim ng sariling prop. Naglalabas ng exception ang pagbabago sa anumang ibang object at nakasaad dito ang dahilan. Nasa [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) ang mga tuntunin.

## Pagsubok [#testing]

Sa builder ng CCK, bina-build ng Build & Test ang world o avatar at binubuksan ito sa ChilloutVR sa lokal na computer. Binubuksan din nito ang laro kung hindi pa ito tumatakbo. Ito ang pinakamabilis na paraan upang masuri ang karamihan sa mga halimbawa. Naiiba ang mga prop dahil sa kasalukuyang build ng laro, hindi nag-i-spawn ang mga ito sa Build & Test (lumalabas ang "Loading local test prop" sa ChilloutVR at walang prop na nakikita), kaya i-upload ang prop at i-spawn ito. Kailangan ng pangalawang client sa parehong instance (ibang manlalaro o pangalawang account) para sa mga halimbawang gumagamit ng networking, kaya i-upload ang content at sumali sa parehong instance mula sa dalawang client. Para sa prop, kailangang kaibigan ng nag-spawn ang pangalawang manlalaro o nakatakda sa Show ang filter na Scripts para sa mga prop. Kung hindi, hindi tatakbo ang script ng prop sa client nito. Napupunta sa log ng laro ang output ng `Debug.Log` at mga exception ng script. Ipinapakita sa [Mga log ng laro](/logs/) kung saan makikita ang log.

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Paggawa ng WASM script](/wasm/authoring/) ang proseso ng pag-script, nakalista sa [Mga Event](/wasm/events/) ang mga pangalan ng method na maaaring i-define sa script, at nakasaad sa [Reperensiya ng API](/wasm/api/) kung saan makikita ang mga type na ginagamit sa bawat halimbawa.
