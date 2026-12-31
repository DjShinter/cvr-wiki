---
title: "StateMachineCallbackSender"
description: "A state behaviour that forwards animator state enter and exit to a CVR Interactable or a Lua script found by a path relative to the animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
---

StateMachineCallbackSender lets an animator state trigger logic outside the animator. When the state is entered or exited, it notifies a receiver under the animator, a [CVR Interactable](/cck/components/cvr-interactable) or a Lua script. Use it to run interactable actions or Lua code at a specific point in an animation, such as when a door finishes opening or a timer state ends.

## Fields

| Name | Type | Default | Description |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Skip the callback on remote copies of an avatar and on props you did not spawn. See [Sync rules](#sync-rules). |
| `receiverPath` | `string` | empty | Path from the animator's GameObject to the receiver, looked up with `Transform.Find`. |

The inspector has an object field next to the path. Drag the receiver object into it and the CCK fills in the relative path for you. The path is relative, so it keeps working however the controller is shared between objects.

## Receivers

The receiver has to be one of these two CCK components. A `MonoBehaviour` of your own is removed when the content loads, and a WASM script on the scripting build gets no state machine event. To react to a state from a world or prop script, check it in `Update` with `Animator.GetCurrentAnimatorStateInfo`, or let an [Animator Driver](/cck/state-behaviours/animator-driver) set a parameter that the script reads with `GetBool` or `GetFloat`.

| Receiver | What happens |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Actions with the On State Machine Enter or On State Machine Exit trigger run. The action's State Tag filters by the state's tag; leave it empty to react to any state. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | The script's `OnStateMachineEnter(animator, stateInfo, layerIndex)` or `OnStateMachineExit(...)` event function is called, see [Lua events](/lua/api/events). |

The sender uses the first receiver component it finds on the target object.

## Enter and exit

The sender looks up its receiver once, the first time the state is entered or exited. If there is no CVR Interactable or CVR Lua Client Behaviour at `receiverPath` at that moment, the sender stays silent for that animator from then on and doesn't look again, so make sure the receiver exists (it may be inactive) before the state first runs. After that, every enter and exit goes to that same receiver.

## Sync rules

The sender forwards calls on each client separately and never sends anything over the network itself. Whether a client forwards depends on the kind of animator (see [State Behaviours](/cck/state-behaviours/)) and on Local Only.

| Animator | Local Only on (default) | Local Only off |
| --- | --- | --- |
| Your own avatar's main animator | forwards | forwards |
| Another player's avatar, main animator | skipped | forwards |
| Prop animator, spawner's client | forwards | forwards |
| Prop animator, everyone else | skipped | forwards |
| World animators and avatar sub-animators | forwards | forwards |

Anything that should reach other players has to be networked by the receiver. Interactable actions on props always run as local, not networked, so a prop that needs everyone to see the result should drive a synced value instead. World interactables can use the networked execution types listed on the CVR Interactable page.

## Avatars, props and worlds

| Content | Works |
| --- | --- |
| Avatars | With a Lua script as the receiver. CVR Interactable is not allowed on avatars and the game removes it. |
| Props | Yes, with either receiver. Interactable actions run locally. |
| Worlds | Yes, with either receiver. Local Only has no effect on world animators. |
