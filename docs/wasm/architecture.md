---
title: How Scripts Run
description: What a ChilloutVR WASM script runs in, what it shares with other scripts, why object references are handles, the time budget per call, and what happens when your script throws.
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
---

When you build a world, prop or avatar, the CCK compiles all of its scripts into one WebAssembly module, and the game runs that module in a sandbox next to the content. Read this page to learn what your scripts share, what they can reach, why object references behave a little differently from normal Unity, how long a call may take, and what the game does when your code throws.

## One module per content

Each loaded copy of a world, prop or avatar gets its own running copy of its module.

| Content | Running copies |
| --- | --- |
| World | One on every client, for as long as the world is loaded. |
| Prop | One for each spawned prop, on every client that loads it and lets its scripts run. Two copies of the same prop share nothing. |
| Avatar | One for each player wearing the avatar, on every client that loads that player's avatar and lets its scripts run. |

All scripts inside one content share their module. They can hold references to each other in fields, find each other with `GetComponent<T>()`, call each other's public methods and share `static` fields. Those calls stay inside the module, so they cost no more than any other C# call. Scripts of different content cannot see each other: a prop cannot call a world script, and `GetComponent<T>()` for a script type only finds scripts of your own content.

A player's Scripts content filter decides whether an avatar's or prop's scripts run on their client at all. By default their client runs them only for their own avatar and props and for those of their friends (see [Who runs your code](runtime-lifecycle.md#who-runs-your-code)). World scripts always run.

Because every client runs its own copy, your `Start` runs once on every client, random numbers differ between clients, and a field you change changes only on the client that ran the code. Decide which client is in charge (see [Script Lifecycle](runtime-lifecycle.md#who-runs-your-code)) and use [Networking](networking.md) to tell the others.

## What a script can reach

Three rules decide whether a call works.

The content type decides which API exists. World scripts get everything. Prop and avatar scripts get a smaller set that leaves out object creation, global settings, input and the world services, listed below. Calling one of those from a prop or avatar compiles and loads, then does nothing.

The ownership rule decides which objects you may change. Most getters work on any object you can get a reference to, but setters and methods that change something only work on objects inside your own content. [What a Script Can Touch](permissions.md) explains the rule and the exception you get when you break it.

Avatar scripts are a special case in the current game build: every member that runs an ownership check throws for them, which is nearly every Unity member. See [Avatar scripts](permissions.md#avatar-scripts).

### What only world scripts can call

| Group | Members |
| --- | --- |
| Input and GPU work | `Input`, `Graphics` (props keep the twelve-argument `Graphics.DrawMeshInstanced` overload that ends in `Camera`, `LightProbeUsage` and `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Creating objects | `Object.Instantiate`, `GameObject.AddComponent` for Unity components, and constructors such as `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, most `new Texture2D` overloads, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Global settings | `RenderSettings` setters, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, the `QualitySettings` shadow settings, `Random.InitState`, NavMesh data and links, `NavMeshSurface.BuildNavMesh`. |
| Rendering on demand | `Camera.Render` and its variants, camera command buffers, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` and `GetData`. |
| CVR services | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Adding one of your own scripts with `gameObject.AddComponent<MyScript>()` throws in world and prop scripts in the current game build, and the log shows `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Put the script on the object in Unity, disabled if needed, and enable it from code. The per-type details are on [Bindings Surface](api/bindings-surface.mdx).

A world-only call in a prop or avatar returns a default value such as `0`, `false`, a zero vector or `null`. If it returns an object, you get an object reference that is not `null` but points at nothing useful, and the first call on it fails or acts on the wrong object. Leave such calls out of prop and avatar builds with `#if CVR_SCRIPTING_CONTEXT_WORLD` (see [Authoring](authoring.md#compile-defines)) instead of checking the result.

## Object references are handles

A `GameObject`, `Transform`, `Player` or other game object in your script is a small handle that the game looks up on every call. That has three consequences.

`obj == null` and `if (obj)` ask the game whether the object still exists, so once the object has been destroyed `obj == null` is true and `if (obj)` is false, as in Unity. `obj is null`, `obj?.Member` and `obj ?? other` only look at the C# reference and miss a destroyed object. Each `== null` on a game object is a call into the game, so do not run it thousands of times per frame.

Two references to the same object compare equal with `==`, even if you got them from different calls. `ReferenceEquals` does not work for this.

A handle only means something inside the running module that received it. Do not save it with `FileStorage` or send its value in a network message: another client, or the same client after a reload, has different handles. Send something stable instead, such as `player.GetNetworkId()`, a child index or an index into an array field.

This prop or world script keeps a `Player` while it runs and sends only the player's network id:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## One thread, one call at a time

The game calls into your module from Unity's main thread, one call at a time, and the module has no threads of its own. You never need a lock, but you also cannot wait inside a call. `StartCoroutine`, `Invoke` and `InvokeRepeating` do not exist and fail to compile, and an `async` method that has to wait at an `await` has nothing that resumes it later, because the game only runs your module when it sends an event. Spread work over frames from `Update` with your own timers instead.

Every bound call checks that it runs on the main thread and throws `InvalidOperationException` with the message `<member> must be called from the main thread.` otherwise. You will not see this from normal event code.

## The time budget

Each call into your module, such as one `Update` for all your scripts or one trigger event, has a time limit. The limit comes from a budget that refills over time.

| | World | Prop or avatar |
| --- | --- | --- |
| Longest single call | 200 ms | 50 ms |
| Shortest limit when the budget is used up | 10 ms | 2 ms |
| Budget refill | 200 ms per second | 50 ms per second |
| Budget size | 10 s | 0.5 s |

On average a world script can therefore use 20 % of real time and a prop or avatar script 5 %. Until the first frame of the content has run, a call may use the whole budget, which gives loading and the first `Start` calls more room. The clock runs from the moment the game enters your module until it returns, so time spent inside game calls counts too. [Limits](limits.md#compute-budget) has the details.

When a call runs past its limit, the game stops it on the spot. Nothing after that point runs: no `catch`, no `finally`, and the scripts that had not had their turn in that call miss it. The game logs a `TrapException` and keeps sending events, but a module stopped in the middle of your code does not recover: every later call into that content fails at once with another `TrapException`, so none of its scripts run again until the content is loaded again. Treat the limit as a hard ceiling, not a skipped frame. If the limit is hit while the game creates your scripts and applies their inspector values, the game also stops sending events (see below).

## When your script throws

What happens to an exception you do not catch depends on where it comes from.

| Where it is thrown | What happens |
| --- | --- |
| A single event such as `Start`, `OnTriggerEnter` or a method a button calls | The call ends, the module logs the exception as an error, and the script keeps running. |
| A frame event such as `Update`, `LateUpdate`, `FixedUpdate` or a `Post` event, or an event that goes to all scripts at once, such as `OnPlayerJoined`, `OnPropSpawned` or `OnInputReady` | The call ends for all your scripts at once: the scripts that had not had their turn yet miss that event for this frame (see [Execution order](events.md#execution-order)). Everything runs again next time. |
| A constructor, a field initializer or `OnAfterDeserialize` | The whole module stops. The log shows `WasmVM threw a trap exception:` and no script in that content receives another event until the content is loaded again. |

Your components stay enabled in every case, and nothing is shown to players. Wrap risky code in `try` and `catch` yourself, and keep constructors and field initializers trivial: do setup work in `Awake` or `Start`.

When a call into the game fails, for example a write to an object you do not own, the game logs `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` and then throws an exception into your script. In the current game build that exception is always a `WasmScripting.WasmRemoteException`, whatever the game threw, so a `catch (WasmAccessDeniedException)` could never match, and it does not even build: in the WASM build that class is not in the `WasmScripting` namespace, so the CCK build fails with `CS0246`. `WasmRemoteException` exists only in the module, so Unity's own compile fails if you name it. Catch `Exception` and read the message, which is the game's message, such as `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` In a Debug build every exception inside a `try` block reaches your `catch` wrapped in another exception (see [Building](build-pipeline.md#debug-and-release-builds)), so read `e.GetBaseException()`, which is the same exception in both builds:

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

To stop your module on purpose, call `CVR.CVRUtils.CrashVM()`. The game logs `Purposely crashing the WasmVM.` and sends no more events to that content. The class exists only in the module, not in the Unity editor, so put the call inside `#if CVR_SCRIPTING_ENVIRONMENT`.

## Reflection is off

The CCK builds the module with reflection metadata removed, which keeps it small. Code that looks up types or members by name at run time, such as `Type.GetType`, `GetMethod` or `Activator.CreateInstance`, does not work. Use a `switch` or a table of delegates instead, or turn on Enable Reflection on the project descriptor and accept a much larger module (see [Building](build-pipeline.md#project-descriptor)).

## Related

[Script Lifecycle](runtime-lifecycle.md) covers when each part of your script runs, [What a Script Can Touch](permissions.md) the ownership rule, [Events](events.md) every event you can receive, and [Limits](limits.md) the numbers for time, storage and networking.
