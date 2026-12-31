---
title: Port ng HnFClimbing
description: Port sa CVR WASM ng HnFClimbing ng HeroesNFools (VRChat Udon) na gumagamit ng mga grip axis ng CVRInput at viewpoint ng ulo para sa pag-akyat gamit ang kamay.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

Sa HnFClimbing, nakaaakyat sa mga pader ang mga manlalarong nasa VR sa pamamagitan ng pagkapit. Tinutukoy nito kung pinisil ang grip ng controller at ibinabatay ang galaw ng manlalaro sa kamay na unang kumapit. Magagamit sa CVR WASM ang mga grip axis (`CVRInput.GripLeft`, `CVRInput.GripRight`) ngunit walang magagamit na mga transform ng kamay, kaya ginagamit ng port ang viewpoint ng ulo (`Player.GetViewPoint()`) bilang pamalit sa kamay at iginagalaw ang manlalaro gamit ang `LocalPlayer.CharacterController`. Inalis ang feature na nagbibigay-daan sa pagkapit sa ibang manlalaro dahil kailangan nito ng access sa mga bone ng remote na manlalaro.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Feature | Suporta sa port |
| --- | --- |
| Pagtukoy sa pagkapit | Oo, gamit ang `CVRInput.GripLeft` / `GripRight` |
| Pagtukoy sa manlalaro sa trigger ng pader | Oo, gamit ang `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Paggalaw ng manlalaro habang nakakapit | Bahagya. Viewpoint ng ulo ang pamalit sa kamay, at ginagamit ang `LocalPlayer.CharacterController.SetPosition` para gumalaw. |
| Stamina bar at pagbawi ng stamina | Oo, mga numerong value lamang ang kailangan. |
| HUD na nakakabit sa kamay | Bahagya. Sa ulo nakakabit dahil walang magagamit na mga transform ng kamay. |
| Pag-sync ng scale ng manlalaro | Bahagya. Walang event ang CVR para sa pagbabago ng scale ng avatar. |
| Pagkapit sa mga bone ng ibang manlalaro | Hindi, dahil walang access sa mga bone ng remote na manlalaro. |
| Pag-adjust ng taas ng talon | Posible gamit ang `LocalPlayer.CharacterController.SetJumpImpulse`, ngunit hindi kasama sa port. |

## Paraan ng pag-port [#port-strategy]

Tumatakbo ang `OnPlayerTriggerEnter(Player player)` sa behaviour ng pader kapag may sinumang manlalarong pumasok sa trigger nito. Lokal na manlalaro (`LocalPlayer.PlayerObject`) lamang ang isinasaalang-alang ng script at sinusubaybayan nito ang `insideTrigger`. Sa `Update`, habang naka-set ang `insideTrigger` at lampas sa threshold ang isang grip axis, sinusukat ng script ang offset ng viewpoint ng ulo mula sa `LocalPlayer.CharacterController.GetPosition()` at iginagalaw ang manlalaro nang kasinlaki ng pagbabago sa offset, sa salungat na direksiyon. Dahil sinusukat ang offset mula sa posisyon ng manlalaro, hindi kasama sa diperensiya ang paggalaw na ginawa mismo ng script.

Sa bawat frame habang nakakapit ang manlalaro, itinatakda ng script sa zero ang velocity upang hindi ito hilahin pababa ng gravity, saka tinatawag ang `LocalPlayer.CharacterController.SetPosition(..., false)` at `SignalDiscontinuity()`. Unti-unting nauubos ang stamina habang nakakapit at bumabalik ito kapag nakabitaw.

Sumusunod ang HUD (`HnFStaminaBar`) sa ulo sa bawat `LateUpdate` gamit ang `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Inalis ang opsyong `renderOnLeftHand` ng orihinal dahil walang transform ng kamay na maaaring sundan ng HUD.

## Pagkabit ng mga component [#wiring]

1. Lagyan ang pader na maaaring akyatin ng collider na may `IsTrigger = true` at idagdag ang `HnFClimbing`.
2. Gumawa ng hiwalay na root para sa HUD na may `HnFStaminaBar`. I-assign ang `currentStaminaOutput` at `maxStaminaOutput` (mga component na `Text` sa world space) at ang `staminaGraphicAnimator` kung mayroon, saka i-drop ito sa `HnFClimbing.staminaBar`.
3. I-adjust ang `GripThreshold` (angkop na default ang 0.75), `MaxStamina` (tagal ng tuloy-tuloy na pagkapit sa segundo) at `StaminaRecoveryRate`.

## Pagsubok sa script [#test-it]

Para sa world ang script sa pag-akyat. Gamitin ang Build & Test sa builder ng CCK at subukan sa VR. Lumakad papasok sa trigger ng pader, hawakan ang grip nang lampas sa threshold at igalaw pababa ang ulo. Aakyat sa pader ang manlalaro. Nauubos ang stamina bar habang nakakapit at napupuno muli kapag bumitaw. Kapag naubos ang stamina, mahuhulog ang manlalaro.

## Pinagmulan [#source]

Binubuo ang port ng [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) at [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
