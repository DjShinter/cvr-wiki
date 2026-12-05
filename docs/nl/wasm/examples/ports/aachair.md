---
title: AAChair-port
description: Een port van Kamishiro's AAChair (VRChat Udon) naar CVR WASM die stations en positionering op basis van bones vervangt door CCK-zitplaatsen die zich aanpassen aan de avatarhoogte.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair is een stoel voor VRChat die de zithoogte aanpast aan de avatar op basis van de posities van de bones van de voet, het onderbeen en het bovenbeen. CVR WASM heeft geen station-API en geeft geen toegang tot de bones van andere spelers. De port gebruikt daarom de CCK-component `CVRSeat` met UnityEvents en berekent een lineaire verschuiving op basis van `Player.GetCurrentHeight()` van de lokale speler.

## Wat het origineel doet

1. De speler klikt op de stoel en `Interact()` roept `UseAttachedStation()` aan.
2. `OnStationEntered` neemt het eigendom over, stuurt een bericht om de collider uit te schakelen en zet een bool in de `Animator` aan.
3. Zolang de speler zit, bepaalt het script bij elke `LateUpdate` de laagste `y` van vier onderbeenbones en de laagste `z` van vier voetbones. Daaruit berekent het de verschuiving van de zitplaats en stelt het het instappunt van het station in.
4. `[UdonSynced]` synchroniseert de verschuiving met andere spelers, zodat zij dezelfde positie van de zitplaats zien.

## Aanpak van de port

| Origineel | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | CCK-component `CVRSeat`, met `onEnterSeat` / `onExitSeat` gekoppeld aan `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (één getal) |
| Aanpassing per bone | Lineaire verschuiving met `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| Opnieuw synchroniseren via `OnPlayerJoined` | Dezelfde gebeurtenisnaam in WASM (een gewone methode) |

## Instellen

1. Zet `AutoAdjustSeat` op het hoofdobject van de stoel.
2. Voeg de CCK-component `CVRSeat` toe aan hetzelfde GameObject. Koppel het UnityEvent **On Enter Seat** aan `AutoAdjustSeat.OnSitClicked` en **On Exit Seat** aan `OnStandClicked`. `CVRSeat` roept deze gebeurtenissen alleen aan op de client van de speler die gaat zitten of opstaat. Die client berekent de verschuiving en stuurt die rond.
3. Wijs de `Animator` en de transform `enterPoint` toe. Die transform is het onderliggende object dat de zitplaats als ankerpunt gebruikt.
4. Stel `referenceHeight` in op de ideale avatarhoogte voor deze stoel. Met `verticalGain` bepaal je hoeveel de zitplaats daalt voor kleinere avatars.

## Broncode

Het script staat in [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). In `OnPlayerJoined` stuurt de speler die de zitplaats beheert de huidige toestand opnieuw rond, zodat ook nieuwe spelers de juiste positie zien. `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Elke client kiest daarom zelf de speler met het laagste netwerk-ID uit `Player.GetAllPlayers()`. Die keuze komt op alle clients overeen.
