---
title: "Animator Driver (State Behaviour)"
description: "A state behaviour that sets, copies, randomises or calculates animator parameters when an animator state is entered or exited."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
---

The Animator Driver state behaviour runs a list of parameter tasks when its animator state is entered and another list when it is exited. Each task writes one parameter from a constant, another parameter, a random number or a small calculation. Use it for counters, randomised idles, menu logic and anything else that should happen once per state change.

This is not the [CVR Animator Driver](/cck/components/cvr-animator-driver) component. That component lives on a GameObject and copies animated float slots into other animators every frame; this one lives on an animator state.

## Fields

| Name | Type | Default | Description |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | empty | Tasks run in list order when the state is entered. Shown as On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | empty | Tasks run in list order when the state is exited. Shown as On Exit Tasks. |
| `localOnly` | `bool` | `false` | Skip the tasks on remote copies of an avatar and on props you did not spawn. See [Sync rules](#sync-rules). |

The inspector shows each task as a formula, for example `Counter = Counter + 1`, and has utility menu items to move a task (or all tasks) between the enter and exit lists. The driver cannot be edited in play mode.

## Task fields

Each entry in the two lists has these fields.

| Name | Type | Default | Description |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type of the parameter to write: `None`, `Float`, `Int`, `Bool` or `Trigger`. The editor fills it from the controller when you pick the parameter. |
| `targetName` | `string` | empty | Name of the parameter to write. |
| `op` | `Operator` | `Set` | The operation, see the table below. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Where each operand comes from: `Static`, `Parameter` or `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | The constant for `Static`, or the minimum for `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | The maximum for `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type of the source parameter for `Parameter`. |
| `aName`, `bName`, `cName` | `string` | empty | Name of the source parameter for `Parameter`. |

A `Random` operand is `Random.Range(min, max)` over floats. A `Parameter` operand reads a Bool as `1` or `0`, an Int with `GetInteger` and a Float with `GetFloat`; a Trigger or `None` source reads as `0`.

## Operators

Operand A is always read. B is read for every operator except `Set`, `IPart` and `FPart`, and C only for `Conditional`. Every result is a float until it is written.

| Operator | Result |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (C# float remainder, keeps the sign of A) |
| `Power` | A to the power of B |
| `Log` | Logarithm of A in base B |
| `Equal`, `NotEqual` | `1` or `0`, compared with `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` or `0` |
| `IPart` | Floor of A |
| `FPart` | A minus the floor of A |
| `LogicalAnd`, `LogicalOr` | `1` or `0`, treating values of `0.5` or more as true |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A and B truncated to `int`, then combined |
| `LeftShift`, `RightShift` | A truncated to `int`, shifted by B |
| `RotateLeft`, `RotateRight` | A truncated to `int`, rotated by B modulo 32 |
| `Conditional` | B if A is `0.5` or more, otherwise C |

The game build spells two of the operators `LessThen` and `MoreThen`. Operators are stored by number, so this makes no difference to your controller.

When the result is written, a Bool target becomes true at `0.5` or more, an Int target is rounded to the nearest whole number (exactly halfway, such as `2.5`, goes to the even number), and a Trigger target fires when the result is `0.5` or more. A lower result does nothing on prop and world animators or avatar sub-animators, but on an avatar's main animator (your own, or your copy of another player's) it resets the trigger, which clears one that was set but not yet used by a transition.

## Enter and exit

All enter tasks run in order when the state is entered, then nothing happens until the state is exited, when all exit tasks run in order. Tasks read parameters at the moment they run, so a later task in the same list sees what an earlier task wrote, as long as the write went straight to the animator. Inside the CCK in Unity's play mode, the driver writes the animator directly with no sync rules.

## Sync rules

The first time the behaviour fires, it decides which kind of animator it is on (see [State Behaviours](/cck/state-behaviours/)). That decides both whether the tasks run and how the result is written.

| Animator | Runs when | How it writes |
| --- | --- | --- |
| Your own avatar's main animator | Always | The same way the Advanced Settings menu writes it. Synced parameters go out to other players as usual, and read-only parameters are ignored (see [Parameter Setters](/avatars/parameter-setters)). |
| Another player's avatar, main animator | Only when Local Only is off | On your copy of their avatar only. The write stays on your client. |
| Prop animator, on the spawner's client | Always | If a sync value of the [CVR Spawnable](/cck/components/cvr-spawnable) uses this parameter name, the sync value is set and syncs to others. Otherwise the animator is written directly. |
| Prop animator, on everyone else | Only when Local Only is off | Directly on the animator. The write stays on that client. |
| World animators and avatar sub-animators | Always, Local Only is ignored | Directly on the animator, on every client. |

In practice, turn Local Only on when the driver writes a synced parameter. The owner computes the value once and everyone else receives it through sync, so remote clients cannot fight over it. Leave it off when every client should compute the value for itself, for example a local `#` parameter on an avatar. Random operands are rolled separately on every client that runs the task, so a random value only matches across players if the owner rolls it into a synced parameter.

Note that avatar sub-animators count as "other" animators. A driver on a sub-animator runs on every client regardless of Local Only and never goes through avatar parameter sync.

## Avatars, props and worlds

| Content | Notes |
| --- | --- |
| Avatars | Works on the main animator with full sync for the wearer. See [Parameter Setters](/avatars/parameter-setters) for how the write reaches other players. |
| Props | The spawner drives sync values by parameter name. Other players only run it with Local Only off, and their writes stay local. |
| Worlds | Runs on every client. Nothing is synced by the driver itself, so drive it from values every client already agrees on. |

## Related

The same type is reachable from Lua, see [CCK bindings](/lua/api/bindings-cck).
