---
title: Port ng HnFClimbing
description: Sa port sa CVR WASM ng HnFClimbing ng HeroesNFools (VRChat Udon), ang mga grip axis ng CVRInput at ang viewpoint ng ulo ang batayan ng pag-akyat gamit ang kamay.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

Sa HnFClimbing, nakaaakyat ang mga manlalaro sa mga pader sa VR sa pamamagitan ng pagkapit. Tinutukoy ng script kung pinisil ang grip ng controller at ibinabatay ang galaw ng manlalaro sa kamay na unang kumapit. May mga grip axis sa CVR WASM (`CVRInput.GripLeft`, `CVRInput.GripRight`), ngunit walang magagamit na transform ng kamay, kaya ginagamit ng port ang viewpoint ng ulo (`Player.GetViewPoint()`) bilang pamalit sa posisyon ng kamay. Iginagalaw nito ang manlalaro gamit ang `LocalPlayer.CharacterController`. Inalis ang kakayahang kumapit sa ibang manlalaro dahil kailangan doon ang access sa mga bone ng remote na manlalaro.

## Saklaw ng port [#what-ports-and-what-doesnt]

| Bahagi | Suporta sa port |
| --- | --- |
| Pagtukoy sa pagkapit | Oo, gamit ang `CVRInput.GripLeft` / `GripRight` |
| Pagtukoy sa manlalaro sa trigger ng pader | Oo, gamit ang `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Paggalaw ng manlalaro habang nakakapit | Bahagya. Viewpoint ng ulo ang batayan sa halip na posisyon ng kamay, at `LocalPlayer.CharacterController.SetPosition` ang ginagamit sa paggalaw ng manlalaro. |
| Stamina bar at pagbawi ng stamina | Oo, mga numerong value lang ang kailangan. |
| HUD na nakakabit sa kamay | Bahagya. Sa ulo ikinakabit ang HUD dahil walang magamit na transform ng kamay. |
| Pag-sync ng scale ng manlalaro | Bahagya. Walang event ang CVR kapag nagbago ang scale ng avatar. |
| Pagkapit sa ibang manlalaro batay sa mga bone | Hindi, dahil walang access sa mga bone ng remote na manlalaro. |
| Pag-adjust sa taas ng talon | Posible gamit ang `LocalPlayer.CharacterController.SetJumpImpulse`, bagaman hindi ito kasama sa port. |

## Paraan ng pag-port [#port-strategy]

Tinatawag ang `OnPlayerTriggerEnter(Player player)` sa behaviour ng pader sa tuwing may manlalarong pumapasok sa trigger nito. Ang lokal na manlalaro lang (`LocalPlayer.PlayerObject`) ang isinasaalang-alang ng script, at itinatala nito sa `insideTrigger` kung nasa loob ng trigger ang manlalarong iyon. Sa `Update`, kapag naka-set ang `insideTrigger` at lampas sa threshold ang value ng isang grip axis, sinusukat ng script ang offset ng viewpoint ng ulo mula sa posisyong ibinabalik ng `LocalPlayer.CharacterController.GetPosition()`. Inililipat nito ang manlalaro nang kasinlaki ng pagbabago sa offset, ngunit sa salungat na direksiyon. Dahil sa posisyon ng manlalaro sinusukat ang offset, hindi nasasama sa diperensiya ang paggalaw na ginawa mismo ng script.

Sa bawat frame na nakakapit ang manlalaro, itinatakda muna ng script sa zero ang velocity upang hindi hilahin pababa ng gravity ang manlalaro, saka tinatawag ang `LocalPlayer.CharacterController.SetPosition(..., false)` at `SignalDiscontinuity()`. Nababawasan ang stamina habang nakakapit ang manlalaro at unti-unti itong bumabalik habang hindi nakakapit.

Sa bawat `LateUpdate`, itinatakda ang posisyon ng HUD (`HnFStaminaBar`) sa ulo gamit ang `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Inalis ang opsyong `renderOnLeftHand` ng orihinal dahil walang transform ng kamay na maaaring pagkabitan ng HUD.

## Pagkabit ng mga component [#wiring]

1. Sa pader na maaaring akyatin, maglagay ng collider na may `IsTrigger = true` at idagdag ang `HnFClimbing`.
2. Gumawa ng hiwalay na root para sa HUD at idagdag ang `HnFStaminaBar`. I-assign ang `currentStaminaOutput` at `maxStaminaOutput` (mga component na `Text` sa world space), pati ang `staminaGraphicAnimator` kung mayroon nito. Saka i-drag ang HUD sa `HnFClimbing.staminaBar`.
3. I-adjust ang `GripThreshold` (angkop na default ang 0.75), `MaxStamina` (tagal ng tuloy-tuloy na pagkapit sa segundo) at `StaminaRecoveryRate`.

## Pinagmulan [#source]

Binubuo ang port ng [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) at [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
