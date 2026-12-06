---
title: Portering av AAChair
description: Kamishiros AAChair för VRChat Udon, porterad till CVR WASM med en CCK-säteskomponent som ersätter VRChat-stationen och anpassar sätet efter avatarens höjd i stället för skelettbenens positioner.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair är en stol för VRChat som anpassar sitthöjden efter avataren utifrån skelettbenens positioner i fot, underben och lår. Eftersom CVR WASM saknar ett API för stationer och inte ger tillgång till andra spelares skelettben ersätter porteringen VRChat-stationen med CCK-komponenten `CVRSeat`, som kopplas via sina Unity-händelser. Sätets förskjutning beräknas linjärt utifrån den lokala spelarens avatarhöjd, som hämtas med `Player.GetCurrentHeight()`.

## Originalets beteende [#what-the-original-does]

1. När spelaren klickar på stolen anropar `Interact()` metoden `UseAttachedStation()`.
2. I `OnStationEntered` tar skriptet över ägarskapet, sänder ut meddelandet ”disable collider” och sätter en boolesk parameter i `Animator` till sant.
3. Vid varje `LateUpdate` så länge spelaren sitter beräknar skriptet det lägsta `y`-värdet för fyra skelettben i underbenen och det lägsta `z`-värdet för fyra skelettben i fötterna. Utifrån de värdena beräknar skriptet sätets förskjutning och ställer in stationens ingångspunkt.
4. Förskjutningen synkroniseras med de andra klienterna via `[UdonSynced]` så att alla spelare ser sätet på samma plats.

## Anpassningar för CVR WASM [#port-strategy]

| Original | Portering |
| --- | --- |
| `VRCStation` och `UseAttachedStation()` | CCK-komponenten `CVRSeat` med `onEnterSeat` och `onExitSeat` kopplade till `OnSitClicked()` respektive `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()`, som bara ger ett skalärt höjdvärde |
| Anpassning efter skelettbenens positioner | Linjär förskjutning enligt `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` och `RequestSerialization` | Packning och läsning med `BufferWriter` och `BufferReader`, sändning med `Networking.SendMessage(..., Reliable)` |
| Omsynkronisering vid `OnPlayerJoined` | Samma händelsenamn i WASM, där händelsen hanteras med en vanlig metod |

## Koppling mellan komponenter [#wiring]

1. Lägg till komponenten `AutoAdjustSeat` på stolens rotobjekt.
2. Lägg till CCK-komponenten `CVRSeat` på samma GameObject och koppla Unity-händelsen **On Enter Seat** till `AutoAdjustSeat.OnSitClicked` och **On Exit Seat** till `OnStandClicked`. Eftersom `CVRSeat` bara utlöser händelserna på klienten där spelaren sätter sig eller reser sig, är det den klienten som beräknar förskjutningen och sänder ut den.
3. Tilldela `Animator` och ange barnobjektets transformkomponent i `enterPoint`, som sätet använder som ankare.
4. Ange den idealiska avatarhöjden för sittande spelare i `referenceHeight` och ställ in `verticalGain` för att styra hur mycket sätet sänks för korta avatarer.

## Källkod [#source]

Källkoden finns i [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). I `OnPlayerJoined` sänder spelaren med skrivrätt ut sätets aktuella tillstånd på nytt, så att även spelare som ansluter senare ser sätet på rätt plats. Eftersom `Networking.GetInstanceOwner()` inte returnerar någon verklig spelare i den aktuella spelbuilden väljer varje klient själv spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Alla klienter kommer då fram till samma val.
