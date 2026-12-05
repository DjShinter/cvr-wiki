---
title: Mga Halimbawa
description: Anim na magkakasunod na halimbawa ng WASM, mula sa pag-log hanggang sa pag-sync ng state sa network, kasama ang mga halimbawa para sa avatar, prop at world at mga port mula sa UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

May anim na script dito na puwede mong gamitin nang hiwa-hiwalay. Saklaw nila ang mga karaniwang gamit ng CVR WASM, mula sa simpleng pag-log hanggang sa pag-sync ng state sa network. May mga halimbawa rin para sa avatar, prop at world, pati mga [port mula sa UdonSharp](/wasm/examples/ports/) kung galing ka sa VRChat. Para sa CCK 4.0.3-Preview.2-WASM ang lahat ng halimbawa.

## Paano gamitin

1. Sa Unity project mong may package na `CVR.CCK.Wasm`, magdagdag ng `CCKWasmProjectDescriptor` sa root ng content mo (root ng world o prop).
2. Kopyahin ang `.cs` file ng halimbawa sa folder na `Assets/` ng project mo.
3. Idagdag ang component sa isang GameObject sa content na iyon, o idagdag ang script sa listahang `includedScripts` ng descriptor.
4. I-assign sa Inspector ang mga naka-serialize na reference (TMP text, mga button, mga transform at array ng mga checkpoint).
5. Mag-build gamit ang CCK. Kino-compile ng build ang lahat ng kasamang script sa iisang module para sa content at bina-bind ito sa runtime.

## Mga script na halimbawa

May idinadagdag ang bawat halimbawa sa nauna. Kung bago ka sa pag-script gamit ang WASM, sundan mo ang pagkakasunod sa table.

| # | Halimbawa | Context | Ipinapakita |
| --- | --- | --- | --- |
| 01 | [Hello World](/wasm/examples/01-hello-world/) | world, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Click Counter](/wasm/examples/02-click-counter/) | world | Pag-redirect ng `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animator na Nakabatay sa Oras](/wasm/examples/03-timed-animator/) | world, prop | Pag-animate ng transform gamit ang `Update`, mga method na pangkontrol sa runtime, pagsusulat sa saklaw na `Self` |
| 04 | [Racing System na may mga Lap](/wasm/examples/04-racing-system/) | world | Setup na may maraming script, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validation ng lap, HUD |
| 05 | [Notepad na may Storage ng File](/wasm/examples/05-file-storage-notepad/) | world | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, patuloy na paggana kapag walang pahintulot |
| 06 | [Counter na Naka-sync sa Network](/wasm/examples/06-networked-counter/) | world | `Networking.SendMessage` + `OnReceiveMessage`, `BufferWriter` / `BufferReader`, awtoridad ng may pinakamababang network ID, paglipat ng awtoridad gamit ang `OnPlayerJoined` / `OnPlayerLeft` |

## Mga halimbawa ayon sa context

Pinangkat ang mas maiikling script ayon sa uri ng content kung saan sila tumatakbo. May mga halimbawa para sa [Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) at [World](/wasm/examples/world/).

## Mga port mula sa UdonSharp

Kung naglilipat ka ng project mula sa VRChat, nasa [talaan ng mga port](/wasm/examples/ports/) ang limang community package (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) at [anim na snippet mula sa dokumentasyon ng VRChat](/wasm/examples/ports/snippets/) na na-port sa CVR WASM. Makikita mo rin kung alin ang gumagana pa rin at alin ang kailangang baguhin.

## Bago ka mag-build

Siguraduhing naka-import ang package na `CVR.CCK.Wasm`. Sa unang build, dina-download ang mga build tool at sine-save ang mga ito sa cache sa `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` para mas mabilis ang mga susunod na build.

Magkaiba ang set ng mga binding ng world at prop. Pareho ang set na gamit ng avatar at prop. Sa set ng world, kasama rin ang `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` at mga type ng Unity na para lang sa world (`Graphics`, `ComputeShader`, `Input`, ...). Kapag tumawag ang module ng prop o avatar sa isang bagay na para lang sa world, pinapalitan ang tawag ng stub na walang ginagawa at nagbabalik ng default na value. May isa pang limitasyon sa avatar. Sa kasalukuyang build ng laro, nagti-throw ng exception ang bawat miyembrong nagsasagawa ng pagsusuri ng access, kaya pumapalya roon ang karamihan ng mga tawag sa Unity. Nasa [Mga Halimbawa para sa Context ng Avatar](/wasm/examples/avatar/) ang mga detalye.

Sinusunod ng lahat ng halimbawa ang modelo ng [Mga pahintulot](/wasm/permissions/). Para makapagsulat ka, dapat nasa sarili mong content ang target. May mga tawag ding nangangailangan ng partikular na context ng may-ari.

## Kaugnay na dokumentasyon

Nasa [Paggawa ng script](/wasm/authoring/) ang buong proseso. Nasa [Mga event](/wasm/events/) ang mga pangalan ng method na hinahanap sa build, at sa [Pangkalahatang gabay sa API](/wasm/api/) mo makikita kung saan hahanapin ang mga type na gamit sa bawat halimbawa.
