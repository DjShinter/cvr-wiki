---
title: "StateMachineCallbackSender"
description: "State behaviour na nagpapasa ng mga abiso sa pagpasok at paglabas sa state ng animator sa CVR Interactable o Lua script na hinahanap gamit ang relative path mula sa animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

Sa StateMachineCallbackSender, maaaring mag-trigger ng logic sa labas ng animator ang isang state nito. Kapag pinasok o nilabasan ang state, nagpapadala ito ng abiso sa receiver sa ilalim ng animator, na maaaring [CVR Interactable](/cck/components/cvr-interactable) o Lua script. Gamitin ito upang patakbuhin ang mga action ng interactable o Lua code sa takdang bahagi ng animation, halimbawa kapag lubusan nang nabuksan ang pinto o natapos na ang timer state.

## Mga field [#fields]

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Nilalaktawan ang callback sa mga remote na kopya ng avatar at sa mga prop na ibang manlalaro ang nag-spawn. Tingnan ang [Mga tuntunin sa sync](#sync-rules). |
| `receiverPath` | `string` | walang laman | Path mula sa GameObject ng animator papunta sa receiver, na hinahanap gamit ang `Transform.Find`. |

May object field sa tabi ng path sa Inspector. I-drag dito ang receiver object at awtomatikong pupunan ng CCK ang relative path. Dahil relative ang path, patuloy itong gumagana kahit ginagamit ang controller sa iba't ibang object.

## Mga receiver [#receivers]

Kailangang isa sa dalawang component na ito ng CCK ang receiver. Inaalis sa pag-load ng content ang sariling gawang `MonoBehaviour`, at walang natatanggap na state machine event ang WASM script sa scripting build. Para tumugon sa isang state mula sa script ng world o prop, suriin ang state sa `Update` gamit ang `Animator.GetCurrentAnimatorStateInfo`, o hayaang magtakda ang [Animator Driver](/cck/state-behaviours/animator-driver) ng parameter na babasahin ng script gamit ang `GetBool` o `GetFloat`.

| Receiver | Epekto |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Tumatakbo ang mga action na may trigger na On State Machine Enter o On State Machine Exit. Nagfi-filter ang State Tag ng action batay sa tag ng state. Iwan itong blangko upang tumugon sa anumang state. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Tinatawag ang event function na `OnStateMachineEnter(animator, stateInfo, layerIndex)` o `OnStateMachineExit(...)` ng script, tingnan ang [Mga event ng Lua](/lua/api/events). |

Ginagamit ng sender ang unang receiver component na matagpuan sa target object.

## Pagpasok at paglabas [#enter-and-exit]

Isang beses lamang hinahanap ng sender ang receiver, sa unang pagpasok o paglabas sa state. Kung walang CVR Interactable o CVR Lua Client Behaviour sa `receiverPath` sa sandaling iyon, hindi na magpapasa ng abiso ang sender para sa animator na iyon at hindi na ito muling maghahanap. Tiyaking naroon ang receiver (puwedeng inactive ito) bago unang tumakbo ang state. Pagkatapos nito, ipinapasa ang bawat enter at exit sa parehong receiver.

## Mga tuntunin sa sync [#sync-rules]

Hiwalay na nagpapasa ng mga tawag ang sender sa bawat client at wala itong sariling ipinapadala sa network. Depende sa uri ng animator (tingnan ang [Mga State Behaviour](/cck/state-behaviours/)) at sa Local Only kung magpapasa ang isang client.

| Animator | Naka-on ang Local Only (default) | Naka-off ang Local Only |
| --- | --- | --- |
| Pangunahing animator ng lokal na avatar | ipinapasa | ipinapasa |
| Pangunahing animator ng avatar ng ibang manlalaro | nilalaktawan | ipinapasa |
| Animator ng prop, sa client ng nag-spawn | ipinapasa | ipinapasa |
| Animator ng prop, sa iba pang client | nilalaktawan | ipinapasa |
| Mga animator ng world at mga sub-animator ng avatar | ipinapasa | ipinapasa |

Kailangang gumamit ng networking ang receiver para sa anumang resultang dapat makarating sa ibang manlalaro. Palaging lokal ang pagtakbo ng mga action ng interactable sa prop, kaya gumamit ng value na naka-sync sa network kung kailangang makita ng lahat ang resulta. Maaaring gamitin ng mga interactable sa world ang mga execution type na gumagamit ng networking na nakalista sa pahina ng CVR Interactable.

## Mga avatar, prop at world [#avatars-props-and-worlds]

| Content | Paggana |
| --- | --- |
| Avatar | Kung Lua script ang receiver. Hindi pinapayagan ang CVR Interactable sa mga avatar at inaalis ito ng laro. |
| Prop | Oo, sa alinmang receiver. Lokal na tumatakbo ang mga action ng interactable. |
| World | Oo, sa alinmang receiver. Walang epekto ang Local Only sa mga animator ng world. |
