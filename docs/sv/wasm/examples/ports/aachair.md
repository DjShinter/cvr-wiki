---
title: Portering av AAChair
description: Kamishiros AAChair (VRChat Udon) porterad till CVR WASM med CCK-säten och höjdjustering efter avataren i stället för stationer och anpassning efter skelettben.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair är en stol för VRChat som anpassar sitthöjden efter avataren genom att läsa positionerna för skelettbenen i foten, underbenet och låret. CVR WASM har inget stations-API och kan inte läsa fjärrspelares skelettben. Porteringen använder ett `CVRSeat` från CCK som kopplas via sina UnityEvents. Sätets förskjutning beräknas linjärt utifrån den lokala spelarens höjd från `Player.GetCurrentHeight()`.

## Så fungerar originalet

1. Spelaren klickar på stolen och `Interact()` utlöser `UseAttachedStation()`.
2. `OnStationEntered` tar över ägarskapet, sänder ut "disable collider" och sätter ett booleskt värde i `Animator` till sant.
3. Vid varje `LateUpdate` medan spelaren sitter hämtar skriptet det lägsta värdet för `y` från fyra skelettben i underbenen och det lägsta för `z` från fyra skelettben i fötterna. Utifrån värdena beräknar skriptet sätets förskjutning och anger stationens ingångspunkt.
4. `[UdonSynced]` skickar förskjutningen till fjärrspelarna så att alla ser sätet på samma plats.

## Så fungerar porteringen

| Original | Portering |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK:s `CVRSeat`, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (bara ett skalärt värde) |
| Anpassning efter enskilda skelettben | Linjär förskjutning enligt `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → synkronisera på nytt | Samma händelsenamn i WASM (vanlig metod) |

## Koppla komponenterna

1. Lägg `AutoAdjustSeat` på stolens rotobjekt.
2. Lägg till `CVRSeat` från CCK på samma GameObject. Koppla dess UnityEvent **On Enter Seat** till `AutoAdjustSeat.OnSitClicked` och **On Exit Seat** till `OnStandClicked`. `CVRSeat` utlöser bara de här händelserna på klienten för den spelare som sätter sig eller ställer sig upp. Den klienten räknar därför ut förskjutningen och sänder ut den.
3. Tilldela `Animator` och transformkomponenten `enterPoint` (barnobjektet som sätet använder som ankare).
4. Ställ in `referenceHeight` på den avatarhöjd du utgår från när spelaren sitter. `verticalGain` styr hur mycket sätet sänks för korta avatarer.

## Källkod

Skriptet finns i [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Spelaren med skrivrätt sänder ut sätets aktuella tillstånd på nytt i `OnPlayerJoined`, så att de som ansluter senare ser samma sak. `Networking.GetInstanceOwner()` returnerar ingen verklig spelare i det aktuella spelbygget, så varje klient väljer själv spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Det blir samma spelare på alla klienter.
