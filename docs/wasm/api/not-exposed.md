---
title: Not Exposed
description: The APIs a CVR WASM script cannot reach in CCK 4.0.2 Preview.3-Wasm.44, what happens when you call one anyway, and what to use instead.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
---

A WASM script can reach Unity types that have a binder, the `CVR` host functions and a handful of WASI stubs, and nothing else. Anything outside that either fails to compile against the guest runtime or links to an empty stub that returns zeroes. Below are the gaps you are most likely to hit, with what to use instead.

## How a missing API behaves

The surface is an allow-list: a call works only if its import is defined in the linker your content uses. Those definitions are the generated Unity binders in `WasmScripting.Bindings.*` (see [Bindings Surface](bindings-surface.mdx)), the `CVR` host functions (see [CVR Host Functions](cvr-bindings.md)), and the WASI and runtime stubs in `WasmStubs`.

Any import that a module needs but the linker lacks is filled with an empty stub before instantiation (`WasmVM.FillNonLinkedWithEmptyStubs`). The stub clears its results, so the call returns `0`, `false`, a zero struct or an empty string and never throws. An object result comes back as handle `0`, which the module wraps as a non-null object because only `-1` means null, so a null check does not catch it. The same thing happens when an avatar or prop script calls a world-only function, since the prop linker does not define it. See [Two linkers on the UnityEngine Surface page](unity-surface.md#two-linkers).

## UnityEngine.Application

Not bound.

| Member | Instead |
| --- | --- |
| `Application.platform`, `version`, `productName` | Not available. Branch at compile time on the `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` and `_WORLD` defines instead. |
| `Application.Quit`, `OpenURL` | Not available. CVR owns the process. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Not available. Use [File Storage](../file-storage.md). |

## UnityEngine.Input (avatars and props)

`Input` is bound for worlds only. World scripts can call `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` and the related members, and while CVR blocks input (for example while a menu has focus) all of them return `0`, `false` or an empty string.

Avatar and prop scripts have no `Input` binding. Use the CVR input API instead (see [CVR Input](cvr-input.md)), or interaction components with persistent UnityEvents (see [Unity Events Rewiring](../unity-events-rewiring.md)). `Input` does not reflect VR controller buttons in a useful way anyway, so the CVR input API is the better choice in worlds too.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

None of these are bound.

| Type | Notes |
| --- | --- |
| `Screen` | The window belongs to CVR. |
| `PlayerPrefs` | Use [File Storage](../file-storage.md) in worlds. Avatars and props have no persistent storage. |
| `Resources.Load`, `AssetBundle` | Content cannot load assets that were not part of its upload. Reference assets through serialized fields instead. |

## UnityEngine.SceneManagement

Not bound, and that includes the `Scene` struct earlier builds exposed. CVR loads world scenes itself.

## Audio mixers and AudioListener

`AudioMixer`, `AudioMixerSnapshot` and `AudioListener` are no longer bound. `AudioMixerGroup` only shows up as the value of `AudioSource.outputAudioMixerGroup`, and setting that requires both the source and the group to be in your own content. An `AudioSource` added at runtime, or played through `AudioSource.PlayClipAtPoint`, is routed to the world mixer group automatically.

## Coroutines and yield instructions

`Coroutine`, `MonoBehaviour.StartCoroutine` and the `WaitFor*` types have no binders, so timed work has to run from `Update` with your own timers, or from a small state machine you tick yourself.

## Most of UnityEngine.Rendering

Only 9 Rendering types are bound: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` and `SphericalHarmonicsL2`. Compared with earlier builds, `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, the ray tracing types from `UnityEngine.Experimental.Rendering` and others are gone. Attaching a command buffer to a camera is world-only.

## World-only APIs

These exist, but only in the world linker, so from an avatar or prop they resolve to empty stubs.

| Group | APIs |
| --- | --- |
| Object creation | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, texture and render texture constructors, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Global state setters | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, `QualitySettings` shadow settings, NavMesh data and links |
| GPU and direct rendering | `Graphics.Blit` and every `Graphics.DrawMeshInstanced` overload, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, the `RenderParams` constructors, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Input and avatars | `Input`, `AvatarBuilder` |
| CVR world APIs | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

The full member list is under [World-only members](unity-surface.md#world-only-members) on the UnityEngine Surface page.

## In the module but not callable

A few names compile but don't work anywhere, because the CCK WASM module and the game build disagree about them.

| API | What happens in the current game build |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` and the rest) | The module declares it, but neither linker defines any `CVRClone_*` import. Every call is a stub in worlds, props and avatars: `Create` returns a handle `0` clone and nothing is cloned. |
| `UnityEngine.PhysicsMaterial` and `PhysicMaterial` | The game binds `PhysicsMaterial`, but the module only has the Unity 2022 name `PhysicMaterial`, so code that names `PhysicsMaterial` does not compile. The current game build no longer binds `PhysicMaterial`, so every `PhysicMaterial` call is a stub. Scripts cannot create or change physics materials; set them on the collider in the editor. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Bound, but always throw `NotImplementedException`. Use `LocalPlayer.CharacterController.SetPosition` and `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Bound for worlds, but always throw `NotImplementedException`. In props and avatars they are stubs. |

## Unity 2022 names the game no longer binds

The CCK WASM module was generated against the game's older Unity 2022 binding set and still offers those names, but the current game build dropped that set, so 125 of these host functions are gone from both linkers. A script that uses one still compiles and loads. The call is an empty stub in worlds, props and avatars alike: it does nothing and returns `0`, `false`, a zero vector or a handle `0` object, with no error. The Unity 6 names that replaced several of them (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) are not bound either. Each member's page in the [Type Reference](/wasm/api/types/) marks it as doing nothing, and the [validator](../validator.mdx) flags it.

| Removed | What to use instead |
| --- | --- |
| `Rigidbody.velocity` | Read with `rb.GetPointVelocity(rb.worldCenterOfMass)`. Change it with `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` still works. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Set damping and mass in the inspector, or use `mass`, which is still bound. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Use `AddForce` and `bodyType`. Set damping in the inspector. |
| `ArticulationBody.velocity` | No bound replacement. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Compare objects directly, use `GetHashCode()`, or read `RaycastHit.collider`. |
| `PhysicMaterial` (every member) | Set the material on the collider in the editor. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | No bound replacement. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, and some `RaycastNonAlloc` and `GetRayIntersectionNonAlloc` overloads | The allocating casts such as `Physics2D.Raycast` and `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` and `PointEffector2D` `drag` and `angularDrag` | No bound replacement. |
| `Light.shape`, `Light.cookieSize` | Set them in the inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | No bound replacement. |
| `OffMeshLink` (every member), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` from `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Set wrapping and kerning in the inspector. `SetText(string)` and `text` still work. |
| `TMP_Asset` `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` `spriteAsset` and `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | No bound replacement. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` with a `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | The other overloads of the same member. |

## Things that exist but are restricted

These are bound, but the scope check limits what you can do with them.

`GameObject.Find` is bound for every content type and can return objects from other content. Those come back with `ExternalContent` scope, so you can read them but not change them. `Object.Destroy` and `DestroyImmediate` need the target to be in your own content.

Prefab assets have scope `None`, and every call on a handle to a prefab asset is denied, reads included. The only way to use one is `Instantiate`, which is world only.

## ScriptableObject

Not supported. `ScriptableObject` only appears as a referenced base type and has no binder, and a field that holds a `ScriptableObject` is not carried into the module. Put shared data in `[WasmSerialized]` classes on a `WasmBehaviour`, or in plain fields on a "config" behaviour. See [Serialization](../serialization.md).

## System.IO

There is no filesystem. The WASI imports are stubs in `WasmStubs` that behave like this:

| Import | Behavior |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | return `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | return `0` but produce no data |
| `environ_get`, `environ_sizes_get` | return `0` with empty output |
| `clock_time_get` | real clocks |
| `random_get`, `mono_wasm_browser_entropy` | fill the buffer from `System.Random` |
| `sched_yield`, `poll_oneoff` | return `0` |

For persistent data in worlds, use [File Storage](../file-storage.md). Note that because `random_get` draws from `System.Random`, the entropy is not cryptographically secure.

## System.Net and sockets

There is no raw TCP, UDP or HTTP; to talk to other players in the instance, use [Networking](../networking.md). The `HttpApiAllowed` and `HttpAllowedDomains` world permissions exist, but this build has no HTTP host function to go with them. See [World Permissions](../world-permissions.md).

## Processes, P/Invoke and Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | No subprocesses. |
| `[DllImport]` | The module can only import functions the CVR linker defines. Anything else becomes an empty stub. |
| `System.Reflection.Emit` | Incompatible with the NativeAOT toolchain. The generated project also sets `IlcDisableReflection` unless you enable reflection on `CCKWasmProjectDescriptor`, which makes the module much larger. |

## Threads and async

WASM threads are not enabled in the Wasmtime config, and `System.Threading.Thread` cannot start a real thread. `Task` and `async` compile, but everything runs on the single VM thread during the event call that started it. Every Unity and CVR binding also throws `InvalidOperationException` if it is called off the main thread.

## Disallowed events

The host never dispatches `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` or `OnConnectedToServer`. See [Events](../events.md).

## Summary

| You want to | Use |
| --- | --- |
| Read or write a file | [File Storage](../file-storage.md) (world, needs permission) |
| Send data to other players | [Networking](../networking.md) |
| Read keyboard or mouse | `Input` in worlds; [CVR Input](cvr-input.md) everywhere |
| Spawn objects at runtime | `Instantiate` in worlds; avatars and props cannot |
| Read the user's identity | `Player.GetUserId()` with the `AccessUserIdentity` world permission |
| Load an asset at runtime | Reference it at build time |
| Run work on another thread | Not possible |

## Related

[Bindings Surface](bindings-surface.mdx) lists everything that is bound. [UnityEngine Surface](unity-surface.md) covers world-only members and guards, and [Permissions](../permissions.md) explains why a bound call can still throw.
