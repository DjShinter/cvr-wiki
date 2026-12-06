---
title: Portering av HnFClimbing
description: Klatring fra HeroesNFools’ HnFClimbing for VRChat Udon, portert til CVR WASM med grepaksene i CVRInput og synspunktet ved hodet.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

I HnFClimbing kan VR-spillere klatre ved å gripe tak i en vegg. Når skriptet registrerer et grep på kontrolleren, knytter det spillerens bevegelse til hånden som tok tak. CVR WASM gir tilgang til grepaksene (`CVRInput.GripLeft`, `CVRInput.GripRight`), men ikke til hendenes Transform-komponenter. Porteringen bruker derfor synspunktet ved hodet (`Player.GetViewPoint()`) til å anslå håndens posisjon og flytter spilleren med `LocalPlayer.CharacterController`. Muligheten til å gripe tak i andre spillere er utelatt fordi den forutsetter tilgang til bein i riggen til andre spilleres avatarer.

## Funksjoner i porteringen [#what-ports-and-what-doesnt]

| Funksjon | Støtte i CVR WASM |
| --- | --- |
| Registrering av grep | Ja, med `CVRInput.GripLeft` / `GripRight` |
| Registrering av spillere i veggens triggervolum | Ja, med `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Forflytning mens spilleren holder grepet | Delvis. Skriptet bruker synspunktet ved hodet som erstatning for håndens posisjon og flytter spilleren med `LocalPlayer.CharacterController.SetPosition`. |
| Utholdenhetsmåler og gjenoppretting av utholdenhet | Ja, begge bruker bare tallverdier. |
| HUD på hånden | Delvis. HUD-en følger hodet fordi hendenes Transform-komponenter er utilgjengelige. |
| Synkronisering av spillerens skala | Delvis, siden CVR ikke har noen hendelse for endring av avatarens skala. |
| Grep om andre spillere via bein i riggen | Nei, fordi skriptet mangler tilgang til beina i andre spilleres avatarer. |
| Justering av hopphøyden | Mulig med `LocalPlayer.CharacterController.SetJumpImpulse`, men utelatt i denne porteringen. |

## Bevegelse og utholdenhet [#port-strategy]

Når en spiller går inn i veggens triggervolum, utløses `OnPlayerTriggerEnter(Player player)` på veggens skriptkomponent. Skriptet tar bare hensyn til den lokale spilleren (`LocalPlayer.PlayerObject`) og bruker `insideTrigger` til å holde rede på om spilleren er innenfor. Når `Update` kjører med `insideTrigger` satt og en grepakse over terskelen, måler skriptet hvor synspunktet ved hodet ligger i forhold til posisjonen fra `LocalPlayer.CharacterController.GetPosition()`. Skriptet flytter spilleren like langt som denne forskyvningen har endret seg, i motsatt retning. Siden målingen er relativ til spilleren, påvirkes den ikke av at skriptet flytter spilleren.

For hvert bilde der spilleren holder grepet, nullstiller skriptet hastigheten slik at tyngdekraften ikke trekker spilleren løs. Deretter kaller det `LocalPlayer.CharacterController.SetPosition(..., false)` og `SignalDiscontinuity()`. Utholdenheten synker mens spilleren holder grepet, og bygges opp igjen ellers.

HUD-en (`HnFStaminaBar`) følger hodet ved å oppdatere posisjonen i hver `LateUpdate` med `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Valget `renderOnLeftHand` fra originalen er utelatt fordi skriptet ikke har tilgang til håndens Transform.

## Oppsett av vegg og HUD [#wiring]

1. Legg til en collider med `IsTrigger = true` på veggen som skal kunne klatres på, og legg `HnFClimbing` på samme objekt.
2. Opprett et eget rotobjekt for HUD-en, og legg til `HnFStaminaBar`. Tilordne `currentStaminaOutput` og `maxStaminaOutput` (`Text`-komponenter i verdenskoordinater), og tilordne `staminaGraphicAnimator` hvis du har en Animator for utholdenhetsmåleren. Dra deretter HUD-en til `HnFClimbing.staminaBar`.
3. Juster `GripThreshold` (0,75 er et godt utgangspunkt), `MaxStamina` (hvor mange sekunder spilleren kan holde grepet sammenhengende) og `StaminaRecoveryRate`.

## Kildekode [#source]

Porteringen bruker skriptene [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) og [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
