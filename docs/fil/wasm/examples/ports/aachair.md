---
title: Port ng AAChair
description: Sa port sa CVR WASM ng AAChair ni Kamishiro (VRChat Udon), upuan ng CCK ang pumapalit sa station at taas ng avatar ang batayan sa pag-adjust ng upuan.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

Kusang inaangkop ng AAChair ang taas ng upuan sa avatar sa VRChat batay sa mga posisyon ng bone sa paa, ibabang bahagi ng binti at hita. Dahil walang station API sa CVR WASM at walang access sa mga bone ng remote na manlalaro, ginagamit ng port ang `CVRSeat` ng CCK kapalit ng station at ikinakabit ito sa script gamit ang mga UnityEvent nito. Pinalitan din ang pagkalkula batay sa mga bone ng linear na offset na nakabatay sa taas na ibinabalik ng `Player.GetCurrentHeight()` para sa lokal na manlalaro.

## Pag-andar ng orihinal na AAChair [#what-the-original-does]

1. Kapag na-click ng manlalaro ang upuan, tini-trigger ng `Interact()` ang `UseAttachedStation()`.
2. Kinukuha ng `OnStationEntered` ang ownership ng upuan, nagba-broadcast ng utos na i-disable ang collider at nagtatakda sa true ng isang bool sa `Animator`.
3. Sa bawat `LateUpdate` habang nakaupo ang manlalaro, kinukuha ng script ang pinakamababang `y` sa apat na bone sa ibabang bahagi ng binti at ang pinakamababang `z` sa apat na bone ng paa. Mula sa dalawang value na ito, kinakalkula ng script ang offset ng upuan at itinatakda ang enter point ng station.
4. Sini-sync ng `[UdonSynced]` ang offset sa mga client ng mga manlalarong nakakakita sa upuan upang pare-pareho ang makita nilang posisyon.

## Paraan ng pag-port [#port-strategy]

| Orihinal | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (scalar na value lang) |
| Pag-angkop ng upuan ayon sa bawat bone | Linear na offset na `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → muling pag-sync | Kapangalan na event sa WASM (karaniwang method) |

## Pagkabit ng mga component [#wiring]

1. Idagdag ang `AutoAdjustSeat` sa root ng upuan.
2. Sa parehong GameObject, idagdag ang `CVRSeat` ng CCK, saka ikabit ang UnityEvent na **On Enter Seat** sa `AutoAdjustSeat.OnSitClicked` at ang **On Exit Seat** sa `OnStandClicked`. Sa client lang ng manlalarong umuupo o tumatayo tinatawag ng `CVRSeat` ang mga UnityEvent na ito, kaya ang client ding iyon ang nagkakalkula at nagba-broadcast ng offset.
3. I-assign ang `Animator` at ang transform na `enterPoint`, ang child na nagsisilbing anchor ng upuan.
4. Bilang `referenceHeight`, itakda ang taas na itinuturing na angkop para sa nakaupong avatar. Ang `verticalGain` ang nagtatakda kung gaano kalaki ang ibababa ng upuan para sa mga avatar na hindi gaanong matangkad.

## Pinagmulan [#source]

Sa script na [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs), muling bina-broadcast ng client na may awtoridad ang kasalukuyang state ng upuan sa `OnPlayerJoined` upang pareho rin ang makita ng mga manlalarong sumali kalaunan. Dahil walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, bawat client ang pumipili kung sino ang may awtoridad. Iisa ang napipili ng lahat ng client, ang manlalarong may pinakamababang network ID sa listahang ibinabalik ng `Player.GetAllPlayers()`.
