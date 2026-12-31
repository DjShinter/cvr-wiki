---
title: HnFClimbing-port
description: Een port van HnFClimbing van HeroesNFools (VRChat Udon) naar CVR WASM, waarmee spelers kunnen klimmen door zich vast te grijpen via de assen voor de greepknoppen in CVRInput en het kijkpunt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

Met HnFClimbing kunnen spelers in VR muren beklimmen door ze vast te grijpen. Het script controleert de greepknoppen van de controllers en gebruikt de hand waarmee de speler zich vastgrijpt als ankerpunt voor de beweging. CVR WASM biedt assen voor de greepknoppen (`CVRInput.GripLeft`, `CVRInput.GripRight`), maar geen handtransforms. De port gebruikt daarom het kijkpunt bij het hoofd van de speler (`Player.GetViewPoint()`) als vervanging voor de hand en verplaatst de speler via `LocalPlayer.CharacterController`. De functie waarmee een speler een andere speler kan vastgrijpen ontbreekt, omdat daarvoor toegang tot de bones van andere spelers nodig is.

## Ondersteuning per functie [#what-ports-and-what-doesnt]

| Functie | Beschikbaarheid in de port |
| --- | --- |
| Detectie van de greepknoppen | Ja, via `CVRInput.GripLeft` / `GripRight` |
| Detectie van het triggergebied van de muur | Ja, via `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Verplaatsing tijdens het vastgrijpen | Deels: het kijkpunt vervangt de hand en `LocalPlayer.CharacterController.SetPosition` verplaatst de speler |
| Balk voor uithoudingsvermogen en herstel | Ja, uitsluitend op basis van getallen |
| Bevestiging van de HUD aan de hand | Deels: de HUD volgt het hoofd omdat handtransforms niet beschikbaar zijn |
| Synchronisatie van de schaal van de speler | Deels: CVR heeft geen gebeurtenis voor wijzigingen van de avatarschaal |
| Andere spelers aan hun bones vastgrijpen | Nee, er is geen toegang tot de bones van andere spelers |
| Aanpassing van de spronghoogte | Mogelijk via `LocalPlayer.CharacterController.SetJumpImpulse`, maar deze port bevat die functie niet |

## Verplaatsing en HUD [#port-strategy]

Zodra een speler het triggergebied van de muur binnenkomt, ontvangt het script op de muur `OnPlayerTriggerEnter(Player player)`. Het script reageert alleen op de lokale speler (`LocalPlayer.PlayerObject`) en houdt in `insideTrigger` bij of die zich binnen het triggergebied bevindt. In `Update` bepaalt het script, zolang `insideTrigger` waar is en de waarde van een as van de greepknoppen boven de drempelwaarde ligt, de positie van het kijkpunt ten opzichte van `LocalPlayer.CharacterController.GetPosition()`. Vervolgens verplaatst het de speler in tegengestelde richting over de afstand waarmee die relatieve positie is veranderd. Door ten opzichte van de speler te meten, telt de verplaatsing door het script zelf niet mee in de verschilwaarde.

In elk frame waarin de speler zich vastgrijpt, zet het script de snelheid op nul zodat de zwaartekracht de speler niet van de muur trekt. Daarna roept het `LocalPlayer.CharacterController.SetPosition(..., false)` en `SignalDiscontinuity()` aan. Het uithoudingsvermogen neemt af zolang de speler zich vasthoudt en herstelt zodra de speler loslaat.

De HUD (`HnFStaminaBar`) volgt het hoofd bij elke `LateUpdate` met `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. De optie `renderOnLeftHand` uit het origineel ontbreekt omdat er geen handtransform beschikbaar is om de HUD aan te bevestigen.

## Configuratie van de muur en de HUD [#wiring]

1. Plaats een collider met `IsTrigger = true` op de beklimbare muur en voeg `HnFClimbing` toe.
2. Maak voor de HUD een afzonderlijk hoofdobject met `HnFStaminaBar`. Wijs `currentStaminaOutput` en `maxStaminaOutput` toe (`Text`-componenten in het wereldcoördinatenstelsel) en indien beschikbaar ook `staminaGraphicAnimator`. Sleep de component vervolgens naar `HnFClimbing.staminaBar`.
3. Stel `GripThreshold` in (0,75 is een goede standaardwaarde), evenals `MaxStamina` (het aantal seconden dat de speler zich onafgebroken kan vasthouden) en `StaminaRecoveryRate`.

## Testen [#test-it]

Het klimscript is bedoeld voor een wereld. Gebruik Build & Test in de builder van de CCK en test het in VR. Loop het triggergebied van de muur binnen, druk een greepknop in tot voorbij de drempelwaarde en beweeg het hoofd omlaag. De speler beweegt omhoog langs de muur. Het uithoudingsvermogen op de balk neemt af tijdens het vasthouden en de balk vult zich weer bij het loslaten. Zodra het uithoudingsvermogen op is, valt de speler.

## Broncode [#source]

De port bestaat uit [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) en [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
