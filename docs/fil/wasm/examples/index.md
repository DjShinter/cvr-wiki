---
title: Mga halimbawa ng WASM
description: Anim na halimbawa ng WASM na magkakaugnay, mula sa simpleng pag-log hanggang sa pag-sync ng state sa network. Kasama rin ang mga script para sa avatar, prop at world at ang mga port mula sa UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Saklaw ng anim na script ang mga karaniwang gamit ng CVR WASM, mula sa simpleng pag-log hanggang sa pag-sync ng state sa network, at puwedeng gamitin ang bawat isa nang hiwalay. May mga pangkat din ng halimbawa para sa avatar, prop at world, pati [mga port mula sa UdonSharp](/wasm/examples/ports/) para sa mga creator na galing sa VRChat. Para sa CCK 4.0.3-Preview.2-WASM ang lahat ng halimbawa.

## Paggamit ng mga halimbawa [#how-to-use]

1. Sa Unity project na may package na `CVR.CCK.Wasm`, idagdag ang `CCKWasmProjectDescriptor` sa root ng content (ang root ng world o ng prop).
2. Ilagay ang kopya ng `.cs` file ng halimbawa sa folder na `Assets/` ng project.
3. Idagdag ang component sa isang GameObject sa loob ng content o isama ang script sa listahang `includedScripts` ng descriptor.
4. Sa Inspector, i-assign ang kaukulang object sa bawat naka-serialize na reference (TMP text, mga button, mga transform at array ng mga checkpoint).
5. I-build ang content gamit ang CCK. Sa pag-build, kino-compile ang lahat ng kasamang script sa isang module para sa content, na bina-bind sa runtime.

## Mga pangunahing halimbawa [#the-examples]

May bagong konseptong idinadagdag ang bawat halimbawa sa nauna, kaya makatutulong na sundan ang pagkakasunod-sunod sa talahanayan sa pagsisimula sa pag-script gamit ang WASM.

| # | Halimbawa | Context | Mga paksa |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | world, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Counter para sa mga pag-click](/wasm/examples/02-click-counter/) | world | Pag-redirect ng `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animasyon ayon sa oras](/wasm/examples/03-timed-animator/) | world, prop | Pag-animate ng transform sa `Update`, mga method para sa pagkontrol sa runtime, pagsulat sa saklaw na `Self` |
| 04 | [Sistema ng karerang may mga lap](/wasm/examples/04-racing-system/) | world | Paggamit ng maraming script, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, pag-validate ng lap, HUD |
| 05 | [Notepad na may storage ng file](/wasm/examples/05-file-storage-notepad/) | world | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, pagpapatuloy ng paggana kapag walang pahintulot |
| 06 | [Counter na naka-sync sa network](/wasm/examples/06-networked-counter/) | world | `Networking.SendMessage` + `OnReceiveMessage`, `BufferWriter` / `BufferReader`, pagpili sa manlalarong may pinakamababang network ID bilang may awtoridad, paglipat ng awtoridad sa `OnPlayerJoined` / `OnPlayerLeft` |

## Mga halimbawa ayon sa context [#context-packs]

Nakapangkat ang mas maiikling script ayon sa uri ng content kung saan tumatakbo ang mga ito. May mga halimbawa sa context ng [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) at [world](/wasm/examples/world/).

## Mga port mula sa UdonSharp [#udonsharp-ports]

Para sa paglilipat ng project mula sa VRChat, tinalakay sa [mga port mula sa UdonSharp](/wasm/examples/ports/) ang pag-port sa CVR WASM ng limang package mula sa komunidad (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) at [anim na snippet mula sa dokumentasyon ng VRChat](/wasm/examples/ports/snippets/). Ipinaliliwanag din kung aling mga bahagi ang nailipat at kung alin ang kinailangang baguhin.

## Mga dapat suriin bago mag-build [#before-you-build]

Tiyaking naka-import ang package na `CVR.CCK.Wasm`. Sa unang build, dina-download ang mga build tool at inilalagay ang mga ito sa cache sa `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` upang bumilis ang mga susunod na build.

Iisang set ng mga binding ang gamit ng prop at avatar, samantalang kasama rin sa set para sa world ang `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` at mga type ng Unity na para lang sa world (`Graphics`, `ComputeShader`, `Input`, at iba pa). Kapag gumamit ang module ng prop o avatar ng tawag na para lang sa world, pinapalitan ito ng stub na walang ginagawa at nagbabalik ng default na value. May dagdag na limitasyon sa avatar sa kasalukuyang build ng laro. Naglalabas ng exception ang bawat member na nagsasagawa ng pagsusuri ng access, kaya nabibigo ang karamihan sa mga tawag sa Unity mula sa avatar. Ipinaliliwanag ito sa [Mga halimbawa sa context ng avatar](/wasm/examples/avatar/).

Sinusunod ng lahat ng halimbawa ang modelong inilalarawan sa [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions/). Makapagsusulat lang ang script kung nasa loob ng content na nagpapatakbo rito ang target, at may mga tawag ding nangangailangan ng partikular na context ng may-ari.

## Mga kaugnay na pahina [#related]

Ipinaliliwanag sa [Pagsulat ng WASM Script](/wasm/authoring/) ang proseso ng paggawa ng script, habang nasa [Mga Event](/wasm/events/) ang mga pangalan ng method na hinahanap sa pag-build. Nasa [Reperensiya ng API](/wasm/api/) ang mga sanggunian sa mga type na ginagamit sa bawat halimbawa.
