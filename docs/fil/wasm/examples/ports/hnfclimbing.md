---
title: Port ng HnFClimbing
description: Port ng HnFClimbing ng HeroesNFools (VRChat Udon) sa CVR WASM na gumagamit ng mga grip axis ng CVRInput at viewpoint ng ulo para sa pag-akyat gamit ang kamay.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Sa HnFClimbing, puwede kang umakyat sa pader sa VR sa pamamagitan ng pagkapit. Dinedetect nito ang grip sa controller at ginagawang anchor ng galaw mo ang kamay na unang kumapit. May mga grip axis na magagamit sa CVR WASM (`CVRInput.GripLeft`, `CVRInput.GripRight`), pero walang transform ng kamay. Ginagamit ng port ang viewpoint ng ulo (`Player.GetViewPoint()`) bilang pamalit sa posisyon ng kamay at ginagalaw ang manlalaro gamit ang `LocalPlayer.CharacterController`. Inalis ang paghawak sa ibang manlalaro dahil kailangan nito ng access sa mga remote na bone.

## Mga bahaging puwedeng i-port

| Feature | Puwedeng i-port? |
| --- | --- |
| Pag-detect ng grip | Oo, gamit ang `CVRInput.GripLeft` / `GripRight` |
| Pag-detect ng trigger ng pader | Oo, gamit ang `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Galaw ng manlalaro habang nakakapit | Bahagya. Viewpoint ng ulo ang pamalit sa posisyon ng kamay. Ginagamit ang `LocalPlayer.CharacterController.SetPosition` para igalaw ang manlalaro. |
| Stamina bar at pag-recover ng stamina | Oo, puro numero lang ang kailangan. |
| HUD na nakakabit sa kamay | Bahagya. Sa ulo ito nakakabit dahil walang magamit na transform ng kamay. |
| Pag-sync ng scale ng manlalaro | Bahagya. Walang event ang CVR para sa pagbabago ng scale ng avatar. |
| Paghawak sa ibang manlalaro gamit ang mga bone | Hindi, dahil walang access sa mga remote na bone. |
| Pag-adjust ng taas ng talon | Puwede gamit ang `LocalPlayer.CharacterController.SetJumpImpulse`. Wala ito sa port. |

## Paraan ng pag-port

Nagti-trigger ang `OnPlayerTriggerEnter(Player player)` sa behaviour ng pader kapag may manlalarong pumasok sa trigger nito. Lokal na manlalaro lang (`LocalPlayer.PlayerObject`) ang pinapansin ng script at mino-monitor nito ang `insideTrigger`. Sa `Update`, habang naka-set ang `insideTrigger` at lampas sa threshold ang isang grip axis, sinusukat ng script ang offset ng viewpoint ng ulo mula sa `LocalPlayer.CharacterController.GetPosition()`. Ginagalaw nito ang manlalaro nang kasinlayo ng pagbabago sa offset, sa kabilang direksiyon. Dahil posisyon ng manlalaro ang batayan ng sukat, hindi nasasama sa pagbabago ng offset ang galaw na gawa mismo ng script.

Sa bawat frame na nakakapit ang manlalaro, sine-set ng script sa zero ang velocity para hindi siya mahila pababa ng gravity. Pagkatapos, tinatawag nito ang `LocalPlayer.CharacterController.SetPosition(..., false)` at `SignalDiscontinuity()`. Unti-unting nauubos ang stamina habang nakakapit at bumabalik ito kapag bumitaw.

Sa bawat `LateUpdate`, kumakabit ang HUD (`HnFStaminaBar`) sa ulo gamit ang `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Wala ang option na `renderOnLeftHand` ng orihinal dahil walang transform ng kamay na pagkakabitan.

## Pagkabit ng mga component

1. Maglagay ng collider na may `IsTrigger = true` sa pader na puwedeng akyatin at idagdag dito ang `HnFClimbing`.
2. Gumawa ng hiwalay na root ng HUD na may `HnFStaminaBar`. I-assign ang `currentStaminaOutput` at `maxStaminaOutput` (mga component na `Text` sa world space), pati ang `staminaGraphicAnimator` kung mayroon ka nito. Pagkatapos, i-drag ang HUD papunta sa `HnFClimbing.staminaBar`.
3. I-adjust ang `GripThreshold` (magandang default ang 0.75), `MaxStamina` (bilang ng segundo na puwedeng tuloy-tuloy na kumapit) at `StaminaRecoveryRate`.

## Source code

Nasa [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) at [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs) ang port.
