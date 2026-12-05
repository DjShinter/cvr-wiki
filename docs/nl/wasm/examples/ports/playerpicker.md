---
title: PlayerPicker-port
description: PickingAvatarsUp van Reimajo (VRChat Udon), overgezet naar CVR WASM. De opgepakte speler volgt degene die hem vasthoudt op basis van netwerkberichten.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Het origineel pakt een andere speler op door de afstand van de hand tot diens bones te meten en het oorsprongspunt van die speler elk frame te teleporteren. In CVR WASM kan elke client alleen zijn eigen lokale speler verplaatsen. Daarom draait de port de rollen om. De speler die iemand oppakt, stuurt een bericht dat aangeeft wie wordt vastgehouden. Op de client van de opgepakte speler beweegt diens eigen script die speler naar degene die hem vasthoudt. Zo blijft de verplaatsing binnen de beveiligingsgrenzen en ziet het er nog steeds uit alsof de speler wordt opgepakt.

## Wat is overgezet?

| Functie | Overgezet? |
| --- | --- |
| De dichtstbijzijnde speler binnen een straal vinden | Ja, met `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| De opgepakte speler verplaatsen | Ja, via een bericht. De opgepakte speler verplaatst zichzelf met `LocalPlayer.CharacterController.SetPosition()` |
| Toelatingslijst | Ja, met een lijst van gebruikers-ID's gescheiden door komma's |
| De afstand van hand tot bone meten | Nee, de bones van andere spelers zijn niet beschikbaar. Het kijkpunt dient als benadering |
| Oude nabootsing van grondcontact | Nee, die is in CVR overbodig |
| Uitgebreide logging en veelvuldige gebeurtenissen | Nee |

## Aanpak van de port

De port gebruikt twee netwerkberichten.

| Tag | Payload | Richting | Wat de ontvanger doet |
| --- | --- | --- | --- |
| `MSG_HOLD` | Netwerk-ID van de opgepakte speler | Van de speler die oppakt naar de opgepakte speler | Stelt `beingHeld = true` in en begint zichzelf te verplaatsen |
| `MSG_RELEASE` | Netwerk-ID van de opgepakte speler | Van de speler die oppakt naar de opgepakte speler | Stelt `beingHeld = false` in en stopt met zichzelf te verplaatsen |

Op de client van de opgepakte speler verplaatst `LateUpdate` de lokale speler elk frame naar de transform van degene die hem vasthoudt. Het script zet de snelheid op nul en roept daarna `SetPosition` en `SignalDiscontinuity` aan. Alleen de eigen client voert deze verplaatsing uit, met de rechten die hij al heeft.

## Waarom de rollen omdraaien?

In het origineel verplaatst degene die een speler vasthoudt die speler zelf. In CVR verplaatst `LocalPlayer.CharacterController` alleen de speler op de client die de aanroep uitvoert. Wil je de ene speler een andere laten verplaatsen, draai de rollen dan op dezelfde manier om. In [Netwerkcommunicatie](../../networking.md) lees je hoe dit berichtenmodel werkt.

## Instellen

1. Voeg `PlayerPicker` toe aan een triggergebied om spelers vast te pakken of aan het hoofdobject van een prop die je vasthoudt.
2. Koppel een CCK-knop (of triggergebied) aan `OnGrabClicked()` en `OnReleaseClicked()`.
3. Aan de kant van de ontvanger hoef je niets extra's in te stellen. Het wereldscript draait op elke client, dus de kopie van `PlayerPicker` op de ontvangende client verwerkt het bericht en verplaatst de lokale speler.
4. Laat `whitelist` leeg om iedereen toe te laten of vul gebruikers-ID's in, gescheiden door komma's. De toelatingslijst gebruikt `GetUserId()`. Die aanroep geeft een GUID met alleen nullen terug zolang de gebruiker het wereldrecht `AccessUserIdentity` niet heeft verleend. Vraag dat recht één keer aan bij het opstarten (zie [Wereldrechten](../../world-permissions.md)) of laat de toelatingslijst leeg.

## Broncode

Het volledige script staat in [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
