---
title: PlayerPicker-port
description: "Port van Reimajo's PickingAvatarsUp (VRChat Udon) naar ChilloutVR WASM: de opgetilde speler volgt via netwerkberichten de speler die hem optilt."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

Het origineel tilt een andere speler op door de afstand tussen de hand en de botten van die speler te meten en het oorsprongspunt van de speler elk frame te teleporteren. In CVR WASM kan een client alleen de eigen lokale speler verplaatsen. Daarom werkt de port andersom. De speler die iemand optilt, verstuurt een bericht dat aangeeft dat de andere speler wordt vastgehouden. Het script van de opgetilde speler verplaatst die speler op de eigen client in de richting van degene die hem optilt. Zo blijft de werking binnen de beveiligingsgrenzen en lijkt het alsof de speler wordt opgetild.

## Overzicht van de port [#what-ports-and-what-doesnt]

| Functie | Overgezet? |
| --- | --- |
| Dichtstbijzijnde speler binnen een straal vinden | Ja, `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| De opgetilde speler verplaatsen | Ja, via een bericht. Het doelwit verplaatst zichzelf met `LocalPlayer.CharacterController.SetPosition()` |
| Toelatingslijst | Ja, een door komma's gescheiden lijst met gebruikers-ID's |
| Afstand tussen hand en bot meten | Nee, de botten van andere spelers zijn niet beschikbaar. Het kijkpunt dient als benadering |
| Ondersteuning voor de oude kunstmatige grond | Nee, overbodig in CVR |
| Uitgebreide logging en grote aantallen gebeurtenissen | Nee, niet overgezet |

## Opzet van de port [#port-strategy]

De port gebruikt twee netwerkberichten.

| Tag | Payload | Richting | Effect bij ontvanger |
| --- | --- | --- | --- |
| `MSG_HOLD` | Netwerk-ID van het doelwit | Speler die iemand optilt → doelwit | Doelwit stelt `beingHeld = true` in en begint zichzelf te verplaatsen |
| `MSG_RELEASE` | Netwerk-ID van het doelwit | Speler die iemand optilt → doelwit | Doelwit stelt `beingHeld = false` in en stopt met zichzelf verplaatsen |

Op de client van het doelwit verplaatst `LateUpdate` de eigen speler elk frame naar de positie van het `PlayerPicker`-object (eerst de snelheid op nul zetten, daarna `SetPosition` en `SignalDiscontinuity` aanroepen). Alleen die client voert de verplaatsing uit, zodat er geen zeggenschap over een andere client nodig is.

## Verplaatsing op de eigen client [#why-the-inversion-matters]

In het origineel verplaatst de speler die iemand optilt de vastgehouden speler. In CVR verplaatst `LocalPlayer.CharacterController` alleen de speler op de client die de aanroep uitvoert. Elk mechanisme waarbij een speler een andere speler verplaatst, moet op dezelfde manier worden omgebouwd. De pagina [Netwerkcommunicatie](../../networking.md) beschrijft het berichtmodel in detail.

## Scèneconfiguratie [#wiring]

1. Voeg `PlayerPicker` toe aan een object in de wereld dat de speler die iemand optilt kan dragen, bijvoorbeeld een `CVR Pickup Object` met een `CVR Object Sync`. De vastgehouden speler wordt op de eigen client elk frame naar de positie van dit object verplaatst. Het object moet dus op elke client bewegen. Object Sync verzorgt dat zolang iemand het vasthoudt.
2. Voeg een `CVR Interactable` toe aan hetzelfde object (of gebruik een UI-`Button`) en koppel de Method Call van een actie aan `PlayerPicker.OnGrabClicked` en die van een andere actie aan `OnReleaseClicked`, bijvoorbeeld bij de triggers On Pickup Use Down en On Pickup Use Up. Laat Broadcast Type op Local Not Networked staan, zodat alleen de client van de speler die iemand optilt de acties uitvoert.
3. Aan de ontvangende kant is geen extra configuratie nodig. Het wereldscript draait op elke client. De kopie van `PlayerPicker` op de client van het doelwit ontvangt het bericht en verplaatst de eigen speler.
4. Laat `whitelist` leeg om iedereen toe te laten of vul een door komma's gescheiden lijst met gebruikers-ID's in. De controle van de toelatingslijst roept `GetUserId()` aan. Die functie geeft een GUID met uitsluitend nullen terug, tenzij de gebruiker het wereldrecht `AccessUserIdentity` heeft verleend. Vraag dit recht dus één keer bij het opstarten aan (zie [Wereldrechten](../../world-permissions.md)) of laat de toelatingslijst leeg.

## Test [#test-it]

Het optilmechanisme is een wereldscript waarvoor twee spelers nodig zijn. Upload de wereld en betreed deze met twee clients. Houd het `PlayerPicker`-object binnen de ingestelde `Grab Radius` (standaard 1 m) van het hoofd van de andere speler en druk op de knop om de speler vast te houden. De afstand wordt gemeten vanaf dat object, niet vanaf de speler die het draagt. Op de andere client wordt de speler elk frame naar het object verplaatst en volgt deze het object tijdens het dragen. Druk op de knop om de speler los te laten. De speler stopt dan met volgen. Als `whitelist` is ingevuld, controleer dan of een speler die niet op de lijst staat niemand kan optillen.

## Broncode [#source]

Het volledige script staat in [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
