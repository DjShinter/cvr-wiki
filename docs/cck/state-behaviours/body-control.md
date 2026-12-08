---
title: "BodyControl"
description: "A state behaviour that turns the local player's IK for the head, pelvis, arms, legs and locomotion on or off when an animator state is entered or exited."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
---

BodyControl lets an avatar animation take a body part away from tracking. On enter or exit it sets the IK weight of a body part for the local player, so an emote can move your arms, a sitting pose can hold your legs, or a dance can stop locomotion from stepping your feet. Set the weight back in a later state, or in the exit tasks, to hand the body part back to tracking.

## Fields

| Name | Type | Default | Description |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | empty | Tasks run in `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | empty | Tasks run in `OnStateExit`. |

Each list can hold each body part at most once. The editor only offers parts that are not in the list yet, and `OnValidate` removes duplicates.

## Task fields

Each entry is an `ABI.CCK.Components.BodyControlTask`.

| Name | Type | Default | Description |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | The body part: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` or `Locomotion`. |
| `targetWeight` | `float` (0 to 1) | `1` | The IK weight to set. The inspector shows this as a dropdown: Enabled writes `1`, Disabled writes `0`. |
| `transitionDuration` | `float` | `0` | Not used by the current game build. |
| `isBlend` | `bool` | `false` | Reserved for a blend mode that the editor hides. In the current game build a task with `isBlend` on does nothing. |

## What each part controls

The weights are stored for the local player and read by the IK system every frame. A part only follows its tracker when tracking for that part is active and its weight is above zero; at `0` the animation drives it instead.

| Target | Effect at weight `0` |
| --- | --- |
| `Head` | The head no longer follows the headset through IK. |
| `Pelvis` | The pelvis no longer follows its tracker. |
| `LeftArm`, `RightArm` | The arm no longer reaches for its controller. |
| `LeftLeg`, `RightLeg` | The leg no longer follows its foot tracker. |
| `Locomotion` | Procedural stepping is turned off, so the feet stay where the animation puts them. |

## Enter and exit

Tasks run in list order when the state is entered or exited and set the weight immediately. Nothing resets them when the state ends on its own, so a part you disable stays disabled until another task (or a script) enables it again. The game resets every weight to `1` when your avatar is cleared, for example when you switch avatars, so a stuck weight never carries over to the next avatar.

Lua scripts can write the same weights with the `SetBodyControl...Weight` methods on the [Player API](/lua/api/player-api), and the last write wins.

## Sync rules

BodyControl only acts when its animator sits under the local player, which means your own avatar on your own client. On everyone else's client the behaviour checks this the first time it fires and then does nothing. Other players see the result anyway, because it changes the pose of your avatar on your side and that pose is what they receive. There is no Local Only option because the behaviour is always local.

## Avatars, props and worlds

| Content | Works |
| --- | --- |
| Avatars | Yes, for the wearer, on the main animator or any animator on the avatar. |
| Props | No. A prop's animator is not under the local player. |
| Worlds | No. To change these weights from a world, use the Lua [Player API](/lua/api/player-api) instead. |
