---
title: Portering af HnFClimbing
description: Portering af HeroesNFools' HnFClimbing (VRChat Udon) til CVR WASM med klatring ved håndgreb styret af grebsakserne i CVRInput og hovedets synspunkt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

Med HnFClimbing kan VR-spillere klatre ved at gribe fat i vægge. Scriptet registrerer grebet på controlleren og forankrer spillerens bevægelse i den hånd, der først greb fat. CVR WASM giver adgang til grebsakserne (`CVRInput.GripLeft`, `CVRInput.GripRight`), men ikke til hændernes transformer. Porteringen bruger derfor hovedets synspunkt (`Player.GetViewPoint()`) som erstatning for hånden og flytter spilleren via `LocalPlayer.CharacterController`. Muligheden for at gribe fat i andre spillere er udeladt, da den kræver adgang til deres knogler.

## Funktioner i porteringen [#what-ports-and-what-doesnt]

| Funktion | Understøttelse |
| --- | --- |
| Registrering af greb | Ja, via `CVRInput.GripLeft` / `GripRight` |
| Registrering af spillere i væggens triggerzone | Ja, via `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spillerens bevægelse under grebet | Delvis. Hovedets synspunkt erstatter hånden, og spilleren flyttes med `LocalPlayer.CharacterController.SetPosition`. |
| Udholdenhedsbjælke og genopbygning af udholdenhed | Ja, kræver kun talberegninger |
| HUD fastgjort til hånden | Delvis. HUD'et følger hovedet, da scriptet ikke har adgang til hændernes transformer. |
| Synkronisering af spillerens skalering | Delvis. CVR har ingen hændelse for ændring af avatarens skalering. |
| Greb om andre spillere via deres knogler | Nej, ingen adgang til andre spilleres knogler |
| Justering af hoppehøjde | Mulig med `LocalPlayer.CharacterController.SetJumpImpulse`, men udeladt af porteringen |

## Bevægelse og udholdenhed i porteringen [#port-strategy]

`OnPlayerTriggerEnter(Player player)` udløses på væggens scriptkomponent, når en spiller kommer ind i dens triggerzone. Scriptet reagerer kun på den lokale spiller (`LocalPlayer.PlayerObject`) og registrerer i `insideTrigger`, om spilleren befinder sig i zonen. I `Update` måler scriptet hovedets synspunkt i forhold til `LocalPlayer.CharacterController.GetPosition()`, når `insideTrigger` er sand, og en grebsakse overstiger tærsklen. Scriptet flytter spilleren lige så langt, som denne forskydning har ændret sig, men i modsat retning. Ved at måle relativt til spillerens position undgår scriptet, at dets egen bevægelse tæller med i forskellen.

I hvert billede, hvor spilleren holder fast, nulstiller scriptet hastigheden, så tyngdekraften ikke trækker spilleren væk fra væggen. Derefter kalder det `LocalPlayer.CharacterController.SetPosition(..., false)` og `SignalDiscontinuity()`. Udholdenheden falder, mens spilleren holder fast, og genopbygges ellers.

HUD'et (`HnFStaminaBar`) følger hovedet ved hvert kald til `LateUpdate` ved at beregne placeringen som `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Originalens indstilling `renderOnLeftHand` er udeladt, da der ikke er adgang til en transform på hånden, som HUD'et kan følge.

## Opsætning [#wiring]

1. Tilføj en collider med `IsTrigger = true` og komponenten `HnFClimbing` til væggen, der skal kunne klatres på.
2. Opret et separat rodobjekt til HUD'et med `HnFStaminaBar`. Tildel `currentStaminaOutput` og `maxStaminaOutput` (komponenter af typen `Text` i verdensrummet) samt `staminaGraphicAnimator`, hvis du har en sådan. Træk derefter komponenten ind i feltet `HnFClimbing.staminaBar`.
3. Justér `GripThreshold` (0,75 er en god standardværdi), `MaxStamina` (antal sekunder, spilleren kan holde fast ad gangen) og `StaminaRecoveryRate`.

## Afprøvning [#test-it]

Klatrescriptet er beregnet til en verden. Brug Build & Test i CCK's byggeværktøj, og afprøv klatringen i VR. Gå ind i væggens triggerzone, hold grebet over tærsklen, og bevæg hovedet nedad. Du bevæger dig så op ad væggen. Udholdenhedsbjælken tømmes, mens du holder fast, og fyldes igen, når du slipper. Når udholdenheden er opbrugt, falder du ned.

## Kildekode [#source]

Porteringen består af [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) og [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
