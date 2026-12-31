---
title: Port ng PlayerPicker
description: Port ng PickingAvatarsUp ni Reimajo (VRChat Udon) sa CVR WASM, kung saan sumusunod ang binubuhat sa nagbubuhat sa tulong ng mga mensahe sa network sa halip na direktang igalaw nito.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "ab777a346efd"
---

Sa orihinal, sinusukat ang layo ng kamay mula sa mga bone ng ibang manlalaro upang buhatin ito. Pagkatapos, tine-teleport ang origin ng binubuhat sa bawat frame. Sa CVR WASM, sariling lokal na manlalaro lamang ang maaaring igalaw ng bawat client, kaya binaligtad ang paraan ng pagpapatakbo sa port. Nagbo-broadcast ang nagbubuhat ng mensaheng nagsasaad na hawak na ang target, at ang sariling script ng target sa client nito ang nagpapalapit sa binubuhat sa nagbubuhat. Nananatili ang aksiyon sa loob ng pinapayagang saklaw at mukha pa ring binubuhat ang manlalaro.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Feature | Kasama sa port? |
| --- | --- |
| Paghahanap sa pinakamalapit na manlalaro sa loob ng radius | Oo, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Paggalaw sa binubuhat na manlalaro | Oo, gamit ang mensahe. Ang target ang gumagalaw sa sarili gamit ang `LocalPlayer.CharacterController.SetPosition()`. |
| Allowlist | Oo, listahan ng mga user ID na pinaghihiwalay ng kuwit |
| Pagsukat sa layo ng kamay mula sa bone | Hindi, walang access sa mga bone ng remote na manlalaro kaya tinatantiya gamit ang viewpoint |
| Suporta sa lumang paraan ng paggaya sa lupa | Hindi, hindi kailangan sa CVR |
| Pag-log at labis na pagpapadala ng mga event | Hindi kasama sa port |

## Daloy ng mga mensahe [#port-strategy]

Dalawang mensahe sa network ang ginagamit sa port.

| Tag | Payload | Direksiyon | Epekto sa tumatanggap |
| --- | --- | --- | --- |
| `MSG_HOLD` | Network ID ng target | Nagbubuhat → target | Itinatakda ng target ang `beingHeld = true` at sinisimulang igalaw ang sarili |
| `MSG_RELEASE` | Network ID ng target | Nagbubuhat → target | Itinatakda ng target ang `beingHeld = false` at itinitigil ang sariling paggalaw |

Sa client ng target, inililipat ng `LateUpdate` ang lokal na manlalaro sa posisyon ng object na `PlayerPicker` sa bawat frame (itinatakda muna sa zero ang velocity bago gamitin ang `SetPosition` at `SignalDiscontinuity`). Sa client lamang na iyon ginagawa ang paglipat, kaya hindi kailangan ang awtoridad sa ibang client.

## Paggalaw sa client ng target [#why-the-inversion-matters]

Sa orihinal, mula sa client ng nagbubuhat ginagalaw ang binubuhat. Sa CVR, ang manlalaro lamang sa client na tumatawag sa `LocalPlayer.CharacterController` ang magagalaw. Kailangang baligtarin din sa ganitong paraan ang anumang mekanikang nagpapagalaw sa ibang manlalaro. Detalyadong tinatalakay sa [Networking](../../networking.md) ang modelo ng pagpapadala ng mensahe.

## Pag-set up ng scene [#wiring]

1. Idagdag ang `PlayerPicker` sa object sa world na dadalhin ng nagbubuhat, gaya ng `CVR Pickup Object` na may `CVR Object Sync`. Sa bawat frame, inililipat ang binubuhat sa posisyon ng object na ito sa sariling client ng binubuhat, kaya kailangang gumalaw ang object sa bawat client. Ginagawa ito ng Object Sync habang hawak ng isang manlalaro ang object.
2. Idagdag ang `CVR Interactable` sa parehong object (o gumamit ng `Button` sa UI) at i-ugnay ang Method Call ng isang action sa `PlayerPicker.OnGrabClicked` at ang sa isa pang action sa `OnReleaseClicked`, halimbawa sa mga trigger na On Pickup Use Down at On Pickup Use Up. Panatilihin ang Broadcast Type sa Local Not Networked upang sa client lamang ng nagbubuhat tumakbo ang mga ito.
3. Wala nang karagdagang kailangang i-set up sa panig ng tatanggap. Tumatakbo ang world script sa bawat client, kaya natatanggap ng kopya ng `PlayerPicker` sa client ng target ang mensahe at ginagalaw nito ang lokal na manlalaro.
4. Iwanang blangko ang `whitelist` upang payagan ang lahat, o punan ito ng mga user ID na pinaghihiwalay ng kuwit. Kapag ginagamit ang allowlist, tinatawag ang `GetUserId()`, na nagbabalik ng GUID na puro zero maliban kung ipinagkaloob ng user ang pahintulot na `AccessUserIdentity` sa world. Hingin ang pahintulot nang isang beses sa pagsisimula (tingnan ang [Mga pahintulot sa world](../../world-permissions.md)) o iwanang blangko ang allowlist.

## Pagsubok sa script [#test-it]

World script ang picker at kailangan dito ng dalawang manlalaro. I-upload ang world at pumasok dito gamit ang dalawang client. Hawakan ang object na `PlayerPicker` sa loob ng `Grab Radius` (1 m bilang default) mula sa ulo ng kabilang manlalaro at pindutin ang button para sa pagbuhat. Mula sa object sinusukat ang distansiya, hindi mula sa nagbubuhat. Sa kabilang client, inililipat ang manlalaro sa object sa bawat frame kaya sumusunod ito sa object habang dinadala. Pindutin ang button para sa pagbitiw upang tumigil ang pagsunod. Kung pinunan ang `whitelist`, tiyaking walang mabubuhat na manlalaro ang wala sa listahan.

## Pinagmulan [#source]

Makukuha ang buong script sa [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
