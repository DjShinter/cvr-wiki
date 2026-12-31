---
title: Port ng OpenFlight
description: Port sa CVR WASM ng OpenFlight ni Mattshark89 (VRChat Udon) na nagpapanatili sa logic ng flight mode at nag-aalis ng pag-angat sa pagaspas na nakabatay sa velocity ng kamay.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

Sa OpenFlight, nakabatay ang pag-angat sa pagbabago ng posisyon ng kamay. Tinutukoy ng script ang pagaspas at naglalapat ng pataas na impulse na proporsyonal sa bilis ng kamay. Walang magagamit na mga transform ng kamay sa mga script sa CVR WASM kaya hindi matutularan ang ganitong paraan ng paglipad sa pagaspas. Pinanatili sa port ang logic na nagpapasya kung sino ang maaaring lumipad at kung kailan (ang state machine na `FlightMode`, pagtukoy sa mga avatar na nasa allowlist at mga hook na `CanFly` / `CannotFly`) at idinagdag bilang pamalit ang `SimpleHoverFlight` na gumagamit ng mga axis ng `CVRInput`.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Bahagi | Suporta sa port | Mga detalye |
| --- | --- | --- |
| Enum na `FlightMode` + state machine | Oo | Kapareho ng orihinal |
| Allowlist ng `AvatarDetection` | Oo | Ginagamit ang `Player.GetWornAvatar().GetContentId()` kapalit ng avatar ID ng VRChat |
| Pag-toggle ng child na GameObject gamit ang `SwitchFlight(bool)` | Oo | Parehong paraan ng paggamit ng `SetActive(bool)` |
| Pag-angat sa pagaspas gamit ang `WingFlightPlusGlide` | Hindi | Kailangan ang velocity ng kamay, na hindi magagamit |
| Paglipad sa VR lamang | Bahagya | Walang direktang katumbas ang `IsUserInVR()`, ngunit laging nagbabalik ang `LocalPlayer.GetPlaySpaceOffset()` ng `Vector3.zero` sa desktop (sa VR, nagbabalik ito ng offset ng playspace na hindi zero), kaya gamitin iyon bilang palatandaan. Sa natatanging kaso ng user na nasa VR at eksaktong nasa sentro ng tracking, zero rin ang makukuhang value hanggang sa gumalaw ang user. |
| JSON na allowlist ng mga avatar na dina-download sa runtime | Hindi | Kabilang ang pahintulot na HTTPS Requests sa mga pahintulot sa world, ngunit walang API sa kasalukuyang module ng CCK para makagawa ng mga request ang script |

## Paraan ng pag-port [#port-strategy]

May tatlong kinakailangang runtime script ang orihinal (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) at marami pang helper para sa UI, integration at pag-log. Tatlo rin ang script sa port. Nasa `OpenFlight` ang state machine at mga koneksiyon, na pareho pa rin ang ayos. Pinanatili sa `AvatarDetection` ang public na entry point na `ReevaluateFlight()`, at nasa Inspector ang allowlist bilang static na `string[]`. Pumapalit ang `SimpleHoverFlight` sa `WingFlightPlusGlide`. Binabasa nito ang `CVRInput.Movement` at mga button na `Jump` / `Sprint` at itinatakda ang velocity gamit ang `LocalPlayer.CharacterController.SetVelocity()`, ayon sa rotation mula sa `LocalPlayer.CharacterController.GetRotation()`.

Hindi na kasama ang lahat ng iba pang bahagi (`PoolController`, `PlayerInfoStore`, ang UI stack, integration ng `CyanPlayerObjectPool`). Para sa pag-sync ng mga player pool ng VRChat ang mga script na iyon at walang direktang katumbas sa CVR.

## Pagkabit ng mga component [#wiring]

1. Idagdag ang `OpenFlight` sa isang walang lamang root object (kailangang 1 ang scale sa world space).
2. Idagdag ang `SimpleHoverFlight` sa isang child na GameObject at i-assign ang child na iyon sa `OpenFlight.wingedFlight`.
3. Idagdag ang `AvatarDetection` sa isa pang GameObject, ikonekta ito sa `OpenFlight.avatarDetection`, punan ang `flightWhitelist` ng mga content ID ng avatar at i-drag ang object na `OpenFlight` sa field na Open Flight ng `AvatarDetection`, dahil walang ginagawa ang `ReevaluateFlight` kapag walang laman ang field na ito.
4. Tawagin ang `avatarDetection.ReevaluateFlight()` kapag nagpalit ng avatar ang manlalaro. Walang natatanggap na event ang script sa pagpapalit ng avatar, kaya tawagin ito mula sa button, timer o `OnPlayerRespawned`.

## Pagsubok sa script [#test-it]

Para sa world ang script na OpenFlight at pinapayagan lamang nito ang paglipad sa VR. Sa pagsisimula nito, itinuturing na desktop ang zero na offset ng playspace, kaya lumilipat ito sa Off at wala nang mababago ang `ReevaluateFlight` pagkatapos. Para sa Build & Test sa desktop, lagyan muna ng check ang Ignore VR Check sa `OpenFlight`. Pagkatapos, isuot ang avatar na may content ID na nasa `flightWhitelist` at tawagin ang `ReevaluateFlight` (halimbawa, mula sa button). Mae-enable ang paglipad, at mapapagalaw nang pataas at pababa ang manlalaro gamit ang jump at sprint, habang sa mga movement key kinokontrol ang direksiyon. Lumipat sa avatar na wala sa listahan, tawagin muli ang `ReevaluateFlight`, at madi-disable ang paglipad.

## Pinagmulan [#source]

Ang mga script ng port ay [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) at [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
