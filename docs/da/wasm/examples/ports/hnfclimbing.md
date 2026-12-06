---
title: Portering af HnFClimbing
description: Porteringen af HeroesNFools' HnFClimbing (VRChat Udon) til CVR WASM bruger grebsakserne i CVRInput og hovedets synspunkt til at styre klatringen.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing lader spillere i VR klatre ved at gribe fat i vægge. Scriptet registrerer grebet på controlleren og bruger bevægelsen af den hånd, der greb fat, til at styre spillerens bevægelse. CVR WASM giver adgang til grebsakserne (`CVRInput.GripLeft`, `CVRInput.GripRight`), men fordi scriptet ikke kan læse hændernes transformer, bruger porteringen hovedets synspunkt (`Player.GetViewPoint()`) som erstatning og flytter spilleren via `LocalPlayer.CharacterController`. Muligheden for at gribe fat i andre spillere er udeladt, da den kræver adgang til deres knogler.

## Funktioner i porteringen [#what-ports-and-what-doesnt]

| Funktion | Understøttelse |
| --- | --- |
| Registrering af greb | Understøttet via `CVRInput.GripLeft` / `GripRight`. |
| Registrering af spillere i væggens triggerzone | Understøttet via `OnPlayerTriggerEnter` / `OnPlayerTriggerExit`. |
| Spillerens bevægelse, mens grebet holdes | Delvist understøttet. Scriptet bruger hovedets synspunkt i stedet for hånden og flytter spilleren med `LocalPlayer.CharacterController.SetPosition`. |
| Visning og genopbygning af udholdenhed | Understøttet, da begge dele kun kræver talberegning. |
| HUD fastgjort til hånden | Delvist understøttet. HUD'et følger hovedet, fordi scriptet ikke kan læse hændernes transformer. |
| Synkronisering af spillerens skalering | Delvist understøttet, da CVR ikke udløser en hændelse, når avatarens skalering ændres. |
| Greb om andre spillere via deres knogler | Udeladt, fordi scriptet ikke har adgang til andre spilleres knogler. |
| Justering af hoppehøjde | Kan laves med `LocalPlayer.CharacterController.SetJumpImpulse`, men er udeladt af porteringen. |

## Bevægelse og udholdenhed i porteringen [#port-strategy]

Når en spiller kommer ind i væggens triggerzone, kaldes `OnPlayerTriggerEnter(Player player)` på væggens scriptkomponent. Scriptet reagerer kun på den lokale spiller (`LocalPlayer.PlayerObject`) og gemmer, om spilleren er i zonen, i `insideTrigger`. I `Update` måler scriptet kun forskydningen, når `insideTrigger` er sand, og en grebsakse overstiger tærsklen. Det måler hovedets synspunkt i forhold til spillerens position fra `LocalPlayer.CharacterController.GetPosition()` og flytter spilleren lige så langt, som forskydningen har ændret sig, men i den modsatte retning. Fordi målingen tager udgangspunkt i spillerens position, tæller den bevægelse, scriptet selv skaber, ikke med i forskellen.

I hvert billede, hvor spilleren holder fast, nulstiller scriptet først hastigheden, så tyngdekraften ikke trækker spilleren væk fra væggen, og kalder derefter `LocalPlayer.CharacterController.SetPosition(..., false)` og `SignalDiscontinuity()`. Spilleren bruger udholdenhed, mens grebet holdes, og genvinder den, når grebet slippes.

HUD'et (`HnFStaminaBar`) følger hovedet ved hvert kald til `LateUpdate`. Scriptet beregner placeringen ved at lægge `view.GetPointPosition()` sammen med `view.GetPointRotation() * headOffset`. Indstillingen `renderOnLeftHand` fra originalen er udeladt, da HUD'et ikke har adgang til den transform, det skulle følge på hånden.

## Opsætning [#wiring]

1. Tilføj en collider med `IsTrigger = true` og komponenten `HnFClimbing` til den væg, der skal kunne klatres på.
2. Opret et særskilt rodobjekt til HUD'et, og tilføj `HnFStaminaBar`. Tildel `currentStaminaOutput` og `maxStaminaOutput` hver sin komponent af typen `Text` i verdensrummet, og tildel også `staminaGraphicAnimator`, hvis HUD'et har en Animator. Træk til sidst rodobjektet til feltet `HnFClimbing.staminaBar`.
3. Justér `GripThreshold` (0,75 er en god standardværdi), `MaxStamina` (hvor mange sekunder spilleren kan holde fast ad gangen) og `StaminaRecoveryRate`.

## Kildekode [#source]

Klatringen styres af [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs), mens [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs) står for HUD'et.
