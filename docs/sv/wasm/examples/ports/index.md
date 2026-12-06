---
title: Porteringar från UdonSharp
description: Fem UdonSharp-paket från VRChat-communityn som har porterats till CVR WASM, med en genomgång av vilka delar som kunde användas och vilka som behövde anpassas.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Fem UdonSharp-paket från VRChat-communityn har porterats till CVR WASM. För varje portering finns källkoden och en genomgång av vad som gick att återanvända och vad som behövde ändras. Vid övergången från UdonSharp ger [Motsvarigheter mellan UdonSharp och CVR WASM](/wasm/udonsharp-mapping/) först en jämförelse mellan API:erna. Paketsidorna visar sedan hur lösningarna fungerar i praktiken.

## Kodexempel [#snippets]

[Porterade kodexempel från UdonSharp](/wasm/examples/ports/snippets/) visar hur enskilda lösningar kan porteras utan att ett helt paket behöver flyttas. Där visas sex korta exempel från VRChat-dokumentationen bredvid sina motsvarigheter i CVR WASM, bland annat en roterande kub, teleportering, hämtning av spelare och kommunikation mellan skriptkomponenter.

## Porterade paket [#the-packages]

| Paket | Grundfunktion | Anpassningar vid portering |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol som automatiskt anpassas efter avataren | Delvis porterad. VRChat-stationen tas bort och anpassningen utgår från avatarens höjd i stället för skelettbenens positioner. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flygning med detektering av vingslag | Endast grundlogiken har porterats, eftersom flygning med vingslag kräver handspårning. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klättring genom grepp om väggar | Delvis porterad. Huvudets vypunkt används som en approximation av handens transformkomponent. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Grepp om och förflyttning av andra spelare | Kopplingarna är anpassade för CVR, där skriptet måste skicka meddelanden för att funktionen ska fungera. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chatt med tangentbord inne i världen | Endast styrlogiken har porterats. Tangentbordsgränssnittet lämnas som övning. |

## Gemensamma anpassningar för Udon-funktioner [#what-doesnt-translate-regardless-of-package]

Vissa funktioner i Udon saknar en direkt motsvarighet i CVR WASM, så paket som använder dem behöver anpassas i sak. Att söka och ersätta namn i koden räcker inte.

| Funktion i Udon | Lösning i CVR WASM |
| --- | --- |
| VRChat-stationer | WASM saknar ett API för stationer. Använd CCK-komponenten `CVRSeat` och dess Unity-händelser `onEnterSeat` och `onExitSeat`. |
| Händernas transformkomponenter och spårningsdata | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` saknar motsvarighet. Använd huvudets vypunkt från `Player.GetViewPoint()` eller låt axlarna i `CVRInput` styra rörelsen. |
| Skelettbenens positioner | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` saknar motsvarighet. Använd det skalära höjdvärdet från `Player.GetCurrentHeight()` eller utelämna funktionen. |
| Fält med `UdonSynced` | Skriptet måste själv hantera all synkronisering i WASM. Använd `Networking.SendMessage` och `Networking.OnReceiveMessage` och packa respektive läs data med `BufferWriter` och `BufferReader`. |
| `OnDeserialization` och `RequestSerialization` | Anropen saknar motsvarighet. Låt skriptet sända ut tillståndet på nytt när det ändras. |
| VRChats hjälpfunktioner för nedladdning | Användaren måste godkänna världsbehörigheten för HTTP (`HttpApiAllowed` med `HttpAllowedDomains`). CVR har ingen komponent för att hämta textsträngar eller bilder. |

Sidan med API-motsvarigheter innehåller den fullständiga jämförelsen.

## Användning av porteringarna [#running-the-ports]

Källfilerna för varje portering finns under `/assets/examples/ports/<package>/`. Lägg berörda `.cs`-filer i mappen `Assets/` i Unity-projektet för CVR WASM och tilldela de GameObject-referenser som anges på paketets sida.
