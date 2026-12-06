---
title: Mga port mula sa UdonSharp
description: Mga port sa CVR WASM ng limang UdonSharp package mula sa komunidad ng VRChat, kasama ang mga bahaging nailipat at mga pagbabagong kinailangan sa bawat isa.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Nakalap dito ang mga port sa CVR WASM ng limang UdonSharp package mula sa komunidad ng VRChat. Kasama sa bawat halimbawa ang source code at ang paliwanag kung ano ang nailipat at kung ano ang kinailangang baguhin. Sa paglipat mula sa UdonSharp, unahing basahin ang reperensiya ng API sa [Pagtutugma ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/), saka tingnan sa mga pahinang ito kung paano ginagamit ang mga katumbas na paraan sa aktuwal na script.

## Mga snippet [#snippets]

Para sa mabilisang pag-port ng isang paraan nang hindi inililipat ang buong package, inihahanay sa [Mga Port ng UdonSharp Snippet](/wasm/examples/ports/snippets/) ang anim na maikling snippet mula sa dokumentasyon ng VRChat at ang kani-kanilang bersiyon sa CVR WASM. Kabilang dito ang pag-ikot ng cube, teleport, pagkuha ng mga manlalaro at pagpapalitan ng mensahe sa pagitan ng mga behaviour.

## Mga package [#the-packages]

| Package | Pangunahing mekanika | Saklaw ng port |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Upuang kusang umaayon sa taas ng avatar | Bahagya. Inalis ang station, at taas ng avatar na ang batayan ng pagkalkula kapalit ng mga posisyon ng bone. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Paglipad gamit ang mga pakpak na tumutugon sa pagaspas | Pangunahing logic lang ang nailipat dahil kailangan ng hand tracking para sa paglipad sa pagaspas. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Pag-akyat sa pader sa pamamagitan ng pagkapit | Bahagya. Viewpoint ng ulo ang nagsisilbing pamalit sa transform ng kamay. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pagbuhat at paglipat sa ibang manlalaro | Binago ang daloy upang gumamit ng mga mensaheng tahasang ipinapadala sa CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat na may keyboard sa loob ng world | Controller lang ang kasama. Bilang pagsasanay, buuin ang keyboard UI. |

## Mga limitasyong pareho sa lahat ng port [#what-doesnt-translate-regardless-of-package]

Kapag nakadepende ang package sa mga konsepto ng Udon na walang direktang katumbas sa CVR WASM, kailangang baguhin ang logic ng package dahil kulang ang pagpapalit lang ng mga pangalan.

| Konsepto sa Udon | Paraan sa CVR WASM |
| --- | --- |
| Mga station ng VRChat | Dahil walang station API sa WASM, gamitin ang `CVRSeat` ng CCK at ang mga UnityEvent nitong `onEnterSeat` / `onExitSeat`. |
| Mga transform ng kamay at tracking data | Walang katumbas ang `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`, kaya gamitin ang viewpoint ng ulo mula sa `Player.GetViewPoint()` o ibatay ang galaw sa mga axis ng `CVRInput`. |
| Mga posisyon ng bone | Walang katumbas ang `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`, kaya gamitin ang scalar na value mula sa `Player.GetCurrentHeight()` o huwag isama ang feature. |
| Mga field na `UdonSynced` | Sa WASM, kailangang tahasang isulat sa script ang lahat ng pag-sync. Palitan ang mga field na ito ng pagpapadala at pagtanggap sa `Networking.SendMessage` at `Networking.OnReceiveMessage`, at i-pack ang data gamit ang `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Walang mga direktang katumbas, kaya muling mag-broadcast kapag nagbago ang state. |
| Mga helper sa pag-download ng VRChat | Kailangang aprubahan ng user ang HTTP flag na nasa mga pahintulot ng world sa CVR (`HttpApiAllowed` kasama ang `HttpAllowedDomains`). Walang component para sa pag-download ng string o larawan. |

Nasa pahina ng pagtutugma ng mga API ang kumpletong talahanayan.

## Pagpapatakbo ng mga port [#running-the-ports]

Makukuha sa `/assets/examples/ports/<package>/` ang mga source file ng mga port. Ilagay ang mga kaukulang `.cs` file sa folder na `Assets/` ng Unity project na may CVR WASM, saka i-assign ang mga GameObject sa mga field na nakasaad sa pahina ng package.
