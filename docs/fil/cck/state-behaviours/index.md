---
title: "Mga State Behaviour"
description: "Mga StateMachineBehaviour ng CCK para sa mga state ng Animator, kabilang ang Animator Driver, BodyControl at StateMachineCallbackSender, at ang mga tuntuning pareho nilang sinusunod."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Ang mga state behaviour ay mga script na ikinakabit sa state o sub-state machine ng Animator Controller, sa halip na sa GameObject. Tumatakbo ang mga ito sa pagpasok o paglabas ng Animator sa state, kaya angkop ang mga ito sa logic na kailangang tumakbo nang isang beses sa bawat transition.

Buksan ang controller sa Animator window ng Unity, pumili ng state at pindutin ang Add Behaviour sa Inspector. Nalalapat ang behaviour sa sub-state machine sa lahat ng state sa loob nito.

## Mga behaviour sa CCK [#behaviours-in-the-cck]

May tatlong state behaviour ang CCK. Lahat ay nasa namespace na `ABI.CCK.Components` at kino-compile sa `Assembly-CSharp.dll`.

| Behaviour | Gamit | Avatar | Prop | World |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Nagtatakda, kumokopya, nagra-randomize o nagkakalkula ng mga parameter ng Animator sa pagpasok at paglabas. | Oo | Oo | Oo |
| [BodyControl](/cck/state-behaviours/body-control) | Nag-o-on o nag-o-off ng IK para sa ulo, balakang, mga braso, mga binti at locomotion ng lokal na manlalaro. | Sa gumagamit lamang | Hindi | Hindi |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Ipinapasa ang pagpasok at paglabas sa CVR Interactable o Lua script. | Mga Lua receiver | Oo | Oo |

Nasa GameObject ang component na [CVR Animator Driver](/cck/components/cvr-animator-driver) at kumokopya ito ng 16 na animated float slot sa ibang Animator sa bawat frame. Nasa state ng Animator ang state behaviour na Animator Driver at minsang nagpapatakbo ng listahan ng mga task sa pagpasok at minsan sa paglabas.

## Pagpasok at paglabas [#enter-and-exit]

Ginagamit ng laro ang karaniwang `OnStateEnter` at `OnStateExit` ng Unity. Tinatawag ang enter sa simula ng transition papasok sa state at ang exit sa pagtatapos ng transition palabas. Kaya sa gitna ng transition, tumakbo na ang enter ng bagong state habang hinihintay pa ang exit ng lumang state. Mahalaga ang pagkakasunod na ito kapag sumusulat sa parehong parameter ang dalawang state.

## Mga uri ng Animator [#which-animator-is-running]

Sa unang pagtakbo, tinutukoy ng Animator Driver at StateMachineCallbackSender ang uri ng Animator na kinalalagyan nila. Pareho ang pagkakasunod ng mga pagsusuri.

| Uri | Batayan ng laro |
| --- | --- |
| Lokal na avatar | Pangunahing Animator ng avatar ng lokal na manlalaro. |
| Remote na avatar | Pangunahing Animator ng avatar ng ibang manlalaro sa lokal na client. |
| Prop | Animator saanman sa ilalim ng `CVRSpawnable`. |
| Iba pa | Lahat ng iba pang Animator, kabilang ang mga Animator ng world at mga sub-Animator ng anumang avatar. |

May epekto lamang ang Local Only sa remote na avatar at prop. Para sa avatar, sa client lamang ng gumagamit nito tumatakbo ang behaviour. Para sa prop, sa client lamang ng nag-spawn nito. Sa iba pang Animator, kabilang ang mga Animator ng world at sub-Animator ng avatar, tumatakbo ito sa bawat client na may Animator anuman ang Local Only.

Sa BodyControl, tumatakbo lamang ang behaviour kung nasa ilalim ng lokal na manlalaro ang Animator.

## Mga kaugnay na pahina [#related]

Nasa [Mga Setter ng Parameter](/avatars/parameter-setters) ang iba pang paraan ng pagsulat sa mga parameter ng avatar. Nasa [Mga Parameter ng Animator](/avatars/animator-parameters) ang mga core parameter na pinananatiling read-only ng laro.
