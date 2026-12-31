---
title: Port ng AAChair
description: Port sa CVR WASM ng AAChair ni Kamishiro (VRChat Udon) na gumagamit ng mga upuan ng CCK kapalit ng mga station at nag-a-adjust ayon sa taas ng avatar kapalit ng pag-angkop ayon sa mga bone.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

Ang AAChair ay upuan sa VRChat na kusang nag-a-adjust ng taas ayon sa avatar gamit ang mga posisyon ng bone sa paa, ibabang bahagi ng binti at hita. Walang station API o access sa mga bone ng remote na manlalaro sa CVR WASM, kaya pumapalit sa station ang action na Sit At Position ng CVR Interactable, na ang mga event para sa upuan ang tumatawag sa script. Pumapalit naman sa pagkalkula batay sa mga bone ang linear na offset na nakabatay sa taas ng lokal na manlalaro mula sa `Player.GetCurrentHeight()`.

## Pag-andar ng orihinal na AAChair [#what-the-original-does]

1. Kapag na-click ng manlalaro ang upuan, tini-trigger ng `Interact()` ang `UseAttachedStation()`.
2. Kinukuha ng `OnStationEntered` ang ownership, nagba-broadcast ng "disable collider" at itinatakda sa true ang isang bool sa `Animator`.
3. Sa bawat `LateUpdate` habang nakaupo ang manlalaro, kinakalkula ang pinakamababang `y` sa apat na bone sa ibabang bahagi ng binti at ang pinakamababang `z` sa apat na bone sa paa. Ginagamit ang mga value na iyon para makuha ang offset ng posisyon ng upuan at itakda ang enter point ng station.
4. Ipinapadala ng `[UdonSynced]` ang offset sa mga remote na manlalarong nakakakita sa upuan upang pareho ang makita nilang posisyon nito.

## Paraan ng pag-port [#port-strategy]

| Orihinal | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Action na Sit At Position ng CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (scalar na value lamang) |
| Pag-angkop ayon sa bawat bone | Linear na offset na `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → muling pag-sync | Parehong pangalan ng event sa WASM (karaniwang method) |

## Pagkabit ng mga component [#wiring]

1. Idagdag ang `AutoAdjustSeat` sa root ng upuan.
2. Magdagdag ng collider at `CVR Interactable` sa upuan. Lagyan ito ng trigger na On Interact Down na may action na Sit At Position, itakda ang Sitting Location ng action sa child na `enterPoint`, at ikonekta ang event na On Enter Seat nito sa `AutoAdjustSeat.OnSitClicked` at ang On Exit Seat sa `OnStandClicked`. Sinusundan ng upuan ang Sitting Location nito, kaya kapag ginalaw ng script ang `enterPoint`, kasabay na gagalaw ang nakaupong manlalaro. Sa client lamang ng manlalarong umuupo o tumatayo tumatakbo ang dalawang event, kaya ang client na iyon ang nagkakalkula at nagba-broadcast ng offset.
3. I-assign ang `Animator` at ang transform na `enterPoint` (ang child na itinakda bilang Sitting Location).
4. Itakda ang `referenceHeight` sa taas na itinuturing na angkop para sa nakaupong avatar. Kinokontrol ng `verticalGain` kung gaano kalaki ang ibababa ng upuan para sa mga avatar na hindi gaanong matangkad.

## Pagsubok sa script [#test-it]

Para sa world ang script ng upuan. I-upload ang world at sumali gamit ang dalawang client dahil ipinapadala sa lahat ang posisyon ng upuan.

1. Umupo sa unang client. Tataas o bababa ang upuan ayon sa taas ng avatar, at makikita rin ng pangalawang client ang parehong posisyon ng upuan.
2. Tumayo. Babalik ang upuan sa rest position nito sa parehong client.
3. Pasalihin ang isa pang client habang may nakaupo. Matatanggap nito ang kasalukuyang posisyon ng upuan mula sa may awtoridad.

## Pinagmulan [#source]

Ang script ay [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Muling bina-broadcast dito ng may awtoridad ang kasalukuyang state ng upuan sa `OnPlayerJoined` upang pareho ang makita ng mga manlalarong sumali kalaunan. Walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, kaya bawat client ang pumipili ng may awtoridad, ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`. Iisang manlalaro ang napipili sa lahat ng client.
