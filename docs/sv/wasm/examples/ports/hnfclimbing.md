---
title: Portering av HnFClimbing
description: HeroesNFools HnFClimbing för VRChat Udon, porterad till CVR WASM med klättring där greppet läses från CVRInput och rörelsen utgår från huvudets vypunkt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Med HnFClimbing kan VR-spelare klättra genom att greppa en vägg. Skriptet känner av greppet på handkontrollen och förankrar spelarens rörelse vid handen som tog tag i väggen. CVR WASM ger skriptet tillgång till greppaxlarna (`CVRInput.GripLeft` och `CVRInput.GripRight`), medan händernas transformkomponenter är otillgängliga. Porteringen använder därför huvudets vypunkt (`Player.GetViewPoint()`) i handens ställe och flyttar spelaren via `LocalPlayer.CharacterController`. Möjligheten att greppa andra spelare har utelämnats eftersom den kräver åtkomst till deras skelettben.

## Stöd för originalets funktioner [#what-ports-and-what-doesnt]

| Funktion | Stöd i porteringen |
| --- | --- |
| Detektering av grepp | Ja, via `CVRInput.GripLeft` och `GripRight` |
| Detektering av spelare i väggens utlösarvolym | Ja, via `OnPlayerTriggerEnter` och `OnPlayerTriggerExit` |
| Spelarens rörelse under greppet | Delvis. Rörelsen utgår från huvudets vypunkt i stället för handen, och `LocalPlayer.CharacterController.SetPosition` flyttar spelaren. |
| Uthållighetsmätare och återhämtning | Ja, båda bygger enbart på beräkningar. |
| HUD fäst vid handen | Delvis. Eftersom händernas transformkomponenter är otillgängliga fästs HUD:en vid huvudet. |
| Synkronisering av spelarens skala | Delvis, eftersom CVR saknar en händelse som utlöses när avatarens skala ändras. |
| Grepp om andra spelare utifrån skelettbenens positioner | Nej, skriptet har inte tillgång till andra spelares skelettben. |
| Justering av hopphöjden | Kan göras med `LocalPlayer.CharacterController.SetJumpImpulse` men ingår inte i porteringen. |

## Anpassningar för CVR WASM [#port-strategy]

När en spelare går in i väggens utlösarvolym körs `OnPlayerTriggerEnter(Player player)` på väggens skriptkomponent. Skriptet tar bara hänsyn till den lokala spelaren (`LocalPlayer.PlayerObject`) och sparar i `insideTrigger` om spelaren befinner sig i volymen. När `Update` körs med `insideTrigger` satt och en greppaxel över tröskelvärdet mäter skriptet förskjutningen mellan huvudets vypunkt och spelarens position från `LocalPlayer.CharacterController.GetPosition()`. Därefter flyttar det spelaren lika långt som förskjutningen har ändrats, men i motsatt riktning. Eftersom förskjutningen mäts relativt spelaren påverkas förändringen inte av den rörelse som skriptet självt orsakar.

Så länge spelaren håller greppet nollställer skriptet hastigheten varje bildruta för att hindra gravitationen från att dra loss spelaren, innan det anropar `LocalPlayer.CharacterController.SetPosition(..., false)` och `SignalDiscontinuity()`. Uthålligheten minskar medan spelaren håller greppet och återhämtas när greppet släpps.

HUD:en (`HnFStaminaBar`) uppdaterar sin position vid huvudet varje gång `LateUpdate` körs, med `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Originalets alternativ `renderOnLeftHand` har utelämnats eftersom HUD:en inte har tillgång till handens transformkomponent.

## Koppling mellan komponenter [#wiring]

1. Lägg till en collider med `IsTrigger = true` på klätterväggen och lägg till komponenten `HnFClimbing` på samma vägg.
2. Skapa ett separat rotobjekt för HUD:en med komponenten `HnFStaminaBar`. Tilldela fälten `currentStaminaOutput` och `maxStaminaOutput` var sin `Text`-komponent som visas i världskoordinater, och tilldela `staminaGraphicAnimator` om en Animator-komponent finns. Dra sedan skriptkomponenten till `HnFClimbing.staminaBar`.
3. Ställ in `GripThreshold`, där 0,75 är ett bra standardvärde, `MaxStamina`, som anger hur många sekunder ett grepp kan hållas, och `StaminaRecoveryRate`.

## Källkod [#source]

Porteringens källkod finns i [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) och [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
