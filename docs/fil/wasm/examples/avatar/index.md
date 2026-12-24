---
title: Mga halimbawa sa context ng avatar
description: "Saklaw at mga limitasyon ng WASM script sa avatar sa kasalukuyang build ng laro, kasama ang mga paraang magagamit sa ilalim ng mga limitasyong iyon."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Sa bawat client na naglo-load ng avatar tumatakbo ang script nito, kasama ang client ng gumagamit ng avatar. Iisang set ng mga binding ang gamit ng module ng avatar at ng prop, kaya mga stub na walang ginagawa ang `FileStorage`, `WorldPermissions`, `WorldSettings` at `World` sa avatar. Higit sa lahat, walang script context ang mga root ng avatar sa kasalukuyang build ng laro, kaya naglalabas ng exception ang bawat tawag na nagsasagawa ng pagsusuri ng access. Basahin ang susunod na seksiyon bago mag-build ng anumang gagana sa avatar.

## Kasalukuyang suporta sa 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

Sa kasalukuyang build ng laro (public-scripting 2026-12-08, build 27217775, ang stable release na 2026.4.0 na may suporta sa scripting), sa mga root lang ng `CVRSpawnable` (prop) at `CVRWorld` (world) nagtatalaga ng context ang `CVRScriptContext`. Parehong `None` ang context ng object at ng may-ari para sa root ng avatar (`CVRAvatar`). Kaya naglalabas ng `WasmAccessDeniedException` ang bawat binding na nagsasagawa ng pagsusuri ng access. Hindi tumutugma ang `None` sa anumang hinihinging context ng may-ari, kahit sa `Any`.

Sumasailalim sa pagsusuri ng access ang lahat ng member ng Unity maliban sa `Debug.Log*`, `Object.ToString` at `Object.GetHashCode`. Kaya naglalabas ng exception ang `transform.position`, `Time.time` at `GetComponent`, pati ang mga tawag sa CVR na may pagsusuri, gaya ng `Player.GetUsername`, `LocalPlayer.Respawn` at `Avatar.SetCollisionExcludeLayers`. Hindi kinikilalang nasa saklaw na `Self` ang mga object sa loob ng avatar, kaya tinatanggihan ang mga operasyong nagsusulat, gaya ng `GameObject.SetActive` sa mga child ng mismong avatar. `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa halip na `Self` o `Other`.

Gumagana pa rin ang mga tawag na walang pagsusuri ng access, kabilang ang `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, ang iba pang getter ng `Player`, `Avatar`, `AvatarPoint`, `Prop` at `Portal`, ang `LocalPlayer.PlayerObject`, ang mga getter ng `LocalPlayer.CharacterController` at ang pagbasa sa `CVRInput`. Para matukoy kung ang lokal na manlalaro ang gumagamit ng avatar, paghambingin ang resulta ng `Avatar.GetCurrentAvatar().GetWearer()` at ang `LocalPlayer.PlayerObject`, dahil parehong walang pagsusuri ng access ang dalawang tawag.

Gumagana ang mga tawag sa `Networking`, ngunit limitado kung aling mga kopya ang puwedeng magpalitan ng mensahe. Mula sa pangalan ng root object ang network ID, at magkaiba ang pangalan ng player object depende sa client. Sa client ng gumagamit ng avatar, `_PLAYERLOCAL` ang pangalan, samantalang user ID ng gumagamit ang pangalan sa lahat ng ibang client. Dahil dito, iba ang network ID ng kopya sa client ng gumagamit ng avatar sa ID ng lahat ng ibang kopya. Hindi nakararating sa ibang kopya ang mga mensahe mula sa gumagamit, at hindi rin nakararating sa kopya ng gumagamit ang mga mensaheng para rito. Ipinaliliwanag sa [Networking](/wasm/networking/#batching-and-flushing) kung paano ginagamit ang ID.

Minamarkahan sa bawat pahina ng [Reperensiya ng mga type](/wasm/api/types/) ang mga member na gumagana sa avatar. Subukan muna sa kasalukuyang client ang anumang script na gagamitin sa avatar. Inilalarawan sa natitirang bahagi ng pahinang ito at sa mga halimbawa ang nilalayong paggana kapag gumagana na ang mga context ng avatar. Iba pa ang aktuwal na paggana sa kasalukuyang build.

## Nilalayong paggana ng script sa avatar [#what-avatar-scripts-are-meant-to-do]

Ang disenyo ng mga script sa avatar ang inilalarawan dito. Sa kasalukuyang build ng laro, naglalabas pa ng exception ang mga tawag sa hierarchy na binabanggit sa seksiyong ito, at `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa bawat client.

Nagbabasa at nagsusulat ang script sa sariling hierarchy ng avatar, saklaw ang `transform`, ang mga child na `GameObject` at ang mga component ng mga ito. Tumutugon ang script sa mga lifecycle event ng Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) pati sa mga trigger at collision event sa mga collider ng avatar. Puwede rin itong makinig sa mga event sa laro gaya ng `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (nangyayari kapag nagpalit ang may-ari ng instance, bagaman walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro) at `OnInputReady`.

Natutukoy ng script kung aling client ang sa gumagamit ng avatar gamit ang `WasmUtils.GetOwnerContext()`, na idinisenyong magbalik ng `Self` sa client ng gumagamit at `Other` sa mga client ng mga remote na manlalarong nakakakita sa avatar. Ginagamit ang `WasmScripting.Networking` upang magpadala at tumanggap ng mga mensahe sa network, bagaman sa kasalukuyang build ng laro ay hindi pa nakapagpapalitan ng mensahe ang kopya sa client ng gumagamit at ang ibang mga kopya. Sa pagbasa gamit ang `CVR.CVRInput`, laging mula sa lokal na user ang mga value, samantalang sa mga VM lang ng world nagkakabisa ang pagsulat gamit ang `CVRInput.Set*`.

## Mga hindi suportadong operasyon sa avatar [#what-avatar-scripts-cannot-do]

Dahil walang binding para sa avatar ang `FileStorage`, `WorldPermissions`, `WorldSettings` at `World`, walang epekto o abiso kapag tinawag ang mga ito. Hindi rin magagamit ang mga type ng Unity na para lang sa world (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Dumaraan sa pagsusuri ng access ang overload ng `Graphics.DrawMeshInstanced` at ang `RenderParams.lightProbeProxyVolume` na nasa prop linker. Kaya naglalabas ang mga ito ng exception sa avatar, gaya ng mga pangalan mula sa Unity 2022 (`Rigidbody.velocity`, `PhysicMaterial` at iba pa) na gumagana na sa prop.

Tinatanggihan sa pagsusuri ng saklaw ang anumang pagtatangka ng script na baguhin ang mga object sa labas ng root ng sarili nitong avatar. Hindi rin natatanggap ng script sa avatar ang `OnWorldPermissionsChanged` dahil sa mga VM lang ng world nangyayari ang event na ito.

## Mga paraan sa ilalim ng kasalukuyang limitasyon [#working-with-these-limits]

Dahil `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa avatar sa kasalukuyang build ng laro, hindi kailanman matutupad ang kondisyong `== Self`. Upang matukoy kung ang lokal na manlalaro ang gumagamit ng avatar, paghambingin ang resulta ng `Avatar.GetCurrentAvatar().GetWearer()` at ang `LocalPlayer.PlayerObject` nang isang beses sa `Start` at i-cache ang resulta ng paghahambing.

Mas angkop ang prop para sa anumang kailangang makita o i-sync sa network. Kapag ikinabit ang prop sa avatar gamit ang `CVR Attachment`, puwedeng gamitin ng prop ang `SetActive` sa sarili nitong mga child at mag-sync sa pagitan ng mga client. Para sa simpleng toggle, sapat na ang Advanced Settings ng avatar at hindi na kailangan ng script.

Tumatakbo sa bawat client ang code na para sa hitsura ng avatar, samantalang sa client ng gumagamit ng avatar dapat tumakbo ang logic na kailangang mangyari nang isang beses lang. Gamitin ang paghahambing sa itaas upang sa client lang ng gumagamit tumakbo ang mabigat na code o ang logic na may awtoridad. Ganoon din sa input. Sa client ng remote na manlalarong nakakakita sa avatar, mula sa manlalarong iyon ang `CVRInput`, kaya sa client lang ng gumagamit ng avatar dapat kumilos ang script batay sa input.

Gumamit ng mga persistent na UnityEvent para ikabit ang UI sa mga `public` na method na may `[ExternallyVisible]`. Lagyan ng `[WasmSerialized]` ang mga private na field na naglalaman ng state na itinakda sa Inspector, gaya ng toggle state o index ng accessory.

## Mga karaniwang pagkakamali [#common-mistakes]

Tinatanggihan sa pagsusuri ng saklaw ang pagbabago sa state ng world mula sa script ng avatar. Gayundin ang mangyayari kapag sinubukang magsulat sa mga transform ng ibang content kahit may reference sa mga iyon. Maging ang pagbasa ay nakadepende sa mask ng saklaw ng bawat binding.

Dahil walang storage API para sa avatar, mananatili ang state habang naka-load lang ang avatar. Hindi rin dini-dispatch ang `OnApplicationQuit`, `OnGUI` at `OnApplicationFocus`. Nakalista sa [Mga Event](/wasm/events/) ang mga event na magagamit sa avatar.

## Kasamang halimbawa [#included-in-this-book]

Ipinapakita sa [Avatar: Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/) ang dalawang paraan sa kasalukuyang build ng laro. Puwedeng gumamit ng toggle sa Advanced Settings na walang script o magkabit sa avatar ng prop na may script para makita ng lahat ang parehong accessory.

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions/) ang modelo ng access, sa [Networking](/wasm/networking/) ang pagpapadala ng mensahe sa ibang client at sa [CVR Input](/wasm/api/cvr-input/) ang mga tuntunin sa pagbasa at pagsulat ng input.
