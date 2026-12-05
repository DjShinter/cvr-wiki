---
title: Mga Halimbawa para sa Context ng World
description: "Mga dagdag na kayang gawin ng WASM script sa world kumpara sa prop, ang mga limitasyon nito, at ang buong koleksiyon ng mga halimbawang laro."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Kumpleto ang set ng mga binding ng world script. Kasama rito ang lahat ng nasa prop, pati ang `FileStorage` (kung may pahintulot), `WorldPermissions`, `WorldSettings`, `World` at mga type ng Unity na para lang sa world. Pumapasa sa pagsusuri ng saklaw ang mga write kung bahagi ng naka-load na scene ng world ang target na object. Karamihan ng mga laro ay akma sa world dahil kailangan nila ng storage na nagtatagal sa pagitan ng mga session at ng shared na state na pinamamahalaan ng may awtoridad.

## Mga kayang gawin ng world script

Kaya ng world script ang lahat ng nagagawa ng prop script. Puwede rin nitong igalaw at i-adjust ang galaw ng lokal na manlalaro sa `LocalPlayer.CharacterController` gamit ang `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` at iba pa. Nire-respawn ng `LocalPlayer.Respawn()` ang manlalaro.

Gamitin ang `FileStorage` para sa save data ng bawat world. Kailangan nito ang `FileStorageApiAllowed` at, para makagawa ng file sa kasalukuyang build ng laro, ang `FileStorageReadRawFiles`. Humihingi ang `WorldPermissions.Request(...)` ng pahintulot mula sa user para sa identity, HTTP o storage. Gumagana ang `WorldSettings.SetPropVisibility` at `WorldSettings.SetPlayerVisibility`. Wala pang host binding ang iba pang method ng `WorldSettings` sa mga stub ng CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`), kaya wala silang ginagawa. Puwedeng basahin ng world script ang `World.GetCurrentWorld().Name` at `ContentId`.

Puwedeng magbasa at magsulat ang script ng mga transform sa scene ng world (saklaw na `Self`), maglipat ng portal gamit ang `Portal.SetPosition` / `SetRotation`, at gumamit ng `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` at `RenderParams`.

Gumagana ang pagsulat ng input gamit ang `CVRInput.Set*` sa loob ng method na `OnInputReady()`. Kinokopya ng mga VM ng world ang mga value pabalik sa laro pagkatapos mismo ng event na iyon. Kailangan ang method para makopya ang mga value.

## Mga limitasyon ng world script

External na content ang mga avatar, kaya hindi pumapasa sa pagsusuri ng saklaw ang mga pagbabago sa hierarchy ng remote na avatar. Sariling lokal na manlalaro lang din ang kayang igalaw ng bawat client. Para magalaw ang ibang manlalaro, magpadala ng mensahe para ang client niya mismo ang magpagalaw sa kanya.

Hindi puwedeng gumawa ng portal o mag-spawn ng prop ang world script. Hanggang sa mga ibinibigay ng `FileStorage`, `Networking` at pahintulot sa HTTP lang ang access nito sa file system at network. Sa loob lang ng isang VM nagtatakda ng pagkakasunod ng mga behaviour ang `[DefaultExecutionOrder]`. Kaya hindi mo nito mababago kung kailan tatakbo ang mga script mo kaugnay ng mga system ng Unity o CVR.

## Mga paraang puwedeng gamitin

Humingi ng mga pahintulot nang isang beses sa `Start` at suriin ulit ang mga ito sa `OnWorldPermissionsChanged`.

Kapag may shared na state gaya ng score, turn o phase ng laro, bigyan ng awtoridad ang isang manlalaro. Walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Piliin sa bawat client ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()` para iisa ang mapili ng lahat (nasa [Networking](/wasm/networking#authority-patterns) ang helper function). Sa bawat natanggap na mensahe, tiyaking ang inaasahan mong may awtoridad ang nagpadala (ang napiling manlalaro o isang partikular na manlalaro). I-pack ang mga mensahe gamit ang `BufferWriter` at basahin ang mga ito gamit ang `BufferReader`. Mas compact at mas pare-pareho ang resulta ng tag na isang byte at ilang primitive na value kaysa sa JSON.

Isinusulat ulit ng `FileStorage.WriteFile` ang buong file. Mag-save lang sa mahahalagang event o gumamit ng timer na magre-reset sa bawat sunod-sunod na pagbabago. Sa HUD, i-update lang ang TMP text kapag nagbago ang state. Kapag natapos ang laro, i-reset ang binago mo sa manlalaro gamit ang `LocalPlayer.CharacterController.Reset()` o `ResetOverrideGravity()`.

## Mga karaniwang pagkakamali

Iwasan ang mga gawaing walang takdang limitasyon sa bawat frame, gaya ng paghahanap sa listahan ng mga manlalaro o paggawa ng mga pansamantalang object. May epoch budget ang bawat tawag mula sa host papunta sa guest (50 ms para sa mga VM ng world sa kasalukuyang build ng laro). Nagti-trap ang VM kapag naubos iyon. Nasa [Performance](/wasm/performance/) kung paano manatili sa loob ng budget.

Hindi dini-dispatch ang `OnApplicationQuit` at iba pang event na hindi pinapayagan. Hindi rin patatakbuhin ng `[RuntimeInitializeOnLoadMethod]` ng Unity ang code mo. Gamitin ang `Start` o ang `[WasmRuntimeInitializeOnLoadMethod]` ng CCK.

Nire-reset ang `Time.time` kasabay ng scene. Gamitin ang `DateTimeOffset.UtcNow` para sukatin ang lumipas na oras sa pagitan ng mga session.

## Mga halimbawa sa gabay na ito

| Halimbawa | Ipinapakita |
|---------|---------------|
| [Clicker](/wasm/examples/world/clicker/) | Larong iisang button ang pinipindot para tumaas ang bilang at may naa-unlock sa mga takdang bilang. |
| [Idle](/wasm/examples/world/idle/) | Pag-ipon ng resources batay sa oras, kasama ang offline na progreso. |
| [Visual Novel](/wasm/examples/world/visual-novel/) | Diyalogong sumasanga ayon sa mga pinili at text na unti-unting ipinapakita. |
| [Turn-based](/wasm/examples/world/turn-based/) | Larong nasa grid para sa dalawang manlalaro, kung saan iisang awtoridad ang nagva-validate ng bawat galaw. |
| [RPG](/wasm/examples/world/rpg/) | Mga stat, pag-level up, pag-save at pag-load para sa isang manlalaro. |
| [Networked RPG](/wasm/examples/world/networked-rpg/) | Bersyon para sa maraming manlalaro kung saan iisang awtoridad ang namamahala sa party. |

## Kaugnay na mga page

Nasa [Mga Pahintulot](/wasm/permissions/) ang model ng access at nasa [Mga Pahintulot ng World](/wasm/world-permissions/) ang mga feature na kailangang aprubahan ng user. Para sa save data, tingnan ang [Storage ng File](/wasm/file-storage/). Para sa pagpapalitan ng mensahe ng mga client, tingnan ang [Networking](/wasm/networking/).
