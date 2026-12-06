---
title: Mga halimbawa sa context ng world
description: "Mga dagdag na kakayahan ng WASM script sa world kumpara sa prop, ang mga limitasyon nito at ang kumpletong talaan ng mga halimbawang laro."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Kumpleto ang mga binding ng world script. Kasama ang lahat ng magagamit sa prop, pati ang `FileStorage` (kung may pahintulot), `WorldPermissions`, `WorldSettings`, `World` at ang mga type ng Unity na para lamang sa world. Pumapasa sa pagsusuri sa saklaw ang pagsusulat sa isang object kung bahagi ito ng naka-load na scene ng world. Mas angkop ang world sa karamihan ng mga laro dahil kailangan ng mga ito ng storage na nagpapanatili ng data sa pagitan ng mga session at ng shared na state na pinamamahalaan ng may awtoridad.

## Mga kakayahan ng script ng world [#what-world-scripts-can-do]

Bukod sa lahat ng nagagawa ng script ng prop, kayang igalaw ng script ng world ang lokal na manlalaro at itakda kung paano ito gagalaw gamit ang `LocalPlayer.CharacterController`. Kabilang sa mga magagamit na method ang `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` at iba pa. Maaaring i-respawn ang lokal na manlalaro gamit ang `LocalPlayer.Respawn()`.

Para sa save data ng bawat world, gamitin ang `FileStorage`, na nangangailangan ng `FileStorageApiAllowed`. Sa kasalukuyang build ng laro, kailangan din ang `FileStorageReadRawFiles` upang makagawa ng file. Gumamit ng `WorldPermissions.Request(...)` upang humingi ng pahintulot sa user para sa identity, HTTP o storage. Gumagana ang `WorldSettings.SetPropVisibility` at `WorldSettings.SetPlayerVisibility`, samantalang wala pang host binding ang iba pang method ng `WorldSettings` sa mga stub ng CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`), kaya wala pang ginagawa ang mga ito. Maaari ring basahin ng script ang `World.GetCurrentWorld().Name` at `ContentId`.

Maaaring basahin at baguhin ang mga transform sa scene ng world (saklaw na `Self`), ilipat o ikutin ang mga portal gamit ang `Portal.SetPosition` / `SetRotation`, at gamitin ang `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` at `RenderParams`.

Maaaring magsulat ng mga value ng input gamit ang `CVRInput.Set*` sa loob ng method na `OnInputReady()`. Kaagad pagkatapos ng event na iyon, kinokopya ng VM ng world ang mga value pabalik sa laro. Kung wala ang method, walang value na makokopya.

## Mga limitasyon ng script ng world [#what-world-scripts-still-cannot-do]

Hindi mababago ng script ng world ang hierarchy ng remote na avatar dahil content ito na hindi sakop ng world, kaya hindi ito pumapasa sa pagsusuri sa saklaw. Dahil sariling lokal na manlalaro lamang ang kayang igalaw ng bawat client, magpadala ng mensahe sa client ng ibang manlalaro upang ang client na iyon ang magpagalaw sa lokal na manlalaro nito.

Hindi makagagawa ng portal o makapag-spawn ng prop ang script ng world. Hanggang sa access na ibinibigay ng `FileStorage`, `Networking` at pahintulot sa HTTP lamang ang magagamit nito sa filesystem at network. Sa loob lamang ng iisang VM itinatakda ng `[DefaultExecutionOrder]` ang pagkakasunod ng pagpapatakbo ng mga behaviour, kaya hindi nito mababago kung kailan tatakbo ang mga script kaugnay ng mga system ng Unity o CVR.

## Mga angkop na paraan [#patterns-that-work]

Humingi ng pahintulot nang isang beses sa `Start`, saka suriin uli ang mga pahintulot sa `OnWorldPermissionsChanged`.

Bigyan ng awtoridad ang isang manlalaro sa shared na state, gaya ng score, turn o phase ng laro. Dahil walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, pinipili ng bawat client ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Sa ganitong paraan, iisang manlalaro ang napipili sa lahat ng client (nasa [Networking](/wasm/networking#authority-patterns) ang helper function). Sa bawat natatanggap na mensahe, tiyaking ang inaasahang may awtoridad ang nagpadala, awtomatiko man itong napili o tahasang itinalaga. Buuin ang mga mensahe gamit ang `BufferWriter` at basahin ang mga ito gamit ang `BufferReader`. Mas maliit ang mensaheng binubuo ng tag na isang byte at ilang value ng mga primitive na type kaysa sa JSON, at mas tiyak ang pagkaka-encode nito.

Dahil muling isinusulat ng `FileStorage.WriteFile` ang buong file, mag-save sa mahahalagang event o gumamit ng timer na nagsisimula muli sa bawat pagbabago bago mag-save. Iwasang mag-save sa bawat frame. Sa HUD, isulat ang text sa TMP kapag nagbago ang state, sa halip na gawin ito sa bawat frame. Kapag tapos na ang laro, ibalik sa dati ang mga binago sa manlalaro gamit ang `LocalPlayer.CharacterController.Reset()` o `ResetOverrideGravity()`.

## Mga karaniwang pagkakamali [#common-mistakes]

Iwasan ang mga gawaing walang takdang hangganan sa bawat frame, gaya ng paghahanap sa listahan ng mga manlalaro o paggawa ng mga pansamantalang object. May epoch budget ang bawat tawag mula sa host patungo sa guest (50 ms para sa mga VM ng world sa kasalukuyang build ng laro), at nagti-trap ang VM kapag naubos ang budget. Inilalarawan sa [Performance](/wasm/performance/) kung paano manatili sa loob ng limitasyong ito.

Hindi kailanman dini-dispatch ang `OnApplicationQuit` at iba pang event na hindi pinapayagan. Hindi rin tatakbo ang code na may attribute na `[RuntimeInitializeOnLoadMethod]` ng Unity. Gamitin ang `Start` o ang `[WasmRuntimeInitializeOnLoadMethod]` ng CCK.

Dahil nagre-reset ang `Time.time` kasabay ng scene, hindi ito angkop sa pagsukat ng aktuwal na oras. Gamitin ang `DateTimeOffset.UtcNow` upang masukat ang lumipas na oras sa pagitan ng mga session.

## Mga halimbawa sa gabay [#included-in-this-book]

| Halimbawa | Mekanika ng laro |
|---------|---------------|
| [Larong clicker](/wasm/examples/world/clicker/) | Pagpapataas ng bilang gamit ang iisang button, na may naa-unlock sa mga takdang bilang. |
| [Larong idle](/wasm/examples/world/idle/) | Pag-ipon ng mga resource habang lumilipas ang oras, kasama ang offline na progreso. |
| [Visual Novel o Storyboard](/wasm/examples/world/visual-novel/) | Dialog na may sumasangang daloy at text na unti-unting ipinapakita. |
| [Larong Turn-Based](/wasm/examples/world/turn-based/) | Larong nasa grid para sa dalawang manlalaro, kung saan iisang manlalarong may awtoridad ang sumusuri kung wasto ang bawat galaw. |
| [Larong RPG (single-player)](/wasm/examples/world/rpg/) | Mga stat, pag-level up, pag-save at pag-load para sa isang manlalaro. |
| [RPG na Naka-sync sa Network](/wasm/examples/world/networked-rpg/) | Bersiyon para sa maraming manlalaro kung saan isang manlalarong may awtoridad ang namamahala sa party. |

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions/) ang modelo ng access at sa [Mga Pahintulot ng World](/wasm/world-permissions/) ang mga kakayahang kailangang pahintulutan ng user. Para sa save data, tingnan ang [Storage ng File](/wasm/file-storage/), at para sa pagpapalitan ng mga mensahe ng mga client, tingnan ang [Networking](/wasm/networking/).
