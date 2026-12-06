---
title: Port ng PlayerPicker
description: Sa port ng PickingAvatarsUp ni Reimajo (VRChat Udon) sa CVR WASM, ang client ng binubuhat na manlalaro ang nagpapalapit dito sa nagbubuhat ayon sa mga mensahe sa network.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Para makabuhat ng ibang manlalaro, sinusukat ng orihinal na script ang layo ng kamay sa mga bone ng manlalarong iyon at tine-teleport ang origin nito sa bawat frame. Sariling lokal na manlalaro lamang ang kayang igalaw ng bawat client sa CVR WASM, kaya ang client ng binubuhat ang gumagawa ng paggalaw sa port. Nagbo-broadcast ang client ng nagbubuhat ng mensaheng nagsasaad na hawak na ang target, at ang script sa client ng target ang nagpapalapit sa lokal na manlalaro sa nagbubuhat. Mukha pa ring binubuhat ang manlalaro, at nananatili ang paggalaw sa loob ng pinapayagang saklaw ng client.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Feature | Status sa port |
| --- | --- |
| Paghahanap sa pinakamalapit na manlalaro sa loob ng radius | Kasama, gamit ang `Player.GetRemotePlayers()` at `GetViewPoint().GetPointPosition()` |
| Paggalaw sa binubuhat na manlalaro | Kasama. Kapag natanggap ang mensahe, ginagalaw ng client ng target ang lokal na manlalaro gamit ang `LocalPlayer.CharacterController.SetPosition()`. |
| Allowlist | Kasama bilang listahan ng mga user ID na pinaghihiwalay ng kuwit. |
| Pagsukat sa layo ng kamay mula sa bone | Walang access sa mga bone ng remote na manlalaro, kaya viewpoint ang ginagamit sa pagtatantiya. |
| Suporta sa lumang paraan ng paggaya sa lupa | Hindi kasama dahil hindi kailangan sa CVR. |
| Pag-log at labis na pagpapadala ng mga event | Hindi kasama sa port. |

## Daloy ng mga mensahe [#port-strategy]

Dalawang mensahe sa network ang ginagamit sa pagbuhat at pagbitiw.

| Tag | Payload | Direksiyon | Aksiyon ng tumatanggap na client |
| --- | --- | --- | --- |
| `MSG_HOLD` | Network ID ng target | Mula sa nagbubuhat papunta sa target | Itinatakda ang `beingHeld = true` at sinisimulang igalaw ang lokal na manlalaro. |
| `MSG_RELEASE` | Network ID ng target | Mula sa nagbubuhat papunta sa target | Itinatakda ang `beingHeld = false` at itinitigil ang paggalaw sa lokal na manlalaro. |

Sa bawat frame, ginagamit ng `LateUpdate` ang transform ng nagbubuhat bilang destinasyon ng lokal na manlalaro. Itinatakda muna sa zero ang velocity bago tawagin ang `SetPosition` at `SignalDiscontinuity`. Sa client lamang ng target ginagawa ito, kaya walang client na kailangang magkaroon ng awtoridad sa iba.

## Paggalaw sa client ng target [#why-the-inversion-matters]

Sa orihinal, ang client ng nagbubuhat ang nagpapagalaw sa binubuhat. Dahil ang lokal na manlalaro lamang sa client na tumawag sa `LocalPlayer.CharacterController` ang magagalaw sa CVR, kailangang gamitin ang parehong daloy ng mensahe sa tuwing ang kilos ng isang manlalaro ang dapat magpagalaw sa iba. Detalyadong inilalarawan ang modelong ito sa [Networking](../../networking.md).

## Pag-set up ng scene [#wiring]

1. Idagdag ang `PlayerPicker` sa trigger volume na ginagamit sa paghawak o sa root ng prop na hawak sa kamay.
2. Ikabit ang button ng CCK (o ang trigger volume) sa `OnGrabClicked()` at `OnReleaseClicked()`.
3. Sapat na ang kasalukuyang setup sa client ng tatanggap. Dahil tumatakbo ang world script sa bawat client, ang kopya ng `PlayerPicker` sa client ng target ang tatanggap ng mensahe at magpapagalaw sa lokal na manlalaro.
4. Iwanang blangko ang `whitelist` upang payagan ang lahat, o ilagay ang mga user ID na pinaghihiwalay ng kuwit. Kapag ginagamit ang allowlist, tinatawag ang `GetUserId()`, na nagbabalik ng GUID na puro zero kung hindi ipinagkaloob ng user ang pahintulot na `AccessUserIdentity` sa world. Hingin ang pahintulot nang isang beses sa pagsisimula (tingnan ang [Mga Pahintulot ng World](../../world-permissions.md)) o iwanang blangko ang allowlist.

## Pinagmulan [#source]

Makikita ang buong script sa [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
