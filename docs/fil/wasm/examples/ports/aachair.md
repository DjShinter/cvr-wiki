---
title: Port ng AAChair
description: Port ng AAChair ni Kamishiro (VRChat Udon) sa CVR WASM na gumagamit ng CCK seat at nag-a-adjust batay sa taas ng avatar kapalit ng station at pagsukat sa mga bone.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

Ang AAChair ay upuan sa VRChat na kusang nag-a-adjust ng taas para bumagay sa avatar. Tinitingnan nito ang posisyon ng mga bone ng paa, binti at hita. Walang station API o access sa mga remote na bone sa CVR WASM, kaya gumagamit ang port ng CCK `CVRSeat` na nakakabit sa pamamagitan ng mga UnityEvent nito. Kapalit ng pagkalkula gamit ang mga bone, linear ang offset at nakabatay ito sa `Player.GetCurrentHeight()` ng lokal na manlalaro.

## Ginagawa ng orihinal

1. Kini-click ng manlalaro ang upuan, at tini-trigger ng `Interact()` ang `UseAttachedStation()`.
2. Kinukuha ng `OnStationEntered` ang pagmamay-ari, nagba-broadcast ng "disable collider" at nagse-set sa true ng bool sa `Animator`.
3. Sa bawat `LateUpdate` habang nakaupo ang manlalaro, kinukuha nito ang pinakamababang `y` sa apat na bone ng binti at ang pinakamababang `z` sa apat na bone ng paa. Ginagamit nito ang mga iyon para kalkulahin ang offset ng posisyon ng upuan at itakda ang enter point ng station.
4. Ipinapadala ng `[UdonSynced]` ang offset sa mga remote na client para pare-pareho ang posisyon ng upuan na nakikita nila.

## Paraan ng pag-port

| Orihinal | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (scalar lang) |
| Pag-fit batay sa bawat bone | Linear na offset na `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → pag-resync | Parehong pangalan ng event sa WASM (karaniwang method) |

## Pagkabit ng mga component

1. Ilagay ang `AutoAdjustSeat` sa root ng upuan.
2. Magdagdag ng CCK `CVRSeat` sa parehong GameObject. Ikabit ang UnityEvent na **On Enter Seat** sa `AutoAdjustSeat.OnSitClicked` at ang **On Exit Seat** sa `OnStandClicked`. Sa client lang ng manlalarong umuupo o tumatayo tinatawag ng `CVRSeat` ang mga ito, kaya ang client na iyon ang nagkakalkula at nagba-broadcast ng offset.
3. I-assign ang `Animator` at ang transform na `enterPoint` (ang child na ginagawang anchor ng upuan).
4. Itakda ang `referenceHeight` sa taas ng avatar na gusto mong gawing batayan kapag nakaupo ito. Kinokontrol ng `verticalGain` kung gaano kalaki ang ibababa ng upuan para sa mabababang avatar.

## Source code

Nasa [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) ang script. Sa `OnPlayerJoined`, bina-broadcast ulit ng may awtoridad ang kasalukuyang state ng upuan para tumugma rin ang makikita ng mga nahuling sumali. Walang totoong manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, kaya sariling pumipili ang bawat client ng may awtoridad. Pinipili nila ang manlalarong may pinakamababang network ID mula sa `Player.GetAllPlayers()`, na pareho sa bawat client.
