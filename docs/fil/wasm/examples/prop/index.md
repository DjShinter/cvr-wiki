---
title: Mga Halimbawa para sa Context ng Prop
description: "Mga kayang gawin at mga limitasyon ng WASM script sa prop, at mga paraang puwede mong gamitin."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Tumatakbo ang prop script sa bawat client na naglo-load ng prop. Pumapasa sa pagsusuri ng saklaw ang mga write sa sariling hierarchy ng prop. Kapag sa world, avatar o ibang prop ang write, tinatanggihan ito. Ang client ng nag-spawn ang may context ng may-ari na `Self` at siya lang ang makakapag-destroy ng prop. Nire-reset ang buong state ng script kapag nag-despawn ang prop.

## Mga kayang gawin ng prop script

Puwedeng magbasa at magsulat ang prop script sa sarili nitong hierarchy. Tumatanggap ito ng mga lifecycle at physics event ng Unity at mga event sa laro gaya ng `OnPlayerJoined`, `OnPropSpawned` at `OnPropDespawned`. Sa sarili nitong mga collider, tumatanggap din ito ng `OnPlayerTriggerEnter(Player)` at iba pang trigger at collision event ng manlalaro.

Para malaman kung sino ang nag-spawn, tawagin ang `Prop.GetCurrentProp().GetSpawner()`. Para malaman kung ang client na ito ang nag-spawn, suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Sa client ng nag-spawn, puwedeng tawagin ng script ang `Prop.Destroy()` sa sarili nitong prop.

Kasama ang `LocalPlayer` at `LocalPlayer.CharacterController` sa set ng mga binding na pareho sa prop at world. Kaya puwedeng patalsikin ng prop na gaya ng jump pad ang lokal na manlalaro. Puwede ring magpadala at tumanggap ang prop ng mga mensahe sa network gamit ang `WasmScripting.Networking` at basahin ang `CVR.CVRInput`, na naglalaman ng mga value ng input ng user sa client na ito. Nakalista sa [Gabay sa Pag-script ng Prop](../../prop-scripting.md) ang bawat miyembrong puwedeng gamitin sa prop at kung paano magpuntirya, magbasa ng mga click at mag-raycast.

## Mga limitasyon ng prop script

May mga binding lang sa world para sa `FileStorage`, `WorldPermissions`, `WorldSettings` at `World`. Sa prop module, mga stub na walang ginagawa ang mga tawag na ito. Para lang din sa world ang ilang type ng Unity (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) at ang paglikha ng mga object. Mga stub sa prop ang `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` at lahat ng constructor ng texture.

Kailangan ng binding ng `Prop.Destroy()` ang context ng may-ari na `Self`. Kaya ang VM ng nag-spawn at mga world script lang ang puwedeng tumawag dito. Hanggang sa root ng prop lang ang saklaw ng script sa pagbabago ng mga transform. Para lang sa mga VM ng world ang pagsulat ng input gamit ang `CVRInput.Set*`.

## Mga paraang puwedeng gamitin

Gamitin ang `WasmUtils.GetOwnerContext()` para malaman kung ikaw ang nag-spawn. `Self` ang sagot sa client ng nag-spawn at `Other` sa lahat ng iba pa. Lagyan ng `[WasmSerialized]` ang state ng bawat prop na gusto mong dalhin mula sa Inspector papunta sa runtime. Mga tawag sa host ang `prop.GetRootTransform()` at `prop.GetRootObject()`, kaya i-cache ang mga resulta nito sa `Start`.

Para sa state na sini-sync sa network, ibigay ang awtoridad sa nag-spawn at ipasuri sa ibang client kung sino ang nagpadala bago nila ilapat ang natanggap na mensahe. Maaaring mas huli nang mag-load ang kopya ng ibang nakakakita sa prop kaysa sa kopya ng nag-spawn. Sa `Start`, ipahingi sa kopyang iyon ang kasalukuyang state mula sa nag-spawn.

## Mga karaniwang pagkakamali

Nawawala ang state kapag nag-despawn ang prop. Bagong VM ang nakukuha nito kapag na-spawn ulit, at walang storage API ang mga prop.

Nati-trigger ang `OnPropSpawned` sa bawat prop na nag-spawn sa client na ito. Gamitin ang `Start` para sa pagsisimula ng sarili mong prop.

Tahimik na nagbabalik ng mga default na value ang mga tawag na para lang sa world kapag ginamit sa prop. Puwede nitong matakpan ang bug, kaya tingnan ang listahan sa [Context ng World](../world/index.md) bago ka mag-port ng code mula sa world. Sa iisang VM lang itinatakda ng `[DefaultExecutionOrder]` ang pagkakasunod ng mga WASM behaviour.

## Mga halimbawa sa gabay na ito

Sa [Dice Roller](/wasm/examples/prop/dice-roller/), ang nag-spawn ang nagro-roll at iisa ang resultang nakikita ng lahat. Hinihingi ng mga client na nahuling mag-load ang numerong nasa ibabaw ng dice.

## Kaugnay na mga page

Nasa [Mga Pahintulot](/wasm/permissions/) ang model ng access at nasa [Mga Event](/wasm/events/#prop-events) ang mga signature ng prop event. Nasa [Networking](/wasm/networking/) ang mga paraan ng pagbibigay ng awtoridad sa may-ari at nasa [Mga Host Function ng CVR](/wasm/api/cvr-bindings/#prop) ang eksaktong pangalan ng mga binding.
