---
title: Portering av HnFClimbing
description: HeroesNFools' HnFClimbing for VRChat Udon, portert til CVR WASM med klatring styrt av grepaksene i CVRInput og synspunktet ved hodet.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

Med HnFClimbing kan VR-spillere klatre ved å gripe tak i vegger. Skriptet registrerer grep på kontrolleren og knytter spillerens bevegelse til hånden som tok tak. CVR WASM gir tilgang til grepaksene (`CVRInput.GripLeft`, `CVRInput.GripRight`), men ikke til hendenes Transform-komponenter. Porteringen bruker derfor synspunktet ved hodet (`Player.GetViewPoint()`) som erstatning for håndens posisjon og flytter spilleren med `LocalPlayer.CharacterController`. Muligheten til å gripe tak i andre spillere er utelatt fordi den krever tilgang til bein i andre spilleres avatarer.

## Funksjoner i porteringen [#what-ports-and-what-doesnt]

| Funksjon | Støtte i CVR WASM |
| --- | --- |
| Registrering av grep | Ja, med `CVRInput.GripLeft` / `GripRight` |
| Registrering av spillere i veggens triggervolum | Ja, med `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Forflytning mens spilleren holder grepet | Delvis. Synspunktet ved hodet erstatter håndens posisjon, og spilleren flyttes med `LocalPlayer.CharacterController.SetPosition`. |
| Utholdenhetsmåler og gjenoppretting av utholdenhet | Ja, bruker bare tallverdier. |
| HUD festet til hånden | Delvis. HUD-en festes til hodet fordi hendenes Transform-komponenter er utilgjengelige. |
| Synkronisering av spillerens skala | Delvis. CVR har ingen hendelse for endring av avatarens skala. |
| Grep om andre spillere via bein i riggen | Nei. Skriptet har ingen tilgang til beina i andre spilleres avatarer. |
| Justering av hopphøyden | Mulig med `LocalPlayer.CharacterController.SetJumpImpulse`, men utelatt i porteringen. |

## Bevegelse og utholdenhet [#port-strategy]

Når en spiller går inn i veggens triggervolum, utløses `OnPlayerTriggerEnter(Player player)` på veggens skriptkomponent. Skriptet tar bare hensyn til den lokale spilleren (`LocalPlayer.PlayerObject`) og holder rede på om spilleren er innenfor med `insideTrigger`. I `Update`, når `insideTrigger` er satt og en grepakse ligger over terskelen, måler skriptet synspunktet ved hodet i forhold til posisjonen fra `LocalPlayer.CharacterController.GetPosition()`. Det flytter deretter spilleren like langt som denne forskyvningen har endret seg, i motsatt retning. Siden målingen er relativ til spilleren, inngår ikke skriptets egen forflytning i den målte endringen.

For hvert bilde der spilleren holder grepet, nullstiller skriptet hastigheten slik at tyngdekraften ikke trekker spilleren løs, og kaller deretter `LocalPlayer.CharacterController.SetPosition(..., false)` og `SignalDiscontinuity()`. Utholdenheten synker mens spilleren holder grepet, og bygges ellers opp igjen.

HUD-en (`HnFStaminaBar`) holder seg festet til hodet ved å oppdatere posisjonen i hver `LateUpdate` med `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Valget `renderOnLeftHand` fra originalen er utelatt fordi skriptet ikke har tilgang til håndens Transform å feste HUD-en til.

## Oppsett av vegg og HUD [#wiring]

1. Legg en collider med `IsTrigger = true` på veggen som skal kunne klatres på, og legg til `HnFClimbing` på samme objekt.
2. Opprett et eget rotobjekt for HUD-en med `HnFStaminaBar`. Tilordne `currentStaminaOutput` og `maxStaminaOutput` (`Text`-komponenter i verdenskoordinater) og eventuelt `staminaGraphicAnimator`, og dra deretter HUD-en til `HnFClimbing.staminaBar`.
3. Juster `GripThreshold` (0,75 er et godt utgangspunkt), `MaxStamina` (antall sekunder spilleren kan holde grepet sammenhengende) og `StaminaRecoveryRate`.

## Testing [#test-it]

Klatreskriptet er laget for verdener. Bruk Build & Test i byggeverktøyet til CCK og test i VR. Gå inn i veggens triggervolum, hold grepet over terskelen og beveg hodet nedover. Da beveger du deg oppover langs veggen. Utholdenhetsmåleren tømmes mens du holder fast, og fylles igjen når du slipper. Når utholdenheten tar slutt, faller du.

## Kildekode [#source]

Porteringen består av [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) og [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
