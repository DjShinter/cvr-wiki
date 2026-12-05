---
title: Port ng PlayerPicker
description: Port ng PickingAvatarsUp ni Reimajo (VRChat Udon) sa CVR WASM kung saan sumusunod ang binuhat na manlalaro sa bumuhat sa kanya batay sa mga mensahe sa network.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Sa orihinal, sinusukat ng script ang layo ng kamay sa mga bone ng ibang manlalaro para mabuhat siya, at tine-teleport nito ang origin ng manlalarong iyon sa bawat frame. Sa CVR WASM, sariling lokal na manlalaro lang ang kayang igalaw ng bawat client, kaya binaligtad ng port ang mekanika. Nagbo-broadcast ang bumuhat ng mensaheng nagsasabing binubuhat ang target. Ang script sa client mismo ng target ang nagpapagalaw sa kanya papunta sa bumuhat. Mukha pa rin itong pagbuhat at nasusunod ang limitasyon sa access.

## Mga nailipat at mga hindi nailipat

| Feature | Nai-port ba? |
| --- | --- |
| Hanapin ang pinakamalapit na manlalaro sa loob ng radius | Oo, gamit ang `Player.GetRemotePlayers()` at `GetViewPoint().GetPointPosition()` |
| Igalaw ang binuhat na manlalaro | Oo, sa pamamagitan ng mensahe. Ginagalaw ng target ang sarili niya gamit ang `LocalPlayer.CharacterController.SetPosition()`. |
| Allowlist | Oo, listahan ng mga user ID na pinaghihiwalay ng kuwit |
| Sukatin ang layo ng kamay sa bone | Hindi. Walang access sa mga remote na bone, kaya viewpoint ang ginamit na pagtatantiya. |
| Suporta sa lumang pekeng ground | Hindi. Hindi ito kailangan sa CVR. |
| Pag-log at sunod-sunod na event | Hindi isinama sa port. |

## Paraan ng pag-port

Dalawang mensahe sa network ang gamit ng port.

| Tag | Payload | Direksiyon | Epekto sa tumanggap |
| --- | --- | --- | --- |
| `MSG_HOLD` | network ID ng target | mula sa bumuhat papunta sa target | Itinatakda ng target ang `beingHeld = true` at sinisimulan niyang igalaw ang sarili niya. |
| `MSG_RELEASE` | network ID ng target | mula sa bumuhat papunta sa target | Itinatakda ng target ang `beingHeld = false` at itinitigil niya ang paggalaw sa sarili niya. |

Sa client ng target, inililipat ng `LateUpdate` ang sariling manlalaro nito sa transform ng bumuhat sa bawat frame. Ginagawang zero ang velocity, saka tinatawag ang `SetPosition` at `SignalDiscontinuity`. Sa client lang ng target ito nangyayari, kaya walang kailangang awtoridad sa ibang client.

## Bakit kailangang baligtarin ang daloy

Sa orihinal, client ng bumuhat ang nagpapagalaw sa binuhat. Sa CVR, ang manlalaro lang sa client na tumawag sa `LocalPlayer.CharacterController` ang gagalaw. Gamitin ang ganitong baligtad na daloy tuwing may manlalarong kailangang magpagalaw ng iba. Detalyado ang model ng pagpapalitan ng mensahe sa page ng [Networking](../../networking.md).

## Pagkabit ng mga event

1. Idagdag ang `PlayerPicker` sa trigger volume para sa paghawak o sa root ng prop na hinahawakan sa kamay.
2. Ikabit ang CCK button (o trigger volume) sa `OnGrabClicked()` at `OnReleaseClicked()`.
3. Walang dagdag na setup sa tatanggap. Tumatakbo ang world script sa bawat client, kaya ang kopya ng `PlayerPicker` sa client ng target ang tatanggap ng mensahe at magpapagalaw sa sarili nitong manlalaro.
4. Iwanang blangko ang `whitelist` para payagan ang lahat, o lagyan ito ng mga user ID na pinaghihiwalay ng kuwit. Kapag ginagamit ang allowlist, tinatawag ang `GetUserId()`. Pawang zero ang ibinabalik nitong GUID kapag walang pahintulot na `AccessUserIdentity` mula sa user. Hingin ang pahintulot nang isang beses sa pagsisimula (tingnan ang [Mga Pahintulot ng World](../../world-permissions.md)) o iwanang blangko ang allowlist.

## Source code

Nasa [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs) ang buong script.
