---
title: Portering af HnFClimbing
description: HeroesNFools' HnFClimbing (VRChat Udon) overført til CVR WASM med klatring styret af grebsakserne i CVRInput og hovedets synspunkt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Med HnFClimbing kan du klatre på vægge i VR ved at gribe fat. Scriptet registrerer grebet på controlleren og lader den hånd, du greb fat med, styre din bevægelse. CVR WASM stiller grebsakserne (`CVRInput.GripLeft`, `CVRInput.GripRight`) til rådighed, men giver ingen adgang til hændernes transformer. Porteringen bruger derfor hovedets synspunkt (`Player.GetViewPoint()`) som erstatning for hånden og flytter spilleren via `LocalPlayer.CharacterController`. Funktionen til at gribe fat i andre spillere er udeladt, fordi den kræver adgang til deres knogler.

## Hvilke funktioner kan overføres?

| Funktion | Kan overføres? |
| --- | --- |
| Registrering af greb | Ja, med `CVRInput.GripLeft` / `GripRight` |
| Registrering af væggens trigger | Ja, med `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spillerbevægelse under greb | Delvist. Hovedets synspunkt erstatter hånden, og `LocalPlayer.CharacterController.SetPosition` flytter spilleren. |
| Udholdenhedsmåler og genopbygning af udholdenhed | Ja, det er ren talbehandling. |
| HUD fastgjort til hånden | Delvist. HUD'et følger hovedet, da hændernes transformer er utilgængelige. |
| Synkronisering af spillerens skalering | Delvist. CVR har ingen hændelse for ændring af avatarens skalering. |
| Greb om andre spilleres knogler | Nej, deres knogler er utilgængelige. |
| Justering af hoppehøjde | Muligt med `LocalPlayer.CharacterController.SetJumpImpulse`, som porteringen udelader. |

## Sådan er porteringen lavet

`OnPlayerTriggerEnter(Player player)` udløses på væggens scriptkomponent, når en spiller træder ind i dens triggerzone. Scriptet reagerer kun på den lokale spiller (`LocalPlayer.PlayerObject`) og gemmer tilstanden i `insideTrigger`. Når `Update` kører, måler scriptet kun, hvis `insideTrigger` er sand, og en grebsakse ligger over tærsklen. Det måler hovedets synspunkt i forhold til `LocalPlayer.CharacterController.GetPosition()`. Spilleren flyttes lige så langt i modsat retning, som den målte forskydning har ændret sig. Målingen er relativ til spilleren, så den bevægelse, scriptet selv skaber, ikke tæller med i forskellen.

For hvert billede, hvor spilleren holder fast, nulstiller scriptet hastigheden, så tyngdekraften ikke trækker spilleren ned. Derefter kalder det `LocalPlayer.CharacterController.SetPosition(..., false)` og `SignalDiscontinuity()`. Udholdenheden falder, mens spilleren holder fast, og genopbygges, når spilleren slipper.

HUD'et (`HnFStaminaBar`) følger hovedet. For hvert `LateUpdate` lægger det `view.GetPointPosition()` sammen med `view.GetPointRotation() * headOffset`. Originalens indstilling `renderOnLeftHand` er udeladt, fordi scriptet ikke kan tilgå håndens transform.

## Opsætning

1. Sæt en collider med `IsTrigger = true` på den væg, du vil kunne klatre på, og tilføj `HnFClimbing` til væggen.
2. Opret et separat rodobjekt til HUD'et med `HnFStaminaBar`. Tildel `currentStaminaOutput` og `maxStaminaOutput` (komponenter af typen `Text` i verdensrummet) samt `staminaGraphicAnimator`, hvis du har en Animator til grafikken. Træk derefter rodobjektet over på `HnFClimbing.staminaBar`.
3. Juster `GripThreshold` (0,75 er en god standardværdi), `MaxStamina` (hvor mange sekunder spilleren kan holde fast uden at slippe) og `StaminaRecoveryRate`.

## Kildekode

Porteringen består af [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) og [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
