---
title: Limits
description: How much time, memory, storage and bandwidth a CVR WASM script gets, what happens when it goes over, which Unity calls the game clamps or refuses, and how to stay inside the limits.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
---

Every script runs under a few limits: a time allowance for each call into your code, guards on the riskier Unity calls, a storage quota per world and a network budget per content. This page lists the numbers, what you see when you go over them and how to stay inside them.

## Compute budget

Each loaded copy of your content (the world, each spawned prop, each avatar) has a time allowance shared by all its behaviours. Every call into your scripts draws from it: an `Update`, a physics callback, a player event, a received message. The time counted is wall-clock time from entering your code until it returns, including the time spent inside the Unity and CVR calls you make.

| Setting | World | Prop or avatar |
| --- | --- | --- |
| Allowance when full | 10000 ms | 500 ms |
| Refill rate | 200 ms per second | 50 ms per second |
| Shortest time a call may run | 10 ms | 2 ms |
| Longest time a call may run | 200 ms | 50 ms |

Before each call the allowance refills for the time that has passed since the last one, up to the full amount. The call may then run for as long as the allowance holds, but never less than the shortest time and never more than the longest. Afterwards the time it used is taken off. In practice a world script can use about 200 ms of compute per second of real time (20 %), and a prop or avatar script about 50 ms (5 %). Spend more than that and the allowance runs dry, and every later call only gets the shortest time.

The first frame is the exception. Until the first physics frame of your content has run, a call may use the whole allowance with no cap, so creating your behaviours, restoring their field values and the first round of events can take up to 10 s in a world or 0.5 s in a prop or avatar.

### What a call that runs over does

The game stops the call where it is, and the log shows a `TrapException`. What happens next depends on when it happened.

| When | What happens |
| --- | --- |
| While your behaviours are being created and their saved field values restored | The log shows `WasmVM threw a trap exception:` with the cause. The content's scripts are marked crashed and no behaviour in that content gets any more events. |
| In any later event | The log shows a `TrapException`. The game keeps calling the content, but a module stopped in the middle of your code does not recover: every later call into that content fails at once with another `TrapException`, so none of its scripts run again until the content is loaded again. Whatever the interrupted call was updating stays half done. |

An unhandled exception in your code is different: the game catches it at the end of the event, logs it and carries on (see [Compiler Errors and Debugging](errors-and-debugging.md#exceptions-in-your-script)). To stop your content's scripts on purpose, call `CVRUtils.CrashVM()` from the `CVR` namespace. The log shows `Purposely crashing the WasmVM.` and no behaviour in that content gets any more events. `CVRUtils` exists only in the WASM build, not in the CCK copy of the API that Unity compiles your scripts against, so keep the call inside `#if CVR_SCRIPTING_ENVIRONMENT`:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Physics rate

`FixedUpdate` does not run at Unity's usual 50 steps per second. The game sets `Time.fixedDeltaTime` from the headset's refresh rate in VR and from the frame rate limit on desktop (144 when there is none), between 30 and 144 steps per second, and lowers the rate in steps when frames take longer. It differs between players and can change while the game runs, so read `Time.fixedDeltaTime` instead of assuming a value.

## Threads and memory

Scripts are single threaded. There are no worker threads, and `async` code continues on the same thread, so `await` gives you no parallel work.

The game sets no memory limit of its own for a script. Memory your script allocates is not handed back while the content stays loaded, even after the garbage collector frees it inside your script, so a large array allocated once keeps that memory for the whole session.

## Guards

The game checks the arguments of a set of Unity calls that could hurt the game or other content. A refused call throws in your script with the message below (the log names it `InvalidOperationException`; [Exceptions in your script](errors-and-debugging.md#exceptions-in-your-script) shows how to catch it), and a clamped value is changed without an error. Most of these calls are world only anyway.

| Calls | Limit | Message when refused |
| --- | --- | --- |
| Creating textures and render textures | At most 16384 pixels per side and 1 GiB per texture | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` or `RenderTexture size is too large: ...` |
| Creating textures with `createUninitialized: true` | Refused | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Only IDs that `Shader.PropertyToID` returned for a name starting with `_CCK`, `_AudioTexture` or `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Setting `Physics.gravity` or `Physics2D.gravity` | Magnitude at most 1000, and finite | `Physics.gravity magnitude is capped at 1000.` (or `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, NavMesh area costs and `NavMesh.avoidancePredictionTime` | Must be finite. Shadow distance is clamped to 0 to 10000, the splits to 0 to 1 and the prediction time to 0 to 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Layer or area index 0 to 31 | `Layer index must be 0..31.` or `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Only agent settings your world's scripts created | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Layers 13 to 15 are always removed from the mask | None, the value is changed |
| `AudioClip.Create` | 1 to 8 channels, 1000 to 192000 Hz, at least one sample, and at most 48,000,000 samples times channels | `AudioClip.Create: invalid length/channels/frequency.` or `AudioClip.Create: clip is too large to be created at runtime.` |

Audio sources a script adds with `AddComponent` are routed through the game's world sound effects mixer, and `AudioSource.PlayClipAtPoint` counts as world audio in a world script and as prop audio otherwise.

When a world unloads, the game undoes what world scripts changed globally: `Time.timeScale` goes back to 1, gravity to `(0, -9.81, 0)`, the 2D layer collision masks and the shadow settings to their defaults, global shader properties the script wrote are reset, temporary render textures it kept are released, and NavMesh data, links and agent settings it created are removed.

## File storage

The full API is on [File Storage](file-storage.md).

| Limit | Value |
| --- | --- |
| Quota | Whatever the player chose on the permissions page: 4 MB if they accepted your request's default, 0 if they never answered. Every saved file counts with its data plus 129 bytes plus its name. A write over the quota throws and writes nothing. |
| Files | 1000 per world, the game's own index file included. |
| File names | At most 100 characters, ASCII, without the characters Windows does not allow in file names. |
| Where | World scripts only, after the player allowed File Storage. Creating a file in the current game build also needs Read User Files. |

## Networking

[Networking](networking.md) explains how the queue and batching use these numbers. Each loaded copy of a content has its own budget.

| Limit | Value | When you go over it |
| --- | --- | --- |
| Message size | 8113 bytes of payload | Dropped when you call `SendMessage`, without an error |
| Sustained rate | 8 KB per second | Messages wait in the queue |
| Burst | 32 KB | Messages wait until the allowance refills |
| Queue | 256 KB | New messages are dropped without an error |

## Startup cost

The first CCK build on a machine downloads the .NET SDK, the WASI SDK and the CCK WASM module into the CVR build tools folder, and later builds reuse them. The game works the same way: the first time it loads your content it compiles the module and caches the result, and later loads use the cache, which is much faster.

## Staying inside the limits

| Avoid | Why, and what to do instead |
| --- | --- |
| Long loops in a single event | On props and avatars 50 ms is the hard ceiling per call, and a drained allowance gives you 2 ms. Spread the work over several frames. |
| Allocating large arrays every frame | Memory grows and is not handed back. Allocate once and reuse. |
| Many Unity or CVR calls per frame per behaviour | Each one costs a trip into the game. Cache values and batch the work (see [Performance](performance.md)). |
| Polling every player every frame | Keep your own list from `OnPlayerJoined` and `OnPlayerLeft`. |
| Sending state every frame | Send when it changes, and keep frequent messages small. |

## Related

[Performance](performance.md) covers how to stay inside the compute budget, [Runtime Lifecycle](runtime-lifecycle.md) lists which calls draw from it, and [Compiler Errors and Debugging](errors-and-debugging.md) shows the log lines these limits produce.
