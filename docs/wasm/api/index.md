---
title: API Reference
description: What a ChilloutVR WASM script can call, how to read the world, prop and avatar availability on the type pages, which objects you may change, and what happens when a call does not work where your script runs.
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
---

Besides plain C#, your `WasmBehaviour` scripts can call three things: the ChilloutVR API, the helpers in `WasmScripting`, and a large part of the Unity API. This page shows what is in each, how to read the availability on the type pages, which objects you are allowed to change, and what happens when a call does not work where your script runs.

This section describes CCK 4.0.3-Preview.2-WASM (CCK WASM module 0.0.86) and game build public-scripting 2026-12-31 (build 27800895).

## What you can call

| Part | Namespaces | What is in it | Where to read |
| --- | --- | --- | --- |
| ChilloutVR API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput`, and `Networking` and `SendType` (in `CVR` in the build and in `WasmScripting` in Unity, so import both namespaces) | [CVR API](cvr-bindings.md) |
| Scripting helpers | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` and the serialization and event attributes | [CVR API](cvr-bindings.md), [BufferReader and BufferWriter](buffer-reader-writer.md), [Available Attributes](available-attributes.md) |
| Unity API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | About 320 types: transforms, physics, rendering, audio, animation, UI, text and navigation | [UnityEngine Surface](unity-surface.md), [Type Reference](/wasm/api/types/), [Bindings Surface](bindings-surface.mdx) |
| Plain C# | `System` and the rest of .NET | Math, strings, collections, LINQ, and Unity value types such as `Vector3`, `Quaternion` and `Color` | Runs inside your script without asking the game, so it works in every content type |

Anything else, such as `Application`, `PlayerPrefs` or coroutines, is not there at all. [Not Exposed](not-exposed.md) lists the common gaps and what to use instead.

## Write code that compiles in Unity and in the build

Your script is compiled twice. Unity compiles it against the CCK's copy of the API, so you can edit it and fill in its fields in the inspector. When you build, the CCK compiles it again against the API the game runs, CCK WASM module 0.0.86. The second compile is the one that counts, and the two do not match exactly.

| In Unity | In the build | What to do |
| --- | --- | --- |
| Unity members that are not bound, such as `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Missing. The build fails, usually with CS0103, CS0117, CS0246 or CS1061 | Leave them out. Put Unity-only attributes inside `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` and `SendType` are in `WasmScripting` | They are in `CVR` | Write `using CVR;` and `using WasmScripting;` and use the short names |
| `WasmAccessDeniedException` exists | Not under that name | Catch `Exception`, see [Errors you can catch](#errors-you-can-catch) |
| `CVRFile.Bytes` is a `byte[]` | It is a `Span<byte>` | Use it as a span |
| `CVR.CVRCamera` exists | Missing | Don't use it, see [CVR Cameras](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` are missing | They exist | Put code that uses them inside `#if CVR_SCRIPTING_ENVIRONMENT`. Only `CVRUtils.CrashVM()` does anything, see [Limits](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` is in `ABI_RC.Core` | It is `CVR.CVRLayers` | Use the layer numbers from [Layers](/cck/layers#the-layer-table) |

One name clashes on both sides: with `using CVR;` and `using UnityEngine;` together, `Avatar` could be `CVR.Avatar` or `UnityEngine.Avatar`, so write `CVR.Avatar` or the compile fails with CS0104.

The build also defines one of `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` or `CVR_SCRIPTING_CONTEXT_AVATAR` for the content you build, so `#if CVR_SCRIPTING_CONTEXT_WORLD` keeps world-only code out of a prop. Unity defines none of them, and `WasmUtils.GetObjectContext()` gives you the same answer at run time.

`CVR_SCRIPTING_ENVIRONMENT` is defined in every build and never in Unity, so `#if CVR_SCRIPTING_ENVIRONMENT` hides build-only names from Unity and `#if !CVR_SCRIPTING_ENVIRONMENT` keeps Unity-only code out of the build (see [Compile defines](../authoring.md#compile-defines)).

## Reading a type page

Every bound type has a page under [Type Reference](/wasm/api/types/). Each member gets three badges, one for world scripts, one for prop scripts and one for avatar scripts.

| Badge | Meaning |
| --- | --- |
| Works | The call runs. The Access column says which objects it accepts |
| Limited | Only some overloads, or only reading or only writing, work here |
| Does nothing | The member is world-only. In a prop or avatar it compiles but does nothing and returns a default value |
| Throws | The call throws here. In avatars this is every member with an access check |

| Access | Meaning |
| --- | --- |
| none | No check, so it also works in avatar scripts |
| any target | Accepts any object. It never throws in worlds and props and always throws in avatars |
| own or other content | Accepts your own content and other content in the scene. A prefab asset throws |
| own content only | Throws unless the object is your own content |
| spawner's copy only | In a prop, only the copy running for the player who spawned it may call it. World scripts always pass |

Reading and writing the same property often differ: reading `Transform.position` accepts other content, writing it needs your own. [Bindings Surface](bindings-surface.mdx) has the same information for every member in one search, plus whether the game keeps each component type on avatars, props and worlds.

## Your own content

Most calls that touch an object first check whose object it is.

| Your script is on | Your own content |
| --- | --- |
| A world | Every object in the world's own scene, including objects your script creates there |
| A prop | The prop's root object and everything under it |
| An avatar | Nothing usable in the current game build, see below |

Everything else is other content: players and their avatars, other props, portals and the game's own objects. Reading other content usually works, and changing it throws. Prefab assets that sit in no scene are refused for every call, reading included, and that covers `Instantiate` too, so to spawn copies in a world keep a disabled template object in the scene and instantiate that. Static members such as `Physics.Raycast` or `Time.time` have no target, so they only depend on where your script runs.

Prop scripts run on every client that has the prop loaded and whose Scripts content filter lets them run (by default the spawner's and their friends' clients). The copy on the spawner's computer is the owner and the other copies are not, and a few calls, such as `Prop.Destroy()`, are reserved for the owner's copy. `WasmUtils.GetOwnerContext()` tells you which copy you are. World scripts also run on every client, and they pass every owner rule.

Avatar scripts load and run, but the current game build gives them no owner, so every call with an access check throws. That is every Unity member except `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` and `Object.GetHashCode`, and every CVR call that changes something. Plain C#, most CVR getters (not `Player.GetUserId()` or `GetUsername()`), `Networking`, `CVRInput` and `== null` checks still work, and the type pages mark each member.

To ask before you change an object, call `WasmUtils.GetScopeContext(obj)`. It returns `Self` for your own content, `ExternalContent` for anything else and `None` for a prefab asset. This world or prop script turns any object you assign, but only if it belongs to the same world or prop:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Unity's Play Mode does not test any of this. In the editor the CCK treats every object as your own and every script as the owner, so a call that throws in the game runs fine there. Test world scripts with Build & Test in the game. Build & Test does not spawn props in the current game build, so upload a prop, spawn it, and check it again from a second client that did not spawn it. That client only runs the prop's script if its player is your friend or has set the Scripts filter for props to Show.

## When a call does not work where you are

Four different things can happen, and only the first shows up while you build.

| What happens | When | What you see |
| --- | --- | --- |
| The build fails | The member does not exist in the build's API | A C# error in the CCK build output, usually CS0103, CS0117, CS0246 or CS1061, although Unity compiled the script |
| The call does nothing | A world-only member called from a prop or avatar script | No error. Numbers come back 0, `bool` is false and structs are zeroed. Strings and arrays from Unity members come back `null`, while CVR members such as `FileStorage` return empty ones. A call that should return an object returns `null` or an object that is not `null` but is not real: using it throws `Handle resolves to ..., expected ...` or acts on another object of yours |
| The call throws | An access check fails, a limit is hit, or the member is not implemented | An exception with the game's message, see below |
| The script is cut off | One call runs longer than its time budget | See [Limits](../limits.md) |

Shared code that can end up in a prop should test `WasmUtils.GetObjectContext()` before it calls a world-only member, because nothing tells you afterwards that the call did nothing.

### Errors you can catch

These are the messages you will meet most often.

| Message | Cause |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | You changed something that is not your own content |
| `... requires Self or ExternalContent scope, the target object is None.` | The object is a prefab asset |
| `... requires Any owner context, this script runs as None.` | An avatar script called a member with an access check |
| `... requires Self owner context, this script runs as Other.` | A prop copy that is not the spawner's called an owner-only member |
| `The method or operation is not implemented.` | The member exists but does nothing yet (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` and others | A safety limit, see [Limits and safety rules](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | The player has not granted file storage |

The first word of an access message names the member in the game's own notation, for example `Transform_set_position_1` for the `Transform.position` setter.

What your `catch` receives depends on how you built. In a normal build (Build & Test, upload) every error the game reports arrives as a `WasmScripting.WasmRemoteException` carrying the message above; that type exists only in the build, so Unity cannot compile a `catch` for it. In a debug build (Unity's Play Mode, or with debugging turned on in the `CCKWasmProjectDescriptor`) the CCK wraps every exception thrown inside a `try` before your `catch` sees it, errors from your own code too: `e.Message` is then not the real message (the wrapper has no message of its own, and unless you turned on reflection it reads like `Exception_WasThrown, ...`), and the real exception is `e.InnerException`. So catch `Exception`, never a specific type, and read `e.GetBaseException().Message`, as the example above does. A typed `catch` such as `catch (IndexOutOfRangeException)` matches in a normal build but never in a debug build.

The game also writes a line such as `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` and the full exception to its log, whether you catch it or not. An exception you don't catch is logged as well (from `OnWorldPermissionsChanged` it shows up as a `TrapException` instead, see [World Permissions](../world-permissions.md#when-your-script-learns-the-answer)). In an event that goes to all your scripts at once, such as `Update`, it also ends that event for the rest of them: the behaviours still waiting for `Update` in the same world or prop miss it that frame.

### Objects you hold

Objects you get from the API are references into the game, kept in a table for your script on this client. Test them with `== null`, which asks the game whether the object still exists; `is null`, `?.` and `??` only look at your C# variable. A destroyed object compares equal to `null`, and calls on it throw.

A reference means nothing outside your script on this client, so never save one in file storage or send one in a network message. Send something stable instead, such as `Player.GetNetworkId()` or an index into an array of your own objects. Arrays you get back, such as `Player.GetAllPlayers()` or `GetComponents<T>()`, are copies made when you call, so call again when you need fresh data, and keep what you fetched in fields rather than asking every frame (see [Performance](../performance.md)).

All of your code runs on the game's main thread, inside the event that called it. Reflection is switched off unless you turn it on in the `CCKWasmProjectDescriptor`, which makes the module much larger.

## Where to find each area

| You want to | Page |
| --- | --- |
| Find players, props, avatars and portals | [CVR API](cvr-bindings.md) |
| Move the local player, change speed, jumping or gravity | [LocalPlayer.CharacterController](character-controller.md) |
| Read or override the player's controls | [CVR Input](cvr-input.md) |
| Hide props or other players | [World Settings](world-settings.md) |
| Use the player's camera or your own cameras | [CVR Cameras](cvr-camera.md) |
| Send data to other players | [Networking](../networking.md) and [BufferReader and BufferWriter](buffer-reader-writer.md) |
| Save data between visits | [File Storage](../file-storage.md) and [World Permissions](../world-permissions.md) |
| Set fields in the inspector, call methods from buttons | [Available Attributes](available-attributes.md) and [Serialization](../serialization.md) |
| React to players joining, triggers and input | [Events](../events.md) |
| Use Unity types and know their limits | [UnityEngine Surface](unity-surface.md) |
| Find out why something is missing | [Not Exposed](not-exposed.md) |
| Check a single member | [Type Reference](/wasm/api/types/) or [Bindings Surface](bindings-surface.mdx) |
