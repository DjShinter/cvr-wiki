---
title: HnFClimbing-port
description: De CVR WASM-port van HnFClimbing van HeroesNFools (VRChat Udon) gebruikt de assen voor de greepknoppen in CVRInput en het kijkpunt om klimmen mogelijk te maken.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Met HnFClimbing kunnen spelers in VR een muur beklimmen door die vast te grijpen. Het oorspronkelijke script leest de greepknoppen van de controllers uit en gebruikt de hand waarmee de speler zich vastgrijpt als ankerpunt voor de beweging. CVR WASM biedt wel assen voor die knoppen (`CVRInput.GripLeft`, `CVRInput.GripRight`), maar geeft scripts geen toegang tot de handtransforms. De port gebruikt daarom het kijkpunt uit `Player.GetViewPoint()` als alternatief voor de hand en verplaatst de speler via `LocalPlayer.CharacterController`. Andere spelers vastgrijpen is weggelaten, omdat het script hun bones daarvoor zou moeten kunnen uitlezen.

## Ondersteuning per functie [#what-ports-and-what-doesnt]

| Functie | Beschikbaarheid in de port |
| --- | --- |
| Detectie van de greepknoppen | Ja, via `CVRInput.GripLeft` / `GripRight`. |
| Detectie van het triggergebied rond de muur | Ja, via `OnPlayerTriggerEnter` / `OnPlayerTriggerExit`. |
| Verplaatsing tijdens het vastgrijpen | Deels. Het kijkpunt dient als ankerpunt en `LocalPlayer.CharacterController.SetPosition` verplaatst de speler. |
| Balk voor uithoudingsvermogen en herstel | Ja, beide zijn uitsluitend gebaseerd op getallen. |
| Bevestiging van de HUD aan de hand | Deels. De HUD volgt het hoofd, omdat de handtransforms niet beschikbaar zijn. |
| Synchronisatie van de schaal van de speler | Deels, omdat CVR geen gebeurtenis biedt die een wijziging van de avatarschaal meldt. |
| Andere spelers aan hun bones vastgrijpen | Nee, het script heeft geen toegang tot de bones van andere spelers. |
| Aanpassing van de springhoogte | Mogelijk via `LocalPlayer.CharacterController.SetJumpImpulse`. De port bevat die functie niet. |

## Verplaatsing en HUD [#port-strategy]

Zodra een speler het triggergebied van de muur binnenkomt, ontvangt het script op de muur `OnPlayerTriggerEnter(Player player)`. Het reageert alleen op de lokale speler (`LocalPlayer.PlayerObject`) en houdt met `insideTrigger` bij of die zich in het gebied bevindt. Zolang `insideTrigger` actief is en de waarde van een van de greepknoppen boven de drempel ligt, bepaalt het script in `Update` waar het kijkpunt ligt ten opzichte van `LocalPlayer.CharacterController.GetPosition()`. Het verplaatst de speler vervolgens even ver als het kijkpunt ten opzichte van de speler is verschoven, maar in de tegengestelde richting. Doordat het script ten opzichte van de speler meet, telt zijn eigen verplaatsing van de speler niet mee.

In elk frame waarin de speler zich vasthoudt, zet het script eerst de snelheid op nul, zodat de zwaartekracht de speler niet van de muur trekt. Daarna roept het `LocalPlayer.CharacterController.SetPosition(..., false)` en `SignalDiscontinuity()` aan. Zolang de speler zich vasthoudt, neemt het uithoudingsvermogen af. Zodra de speler loslaat, herstelt het.

De HUD (`HnFStaminaBar`) volgt het hoofd door bij elke `LateUpdate` zijn positie te bepalen met `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. De optie `renderOnLeftHand` uit het origineel ontbreekt, omdat het script de handtransform niet kan gebruiken als bevestigingspunt voor de HUD.

## Configuratie van de muur en de HUD [#wiring]

1. Voeg aan de beklimbare muur een collider met `IsTrigger = true` toe en plaats `HnFClimbing` op hetzelfde object.
2. Maak voor de HUD een eigen hoofdobject met `HnFStaminaBar`. Vul `currentStaminaOutput` en `maxStaminaOutput` in met `Text`-componenten in het wereldcoördinatenstelsel en wijs ook `staminaGraphicAnimator` toe als er een Animator voor de balk is. Sleep het HUD-object vervolgens naar `HnFClimbing.staminaBar`.
3. Stel `GripThreshold` in (0,75 is een goede standaardwaarde), evenals `MaxStamina` (de maximale tijd in seconden dat een speler zich aaneengesloten kan vasthouden) en `StaminaRecoveryRate`.

## Broncode [#source]

De port bestaat uit [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) en [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
