---
title: Portering av HnFClimbing
description: HeroesNFools HnFClimbing för VRChat Udon, porterad till CVR WASM med klättring som styrs av greppaxlarna i CVRInput och huvudets vypunkt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing låter VR-spelare klättra genom att ta tag i väggar. Skriptet känner av greppet på handkontrollen och förankrar spelarens rörelse vid den hand som tog tag i väggen. CVR WASM ger tillgång till greppaxlarna (`CVRInput.GripLeft`, `CVRInput.GripRight`) men inte till händernas transformkomponenter. Porteringen använder därför huvudets vypunkt (`Player.GetViewPoint()`) som ersättning för handen och flyttar spelaren via `LocalPlayer.CharacterController`. Funktionen för att ta tag i andra spelare har utelämnats eftersom den kräver åtkomst till deras skelettben.

## Stöd för originalets funktioner [#what-ports-and-what-doesnt]

| Funktion | Stöd i porteringen |
| --- | --- |
| Avläsning av grepp | Ja, via `CVRInput.GripLeft` och `GripRight` |
| Avläsning av väggens utlösarvolym | Ja, via `OnPlayerTriggerEnter` och `OnPlayerTriggerExit` |
| Spelarens rörelse under greppet | Delvis. Huvudets vypunkt får representera handen och spelaren flyttas med `LocalPlayer.CharacterController.SetPosition`. |
| Uthållighetsmätare och återhämtning | Ja, bygger enbart på numeriska beräkningar. |
| HUD fäst vid handen | Delvis. HUD:en fästs vid huvudet eftersom händernas transformkomponenter inte är tillgängliga. |
| Synkronisering av spelarens skala | Delvis, CVR saknar en händelse för ändring av avatarens skala. |
| Grepp om andra spelare via skelettben | Nej, åtkomst till andra spelares skelettben saknas. |
| Justering av hopphöjd | Möjligt med `LocalPlayer.CharacterController.SetJumpImpulse`, men ingår inte i porteringen. |

## Anpassningar för CVR WASM [#port-strategy]

`OnPlayerTriggerEnter(Player player)` utlöses på väggens skriptkomponent när en spelare går in i väggens utlösarvolym. Skriptet filtrerar fram den lokala spelaren (`LocalPlayer.PlayerObject`) och håller reda på om spelaren befinner sig i volymen med `insideTrigger`. I `Update`, när `insideTrigger` är satt och en greppaxel ligger över tröskelvärdet, mäter skriptet huvudets vypunkt relativt spelarens position från `LocalPlayer.CharacterController.GetPosition()`. Spelaren flyttas sedan lika långt som den relativa förskjutningen har ändrats, fast i motsatt riktning. Genom att mäta relativt spelaren undviks att skriptets egen förflyttning påverkar differensen.

Varje bildruta som greppet hålls nollställer skriptet hastigheten så att gravitationen inte drar loss spelaren, och anropar därefter `LocalPlayer.CharacterController.SetPosition(..., false)` och `SignalDiscontinuity()`. Uthålligheten minskar under greppet och återhämtas däremellan.

HUD:en (`HnFStaminaBar`) placerar sig vid huvudet vid varje `LateUpdate` med `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Originalets alternativ `renderOnLeftHand` har tagits bort eftersom handens transformkomponent inte finns tillgänglig.

## Koppling mellan komponenter [#wiring]

1. Lägg till en collider med `IsTrigger = true` på väggen som ska gå att klättra på och lägg till `HnFClimbing` på samma objekt.
2. Skapa ett separat rotobjekt för HUD:en med `HnFStaminaBar`. Tilldela `currentStaminaOutput` och `maxStaminaOutput` var sin `Text`-komponent i världskoordinater och tilldela `staminaGraphicAnimator` om en sådan komponent finns. Dra sedan HUD-komponenten till `HnFClimbing.staminaBar`.
3. Ställ in `GripThreshold` (0,75 är ett lämpligt standardvärde), `MaxStamina` (antal sekunder som greppet kan hållas i sträck) och `StaminaRecoveryRate`.

## Testning [#test-it]

Klättringsskriptet är avsett för världar. Använd Build & Test i CCK:s byggverktyg och testa i VR. Gå in i väggens utlösarvolym, håll in greppet över tröskelvärdet och rör huvudet nedåt, så flyttas spelaren uppåt längs väggen. Uthållighetsmätaren töms medan greppet hålls och fylls på när det släpps. När uthålligheten tar slut faller spelaren.

## Källkod [#source]

Porteringen består av [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) och [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
