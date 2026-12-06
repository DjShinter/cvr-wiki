---
title: Port ng OpenFlight
description: Pinanatili sa port sa CVR WASM ng OpenFlight ni Mattshark89 (VRChat Udon) ang logic ng flight mode, at inalis ang pag-angat sa pagaspas na nakabatay sa velocity ng kamay.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

Sa OpenFlight, sinusundan ng script ang pagbabago sa posisyon ng mga kamay upang matukoy ang pagaspas, saka naglalapat ng pataas na impulse na proporsyonal sa bilis ng kamay. Dahil walang magagamit na transform ng kamay ang mga script sa CVR WASM, hindi matutularan ang ganitong paraan ng pag-angat. Pinanatili sa port ang logic na nagtatakda kung sino ang maaaring lumipad at kung kailan, kasama ang state machine na `FlightMode`, ang pagsusuri sa allowlist ng mga avatar at ang mga hook na `CanFly` / `CannotFly`. Idinagdag bilang pamalit ang `SimpleHoverFlight`, na kumukuha ng input mula sa mga axis ng `CVRInput`.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Bahagi | Suporta sa port | Mga detalye |
| --- | --- | --- |
| Enum na `FlightMode` at state machine | Oo | Kapareho ng orihinal. |
| Allowlist ng `AvatarDetection` | Oo | Kinukuha sa `Player.GetWornAvatar().GetContentId()` ang ID na ginagamit kapalit ng avatar ID ng VRChat. |
| Pag-toggle sa child na GameObject gamit ang `SwitchFlight(bool)` | Oo | Ginagamit pa rin ang `SetActive(bool)` sa parehong paraan. |
| Pag-angat sa pagaspas gamit ang `WingFlightPlusGlide` | Hindi | Kailangan ang velocity ng kamay, na hindi makukuha ng script. |
| Paglipad sa VR lamang | Bahagya | Walang direktang katumbas ang `IsUserInVR()`, ngunit puwedeng gamiting palatandaan na laging `Vector3.zero` ang ibinabalik ng `LocalPlayer.GetPlaySpaceOffset()` sa desktop mode, samantalang karaniwang iba sa zero ang offset ng playspace sa VR. Kung eksaktong nasa sentro ng tracking ang user na nasa VR, zero rin ang ibinabalik hanggang sa gumalaw ang user. |
| Pag-download sa runtime ng JSON na allowlist para sa mga avatar | Hindi | May HTTP flag sa mga pahintulot ng world (`HttpApiAllowed`). Kung kailangan ang pag-download, ang creator ang magdaragdag nito. |

## Paraan ng pag-port [#port-strategy]

Tatlong runtime script ang kailangan sa orihinal (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), na may kasama pang maraming helper para sa UI, integration at pag-log. Tatlo rin ang script ng port. Nasa `OpenFlight` pa rin ang state machine at mga koneksiyon sa parehong ayos. Nasa `AvatarDetection` pa rin ang public na entry point na `ReevaluateFlight()`, at nasa Inspector ang allowlist bilang static na `string[]`. Pinalitan ng `SimpleHoverFlight` ang `WingFlightPlusGlide`. Binabasa nito ang `CVRInput.Movement` at ang mga button na `Jump` / `Sprint`, saka itinatakda ang velocity gamit ang `LocalPlayer.CharacterController.SetVelocity()`. Iniikot ang velocity ayon sa rotation na ibinabalik ng `LocalPlayer.CharacterController.GetRotation()`.

Hindi na isinama ang iba pang bahagi (`PoolController`, `PlayerInfoStore`, ang UI stack at ang integration ng `CyanPlayerObjectPool`) dahil pang-sync ang mga ito sa mga player pool ng VRChat at wala silang direktang katumbas sa CVR.

## Pagkabit ng mga component [#wiring]

1. Idagdag ang `OpenFlight` sa isang walang lamang root object na may scale na 1 sa world space.
2. Idagdag ang `SimpleHoverFlight` sa isang child na GameObject, saka i-assign ang child na iyon sa `OpenFlight.wingedFlight`.
3. Sa ibang GameObject, idagdag ang `AvatarDetection` at i-assign ito sa `OpenFlight.avatarDetection`. Punan ang `flightWhitelist` ng mga content ID ng avatar.
4. Kapag nagpalit ng avatar ang manlalaro, tawagin ang `avatarDetection.ReevaluateFlight()`. Dahil walang natatanggap na event ang script sa pagpapalit ng avatar, gamitin ang button, timer o `OnPlayerRespawned` para tawagin ang method.

## Pinagmulan [#source]

Binubuo ang port ng [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) at [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
