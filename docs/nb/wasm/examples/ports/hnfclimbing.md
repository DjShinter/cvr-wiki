---
title: Portering av HnFClimbing
description: HeroesNFools’ HnFClimbing (VRChat Udon) portert til CVR WASM med klatring styrt av grepaksene i CVRInput og synspunktet ved hodet.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Med HnFClimbing kan VR-spillere klatre ved å gripe tak i vegger. Skriptet registrerer grepet på kontrolleren og forankrer spillerens bevegelse til hånda som tok tak. CVR WASM gir tilgang til grepaksene (`CVRInput.GripLeft`, `CVRInput.GripRight`), men skriptene har ikke tilgang til hendenes Transform-komponenter. Porteringen bruker synspunktet ved hodet (`Player.GetViewPoint()`) i stedet for hånda og flytter spilleren med `LocalPlayer.CharacterController`. Funksjonen for å gripe tak i andre spillere er utelatt, siden den trenger tilgang til beina i riggen deres.

## Hva kan porteres?

| Funksjon | Kan porteres? |
| --- | --- |
| Registrering av grep | Ja, med `CVRInput.GripLeft` / `GripRight` |
| Registrering av spillere i veggens triggervolum | Ja, med `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spillerbevegelse mens grepet holdes | Delvis. Synspunktet ved hodet brukes som erstatning for hånda. Spilleren flyttes med `LocalPlayer.CharacterController.SetPosition`. |
| Utholdenhetsmåler og gjenvinning av utholdenhet | Ja, beregnes med tallverdier |
| HUD festet til hånda | Delvis. Festes til hodet fordi hendenes Transform-komponenter er utilgjengelige. |
| Synkronisering av spillerens skala | Delvis. CVR har ingen hendelse for endring av avatarens skala. |
| Gripe andre spillere via beina i riggen | Nei, beina til andre spillere er utilgjengelige |
| Justere hopphøyden | Mulig med `LocalPlayer.CharacterController.SetJumpImpulse`, men utelatt i porteringen |

## Slik er skriptet portert

`OnPlayerTriggerEnter(Player player)` utløses på veggens skriptkomponent når en spiller går inn i triggervolumet. Skriptet følger bare med på den lokale spilleren (`LocalPlayer.PlayerObject`) og registrerer om spilleren er innenfor i `insideTrigger`. I `Update` sjekker skriptet om `insideTrigger` er satt og en grepakse ligger over terskelen. I så fall måler det hvor synspunktet ved hodet ligger i forhold til `LocalPlayer.CharacterController.GetPosition()`. Det flytter spilleren like langt som denne forskyvningen har endret seg, men i motsatt retning. Ved å måle relativt til spilleren holder skriptet sin egen forflytning utenfor beregningen.

For hvert bilde der du holder grepet, nullstiller skriptet hastigheten slik at tyngdekraften ikke drar spilleren ned. Deretter kaller det `LocalPlayer.CharacterController.SetPosition(..., false)` og `SignalDiscontinuity()`. Utholdenheten synker mens du holder grepet og bygges opp igjen når du slipper.

HUD-en (`HnFStaminaBar`) festes til hodet ved hver `LateUpdate` med `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Valget `renderOnLeftHand` fra originalen er fjernet fordi skriptet ikke har tilgang til en Transform på hånda.

## Oppsett

1. Legg til en kolliderer med `IsTrigger = true` på veggen du skal kunne klatre på, og legg til `HnFClimbing` på samme objekt.
2. Lag et eget rotobjekt for HUD-en med `HnFStaminaBar`. Tilordne `currentStaminaOutput` og `maxStaminaOutput` (`Text`-komponenter i verdenskoordinater) og eventuelt `staminaGraphicAnimator`. Dra deretter HUD-en til `HnFClimbing.staminaBar`.
3. Juster `GripThreshold` (0.75 er et godt utgangspunkt), `MaxStamina` (sekunder du kan holde grepet sammenhengende) og `StaminaRecoveryRate`.

## Kildekode

Porteringen består av [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) og [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
