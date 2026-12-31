---
title: Mga halimbawa sa context ng prop
description: "Mga kakayahan at limitasyon ng WASM script sa prop, kasama ang mga paraang angkop sa context na ito."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Tumatakbo ang script ng prop sa bawat client kung saan naka-load ang prop at pinapayagang tumakbo ang mga script nito (bilang default, ang client ng nag-spawn at ng mga kaibigan nito). Maaari nitong baguhin ang mga object sa loob ng sariling prop lamang at matukoy kung tumatakbo ito sa client ng nag-spawn. Nawawala ang buong state ng script kapag binura ang prop.

## Mga kakayahan ng script ng prop [#what-prop-scripts-can-do]

Maaaring magbasa at magbago ang script ng prop ng mga object sa ilalim ng sariling root. Tumatanggap ito ng mga event sa lifecycle at physics ng Unity, mga event sa laro gaya ng `OnPlayerJoined`, `OnPropSpawned` at `OnPropDespawned`, at `OnPlayerTriggerEnter(Player)` kasama ng iba pang trigger at collision event ng manlalaro sa sariling mga collider.

Tawagin ang `Prop.GetCurrentProp().GetSpawner()` upang matukoy kung sino ang nag-spawn. Suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para malaman kung nasa client ng nag-spawn ang kasalukuyang kopya. Ang context ay `Self` sa client ng nag-spawn at `Other` sa lahat ng iba pang client. Maaaring burahin ng kopya sa client ng nag-spawn ang sarili nitong prop gamit ang `Prop.Destroy()`.

Magagamit din sa mga prop ang `LocalPlayer` at `LocalPlayer.CharacterController`, kaya maaaring itulak sa ere ang lokal na manlalaro gamit ang prop na gaya ng jump pad. Maaaring magpadala at tumanggap ng mga mensahe sa network ang prop gamit ang `Networking`, at natatanggap ng bawat kopya ng parehong na-spawn na prop ang ipinapadala ng iba pang kopya. Mababasa rin nito ang `CVR.CVRInput`, na ang mga value ay palaging tumutukoy sa input ng manlalaro sa kasalukuyang client. Tinatalakay sa [Gabay sa pag-script para sa mga prop](../../prop-scripting.md) ang bawat kakayahan at ipinapakita kung paano magpuntirya, magbasa ng mga click at mag-raycast.

## Mga limitasyon ng script ng prop [#what-prop-scripts-cannot-do]

Para lamang sa world ang `FileStorage`, `WorldPermissions`, `WorldSettings` at `World`. Nako-compile ang mga tawag sa mga ito sa prop, ngunit wala silang ginagawa at nagbabalik sila ng mga default na value nang walang error. Para lamang din sa world ang paggawa ng mga object. Walang ginagawa sa prop ang `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` at karamihan sa mga constructor ng `Texture2D`. Kung dapat magbalik ng object ang isang tawag, nagbabalik ito ng object na hindi `null` ngunit iba sa hiniling na object. Isama na sa prop sa Unity ang lahat ng kailangan nito at gamitin ang `SetActive` upang i-on at i-off ang mga bahagi. Para lamang din sa world ang `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` at mga tawag sa `Graphics`, kaya basahin ang mga kontrol ng manlalaro gamit ang `CVRInput` sa halip na `Input`. Ang mga pagbubukod na gumagana sa prop ay ang `new PhysicMaterial(...)`, ang `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` na may walong argument at ang `Graphics.DrawMeshInstanced` na may labindalawang argument at nagtatapos sa `LightProbeProxyVolume`. Nakasaad sa bawat pahina ng [Reperensiya ng mga type](/wasm/api/types/) kung aling mga member ang gumagana sa prop.

Sa client lamang ng nag-spawn gumagana ang `Prop.Destroy()`. Sa ibang client, naglalabas ito ng exception na ang mensahe ay nagsasabing kailangan ang context ng may-ari na `Self`. Hindi rin maaaring baguhin ng script ng prop ang mga object sa labas ng sarili nitong prop (ang world, mga avatar o ibang prop), at walang epekto ang `CVRInput.Set*` sa prop dahil mga world script lamang ang maaaring magbago ng input ng manlalaro.

## Mga angkop na paraan [#patterns-that-work]

Basahin nang isang beses ang `WasmUtils.GetOwnerContext()` sa `Start` upang malaman kung ang lokal na manlalaro ang nag-spawn. Lagyan ng `[SerializeField]` ang mga private na field na kailangang itakda sa Inspector. Kung `[WasmSerialized]` lamang ang nakalagay, mananatili ang value mula sa code dahil hindi ipinapakita o sine-save ng Unity ang field. I-cache ang `prop.GetRootTransform()` at `prop.GetRootObject()` sa `Start` sa halip na kunin ang mga ito sa bawat frame.

Para sa state na dapat makita ng lahat, ibigay ang awtoridad sa nag-spawn at hayaang ilapat ng ibang kopya ang mga natanggap na mensahe pagkatapos lamang suriin ang nagpadala. Maaaring matagal nang naka-load ang kopya ng prop sa client ng nag-spawn bago mag-load ang kopya sa client ng ibang manlalaro, kaya mula sa sariling `Start` ng bagong kopya, ipahingi rito sa nag-spawn ang kasalukuyang state.

## Mga karaniwang pagkakamali [#common-mistakes]

Nawawala ang state ng prop kapag binura ang prop. Mula sa simula ang state ng prop na muling na-spawn at walang storage API ang mga prop.

Hindi nangangahulugang ang mismong prop ang bagong na-spawn kapag tinawag ang `OnPropSpawned`. Tinatawag ito para sa bawat prop na na-spawn habang tumatakbo ang script, kaya gamitin ang `Start` para sa pagsisimula ng sariling prop.

Hindi naglalabas ng exception sa prop ang mga tawag na para lamang sa world. Nagbabalik ang mga ito ng mga default na value nang walang abiso, kaya maaaring hindi mapansin ang isang bug. Suriin ang listahan sa [Mga halimbawa sa context ng world](../world/index.md) bago mag-port ng code mula sa world. Nako-compile rin ang `[DefaultExecutionOrder]` ngunit wala itong epekto sa kasalukuyang CCK, kaya direktang tawagin ang isang script mula sa isa pa kapag mahalaga ang pagkakasunod-sunod.

## Pagsubok sa script [#test-it]

Hindi nag-spawn ng mga prop ang Build & Test sa kasalukuyang build ng laro. Ipinapakita ng ChilloutVR ang "Loading local test prop" at walang lumilitaw. I-upload ang prop at i-spawn ito. Sapat na ito sa sariling client para sa logic na ang nag-spawn lamang ang nakakakita. Kailangan ang pangalawang client para sa anumang naka-sync. Sumali sa parehong instance mula sa pangalawang client, i-spawn ang prop sa isa at suriin kung ano ang nakikita sa kabila, pati pagkatapos sumali ulit ang kabilang client. Gumamit ng account na kaibigan ng nag-spawn o itakda sa Show ang filter na Scripts para sa mga prop sa client na iyon. Kung hindi, hindi tatakbo ang script ng prop sa pangalawang client.

## Mga halimbawa sa seksiyong ito [#examples-in-this-section]

Sa [Dice Roller](/wasm/examples/prop/dice-roller/), ang nag-spawn ang nagro-roll, iisa ang resultang nakikita ng lahat at hinihingi ng mga manlalarong sumali kalaunan ang kasalukuyang numero sa ibabaw ng dado.

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) ang modelo ng access, sa [Mga Event](/wasm/events/#prop-events) ang mga signature ng mga event ng prop, sa [Networking](/wasm/networking/) ang mga paraang nagbibigay ng awtoridad sa nag-spawn, at sa [CVR API](/wasm/api/cvr-bindings/#prop) ang mga member ng `Prop`.
