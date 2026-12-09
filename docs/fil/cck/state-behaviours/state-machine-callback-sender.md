---
title: "StateMachineCallbackSender"
description: "State behaviour na nagpapasa ng pagpasok at paglabas sa state ng Animator sa CVR Interactable o Lua script na tinutukoy ng path mula sa Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

Sa StateMachineCallbackSender, maaaring magpatakbo ng logic sa labas ng Animator ang isang state nito. Sa pagpasok o paglabas sa state, tinatawag nito ang `OnStateMachineEnter` o `OnStateMachineExit` sa receiver object sa ilalim ng Animator. Magagamit ito upang patakbuhin ang mga action ng interactable o Lua code sa takdang bahagi ng animation, gaya ng pagtatapos ng pagbukas ng pinto o ng timer state.

## Mga field [#fields]

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Nilalaktawan ang callback sa mga remote na kopya ng avatar at sa mga prop na ibang manlalaro ang nag-spawn. Tingnan ang [Mga tuntunin sa sync](#sync-rules). |
| `receiverPath` | `string` | walang laman | Path mula sa GameObject ng Animator papunta sa receiver, na hinahanap gamit ang `Transform.Find`. |

May object field sa tabi ng path sa inspector. I-drag dito ang receiver object upang awtomatikong punan ng CCK ang relative path. Dahil relative ang path, gumagana pa rin ito kahit ginagamit ang controller sa iba-ibang object.

## Mga receiver [#receivers]

Maaaring receiver ang anumang component na nagpapatupad ng `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Dalawang component ang nagpapatupad nito.

| Receiver | Epekto |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Tumatakbo ang mga action na may trigger na On State Machine Enter o On State Machine Exit. Nagfi-filter ang State Tag ng action ayon sa tag ng state. Iwan itong blangko upang tumugon sa anumang state. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Tinatawag ang event function na `OnStateMachineEnter(animator, stateInfo, layerIndex)` o `OnStateMachineExit(...)` ng script. Tingnan ang [Mga event ng Lua](/lua/api/events). |

Ginagamit ng sender ang unang receiver component na makita nito sa target object.

## Pagpasok at paglabas [#enter-and-exit]

Minsan lamang hinahanap ng sender ang receiver, sa unang pagpasok o paglabas sa state. Kung walang component sa `receiverPath` na nagpapatupad sa interface sa sandaling iyon, hindi na muling maghahanap o magpapasa ng callback ang sender para sa Animator na iyon. Tiyaking naroon ang receiver bago unang tumakbo ang state, kahit inactive ito. Pagkatapos nito, tinatawag ng bawat enter ang `OnStateMachineEnter` at ng bawat exit ang `OnStateMachineExit` sa parehong receiver.

## Mga tuntunin sa sync [#sync-rules]

Hiwalay na nagpapasa ng mga tawag ang sender sa bawat client at wala itong sariling ipinapadala sa network. Nakabatay ang pagpasa sa uri ng Animator (tingnan ang [Mga State Behaviour](/cck/state-behaviours/)) at sa Local Only.

| Animator | Naka-on ang Local Only (default) | Naka-off ang Local Only |
| --- | --- | --- |
| Pangunahing Animator ng lokal na avatar | Ipinapasa | Ipinapasa |
| Pangunahing Animator ng avatar ng ibang manlalaro | Nilalaktawan | Ipinapasa |
| Animator ng prop, sa client ng nag-spawn | Ipinapasa | Ipinapasa |
| Animator ng prop, sa iba pang client | Nilalaktawan | Ipinapasa |
| Mga Animator ng world at mga sub-Animator ng avatar | Ipinapasa | Ipinapasa |

Ang receiver ang kailangang magpadala sa network ng anumang resultang dapat makarating sa ibang manlalaro. Lokal lamang tumatakbo ang mga action ng interactable sa prop, kaya gumamit ng naka-sync na value kung dapat makita ng lahat ang resulta sa prop. Maaaring gamitin ng mga interactable sa world ang mga networked execution type na nakalista sa pahina ng CVR Interactable.

## Mga avatar, prop at world [#avatars-props-and-worlds]

| Content | Paggana |
| --- | --- |
| Avatar | Gumagana kung Lua script ang receiver. Inaalis ng laro ang CVR Interactable dahil hindi ito pinapayagan sa avatar. |
| Prop | Gumagana sa alinmang receiver. Lokal na tumatakbo ang mga action ng interactable. |
| World | Gumagana sa alinmang receiver. Walang epekto ang Local Only sa mga Animator ng world. |
