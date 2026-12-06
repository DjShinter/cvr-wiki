---
title: PlayerPicker-port
description: In de CVR WASM-port van Reimajo's PickingAvatarsUp (VRChat Udon) gebruikt de opgepakte speler netwerkberichten om op de eigen client de speler te volgen die hem vasthoudt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Om een andere speler op te pakken meet het oorspronkelijke script de afstand van de hand tot de bones van die speler en teleporteert het diens oorsprongspunt elk frame. In CVR WASM kan een client alleen de eigen lokale speler verplaatsen. Daarom verstuurt de speler die iemand oppakt een netwerkbericht dat aangeeft wie wordt vastgehouden. Het script op de ontvangende client beweegt de opgepakte speler vervolgens naar degene die hem vasthoudt. Voor de spelers ziet dat eruit als een gewone tilbeweging, terwijl de verplaatsing binnen de beveiligingsgrenzen blijft.

## Functieoverzicht van de port [#what-ports-and-what-doesnt]

| Functie | Ondersteuning in de port |
| --- | --- |
| Dichtstbijzijnde speler binnen een straal bepalen | Ja, via `Player.GetRemotePlayers()` en `GetViewPoint().GetPointPosition()` |
| Opgepakte speler verplaatsen | Ja, via een netwerkbericht waarop de opgepakte speler zichzelf verplaatst met `LocalPlayer.CharacterController.SetPosition()` |
| Toelatingslijst | Ja, met gebruikers-ID's die door komma's zijn gescheiden |
| Afstand tussen hand en bone meten | CVR stelt de bones van andere spelers niet beschikbaar. Het kijkpunt dient als benadering |
| Oude simulatie van grondcontact | Niet overgezet, omdat die in CVR overbodig is |
| Overmatige logging en gebeurtenismeldingen | Niet overgezet |

## Opzet van de port [#port-strategy]

De port gebruikt een netwerkbericht voor het oppakken en een voor het loslaten.

| Tag | Payload | Richting | Actie bij ontvangst |
| --- | --- | --- | --- |
| `MSG_HOLD` | Netwerk-ID van de opgepakte speler | Van de speler die oppakt naar de opgepakte speler | De ontvangende client stelt `beingHeld = true` in en begint de lokale speler te verplaatsen |
| `MSG_RELEASE` | Netwerk-ID van de opgepakte speler | Van de speler die loslaat naar de opgepakte speler | De ontvangende client stelt `beingHeld = false` in en stopt met het verplaatsen van de lokale speler |

Op de ontvangende client brengt `LateUpdate` de opgepakte speler elk frame naar de positie van de Transform van de speler die hem vasthoudt. Daarbij zet het script eerst de snelheid op nul en roept het daarna `SetPosition` en `SignalDiscontinuity` aan. De verplaatsing gebeurt volledig op de eigen client van de opgepakte speler en vereist dus geen bevoegdheden op een andere client.

## Verplaatsing op de ontvangende client [#why-the-inversion-matters]

In het oorspronkelijke script verplaatst de client van de speler die iemand vasthoudt de opgepakte speler. In CVR werkt `LocalPlayer.CharacterController` uitsluitend voor de lokale speler van de client die de aanroep doet. Laat daarom bij elke interactie waarbij de ene speler de andere verplaatst de ontvangende client de eigen speler bewegen. De pagina [Netwerkcommunicatie](../../networking.md) beschrijft het berichtenmodel in detail.

## Configuratie [#wiring]

1. Voeg `PlayerPicker` toe aan het triggergebied waarmee een speler wordt opgepakt of aan het hoofdobject van een prop die in de hand wordt gehouden.
2. Verbind een CCK-knop of triggergebied met `OnGrabClicked()` en `OnReleaseClicked()`.
3. Houd voor de ontvanger dezelfde configuratie aan. Het wereldscript draait op elke client, zodat de kopie van `PlayerPicker` op de ontvangende client het bericht verwerkt en de lokale speler verplaatst.
4. Laat `whitelist` leeg om alle spelers toe te laten of vul een lijst met door komma's gescheiden gebruikers-ID's in. De controle van de toelatingslijst gebruikt `GetUserId()`, dat een GUID met alleen nullen teruggeeft zolang de gebruiker het wereldrecht `AccessUserIdentity` niet heeft verleend. Vraag dat recht bij het opstarten één keer aan (zie [Wereldrechten](../../world-permissions.md)) of laat de toelatingslijst leeg.

## Broncode [#source]

De volledige implementatie staat in [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
