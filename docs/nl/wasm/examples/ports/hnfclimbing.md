---
title: HnFClimbing-port
description: Een port van HnFClimbing van HeroesNFools (VRChat Udon) naar CVR WASM waarmee je klimt via de invoer van de greepknoppen in CVRInput en het kijkpunt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Met HnFClimbing kunnen VR-spelers muren beklimmen door ze vast te grijpen. Het script detecteert de greepknop en gebruikt de hand waarmee de speler zich vastgrijpt als anker voor de beweging. CVR WASM biedt wel assen voor de greepknoppen (`CVRInput.GripLeft`, `CVRInput.GripRight`), maar geen handtransforms. De port gebruikt daarom het kijkpunt van het hoofd (`Player.GetViewPoint()`) als vervanging voor de hand en verplaatst de speler via `LocalPlayer.CharacterController`. Andere spelers vastgrijpen is weggelaten omdat dat toegang tot hun bones vereist.

## Welke functies zijn overgezet?

| Functie | Overgezet? |
| --- | --- |
| Greep detecteren | Ja, met `CVRInput.GripLeft` / `GripRight` |
| Triggergebied van de muur detecteren | Ja, met `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Speler verplaatsen tijdens het vastgrijpen | Deels. Het kijkpunt dient als vervanging voor de hand. Het script verplaatst de speler met `LocalPlayer.CharacterController.SetPosition`. |
| Balk voor uithoudingsvermogen en herstel | Ja, dit werkt met getallen. |
| HUD aan de hand vastmaken | Deels. De HUD volgt het hoofd, omdat handtransforms onbeschikbaar zijn. |
| Schaal van de speler synchroniseren | Deels. CVR heeft geen gebeurtenis voor wijzigingen in de avatarschaal. |
| Andere spelers bij hun bones vastgrijpen | Nee, het script heeft geen toegang tot de bones van andere spelers. |
| Springhoogte aanpassen | Mogelijk met `LocalPlayer.CharacterController.SetJumpImpulse`. Deze port gebruikt die aanroep niet. |

## Aanpak van de port

`OnPlayerTriggerEnter(Player player)` gaat af op de behaviour van de muur zodra een speler het triggergebied binnenkomt. Het script filtert op de lokale speler (`LocalPlayer.PlayerObject`) en houdt `insideTrigger` bij. Als `insideTrigger` actief is en de waarde van een greepknop boven de drempel ligt, meet het script in `Update` het kijkpunt ten opzichte van `LocalPlayer.CharacterController.GetPosition()`. Vervolgens verplaatst het de speler evenveel in de tegengestelde richting als die relatieve positie is veranderd. Door ten opzichte van de speler te meten, telt de verplaatsing die het script zelf veroorzaakt niet mee.

In elk frame waarin de speler zich vasthoudt, zet het script de snelheid op nul zodat de zwaartekracht de speler niet omlaag trekt. Daarna roept het `LocalPlayer.CharacterController.SetPosition(..., false)` en `SignalDiscontinuity()` aan. Het uithoudingsvermogen neemt af zolang de speler zich vasthoudt en herstelt zodra de speler loslaat.

De HUD (`HnFStaminaBar`) volgt het hoofd bij elke `LateUpdate` met `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. De oorspronkelijke optie `renderOnLeftHand` is weggelaten omdat er geen handtransform is om de HUD aan vast te maken.

## Instellen

1. Zet op de beklimbare muur een collider met `IsTrigger = true` en voeg `HnFClimbing` toe aan dat object.
2. Maak een apart hoofdobject voor de HUD met `HnFStaminaBar`. Wijs `currentStaminaOutput` en `maxStaminaOutput` toe (`Text`-componenten in de wereldruimte) en zo nodig ook `staminaGraphicAnimator`. Sleep de HUD vervolgens naar `HnFClimbing.staminaBar`.
3. Stel `GripThreshold` in (0,75 is een goede standaardwaarde), samen met `MaxStamina` (het aantal seconden dat je je achtereen kunt vasthouden) en `StaminaRecoveryRate`.

## Broncode

De port bestaat uit [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) en [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
