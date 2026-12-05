---
title: Mga Port mula sa UdonSharp
description: Limang UdonSharp package ng komunidad ng VRChat na na-port sa CVR WASM, kasama ang paliwanag kung alin ang nailipat at alin ang kinailangang baguhin.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Limang UdonSharp package ng komunidad ng VRChat ang na-port dito sa CVR WASM. Makikita mo ang source code ng bawat isa at kung alin ang nailipat at alin ang kinailangang baguhin. Kung galing ka sa UdonSharp, basahin muna ang [Pagtutugma ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/) bilang reperensiya ng API. Pagkatapos, tingnan ang mga page na ito para makita kung paano ginagamit sa aktuwal na script ang mga katumbas sa CVR WASM.

## Mga snippet

Kung gusto mo ng mabilisang halimbawa ng pag-port, nasa [Mga Port ng UdonSharp Snippet](/wasm/examples/ports/snippets/) ang anim na maikling snippet mula sa dokumentasyon ng VRChat (pag-ikot ng cube, teleport, pagkuha ng mga manlalaro, pagpapalitan ng mensahe ng mga behaviour, at iba pa) na magkatabi sa mga bersyon nila sa CVR WASM.

## Mga package

| Package | Pangunahing mekanika | Gaano karami ang nai-port? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Upuang kusang nag-a-adjust para bumagay sa avatar | Bahagya. Inalis ang station at ginamit ang taas ng avatar sa pagkalkula, kapalit ng pagsukat sa mga bone. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Paglipad gamit ang mga pakpak na may pag-detect ng flap | Pangunahing logic lang. Kailangan ng hand tracking para sa paglipad gamit ang flap. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Pag-akyat sa pader gamit ang grip | Bahagya. Viewpoint ang ginamit na pamalit sa transform ng kamay. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pagbuhat at paglipat sa ibang manlalaro | Binago ang koneksiyon. Kailangang magpadala ng mga mensahe para rito sa CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat sa loob ng world na may keyboard | Controller lang. Puwede mong subukang gawin ang keyboard UI. |

## Mga limitasyon sa pag-port ng anumang package

May mga konsepto sa Udon na walang direktang katumbas sa CVR WASM. Kung umaasa rito ang isang package, kailangan mong baguhin ang logic nito, higit pa sa pagpapalit ng mga pangalan.

| Konsepto sa Udon | Gagawin sa CVR WASM |
| --- | --- |
| Mga station ng VRChat | Walang station API sa WASM. Gamitin ang CCK component na `CVRSeat` at ang mga UnityEvent nitong `onEnterSeat` / `onExitSeat`. |
| Mga transform ng kamay at tracking data | Walang katumbas ang `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Gamitin ang viewpoint ng ulo mula sa `Player.GetViewPoint()`, o ibatay ang galaw sa mga axis ng `CVRInput`. |
| Mga posisyon ng bone | Walang katumbas ang `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Gamitin ang scalar na `Player.GetCurrentHeight()` o laktawan ang feature. |
| Mga field na `UdonSynced` | Kailangang ikaw ang magpatakbo ng lahat ng pag-sync sa WASM. Gamitin ang `Networking.SendMessage` at `Networking.OnReceiveMessage` para rito at i-pack ang data gamit ang `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Walang katumbas. Mag-broadcast ulit kapag nagbago ang state. |
| Mga download helper ng VRChat | May HTTP flag sa mga pahintulot ng world sa CVR (`HttpApiAllowed` kasama ang `HttpAllowedDomains`) na kailangang aprubahan ng user. Walang component na nagda-download ng string o larawan. |

Nasa page ng pagtutugma ang buong table.

## Pagpapatakbo ng mga port

Nasa `/assets/examples/ports/<package>/` ang mga source file ng lahat ng port. Ilagay ang mga kailangang `.cs` file sa folder na `Assets/` ng Unity project mo na may CVR WASM at i-assign ang mga field ng GameObject gaya ng nakasaad sa page ng package.
