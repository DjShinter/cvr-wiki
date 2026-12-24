---
title: API Reference
description: What a CVR WASM script can call, how its imports are named, and which bindings world scripts get compared with prop and avatar scripts.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
---

Your C# script calls Unity types and a small set of CVR types (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Each of those calls compiles to a WASM import, and the game resolves the import against one of two linkers: the world linker for world scripts, or the prop linker for props and avatars. The world linker has everything the prop linker has, plus object creation, global render and physics state, compute, `Input`, and the World, WorldSettings, WorldPermissions and FileStorage APIs.

This section describes CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) against game build public-scripting 2026-12-20 (build 27542724).

## Pages in this section

| Page | Covers |
| --- | --- |
| [Bindings Surface](bindings-surface.mdx) | Every bound Unity type by namespace, with world and prop availability |
| [CVR Host Functions](cvr-bindings.md) | Every import in the `CVR` module, grouped by API, with access checks |
| [LocalPlayer.CharacterController](character-controller.md) | Movement, gravity, jumping and teleport of the local player |
| [UnityEngine Surface](unity-surface.md) | Practical guide to the Unity types you will actually use |
| [Not Exposed](not-exposed.md) | What the sandbox leaves out and what to use instead |
| [Available Attributes](available-attributes.md) | Attributes the WASM toolchain understands |
| [BufferReader and BufferWriter](buffer-reader-writer.md) | Binary packing helpers for network messages and file blobs |
| [CVR Input](cvr-input.md) | `CVR.CVRInput`: read and override local player input |
| [CVR Cameras](cvr-camera.md) | `CVR.CVRCamera` stubs and their status in this build |
| [World Settings](world-settings.md) | `CVR.WorldSettings`: local prop and player visibility |

## How a call reaches the game

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

You compile against the shims in the CCK WASM module. They turn each Unity or CVR member into a WASM import, such as module `UnityEngine`, name `Transform_set_position_1`. On the game side that import is answered by a host delegate in the world or prop linker, which runs `WasmAccessManager.CheckAccess` (owner, scope and target scope) and then makes the real Unity or CVR call.

The guest-side shims ship in the CCK WASM module, which the CCK downloads at build time. The host side is generated per type as `WasmScripting.Bindings.<Namespace>.<Type>Links` classes (for example `WasmScripting.Bindings.UnityEngine.TransformLinks`) in `Assembly-CSharp.dll`, and both the CCK and the game carry a copy. A few Unity bindings are written by hand in `WasmScripting.Bindings.Manual`, and the CVR APIs live in binder classes such as `WasmScripting.PlayerBindings`.

## Import naming

Each import lives in a WASM module named after the C# namespace of the bound type: `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro`, and `CVR` for the CVR APIs. Import names follow one pattern:

| Pattern | Example | Meaning |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Method; `<n>` numbers the overloads |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Property getter |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Property setter |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

Nested types use an underscore (`ParticleSystem_MainModule`). The shims write these names for you, so you only run into them when reading a build log, a trap message or the [bindings data](bindings-surface.mdx).

## World linker versus prop linker

At startup `WasmManager` builds two `Linker` objects on one shared `Engine`. `BindingManager.BindWorld` fills the world linker and `BindingManager.BindProp` fills the prop linker. When content loads, `WasmScriptingBridge` instantiates the world's module against `WasmManager.WorldLinker` and every avatar or prop module against `WasmManager.PropLinker`.

| Binding group | World scripts | Prop scripts | Avatar scripts |
| --- | --- | --- | --- |
| Generated Unity bindings (most types) | Yes | Yes, subject to the access check | Throws (see note) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, the `RenderParams` constructors, and every `Graphics` call except the twelve-argument `DrawMeshInstanced` overload | Yes | No (stubbed) | No (stubbed) |
| World-only members of shared types (object constructors, global setters, direct rendering) | Yes | No (stubbed) | No (stubbed) |
| `Object.Instantiate`, `GameObject.AddComponent` (manual) | Yes | No (stubbed) | No (stubbed) |
| Unity 2022 compatibility imports (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` and others, see [Compatibility imports](unity-surface.md#compatibility-imports)) | Yes | Yes, subject to the access check | Throws |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manual, no access check) | Yes | Yes | Yes |
| `Object.Destroy`, `GameObject.GetComponent*` (manual) | Yes | Yes, subject to the access check | Throws |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Yes | Yes | Yes (see note) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Yes (every `World` member throws `NotImplementedException`) | No (stubbed) | No (stubbed) |

The world-only members of shared types are the Unity members that create objects or change global state, for example `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (every overload but one), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, all `RenderSettings` setters, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, the `QualitySettings` shadow setters, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` and the command-buffer methods, plus the `AudioSource.priority` and `spatialize` setters. [Bindings Surface](bindings-surface.mdx) lists them per type.

A prop or avatar module that imports a world-only function still loads. Before instantiation, `WasmVM.FillNonLinkedWithEmptyStubs` defines every unresolved import as a stub that zeroes its results, so the call does nothing and returns `0`, `false`, a zero struct or an empty string. It does not throw. Calls that return an object are the trap here: they get handle `0`, which the module wraps as a non-null object (only `-1` is null), so your null check passes and you are holding something that is not the object you asked for.

Avatar note: in this game build `CVRScriptContext` only recognises `CVRSpawnable` (Prop) and `CVRWorld` (World) roots, so an avatar root resolves to `None` for both the object context and the owner context. `CheckAccess` requires the owner mask to overlap the script's owner context, and `None` overlaps nothing. The result is that every binding that runs an access check throws `WasmAccessDeniedException` in an avatar script, even checks that accept any target. That covers every Unity member except `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` and `Object.ToString`, and every CVR mutator. Members with no check still work: the `Player`, `Avatar`, `AvatarPoint`, `Prop` and `Portal` getters, the `LocalPlayer.CharacterController` getters, `Networking.SendMessage` and the other `Networking` calls, and `WasmUtils.GetOwnerContext`. About 137 of the bound members run in an avatar, and the [Type Reference](types/) marks each one. Code that makes no host call at all, such as `Vector3`, `Quaternion` and `Mathf` arithmetic, runs inside the module and works everywhere.

## Access checks

`CheckAccess` takes three arguments: the required owner mask, the required scope mask, and the scope of the target object. There is no object-context axis, because the linker split above already does that job.

| Axis | Values | Where it comes from |
| --- | --- | --- |
| Owner | `Self`, `Other`, `Any` | Props: `Self` on the spawner's client, `Other` elsewhere. Worlds: `Any`. Avatars: `None` |
| Scope | `Self`, `ExternalContent`, `GameInternal`, `Any` | Per handle: `Self` inside your own content, `ExternalContent` elsewhere, `None` for prefab assets |

Typical Unity getters require scope `Self | ExternalContent` and typical setters require `Self`, which means you can read other content but only change your own. Static members and members of value types usually have no target object. Their check only tests the owner context, so it passes in every world and prop script and still throws in avatars; the type pages show these as "any target". See [Permissions](../permissions.md).

## Reading the tables

| Column | Meaning |
| --- | --- |
| Import | The name in the `CVR` module, without the module prefix. |
| Owner / Scope | The masks passed to `CheckAccess`. `none` means the binding does not call `CheckAccess` at all. |

Shapes use WASM types: `i32` is a 32-bit value (also used for guest-memory pointers and lengths), `i64` is a 64-bit value (used for object handles), and `f32` / `f64` are floats.

## Handles and memory

Host objects cross the boundary as 64-bit handles. A handle packs a slot index in the low 32 bits and a version in the high 32 bits, and the table that maps them lives in `WasmAccessManager`.

A handle is not a pointer, so don't do arithmetic on it or persist it. When its slot is freed the version changes, and using the old handle throws `WasmInvalidHandleException` ("Handle ... is stale"). `-1` is the null handle.

For variable-length results such as strings and arrays, the host calls the guest export `scripting_alloc(size)`, writes into the returned buffer and passes back a pointer and length. Host exceptions are raised in the guest through `scripting_raise_exception`, so you can `try`/`catch` them in C#.

## Source

| Type | Relevant members |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Which linker each content type gets. |
| `CVRScriptContext` | Object and owner context resolution. |
| `WasmAccessManager` | Handles, scope resolution, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` and `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 compatibility imports, registered into both linkers. |

## Related

See [Architecture](../architecture.md), [Permissions](../permissions.md) and [Limits](../limits.md).
