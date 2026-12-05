---
title: Port ng OpenFlight
description: Port ng OpenFlight ni Mattshark89 (VRChat Udon) sa CVR WASM na pinapanatili ang logic ng flight mode at inaalis ang flap model na nakabatay sa velocity ng kamay.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

Sa OpenFlight, umaangat ang manlalaro batay sa pagbabago ng posisyon ng mga kamay. Dinedetect ng script ang flap at nagbibigay ito ng pataas na impulse na proporsyonal sa bilis ng kamay. Walang transform ng kamay na magagamit ng mga script sa CVR WASM, kaya hindi magagaya ang flap model na iyon. Pinanatili ng port ang logic na nagpapasya kung sino ang puwedeng lumipad at kung kailan (ang state machine na `FlightMode`, ang pagsusuri sa allowlist ng avatar at ang mga hook na `CanFly` / `CannotFly`). Idinagdag ang `SimpleHoverFlight` bilang pamalit na pinapagana ng mga axis ng `CVRInput`.

## Mga bahaging puwedeng i-port

| Bahagi | Puwedeng i-port? | Mga detalye |
| --- | --- | --- |
| Enum na `FlightMode` + state machine | Oo | Pareho sa orihinal |
| Allowlist ng `AvatarDetection` | Oo | `Player.GetWornAvatar().GetContentId()` ang ginagamit kapalit ng avatar ID ng VRChat. |
| Pag-toggle ng child na GameObject gamit ang `SwitchFlight(bool)` | Oo | Pareho ang paggamit sa `SetActive(bool)`. |
| Pag-angat sa bawat flap gamit ang `WingFlightPlusGlide` | Hindi | Kailangan ang velocity ng kamay, na hindi mabasa ng script. |
| Paglipad sa VR lang | Bahagya | Walang direktang katumbas ang `IsUserInVR()`. Laging `Vector3.zero` ang ibinabalik ng `LocalPlayer.GetPlaySpaceOffset()` sa desktop mode (sa VR, may playspace offset na iba sa zero), kaya puwede mo itong gamiting palatandaan. Kapag eksakto sa sentro ng tracking ang user na naka-VR, zero rin ang makukuha hanggang sa gumalaw siya. |
| JSON na allowlist ng avatar na dina-download sa runtime | Hindi | May HTTP flag ang mga pahintulot ng world (`HttpApiAllowed`). Ikaw na ang magdagdag ng pag-download kung kailangan mo ito. |

## Paraan ng pag-port

May tatlong runtime script na kailangan mo sa orihinal (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), kasama ang marami pang helper para sa UI, integration at pag-log. Tatlo rin ang script ng port. Pareho pa rin ang ayos ng state machine at mga koneksiyon sa `OpenFlight`. Nasa `AvatarDetection` pa rin ang public na entry point na `ReevaluateFlight()`, at makikita ang allowlist sa Inspector bilang static na `string[]`. Pinalitan ng `SimpleHoverFlight` ang `WingFlightPlusGlide`. Binabasa nito ang `CVRInput.Movement` at ang mga button na `Jump` / `Sprint`, tapos itinatakda ang velocity gamit ang `LocalPlayer.CharacterController.SetVelocity()` ayon sa rotation mula sa `LocalPlayer.CharacterController.GetRotation()`.

Nilaktawan ang lahat ng iba pa (`PoolController`, `PlayerInfoStore`, ang UI stack at ang integration ng `CyanPlayerObjectPool`). Para ang mga script na iyon sa pag-sync ng mga player pool ng VRChat at wala silang direktang katumbas sa CVR.

## Pagkabit ng mga component

1. Ilagay ang `OpenFlight` sa bakanteng root object (dapat 1 ang scale nito sa world space).
2. Ilagay ang `SimpleHoverFlight` sa isang child na GameObject at i-assign ang child na iyon sa `OpenFlight.wingedFlight`.
3. Ilagay ang `AvatarDetection` sa ibang GameObject, ikabit ito sa `OpenFlight.avatarDetection` at punan ang `flightWhitelist` ng mga content ID ng avatar.
4. Tawagin ang `avatarDetection.ReevaluateFlight()` kapag nagpalit ng avatar ang manlalaro. Walang natatanggap na event ang script kapag nagpalit ng avatar, kaya tawagin ito mula sa button, timer o `OnPlayerRespawned`.

## Source code

Ang mga script ng port ay [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) at [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
