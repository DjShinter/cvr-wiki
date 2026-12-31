---
title: Mga port mula sa UdonSharp
description: Limang UdonSharp package mula sa komunidad ng VRChat na ini-port sa pag-script gamit ang CVR WASM, kasama ang mga paliwanag kung ano ang nailipat at kung ano ang kinailangang baguhin sa bawat isa.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Narito ang mga port sa CVR WASM ng limang UdonSharp package mula sa komunidad ng VRChat. Kasama ng source code ng bawat isa ang mga paliwanag tungkol sa mga bahaging nailipat at mga pagbabagong kinailangan. Sa paglipat mula sa UdonSharp, unahing basahin ang [Pagtutugma ng UdonSharp at CVR WASM](/wasm/udonsharp-mapping/) para sa reperensiya ng API, saka gamitin ang mga pahinang ito upang makita kung paano ginagamit sa aktuwal na script ang mga katumbas na paraan.

## Mga snippet [#snippets]

Para sa mabilisang pag-port ng isang paraan sa halip na buong package, inihahanay sa [Mga port ng UdonSharp snippet](/wasm/examples/ports/snippets/) ang anim na maikling snippet mula sa dokumentasyon ng VRChat (pag-ikot ng cube, teleport, pagkuha ng mga manlalaro, komunikasyon sa pagitan ng mga behaviour, at iba pa) at ang mga bersiyon ng mga ito sa CVR WASM.

## Mga package [#the-packages]

| Package | Pangunahing mekanika | Saklaw ng port |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Upuang kusang umaangkop sa avatar | Bahagya. Inalis ang station at pinalitan ng taas ang pagkalkula batay sa mga bone. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Paglipad gamit ang mga pakpak na may pagtukoy sa pagaspas | Pangunahing logic lamang, dahil kailangan ang hand tracking sa paglipad sa pamamagitan ng pagaspas. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Pag-akyat sa mga pader sa pamamagitan ng pagkapit | Bahagya. Ginagamit ang viewpoint bilang pamalit sa transform ng kamay. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pagbuhat at paggalaw sa ibang manlalaro | Binago ang mga koneksiyon. Gumagamit ang CVR ng tahasang pagpapadala ng mensahe para rito. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat na may keyboard sa loob ng world | Controller lamang. Iniwan bilang pagsasanay ang paggawa ng keyboard UI. |

## Mga limitasyon sa lahat ng port [#what-doesnt-translate-regardless-of-package]

May mga konsepto sa Udon na walang direktang katumbas sa CVR WASM, kaya kailangang baguhin ang logic ng anumang package na nakadepende sa mga ito. Hindi sapat ang paghahanap at pagpapalit lamang ng pangalan.

| Konsepto sa Udon | Paraan sa CVR WASM |
| --- | --- |
| Mga station ng VRChat | Walang station API sa WASM. Magdagdag ng CVR Interactable na may action na Sit At Position at ikonekta ang mga event nitong On Enter Seat at On Exit Seat sa mga method ng script na may `[ExternallyVisible]`. |
| Mga transform ng kamay at tracking data | Walang katumbas ang `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)`. Gamitin ang viewpoint ng ulo mula sa `Player.GetViewPoint()` bilang pamalit, o ibatay ang galaw sa mga axis ng `CVRInput`. |
| Mga posisyon ng bone | Walang katumbas ang `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)`. Gamitin ang scalar na value mula sa `Player.GetCurrentHeight()` o huwag isama ang feature. |
| Mga field na `UdonSynced` | Kailangang tahasang gawin ang lahat ng pag-sync sa WASM. Palitan ang mga ito ng `Networking.SendMessage` at `Networking.OnReceiveMessage`, at i-pack ang data gamit ang `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Walang katumbas. Muling mag-broadcast kapag nagbago ang state. |
| Mga helper sa pag-download ng VRChat | Walang pang-download ng string o larawan. Kabilang ang pahintulot na HTTPS Requests (`HttpApiAllowed` kasama ang `HttpAllowedDomains`) sa mga pahintulot sa world, ngunit walang API ang kasalukuyang module ng CCK para makagawa ng mga request ang script. |

Nasa pahina ng pagtutugma ng mga API ang kumpletong talahanayan.

## Pagpapatakbo ng mga port [#running-the-ports]

Makukuha ang lahat ng source file ng mga port sa ilalim ng `/assets/examples/ports/<package>/`. Ilagay ang mga script ng package sa folder na `Assets/` ng Unity project at ikonekta ang mga field ayon sa paglalarawan sa pahina ng package. Para sa world ang lahat ng limang port.

Nilo-load ng Build & Test sa builder ng CCK ang world sa lokal na client, na sapat na para sa OpenFlight at HnFClimbing. Nagpapadala ng mensahe sa pagitan ng mga manlalaro ang AAChair, PlayerPicker at UdonChat, kaya i-upload ang world at subukan ang mga ito gamit ang pangalawang client sa parehong instance (ibang manlalaro o pangalawang account). Nakalista sa bawat pahina ang mga dapat suriin.
