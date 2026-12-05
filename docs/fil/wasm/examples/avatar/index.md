---
title: Mga Halimbawa para sa Context ng Avatar
description: "Mga kayang gawin at mga limitasyon ng WASM script sa avatar sa kasalukuyang build ng laro, at mga paraang puwede mong gamitin."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Tumatakbo ang avatar script sa bawat client na naglo-load ng avatar, kasama ang client ng nakasuot nito. Pareho ang set ng mga binding na gamit ng avatar at prop module, kaya mga stub na walang laman ang `FileStorage`, `WorldPermissions`, `WorldSettings` at `World` sa avatar. Sa kasalukuyang build ng laro, walang script context ang root ng avatar, kaya nagti-throw ng exception ang bawat tawag na nagsasagawa ng pagsusuri ng access. Basahin ang susunod na seksiyon bago ka mag-build ng anumang gagana sa avatar.

## Kasalukuyang lagay sa 4.0.3-Preview.2-WASM

Sa kasalukuyang build ng laro, sa mga root lang ng `CVRSpawnable` (prop) at `CVRWorld` (world) nag-a-assign ng context ang `CVRScriptContext`. `None` ang nakukuha ng root ng avatar (`CVRAvatar`) para sa context ng object at ng may-ari. Kaya nagti-throw ng `WasmAccessDeniedException` ang bawat binding na nagsasagawa ng pagsusuri ng access. Walang tinutugmang kinakailangang may-ari ang `None`, kahit `Any`.

Sakop nito ang lahat ng miyembro ng Unity maliban sa `Debug.Log*`, `Object.ToString` at `Object.GetHashCode`. Kaya nagti-throw ng exception ang `transform.position`, `Time.time` at `GetComponent`, pati ang mga sinusuring tawag sa CVR gaya ng `Player.GetUsername`, `LocalPlayer.Respawn` at `Avatar.SetCollisionExcludeLayers`. Wala sa saklaw na `Self` ang mga object sa loob ng avatar, kaya tinatanggihan ang mga write gaya ng `GameObject.SetActive` sa sariling mga child ng avatar. `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa halip na `Self` o `Other`.

Gumagana pa rin ang mga tawag na walang pagsusuri ng access. Kasama rito ang `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, ang iba pang getter ng `Player`, `Avatar`, `AvatarPoint`, `Prop` at `Portal`, ang `LocalPlayer.PlayerObject`, ang mga getter ng `LocalPlayer.CharacterController` at ang pagbasa sa `CVRInput`. Puwede mong matukoy kung sino ang nakasuot sa paghahambing ng `Avatar.GetCurrentAvatar().GetWearer()` at `LocalPlayer.PlayerObject`, dahil parehong walang pagsusuri ng access ang mga tawag na iyon.

Gumagana ang mga tawag sa `Networking`, pero limitado ang naaabot ng mga ito. Mula sa pangalan ng root object ang network ID. Sa client ng nakasuot, `_PLAYERLOCAL` ang player object niya. Sa iba, user ID niya ang nakikita nilang pangalan. Kaya iba ang ID ng kopya ng avatar sa client ng nakasuot kumpara sa lahat ng ibang kopya. Walang nakakarating na mensahe mula sa nakasuot sa ibang kopya, at wala ring mensaheng nakakarating sa kopya ng nakasuot. Nasa [Networking](/wasm/networking/#batching-and-flushing) kung paano ginagamit ang ID.

Nakasaad sa bawat page ng [Reperensiya ng mga type](/wasm/api/types/) kung aling mga miyembro ang gumagana sa avatar. Subukan ang mga avatar script sa kasalukuyang client bago ka umasa sa mga ito. Ang iba pang bahagi ng page na ito at ang mga halimbawa ay naglalarawan kung paano gagamitin ang mga avatar script kapag gumagana na ang mga context ng avatar.

## Mga dapat magawa ng avatar script

Ganito ang disenyo para sa avatar script. Sa kasalukuyang build ng laro, nagti-throw pa ng exception ang mga tawag sa hierarchy sa ibaba at `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa lahat ng client.

Nagbabasa at nagsusulat ang avatar script sa sarili nitong hierarchy, kasama ang `transform`, mga child na `GameObject` at mga component ng mga iyon. Tumutugon ito sa mga lifecycle event ng Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) at sa mga trigger at collision event sa sarili nitong mga collider. Puwede rin itong makinig sa mga event sa laro gaya ng `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (nagti-trigger kapag nagbago ang may-ari ng instance, bagaman walang totoong manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro) at `OnInputReady`.

Tinutukoy ng script ang nakasuot gamit ang `WasmUtils.GetOwnerContext()`, na dapat magbalik ng `Self` sa client ng nakasuot at `Other` sa mga remote na client na nakakakita sa avatar. Nagpapadala at tumatanggap ito ng mga mensahe sa network gamit ang `WasmScripting.Networking`. Sa kasalukuyang build ng laro, walang koneksiyon ang kopya ng nakasuot sa ibang kopya. Nagbabasa ito ng input gamit ang `CVR.CVRInput`. Galing palagi sa lokal na user ang mga value, at sa mga VM ng world lang ume-epekto ang pagsusulat gamit ang `CVRInput.Set*`.

## Mga hindi kayang gawin ng avatar script

Walang binding para sa avatar ang `FileStorage`, `WorldPermissions`, `WorldSettings` at `World`, kaya walang ginagawa ang mga tawag sa mga ito at walang lumalabas na error. Wala rin ang mga type ng Unity na para lang sa world (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`).

Walang mababagong object ang avatar script sa labas ng sariling root ng avatar dahil bagsak ito sa pagsusuri ng saklaw. Sa mga VM lang ng world nagti-trigger ang `OnWorldPermissionsChanged`, kaya hindi ito natatanggap ng avatar script.

## Mga paraan para makasunod sa mga limitasyon

Sa kasalukuyang build ng laro, `None` ang resulta ng `WasmUtils.GetOwnerContext()` sa avatar, kaya laging bagsak ang check na `== Self`. Para matukoy ang nakasuot, ikumpara nang isang beses ang `Avatar.GetCurrentAvatar().GetWearer()` at `LocalPlayer.PlayerObject` sa `Start` at i-cache ang resulta.

Ilagay sa prop ang kailangang makita o i-sync sa network. Ang prop na nakakabit sa avatar gamit ang `CVR Attachment` ay puwedeng tumawag ng `SetActive` sa sarili nitong mga child at mag-sync sa ibang client. Para sa simpleng toggle, sapat na ang Advanced Settings ng avatar at wala kang kailangang script.

Tumatakbo sa bawat client ang cosmetic code. Kung may logic na dapat isang beses lang tumakbo, sa client ng nakasuot mo ito patakbuhin. Gamitin ang check sa itaas bago patakbuhin ang mabigat na code o logic na nagpapasya para sa lahat. Ganoon din sa input. Sa remote na client, mula sa user ng client na iyon ang `CVRInput`, kaya ang nakasuot lang ang dapat kumilos batay sa input niya.

Ikabit ang UI sa mga `public` na method na may `[ExternallyVisible]` gamit ang mga persistent na UnityEvent. Lagyan ng `[WasmSerialized]` ang mga private na field na may state na itinatakda sa Inspector, gaya ng toggle state o index ng accessory.

## Mga karaniwang pagkakamali

Bagsak sa pagsusuri ng saklaw ang pagbabago ng state ng world mula sa avatar script. Bagsak din ang pagsusulat sa mga transform ng ibang content kahit may reference ka sa mga iyon. Kahit sa pagbasa, nakadepende ka sa mask ng saklaw ng bawat binding.

Walang storage API para sa avatar, kaya habang naka-load lang ang avatar mananatili ang state. Hindi rin dini-dispatch ang `OnApplicationQuit`, `OnGUI` at `OnApplicationFocus` (nasa [Mga event](/wasm/events/) ang mga event na puwede mong gamitin sa avatar).

## Kasamang halimbawa

Ipinapakita sa [Pag-toggle ng Accessory](/wasm/examples/avatar/accessory-toggle/) kung paano mag-toggle ng mga accessory sa kasalukuyang build ng laro. Puwede kang gumamit ng toggle sa Advanced Settings na walang script o ng prop na may script. Kumakabit ang prop sa avatar at sini-sync ang nakikitang accessory sa lahat.

## Kaugnay na dokumentasyon

Nasa [Mga pahintulot](/wasm/permissions/) ang modelo ng access, nasa [Networking](/wasm/networking/) ang pagpapadala sa ibang client, at nasa [CVR Input](/wasm/api/cvr-input/) ang mga tuntunin sa pagbasa at pagsulat ng input.
