---
title: Portering av AAChair
description: Kamishiros AAChair för VRChat Udon, porterad till CVR WASM med CCK-säten och höjdanpassning efter avataren i stället för VRChat-stationer och anpassning efter skelettben.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair är en stol i VRChat som automatiskt anpassar sitthöjden efter avataren genom att läsa av skelettbenens positioner i fot, underben och lår. CVR WASM saknar ett API för stationer och åtkomst till andra spelares skelettben. I porteringen ersätts därför stationen med åtgärden Sit At Position i CVR Interactable, vars säteshändelser anropar skriptet. Förskjutningen beräknas linjärt utifrån den lokala spelarens avatarhöjd från `Player.GetCurrentHeight()`.

## Originalets funktion [#what-the-original-does]

1. När spelaren klickar på stolen utlöser `Interact()` anropet `UseAttachedStation()`.
2. Vid `OnStationEntered` tar skriptet över ägarskapet, sänder ut "disable collider" och aktiverar en boolesk parameter i `Animator`.
3. Så länge spelaren sitter beräknar skriptet vid varje `LateUpdate` det lägsta `y`-värdet för fyra skelettben i underbenen och det lägsta `z`-värdet för fyra skelettben i fötterna. Utifrån dessa värden beräknas sätets förskjutning och stationens ingångspunkt ändras.
4. Förskjutningen skickas via `[UdonSynced]` till andra klienter så att alla spelare ser samma sätesposition.

## Anpassningar för CVR WASM [#port-strategy]

| Original | Portering |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Åtgärden Sit At Position i CVR Interactable, där On Enter Seat och On Exit Seat kopplas till `OnSitClicked()` respektive `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (endast ett skalärt värde) |
| Anpassning till enskilda skelettben | Linjär anpassning enligt `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` och `BufferReader` tillsammans med `Networking.SendMessage(..., Reliable)` |
| Ny synkronisering vid `OnPlayerJoined` | Samma händelsenamn i WASM (vanlig metod) |

## Koppling mellan komponenter [#wiring]

1. Lägg till `AutoAdjustSeat` på stolens rotobjekt.
2. Lägg till en collider och en `CVR Interactable` på stolen. Lägg till utlösaren On Interact Down med åtgärden Sit At Position, ange barnobjektet `enterPoint` som åtgärdens Sitting Location och koppla händelsen On Enter Seat till `AutoAdjustSeat.OnSitClicked` och On Exit Seat till `OnStandClicked`. Sätet följer sin Sitting Location, så när skriptet flyttar `enterPoint` följer den sittande spelaren med. Båda händelserna körs bara på klienten där spelaren sätter sig eller reser sig, så den klienten beräknar förskjutningen och sänder ut den.
3. Tilldela `Animator` och transformkomponenten för `enterPoint` (barnobjektet som angavs som Sitting Location).
4. Ange den idealiska höjden för en sittande spelares avatar i `referenceHeight`. Fältet `verticalGain` styr hur mycket sätet sänks för korta avatarer.

## Testning [#test-it]

Stolen använder ett världsskript. Ladda upp världen och anslut med två klienter eftersom sätets position skickas till alla spelare.

1. Sätt den första klientens spelare på stolen. Sätet höjs eller sänks beroende på avatarens höjd, och samma sätesposition visas på den andra klienten.
2. Res spelaren från stolen. Sätet återgår till sitt viloläge på båda klienterna.
3. Anslut med ytterligare en klient medan någon sitter på stolen. Den får sätets aktuella position från spelaren med skrivrätt.

## Källkod [#source]

Skriptet finns i [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). I `OnPlayerJoined` sänder spelaren med skrivrätt ut sätets aktuella tillstånd på nytt, så att även spelare som ansluter senare ser samma position. `Networking.GetInstanceOwner()` returnerar ingen verklig spelare i den aktuella spelbuilden. Varje klient väljer därför själv spelaren med lägst nätverks-ID från `Player.GetAllPlayers()` som spelare med skrivrätt. Alla klienter väljer därmed samma spelare.
