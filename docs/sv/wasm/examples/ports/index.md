---
title: Porteringar från UdonSharp
description: Fem UdonSharp-paket från VRChat-communityn porterade till CVR WASM, med en genomgång av vad som gick att återanvända och vad som behövde ändras.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Här finns fem UdonSharp-paket från VRChat-communityn som har porterats till CVR WASM. Varje paket har källkod och en genomgång av vad som gick att återanvända och vad som behövde ändras. Om du kommer från UdonSharp, börja med [Motsvarigheter mellan UdonSharp och CVR WASM](/wasm/udonsharp-mapping/) för en jämförelse mellan API:erna. På de här sidorna ser du sedan hur lösningarna fungerar i praktiken.

## Kodexempel

I [Porterade kodexempel från UdonSharp](/wasm/examples/ports/snippets/) kan du jämföra sex korta exempel från VRChat-dokumentationen med deras CVR WASM-versioner, bland annat en roterande kub, teleportering, hämtning av spelare och kommunikation mellan skriptkomponenter.

## Paketen

| Paket | Grundfunktion | Går att portera direkt? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stol som anpassar sig automatiskt efter avataren | Delvis. VRChat-stationen tas bort och avatarens höjd ersätter beräkningar utifrån skelettben. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Flygning med vingar som känner av vingslag | Bara grundlogiken. Flygning med vingslag kräver handspårning. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Klättra genom att greppa väggar | Delvis. Blickpunkten ersätter handens transformkomponent. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Greppa och flytta andra spelare | Kräver omkoppling. CVR använder uttryckliga meddelanden. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chatt i världen med tangentbord | Bara styrlogiken. Tangentbordsgränssnittet får du bygga själv. |

## Udon-funktioner som kräver ändringar oavsett paket

Vissa funktioner i Udon saknar direkta motsvarigheter i CVR WASM. Paket som använder dem kräver ändringar i hur koden fungerar.

| Funktion i Udon | Så gör du i CVR WASM |
| --- | --- |
| VRChat-stationer | WASM har inget stations-API. Använd CCK-komponenten `CVRSeat` och dess UnityEvents `onEnterSeat` / `onExitSeat`. |
| Händernas transformkomponenter och spårningsdata | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` saknar motsvarighet. Utgå från huvudets blickpunkt som du får från `Player.GetViewPoint()` eller styr rörelsen med axlarna i `CVRInput`. |
| Skelettbenens positioner | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` saknar motsvarighet. Använd det skalära värdet från `Player.GetCurrentHeight()` eller utelämna funktionen. |
| Fält med `UdonSynced` | I WASM styr du själv all synkronisering. Använd `Networking.SendMessage` och `Networking.OnReceiveMessage` och packa och läs data med `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Det finns ingen direkt motsvarighet. Sänd ut tillståndet på nytt när det ändras. |
| VRChats hjälpfunktioner för nedladdning | CVR:s världsbehörigheter har en HTTP-flagga (`HttpApiAllowed` med `HttpAllowedDomains`) som användaren måste godkänna. Det finns ingen komponent för att ladda ner textsträngar eller bilder. |

Hela jämförelsen finns på sidan med API-motsvarigheter.

## Så använder du porteringarna

Källkoden till alla porteringar finns under `/assets/examples/ports/<package>/`. Lägg de `.cs`-filer du behöver i mappen `Assets/` i ditt Unity-projekt för CVR WASM och koppla GameObject-fälten som beskrivs på paketets sida.
