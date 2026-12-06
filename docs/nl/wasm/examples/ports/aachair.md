---
title: AAChair-port
description: In de CVR WASM-port van AAChair van Kamishiro (VRChat Udon) neemt een CCK-zitplaats de rol van het station over en bepaalt de avatarhoogte de zithoogte in plaats van de posities van afzonderlijke bones.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

De stoel AAChair stemt in VRChat de zithoogte af op de avatar door de posities van de bones in de voet, het onderbeen en het bovenbeen uit te lezen. Omdat CVR WASM geen station-API heeft en geen toegang geeft tot de bones van andere spelers, vervangt de port het station door de CCK-component `CVRSeat` met zijn UnityEvents. De berekening op basis van bones maakt plaats voor een lineaire verschuiving op basis van de avatarhoogte die `Player.GetCurrentHeight()` voor de lokale speler teruggeeft.

## Werking in VRChat [#what-the-original-does]

1. Zodra de speler op de stoel klikt, roept `Interact()` de methode `UseAttachedStation()` aan.
2. `OnStationEntered` neemt het eigenaarschap van de stoel over, stuurt het bericht om de collider uit te schakelen naar alle clients en zet een booleaanse parameter in de `Animator` aan.
3. Zolang de speler zit, bepaalt het script bij elke `LateUpdate` de laagste `y` van vier onderbeenbones en de laagste `z` van vier voetbones. Uit die waarden berekent het de verschuiving van de zitpositie en stelt het daarmee het instappunt van het station in.
4. Met `[UdonSynced]` bereikt de verschuiving ook de overige clients, zodat alle spelers de zitplaats op dezelfde positie zien.

## Aanpassingen voor CVR WASM [#port-strategy]

| VRChat | CVR WASM |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | De CCK-component `CVRSeat`, met `onEnterSeat` / `onExitSeat` gekoppeld aan `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` geeft alleen de hoogte als getal terug. |
| Berekening op basis van afzonderlijke bones | Lineaire verschuiving volgens `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| Hersynchronisatie via `OnPlayerJoined` | De gebeurtenis heeft in WASM dezelfde naam en wordt afgehandeld met een gewone methode. |

## Configuratie van de stoel [#wiring]

1. Voeg `AutoAdjustSeat` toe aan het hoofdobject van de stoel.
2. Voeg de CCK-component `CVRSeat` toe aan hetzelfde GameObject en koppel het UnityEvent **On Enter Seat** aan `AutoAdjustSeat.OnSitClicked` en **On Exit Seat** aan `OnStandClicked`. Omdat `CVRSeat` die gebeurtenissen alleen activeert op de client van de speler die gaat zitten of opstaat, berekent die client de verschuiving en stuurt die rond.
3. Wijs de `Animator` en de Transform `enterPoint` toe. Dat onderliggende object dient als ankerpunt voor de zitplaats.
4. Stel `referenceHeight` in op de gewenste avatarhoogte in zittende houding. `verticalGain` bepaalt hoeveel de zitplaats daalt bij kleinere avatars.

## Broncode [#source]

De port bestaat uit [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). In `OnPlayerJoined` stuurt de speler die de toestand van de zitplaats bepaalt die toestand opnieuw rond, zodat ook spelers die later aansluiten dezelfde positie zien. Omdat `Networking.GetInstanceOwner()` in de huidige build geen echte speler teruggeeft, kiest elke client zelf de speler die de toestand bepaalt. Alle clients komen uit bij dezelfde speler, die met het laagste netwerk-ID uit `Player.GetAllPlayers()`.
