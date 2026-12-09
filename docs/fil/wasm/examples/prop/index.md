---
title: Mga halimbawa sa context ng prop
description: "Saklaw at mga limitasyon ng WASM script sa prop, kasama ang mga paraang angkop sa context na ito."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Tumatakbo ang script ng prop sa bawat client na naglo-load nito. Pinapayagan ng pagsusuri sa saklaw ang pagsulat sa sariling hierarchy ng prop, samantalang tinatanggihan ang pagsulat sa world, mga avatar o ibang prop. Sa client ng nag-spawn, `Self` ang context ng may-ari, kaya sa client lamang na iyon maaaring alisin ng script ang prop. Nire-reset ang buong state ng script kapag nag-despawn ang prop.

## Mga kakayahan ng script ng prop [#what-prop-scripts-can-do]

Maaaring magbasa at magsulat ang script ng prop sa sariling hierarchy nito. Tumatanggap ito ng mga event sa lifecycle at physics ng Unity at mga event sa laro gaya ng `OnPlayerJoined`, `OnPropSpawned` at `OnPropDespawned`. Para naman sa sariling mga collider ng prop, tumatanggap ang script ng `OnPlayerTriggerEnter(Player)` at iba pang trigger at collision event ng manlalaro.

Tawagin ang `Prop.GetCurrentProp().GetSpawner()` upang matukoy kung sinong manlalaro ang nag-spawn ng prop, o suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` upang malaman kung ang lokal na manlalaro ang nag-spawn. Maaaring tawagin ng script ang `Prop.Destroy()` sa sarili nitong prop mula sa client ng nag-spawn.

Kasama ang `LocalPlayer` at `LocalPlayer.CharacterController` sa mga binding na magagamit kapwa sa prop at world, kaya maaaring itulak sa ere ng prop na gaya ng jump pad ang lokal na manlalaro. Maaari ring magpadala at tumanggap ang script ng mga mensahe sa network gamit ang `WasmScripting.Networking`, at basahin ang `CVR.CVRInput` upang makuha ang mga value ng input ng lokal na user sa client na iyon. Inililista sa [Gabay sa pag-script ng prop](../../prop-scripting.md) ang bawat magagamit na member at ipinapakita kung paano magpuntirya, magbasa ng mga click at mag-raycast.

## Mga limitasyon ng script ng prop [#what-prop-scripts-cannot-do]

Para lamang sa world ang mga binding ng `FileStorage`, `WorldPermissions`, `WorldSettings` at `World`, kaya mga stub na walang ginagawa ang mga tawag sa mga ito sa prop module. Hindi rin magagamit ang mga type ng Unity na para lamang sa world (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), maliban sa isang overload ng `Graphics.DrawMeshInstanced` at sa `RenderParams.lightProbeProxyVolume`. Limitado rin ang paggawa ng object sa script ng prop dahil mga stub ang `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` at mga constructor ng texture. Magagamit ang `new PhysicMaterial(...)` at ang overload ng `new Texture2D(...)` na may walong argument dahil binibigyan ng laro ang prop ng binding para sa dalawa sa pamamagitan ng mga import para sa compatibility sa Unity 2022.

Hindi maaaring tawagin ang `Prop.Destroy()` sa client ng manlalarong nakakakita sa prop dahil kailangan ng binding ang context ng may-ari na `Self`. Ang VM ng nag-spawn at mga world script lamang ang maaaring tumawag dito. Hanggang sa hierarchy ng root ng prop ang saklaw ng pagbabago sa mga transform, at hindi maaaring magsulat ng input ang script ng prop dahil sa VM lamang ng world nagkakabisa ang `CVRInput.Set*`.

## Mga angkop na paraan [#patterns-that-work]

Matutukoy sa `WasmUtils.GetOwnerContext()` kung ang lokal na manlalaro ang nag-spawn ng prop. `Self` ang ibinabalik sa client ng nag-spawn at `Other` sa lahat ng iba pang client. Lagyan ng `[WasmSerialized]` ang state ng bawat prop na kailangang maipasa mula sa Inspector patungo sa runtime. Dahil tawag sa host ang `prop.GetRootTransform()` at `prop.GetRootObject()`, i-cache ang mga resulta sa `Start`.

Para sa state na naka-sync sa network, ibigay ang awtoridad sa nag-spawn at ipasuri sa ibang client ang nagpadala bago ilapat ang mga natanggap na mensahe. Maaaring matagal nang naka-load ang prop sa client ng nag-spawn bago mag-load ang kopya nito sa ibang client, kaya sa `Start`, ipahingi sa bagong naka-load na kopya ang kasalukuyang state mula sa nag-spawn.

## Mga karaniwang pagkakamali [#common-mistakes]

Nawawala ang state kapag nag-despawn ang prop dahil bagong VM ang ginagamit sa muling pag-spawn at walang storage API ang mga prop.

Nati-trigger ang `OnPropSpawned` sa bawat prop na nag-spawn sa client na iyon, kaya gamitin ang `Start` para sa pagsisimula ng mismong prop kung saan tumatakbo ang script.

Kapag ginamit sa prop, nagbabalik ng mga default na value nang walang exception ang mga tawag na para lamang sa world, kaya maaaring matakpan ang isang bug. Suriin ang listahan sa [Mga halimbawa sa context ng world](../world/index.md) bago mag-port ng code mula sa world. Sa loob lamang ng iisang VM itinatakda ng `[DefaultExecutionOrder]` ang pagkakasunod ng mga WASM behaviour, kaya hindi nito mababago kung kailan tatakbo ang script kaugnay ng Unity.

## Halimbawa sa gabay [#included-in-this-book]

Sa [Prop na Dice Roller](/wasm/examples/prop/dice-roller/), ang nag-spawn ang nagro-roll ng dado at iisa ang resultang nakikita ng lahat. Hinihingi ng mga client na mas huling nag-load ng prop ang kasalukuyang numerong nasa ibabaw ng dado.

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions/) ang modelo ng access, at nakalista sa [Mga Event](/wasm/events/#prop-events) ang mga signature ng mga event ng prop. Saklaw ng [Networking](/wasm/networking/) ang mga paraan ng pagbibigay ng awtoridad sa may-ari, at nasa [Mga Host Function ng CVR](/wasm/api/cvr-bindings/#prop) ang eksaktong pangalan ng mga binding.
