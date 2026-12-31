---
title: AAChair-port
description: Een port van AAChair van Kamishiro (VRChat Udon) naar CVR WASM met CCK-zitplaatsen in plaats van stations en aanpassing van de zithoogte op basis van de avatarhoogte.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair is een stoel voor VRChat die de zithoogte aanpast aan de avatar door de posities van de bones in de voet, het onderbeen en het bovenbeen uit te lezen. CVR WASM biedt geen station-API of toegang tot de bones van andere spelers. De port vervangt het station daarom door een Sit At Position-actie van CVR Interactable, waarvan de zitplaatsgebeurtenissen het script aanroepen. In plaats van de berekening op basis van bones gebruikt de port een lineaire verschuiving op basis van de hoogte van de lokale speler uit `Player.GetCurrentHeight()`.

## Werking in VRChat [#what-the-original-does]

1. De speler klikt op de stoel, waarna `Interact()` de methode `UseAttachedStation()` aanroept.
2. `OnStationEntered` neemt het eigenaarschap over, stuurt naar alle clients het bericht "disable collider" en zet een booleaanse parameter in de `Animator` aan.
3. Zolang de speler zit, bepaalt het script bij elke `LateUpdate` de laagste `y` van vier onderbeenbones en de laagste `z` van vier voetbones. Daarmee berekent het de verschuiving van de zitpositie en stelt het het instappunt van het station in.
4. `[UdonSynced]` synchroniseert de verschuiving met de overige clients, zodat alle spelers dezelfde positie van de zitplaats zien.

## Aanpassingen voor CVR WASM [#port-strategy]

| Origineel | Port |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Sit At Position-actie van CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (alleen een scalaire waarde) |
| Afstelling per bone | Lineair: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` voor hersynchronisatie | Dezelfde gebeurtenisnaam in WASM (gewone methode) |

## Configuratie van de stoel [#wiring]

1. Voeg `AutoAdjustSeat` toe aan het hoofdobject van de stoel.
2. Voeg een collider en een `CVR Interactable` toe aan de stoel. Gebruik een On Interact Down-trigger met een Sit At Position-actie, stel Sitting Location in op het onderliggende object `enterPoint` en koppel de gebeurtenis On Enter Seat aan `AutoAdjustSeat.OnSitClicked` en On Exit Seat aan `OnStandClicked`. De zitplaats volgt de Sitting Location. Als het script `enterPoint` verplaatst, beweegt de zittende speler dus mee. Beide gebeurtenissen worden alleen uitgevoerd op de client van de speler die gaat zitten of opstaat. Die client berekent daardoor de verschuiving en stuurt deze rond.
3. Wijs de `Animator` en de Transform `enterPoint` toe (het onderliggende object dat als Sitting Location is ingesteld).
4. Stel `referenceHeight` in op de ideale avatarhoogte in zittende houding. `verticalGain` bepaalt hoe ver de zitplaats zakt bij kleine avatars.

## Testen [#test-it]

De stoel gebruikt een wereldscript. Upload de wereld en ga met twee clients dezelfde instantie binnen, omdat de positie van de zitplaats naar alle spelers wordt verzonden.

1. Ga met de eerste client op de stoel zitten. De zitplaats gaat omhoog of omlaag afhankelijk van de avatarhoogte en de tweede client toont dezelfde zitpositie.
2. Sta op. De zitplaats keert op beide clients terug naar de rustpositie.
3. Laat een andere client aansluiten terwijl er iemand zit. Die ontvangt de actuele zitpositie van de speler die de toestand bepaalt.

## Broncode [#source]

Het script is [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). De speler die de toestand bepaalt, stuurt in `OnPlayerJoined` de huidige stand van de zitplaats opnieuw rond, zodat ook spelers die later aansluiten dezelfde positie zien. `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Elke client kiest daarom zelf wie de toestand bepaalt: de speler met het laagste netwerk-ID uit `Player.GetAllPlayers()`. Dat is op elke client dezelfde speler.
