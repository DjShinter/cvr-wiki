---
title: Mga halimbawa sa context ng world
description: "Mga kakayahan ng WASM script sa world bukod sa nagagawa sa prop, mga limitasyon nito at kumpletong talaan ng mga halimbawang laro."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Pinakamaraming kakayahan ang mga script sa world. Bukod sa lahat ng magagamit sa mga prop, kasama rito ang `FileStorage` (kung may pahintulot ng manlalaro), `WorldPermissions`, `WorldSettings`, paggawa ng mga object sa runtime at mga type ng Unity na para lamang sa world. Maaari ding baguhin ang anumang object sa sariling scene ng world. Sa world pinakaangkop ang karamihan ng mga laro dahil kailangan ng mga ito ng naka-save na progreso at shared na state para sa lahat.

## Mga kakayahan ng script ng world [#what-world-scripts-can-do]

Nagagawa ng script sa world ang lahat ng kayang gawin ng script sa prop. Kasama na rito ang paggalaw at pagbabago ng mga setting sa paggalaw ng lokal na manlalaro gamit ang `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` at iba pa), pag-respawn gamit ang `LocalPlayer.Respawn()` at paglipat ng mga portal gamit ang `Portal.SetPosition` at `SetRotation`. Nasa ibaba ang mga kakayahang para lamang sa world.

Para sa naka-save na data ng bawat manlalaro sa bawat world, may `FileStorage`. Kailangang payagan ng manlalaro ang `FileStorageApiAllowed` at, sa kasalukuyang build ng laro, ang `FileStorageReadRawFiles` din bago makagawa ng bagong file. Humihingi ng pahintulot ang `WorldPermissions.Request(...)` sa manlalaro para sa user identity, storage ng file o HTTPS access, at ipinapaalam ng `OnWorldPermissionsChanged` ang pinili ng manlalaro. Gumagana ang `WorldSettings.SetPropVisibility` at `WorldSettings.SetPlayerVisibility`. Sa kopya ng CCK ng `WorldSettings`, nasa loob lamang ng comment ang `SetPropUsability`, `SetPenVisibility` at `SetPenUsability`, kaya wala ang mga ito sa Unity at sa module ng script. Hindi mako-compile ang script na tumatawag sa mga ito. May `World.GetCurrentWorld()`, pero sa kasalukuyang build ng laro, naglalabas ito ng exception (makikita ang `NotImplementedException` sa log ng laro), gayundin ang `Name` at `ContentId`.

Kayang basahin at baguhin ng script sa world ang anumang object sa scene ng world, gumawa ng mga object gamit ang `Instantiate`, `AddComponent`, `new GameObject()` at `new Material(...)`, at gumamit ng `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` at `RenderParams`.

Maaari ring baguhin ng script sa world ang input ng manlalaro. Sa loob ng method na pinangalanang `OnInputReady()`, pinapalitan ng mga value na itinakda gamit ang `CVRInput.Set*` ang input ng manlalaro para sa frame na iyon. Sa labas ng `OnInputReady` at sa mga prop at avatar, walang epekto ang mga isinusulat na value.

## Mga limitasyon ng script ng world [#what-world-scripts-still-cannot-do]

Hindi mababago ng script sa world ang mga prop o avatar kahit nasa world ang mga ito. Content ito ng ibang tao, at naglalabas ng exception ang pagsulat sa mga ito na nagsasaad na hindi sariling content ang target. Bukod dito ang pag-alis ng prop. Binubura ng `prop.Destroy()` ang prop na na-spawn ng lokal na manlalaro, at itinatago ang prop ng iba sa client na ito lamang, katulad ng pagpili sa Hide sa menu. Tumatakbo ang script sa world sa bawat client, kaya kapag tinawag ito sa lahat ng client, mawawala ang prop para sa lahat ([CVR API](/wasm/api/cvr-bindings/#prop)). Hindi rin nito maigalaw ang ibang manlalaro. Sariling lokal na manlalaro lamang ang kayang igalaw ng bawat client, kaya magpadala ng mensahe at hayaang ang client ng nasabing manlalaro ang maggalaw sa sarili nitong manlalaro.

Hindi ito makagagawa ng mga portal o makapag-spawn ng mga prop, at wala itong access sa file system o network sa labas ng `FileStorage` at `Networking`. Kabilang sa mga pahintulot sa world ang HTTPS Requests, pero walang API sa kasalukuyang module ng CCK para makapagpadala ng ganoong request ang mga script. Nabu-build ang `[DefaultExecutionOrder]` pero walang epekto sa kasalukuyang CCK, kaya hindi nito itinatakda ang pagkakasunod-sunod ng sariling mga script o anupamang code. Kung mahalaga ang pagkakasunod-sunod, tawagin ang isang script mula sa isa pa.

## Mga angkop na paraan [#patterns-that-work]

Humingi ng pahintulot nang isang beses sa `Start` at iproseso ang sagot sa `OnWorldPermissionsChanged`, na tumatakbo dala ang mga naka-save na pagpili sa pag-load ng world at sa tuwing maglalapat ang manlalaro ng mga bagong pagpili.

Para sa shared na state gaya ng score, turn o phase ng laro, magtalaga ng isang manlalarong may awtoridad. Hindi magagamit ang `Networking.GetInstanceOwner()` para rito sa kasalukuyang build ng laro dahil wala itong ibinabalik na aktuwal na manlalaro. Kaya pinipili ng bawat client ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`, at pare-pareho ang napipili nilang manlalaro (nasa [Networking](/wasm/networking#authority-patterns) ang helper function). Sa bawat natatanggap na mensahe, tiyaking ang inaasahang may awtoridad ang nagpadala. I-pack ang mga mensahe gamit ang `BufferWriter` at basahin gamit ang `BufferReader`. Mas maliit at mas tiyak ang format ng tag na isang byte at ilang value kaysa JSON.

Muling isinusulat ng `FileStorage.WriteFile` ang buong file, kaya mag-save sa mahahalagang event o sa takdang oras gamit ang timer. Huwag mag-save sa bawat frame. Ganoon din sa HUD, isulat ang text kapag nagbago ang state, at huwag sa bawat frame. Kapag natapos na ang laro, ibalik sa dati ang mga binago sa manlalaro gamit ang `LocalPlayer.CharacterController.Reset()` o `ResetOverrideGravity()`.

## Mga karaniwang pagkakamali [#common-mistakes]

Iwasan ang gawaing walang takdang hangganan sa loob ng iisang event, gaya ng paghahanap sa mahahabang listahan ng mga manlalaro o paggawa ng malalaking pansamantalang object sa bawat frame. May budget sa oras ang bawat tawag sa script, mula 10 hanggang 200 ms sa world. Kapag lumampas ang tawag sa budget, itinitigil ito at may error sa log ng laro. Nasa [Mga limitasyon](/wasm/limits/) ang mga bilang at nasa [Bilis ng mga WASM script](/wasm/performance/) ang mga paraan upang manatili sa loob ng mga limitasyong ito.

Hindi kailanman tinatawag ang `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` at `OnGUI`. Hindi magagamit sa mga script ang `[RuntimeInitializeOnLoadMethod]` ng Unity at ang `[WasmRuntimeInitializeOnLoadMethod]` ng CCK, at hindi mabu-build ang mga ito. Kaya ilagay ang code para sa pagsisimula sa `Awake` o `Start`.

Binibilang ng `Time.time` ang mga segundong lumipas mula nang magsimula ang laro, kaya hindi ito angkop sa pagsukat ng oras sa pagitan ng mga session o sa paghahambing ng oras ng mga client. Gamitin ang `DateTimeOffset.UtcNow`, na nagbibigay ng totoong oras sa UTC sa loob ng mga script.

## Pagsubok sa mga script ng world [#testing-world-scripts]

Nilo-load ng Build & Test sa builder ng CCK ang world sa sariling client. Magagamit ito sa pagsubok ng single-player na logic, mga save at prompt para sa pahintulot. Para sa anumang gumagamit ng networking, i-upload ang world at sumali sa parehong instance mula sa pangalawang client (ibang manlalaro o pangalawang account). Upang i-reset ang mga naka-save na file at mga pagpili ng pahintulot para sa isang world, burahin ang folder nito sa loob ng `%LOCALAPPDATA%\ChilloutVR\WorldData\`, gaya ng nakasaad sa [05: Notepad na may storage ng file](../05-file-storage-notepad.md). Sarili ang world ID na ginagamit ng Build & Test, kaya hiwalay ang folder nito sa folder ng na-upload na world.

## Mga halimbawa sa seksiyong ito [#examples-in-this-section]

| Halimbawa | Mekanika ng laro |
|---------|---------------|
| [Larong clicker](/wasm/examples/world/clicker/) | Pag-iipon gamit ang iisang button, na may naa-unlock kapag naabot ang mga takdang bilang. |
| [Larong idle](/wasm/examples/world/idle/) | Pag-ipon ng mga resource batay sa oras, kasama ang offline na progreso. |
| [Visual novel o storyboard](/wasm/examples/world/visual-novel/) | Sumasangang daloy ng dialog na unti-unting nagpapakita ng text. |
| [Larong turn-based](/wasm/examples/world/turn-based/) | Larong nasa grid para sa dalawang manlalaro, kung saan sinusuri ng isang may awtoridad ang bawat galaw. |
| [RPG](/wasm/examples/world/rpg/) | Mga stat, pag-level up, pag-save at pag-load para sa single-player. |
| [RPG na naka-sync sa network](/wasm/examples/world/networked-rpg/) | Multiplayer na bersiyon kung saan isang may awtoridad ang namamahala sa party. |

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) ang modelo ng access at sa [Mga pahintulot sa world](/wasm/world-permissions/) ang mga pagpili ng manlalaro. Para sa save data, tingnan ang [Storage ng file](/wasm/file-storage/), at para sa mga mensahe sa pagitan ng mga client, tingnan ang [Networking](/wasm/networking/).
