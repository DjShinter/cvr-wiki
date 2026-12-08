---
title: "State Behaviours"
description: "The StateMachineBehaviours the CCK ships for Animator states: Animator Driver, BodyControl and StateMachineCallbackSender, and the rules they share."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
---

State behaviours are scripts you attach to a state (or a sub-state machine) in an Animator Controller instead of to a GameObject. They run when the animator enters or leaves that state, which makes them the place for logic that should happen once per transition rather than every frame.

To add one, open the controller in Unity's Animator window, select a state and press Add Behaviour in the Inspector. A behaviour on a sub-state machine applies to every state inside it.

## Behaviours in the CCK

The CCK ships three state behaviours. All of them live in the `ABI.CCK.Components` namespace and compile into `Assembly-CSharp.dll`.

| Behaviour | What it does | Avatars | Props | Worlds |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Sets, copies, randomises or calculates animator parameters on enter and exit. | yes | yes | yes |
| [BodyControl](/cck/state-behaviours/body-control) | Turns IK for the head, pelvis, arms, legs and locomotion on or off for the local player. | wearer only | no | no |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Forwards enter and exit to a CVR Interactable or a Lua script. | Lua receivers | yes | yes |

The Animator Driver state behaviour is not the same thing as the [CVR Animator Driver](/cck/components/cvr-animator-driver) component. The component sits on a GameObject and copies 16 animated float slots into other animators every frame. The state behaviour sits on an animator state and runs a list of parameter tasks once on enter and once on exit.

## Enter and exit

The game uses Unity's normal `OnStateEnter` and `OnStateExit` callbacks. Unity calls enter when a transition into the state starts and exit when the transition out of it finishes, so during a transition the old state's exit has not fired yet while the new state's enter already has. Keep that in mind when two states write the same parameter.

## Which animator is running

The Animator Driver and the StateMachineCallbackSender both work out, the first time they fire, what kind of animator they sit on. The order of checks is the same for both.

| Kind | How the game decides |
| --- | --- |
| Local avatar | The animator is the main avatar animator of the local player. |
| Remote avatar | The animator is the main avatar animator of another player's avatar on your client. |
| Prop | The animator is anywhere under a `CVRSpawnable`. |
| Other | Everything else: world animators, and sub-animators on any avatar. |

Their Local Only option only means something for the remote avatar and prop kinds. On a remote avatar it skips the behaviour on everyone except the wearer. On a prop it skips the behaviour on everyone except the player who spawned it. For every other animator, including world animators and sub-animators on avatars, Local Only is ignored and the behaviour runs on every client that has the animator.

BodyControl uses a simpler test: it only does anything when its animator sits under the local player.

## Related

See [Parameter Setters](/avatars/parameter-setters) for every other path that writes avatar parameters, and [Animator Parameters](/avatars/animator-parameters) for the core parameters the game keeps read-only.
