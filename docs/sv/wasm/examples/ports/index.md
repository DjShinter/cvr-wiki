---
title: Porteringar från UdonSharp
description: Fem UdonSharp-paket från VRChat-communityn porterade till CVR WASM, med en genomgång av vad som kunde återanvändas och vad som behövde ändras i varje paket.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Här finns fem UdonSharp-paket från VRChat-communityn som har porterats till CVR WASM, med källkod och en beskrivning av vilka delar som kunde behållas och vilka som behövde ändras. Vid övergången från UdonSharp ger [Motsvarigheter mellan UdonSharp och CVR WASM](/wasm/udonsharp-mapping/) en jämförelse av API:erna. Paketsidorna visar sedan hur lösningarna ser ut i praktiken.

## Kodexempel [#snippets]

För portering av enskilda funktioner finns [porterade kodexempel från UdonSharp](/wasm/examples/ports/snippets/), där sex korta exempel från VRChat-dokumentationen visas sida vid sida med sina motsvarigheter i CVR WASM (roterande kub, teleportering, hämtning av spelare, kommunikation mellan skriptkomponenter med mera).

## Porterade paket [#the-packages]

| Paket | Grundfunktion | Stöd vid portering |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol som automatiskt anpassas efter avataren | Delvis. Stationen tas bort och beräkningarna utgår från avatarens höjd i stället för skelettben. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flygning med vingar och avläsning av vingslag | Bara grundlogiken, eftersom flygning med vingslag kräver handspårning. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klättring genom grepp om väggar | Delvis. Handens transformkomponent approximeras med huvudets vypunkt. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Grepp om och förflyttning av andra spelare | Anpassade kopplingar. I CVR sker kommunikationen med uttryckliga meddelanden. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chatt i världen med tangentbord | Endast styrlogiken. Ett tangentbordsgränssnitt lämnas som övning. |

## Gemensamma begränsningar vid portering [#what-doesnt-translate-regardless-of-package]

Vissa Udon-funktioner saknar en direkt motsvarighet i CVR WASM. Paket som bygger på dem behöver därför funktionella ändringar utöver att namn i koden byts ut.

| Funktion i Udon | Lösning i CVR WASM |
| --- | --- |
| VRChat-stationer | WASM saknar ett API för stationer. Lägg till CVR Interactable med åtgärden Sit At Position och koppla dess händelser On Enter Seat och On Exit Seat till metoder med `[ExternallyVisible]` i skriptet. |
| Händernas transformkomponenter och spårningsdata | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` saknar motsvarighet. Använd huvudets vypunkt från `Player.GetViewPoint()` som reservlösning eller styr rörelsen med axlarna i `CVRInput`. |
| Skelettbenens positioner | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` saknar motsvarighet. Använd det skalära värdet från `Player.GetCurrentHeight()` eller utelämna funktionen. |
| Fält med `UdonSynced` | All synkronisering i WASM hanteras uttryckligen av skriptet. Ersätt fälten med `Networking.SendMessage` och `Networking.OnReceiveMessage`, och packa respektive läs data med `BufferWriter` och `BufferReader`. |
| `OnDeserialization` och `RequestSerialization` | Motsvarighet saknas. Sänd ut tillståndet på nytt när det ändras. |
| VRChats hjälpfunktioner för nedladdning | Det finns ingen funktion för nedladdning av textsträngar eller bilder. Bland världsbehörigheterna finns HTTPS Requests (`HttpApiAllowed` med `HttpAllowedDomains`), men den aktuella CCK-modulen saknar API för att göra sådana anrop från skript. |

Den fullständiga jämförelsen finns på sidan med API-motsvarigheter.

## Användning av porteringarna [#running-the-ports]

Porteringarnas källfiler finns under `/assets/examples/ports/<package>/`. Lägg paketets skript i Unity-projektets mapp `Assets/` och koppla fälten enligt anvisningarna på paketets sida. Alla fem porteringarna är avsedda för världar.

Build & Test i CCK:s byggverktyg läser in världen på den lokala klienten, vilket räcker för OpenFlight och HnFClimbing. AAChair, PlayerPicker och UdonChat skickar meddelanden mellan spelare. Ladda därför upp världen och testa med en andra klient i samma instans (en annan spelare eller ett andra konto). På varje sida anges vad som ska kontrolleras.
