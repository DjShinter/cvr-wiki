---
title: Not Exposed
description: What a ChilloutVR WASM script cannot use in CCK 4.0.3-Preview.2-WASM, what happens when you try (a build error, a call that does nothing, or an exception), and what to use instead.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
---

A WASM script can use the bound Unity types, the ChilloutVR API and plain C#, and nothing else. These are the gaps you are most likely to run into, what happens when you do, and what to use instead.

## How a missing API behaves

Unity compiles your script against the full Unity API, so the editor accepts things the game does not have. What happens next depends on the kind of gap.

| Gap | What happens |
| --- | --- |
| The type or member is not in the build's API (`Application`, `StartCoroutine`, `FindObjectOfType` and the others on this page) | The build fails with CS0103, CS0117, CS0246 or CS1061, even though Unity compiled the script |
| The member exists but is world-only, and your script is on a prop or avatar | It compiles and does nothing. You get 0, `false`, a zeroed struct, `null` (also for strings and arrays from Unity members), or an object that is not real |
| The member exists but the game does not support it | It throws or does nothing everywhere, see [In the module but not callable](#in-the-module-but-not-callable) |

[API Reference](index.md#when-a-call-does-not-work-where-you-are) explains each outcome and the error messages.

## Application, Screen, PlayerPrefs and loading

None of these are bound, and code that names them fails to build.

| API | Instead |
| --- | --- |
| `Application.platform`, `version`, `productName` | Branch at build time with `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` or `_AVATAR`, or call `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Not possible. The game owns the process |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [File Storage](../file-storage.md) in worlds. Props and avatars have no storage |
| `Screen`, `Cursor` | Not available. The window belongs to the game |
| `Resources.Load`, `AssetBundle` | Reference assets in your script's fields. Content cannot load assets that were not part of its upload |
| `SceneManager`, `Scene` | Not available. The game loads world scenes itself |

## Finding objects

`GameObject.Find(string)` works in worlds and props and searches the active objects of every loaded scene, so it can return objects from other content, which you can read but not change. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` and `DontDestroyOnLoad` don't exist in the build. Reference what you need in fields, or search under your own root with `Transform.Find` and `GetComponentsInChildren<T>()`.

## Input in props and avatars

`UnityEngine.Input` is world-only. In props and avatars every read compiles and returns `0`, `false`, or `null` for `Input.inputString`. Read the player's controls with [CVR Input](cvr-input.md), which works in every content type, or use interaction components with UnityEvents (see [Unity Events Rewiring](../unity-events-rewiring.md)).

## Audio mixers and AudioListener

`AudioMixer`, `AudioMixerSnapshot` and `AudioListener` are not bound. `AudioMixerGroup` only appears as the value of `AudioSource.outputAudioMixerGroup`, and setting it needs both the source and the group to be your own content. An `AudioSource` a world script adds at run time, and the one behind `AudioSource.PlayClipAtPoint`, go to the world's sound effects output.

## Coroutines and Invoke

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` and the `WaitFor*` types are not in the build. Run timed work from `Update` with your own timer, or tick a small state machine there:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Most of UnityEngine.Rendering

Nine `UnityEngine.Rendering` types are bound: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` and `SphericalHarmonicsL2`. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` and the ray tracing types are not. Attaching a command buffer to a camera is world-only.

## World-only APIs

These exist, but only world scripts get them. In avatars and props they compile and do nothing.

| Group | APIs |
| --- | --- |
| Object creation | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, render texture constructors, every texture constructor except the eight-argument `Texture2D` one, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Shared state | `RenderSettings` setters, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, the `QualitySettings` shadow setters, NavMesh data and links |
| GPU and direct rendering | `Graphics` (apart from one `DrawMeshInstanced` overload), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, the `RenderParams` constructors, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Audio source settings | The `AudioSource.priority` and `AudioSource.spatialize` setters (reading them works in props) |
| Input and avatars | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

[World-only members](unity-surface.md#world-only-members) has the full list.

## In the module but not callable

These names exist in only one of the two places your script is compiled, or exist in both but don't work in the game.

| API | What happens in the current game build |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` and the rest) | Exists in the build but not in Unity, so a script that uses it does not compile in Unity. Even in the build the game has nothing behind it: every call does nothing, and `Create` returns a clone that is not real |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Exist in Unity but not in the build, so the build fails. See [CVR Cameras](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` and the rest) | Exists in the build but not in Unity. Every member is empty: it returns `null` or `0` and does nothing |
| `CVR.CVRUtils.CrashVM()` | Exists in the build but not in Unity, so keep the call inside `#if CVR_SCRIPTING_ENVIRONMENT`. In the game it works: it stops every script of your world, or of that copy of your prop or avatar, on this client until the content loads again (see [Limits](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | The class exists in Unity but not under that name in the build, so the build fails. Catch `Exception` |
| `UnityEngine.PhysicsMaterial` | The build fails: write the Unity 2022 name `PhysicMaterial`, which works in worlds and props (see [Unity 2022 names](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Always throw. The game logs `NotImplementedException`, but your script receives an exception with the message `The method or operation is not implemented.` (an access error in an avatar), so catch `Exception`. Use `LocalPlayer.CharacterController.SetPosition` and `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | World scripts only, and there they always throw the same not implemented error, so catch `Exception`. In a prop or avatar `GetCurrentWorld` returns an object that is not real, and `Name` and `ContentId` throw `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Returns a player object that is not a real player, see [Networking](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Does nothing in any content type and returns `false`. `GetSpatializerFloat` still reads; shape 3D sound with `spatialBlend`, `spread`, `minDistance` and `maxDistance` |
| `GameObject.AddComponent<T>()` with one of your own `WasmBehaviour` classes | Throws in worlds and props. It works in Unity's Play Mode, so only a test in the game shows the failure. Put the behaviour on the object in Unity and turn it on with `enabled` when you need it |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | See [Available Attributes](available-attributes.md) |

## Unity 2022 names

The CCK WASM module was made from Unity 2022, so it offers the older names (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` and others) while the game runs Unity 6. The game passes these names on to the Unity 6 members, so `velocity`, `drag` and `angularDrag` drive `linearVelocity`, `linearDamping` and `angularDamping`. They work in worlds and props with the usual own-content rules. [Unity 2022 names](unity-surface.md#unity-2022-names) on the UnityEngine Surface page has the full list.

| Situation | What happens |
| --- | --- |
| You write a Unity 6 name such as `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` or `PhysicsMaterial` | The build fails. Use the Unity 2022 name |
| `TMP_TextInfo.Clear` or `ClearLineInfo` | Runs and clears nothing |
| `Object.GetInstanceID` on an object from other content | Throws, because it needs your own content. Compare objects with `==` or use `GetHashCode()` |
| Any of these names in an avatar script | Throws, like every member with an access check |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` or `PointEffector2D` in a prop | The members exist, but the game keeps these components only on worlds, so a prop has none to call them on |

## Bound, but restricted

These work, within limits. `Object.Destroy` and `DestroyImmediate` need the object to be your own content. Calls on objects from other content can read but not change them. A prefab asset that sits in no scene is refused for every call, reading included, and that includes `Instantiate`. To spawn copies in a world, keep a disabled template object in the world's scene and instantiate that:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject and Gizmos

`ScriptableObject` compiles, but it has no bound members, so a script cannot read the data in a ScriptableObject asset. Keep shared settings in `[Serializable]` `partial` classes or on a settings behaviour instead (see [Serialization](../serialization.md#your-own-classes-and-structs)). `Gizmos` exists so that `OnDrawGizmos` code builds, but every `Gizmos` call does nothing in the game.

## Files, network and system access

There is no file system. `System.IO` compiles, but nothing reaches a disk; save data with [File Storage](../file-storage.md) in worlds. There is no network access either, apart from [Networking](../networking.md) between copies of your script: no sockets and no HTTP. The `HttpApiAllowed` and `HttpAllowedDomains` world permissions exist, but the current game build has no HTTP API to go with them.

`DateTime.UtcNow` and `Stopwatch` read real clocks. Randomness the runtime asks the system for, such as `Guid.NewGuid()`, `RandomNumberGenerator` and default seeds, comes from a generator that is not cryptographically secure, so don't use it for secrets. Write output with `Debug.Log`, which goes to the game's log.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | No processes |
| `[DllImport]` | Compiles, but calling the method throws `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`); there is no native code to call |
| `System.Reflection.Emit` | Not supported by the compiler the CCK uses. Plain reflection is off unless you enable it on the `CCKWasmProjectDescriptor`, which makes the module much larger |
| `System.Threading.Thread`, `Task`, `async` | Compile, but your script has a single thread, so nothing runs in parallel. Every Unity and CVR call must come from the main thread |

## Events that never run

The game never calls `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` or `OnConnectedToServer` on a `WasmBehaviour`. See [Events](../events.md) for the ones it does call.

## Summary

| You want to | Use |
| --- | --- |
| Read or write a file | [File Storage](../file-storage.md) (world, needs the player's permission) |
| Send data to other players | [Networking](../networking.md) |
| Read keyboard, mouse or controllers | [CVR Input](cvr-input.md) everywhere, `Input` in worlds |
| Spawn objects at run time | `Instantiate` of a scene template in worlds. Props and avatars cannot |
| Wait before doing something | A timer in `Update` |
| Read the player's identity | `Player.GetUserId()` with the `AccessUserIdentity` world permission |
| Load an asset at run time | Reference it in a field before you build |
| Run work on another thread | Not possible |

## Related

[Bindings Surface](bindings-surface.mdx) lists everything that is bound. [UnityEngine Surface](unity-surface.md) covers world-only members and limits, and [Permissions](../permissions.md) explains why a bound call can still throw.
