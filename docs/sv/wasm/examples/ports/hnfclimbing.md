---
title: Portering av HnFClimbing
description: HeroesNFools HnFClimbing (VRChat Udon) porterad till CVR WASM med klättring som styrs av greppaxlarna i CVRInput och huvudets blickpunkt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Med HnFClimbing kan du klättra på väggar i VR genom att greppa dem. Skriptet känner av greppet på handkontrollen och förankrar spelarens rörelse i handen som tog greppet. CVR WASM ger dig greppaxlarna (`CVRInput.GripLeft`, `CVRInput.GripRight`) men inga transformkomponenter för händerna. Porteringen använder därför huvudets blickpunkt (`Player.GetViewPoint()`) som ersättning för handen och flyttar spelaren via `LocalPlayer.CharacterController`. Att greppa andra spelare kräver åtkomst till deras skelettben och har utelämnats.

## Vad går att portera?

| Funktion | Går att portera? |
| --- | --- |
| Känna av grepp | Ja, med `CVRInput.GripLeft` / `GripRight` |
| Känna av väggens utlösarvolym | Ja, med `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Spelarens rörelse under grepp | Delvis. Huvudets blickpunkt ersätter handen och `LocalPlayer.CharacterController.SetPosition` flyttar spelaren. |
| Uthållighetsmätare och återhämtning | Ja, det är rena beräkningar. |
| HUD fäst på handen | Delvis. HUD:en fästs på huvudet eftersom händernas transformkomponenter inte är tillgängliga. |
| Synkronisering av spelarskala | Delvis. CVR har ingen händelse för ändrad avatarskala. |
| Greppa andra spelare i deras skelettben | Nej, fjärrspelares skelettben är inte tillgängliga. |
| Ändra hopphöjd | Möjligt med `LocalPlayer.CharacterController.SetJumpImpulse`. Funktionen ingår inte i porteringen. |

## Så fungerar porteringen

`OnPlayerTriggerEnter(Player player)` körs på väggens skriptkomponent när en spelare går in i dess utlösarvolym. Skriptet tar bara hänsyn till den lokala spelaren (`LocalPlayer.PlayerObject`) och håller reda på om spelaren är inne med `insideTrigger`. I `Update`, medan `insideTrigger` är satt och en greppaxel ligger över gränsvärdet, mäter skriptet huvudets blickpunkt i förhållande till `LocalPlayer.CharacterController.GetPosition()`. Spelaren flyttas lika långt som förskjutningen har ändrats, fast åt motsatt håll. Genom att mäta relativt spelaren räknar skriptet bort den rörelse det självt orsakar.

Varje bildruta som greppet hålls nollställer skriptet hastigheten så att gravitationen inte drar loss spelaren. Sedan anropar det `LocalPlayer.CharacterController.SetPosition(..., false)` och `SignalDiscontinuity()`. Uthålligheten sjunker under greppet och återhämtar sig när du släpper.

HUD:en (`HnFStaminaBar`) placeras vid huvudet varje `LateUpdate` med `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Originalets alternativ `renderOnLeftHand` har utelämnats eftersom skriptet saknar en transformkomponent för handen.

## Koppla komponenterna

1. Sätt en collider med `IsTrigger = true` på väggen som ska gå att klättra på och lägg till `HnFClimbing` där.
2. Skapa ett separat rotobjekt för HUD:en med `HnFStaminaBar`. Tilldela `currentStaminaOutput` och `maxStaminaOutput` (komponenter av typen `Text` i världskoordinater) samt `staminaGraphicAnimator` om du har en. Dra sedan skriptkomponenten till `HnFClimbing.staminaBar`.
3. Justera `GripThreshold` (0.75 är ett bra standardvärde), `MaxStamina` (antal sekunder du kan hålla greppet) och `StaminaRecoveryRate`.

## Källkod

Porteringen finns i [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) och [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
