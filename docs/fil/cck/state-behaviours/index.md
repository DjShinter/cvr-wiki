---
title: "Mga State Behaviour"
description: "Mga StateMachineBehaviour na kasama sa CCK para sa mga state ng Animator, ang Animator Driver, BodyControl at StateMachineCallbackSender, at ang mga tuntuning pare-pareho nilang sinusunod."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Ang mga state behaviour ay mga script na maaaring ikabit sa state o sub-state machine ng Animator Controller sa halip na sa GameObject. Tumatakbo ang mga ito kapag pumapasok o lumalabas ang animator sa state, kaya angkop ang mga ito sa logic na dapat tumakbo nang isang beses sa bawat transition sa halip na sa bawat frame.

Para magdagdag ng behaviour, buksan ang controller sa Animator window ng Unity, piliin ang isang state at pindutin ang Add Behaviour sa Inspector. Nalalapat ang behaviour na nasa sub-state machine sa bawat state sa loob nito.

## Mga behaviour sa CCK [#behaviours-in-the-cck]

May kasamang tatlong state behaviour ang CCK.

| Behaviour | Gamit | Avatar | Prop | World |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Nagtatakda, kumokopya, nagra-randomize o nagkakalkula ng mga parameter ng animator sa pagpasok at paglabas sa state. | oo | oo | oo |
| [BodyControl](/cck/state-behaviours/body-control) | Nag-o-on o nag-o-off ng IK para sa ulo, balakang, mga braso, mga binti at locomotion ng lokal na manlalaro. | para lamang sa gumagamit ng avatar | hindi | hindi |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Nagpapasa ng mga abiso sa pagpasok at paglabas sa CVR Interactable o Lua script. | mga Lua receiver | oo | oo |

Magkaiba ang state behaviour na Animator Driver at ang component na [CVR Animator Driver](/cck/components/cvr-animator-driver). Nasa GameObject ang component at kumokopya ito ng 16 na animated float slot sa ibang animator sa bawat frame. Nasa state ng animator ang state behaviour at nagpapatakbo ito ng listahan ng mga task sa parameter nang isang beses sa pagpasok at isang beses sa paglabas.

## Pagpasok at paglabas [#enter-and-exit]

Tumatakbo ang mga behaviour kapag pumapasok o lumalabas ang Unity sa state. Sa simula ng transition papasok sa state tumatakbo ang enter, at sa pagtatapos ng transition palabas tumatakbo ang exit. Kaya habang may transition, tumakbo na ang enter ng bagong state kahit hindi pa tumatakbo ang exit ng lumang state. Isaalang-alang ang pagkakasunod na ito kapag nagsusulat ng value sa parehong parameter ang dalawang state.

## Mga uri ng animator [#which-animator-is-running]

Sa unang pagtakbo, tinutukoy ng Animator Driver at StateMachineCallbackSender kung anong uri ng animator ang kinalalagyan nila, ayon sa pagkakasunod na ito.

| Uri | Mga animator |
| --- | --- |
| Lokal na avatar | Pangunahing animator ng avatar ng lokal na manlalaro. |
| Remote na avatar | Pangunahing animator ng avatar ng ibang manlalaro sa lokal na client. |
| Prop | Animator saanman sa ilalim ng `CVRSpawnable`. |
| Iba pa | Lahat ng iba pa, kabilang ang mga animator ng world at mga sub-animator sa anumang avatar. |

May epekto lamang ang opsyong Local Only sa mga uri na remote na avatar at prop. Para sa remote na avatar, nilalaktawan ang behaviour sa lahat maliban sa client ng gumagamit ng avatar. Para sa prop, nilalaktawan ito sa lahat maliban sa client ng manlalarong nag-spawn ng prop. Sa lahat ng iba pang animator, kabilang ang mga animator ng world at mga sub-animator sa mga avatar, binabalewala ang Local Only at tumatakbo ang behaviour sa bawat client na may animator.

Mas simple ang kondisyon ng BodyControl. May epekto lamang ito kapag nasa ilalim ng lokal na manlalaro ang animator nito.

## Mga kaugnay na pahina [#related]

Tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters) para sa lahat ng iba pang paraan ng pagsulat ng value sa mga parameter ng avatar, at ang [Mga Parameter ng Animator](/avatars/animator-parameters) para sa mga core parameter na pinananatiling read-only ng laro.
