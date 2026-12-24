---
title: WASM Scripting
description: How ChilloutVR runs C# scripts as sandboxed WebAssembly on Wasmtime, and where to find the architecture, authoring, permissions, API reference and examples.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
---

CVR runs your C# scripts as WebAssembly modules inside an embedded Wasmtime runtime. The CCK compiles them with the .NET 10 preview NativeAOT toolchain and WASI SDK 25, and the client loads one module per content root, meaning one per world, prop or avatar. Worlds get the full API surface. Props and avatars get a smaller one that leaves out object creation, global settings and the world services.

Everything in this section is written against CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) and the game build public-scripting 2026-12-20 (build 27542724).

> Status: WASM content already runs on the public-scripting branch, which follows the stable release, and on public-nightly, but the WASM CCK that builds it is still in closed testing. The plan is for it to replace CVR's Lua scripting, and both the API surface and the toolchain still change between CCK releases.

## World, prop and avatar scripts

| | World | Prop | Avatar |
| --- | --- | --- | --- |
| Host linker | World linker | Prop linker | Prop linker |
| Compute budget per call | 10 to 200 ms | 2 to 50 ms | 2 to 50 ms |
| Object creation: `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, most `new Texture2D` overloads | Yes | No | No |
| Global render, physics, time and quality settings | Yes | No | No |
| `Input`, compute shaders, `Graphics` (apart from one `DrawMeshInstanced` overload) | Yes | No | No |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Yes | No | No |
| Player, Prop, Portal, Networking, LocalPlayer APIs | Yes | Yes | Only members without an access check (the getters and `Networking`) |
| Unity members with an access check (nearly all of them, including `transform.position`) | Yes | Yes, on targets the check allows | No, they throw |
| Owner context | `Any` | `Self` on the spawner, `Other` elsewhere | `None` in this build |

A world-only call made from a prop or avatar compiles and loads, then does nothing. Avatars are stricter still: in the current game build an avatar script throws on every member that runs an access check, and that is every Unity member except `Debug.Log*`, `Object.ToString` and `Object.GetHashCode`. About 137 bound members run in an avatar, most of them CVR getters. [Architecture](architecture.md) and [Permissions](permissions.md) have the details.

If you are writing a prop script, start with the [Prop Scripting Guide](/wasm/prop-scripting/). It covers what a prop can call, how to aim and raycast from the player's view, how to read clicks, and which calls silently do nothing.

## Before you write code

Not every Unity member is bound, and a missing or world-only member does not fail the build. Instead it returns `0`, `false`, a zero vector, or a handle that is not `null` but fails the first time you use it, and none of these log an error. Check each member on its page in the [Type Reference](/wasm/api/types/) or the [Bindings Surface](/wasm/api/bindings-surface/) before you rely on it, and read the page for your content type instead of assuming Unity behaves as usual. The table below lists what people and AI assistants get wrong most often.

| Question | Answer in the current game build |
| --- | --- |
| Can a prop read the mouse or keyboard? | Not through `UnityEngine.Input`, which is world-only. Read `CVR.CVRInput`: on desktop the left mouse button is `InteractRight` and the right mouse button is `GripRight`. See [CVR Input](/wasm/api/cvr-input/). |
| Do `OnMouseDown` and the other `OnMouse*` events fire? | No, in no content type. See [Events](/wasm/events/). |
| Can a prop raycast? | Yes. Every `Physics` query is bound for props, including the `Ray` overloads and `QueryTriggerInteraction`. Only setting `Physics.gravity` is world-only. |
| Where does a prop aim from? | `Camera.main` (readable, not writable), or `LocalPlayer.PlayerObject.GetViewPoint()` as a fallback. |
| Who runs the input code? | Every client runs the script. Gate input on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, which is only true for the spawner. |
| Can a prop create objects or add components? | No. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` and the texture constructors are stubs in a prop. Build everything into the prop and toggle it. Small value objects such as `new MaterialPropertyBlock()` and `new Keyframe(...)` do work, and so do `new PhysicMaterial()` and the eight-argument `new Texture2D(...)` overload, which the game's Unity 2022 compatibility imports bind for props as well. |
| What can an avatar script call? | Only members without an access check: the CVR getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, the `CharacterController` getters), `Networking`, `WasmUtils.GetOwnerContext` and `Debug.Log*`. Everything else, including `transform.position` and `SetActive`, throws `WasmAccessDeniedException` in the current game build. `GetOwnerContext()` is `None`, and messages from the wearer's copy never reach other clients, so put visible or networked logic in an attached prop. See [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/). |
| Does `Rigidbody.velocity` work? | Yes, in worlds and props. The game registers Unity 2022 compatibility imports in both linkers, so the 2022 names the CCK module offers reach the Unity 6 members behind them: `velocity` reads and writes `linearVelocity`, and `drag` and `angularDrag` map to `linearDamping` and `angularDamping`. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` and about 60 more members work the same way. As with any setter, writing them needs the target inside your own content, and `GetInstanceID` does too. In avatars they throw like every other checked call. See [Not Exposed](/wasm/api/not-exposed/#unity-2022-names). |
| Can a script drive a CVR Wheel Hub Controller? | Not directly: the CCK vehicle components have no WASM binding. Drive their inputs through an animator, read speed through a CVR Parameter Stream, or drive `WheelCollider` yourself. See [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Can a prop set an `AudioSource`'s `priority` or `spatialize`? | No. Both setters are world-only and do nothing in a prop, though reading them works. `SetSpatializerFloat` does nothing in any content type and returns `false`, because the game no longer binds it. Shape a prop's sound with `spatialBlend`, `spread`, `minDistance` and `maxDistance`. See [Not Exposed](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Can a world save files? | Yes, with `FileStorage` once the user grants `FileStorageApiAllowed`. In the current game build, creating a file also needs `FileStorageReadRawFiles`, and test mode in the editor runs newer storage code that hides the problem. See [File Storage](/wasm/file-storage/#differences-in-the-current-game-build). |
| Do late joiners get earlier network messages? | No. Ask the owner for the current state in `Start`. See [Networking](/wasm/networking/). |

## Reading these pages as plain text

Every page has a Markdown copy at its address plus `.md`, for example https://cvr.wiki/wasm/events.md or https://cvr.wiki/wasm/prop-scripting.md. Requesting the normal address with `Accept: text/markdown` returns the same copy. https://cvr.wiki/llms.txt lists every page, and https://cvr.wiki/wasm/llms-full.txt and https://cvr.wiki/wasm/api/llms-full.txt put whole sections in one file. These help when a tool only returns a summary of the rendered page or drops the code blocks.

## How this section is organized

### Start here

[Quickstart](/wasm/quickstart/) gets a "Hello, world!" script running in five minutes. If you want an AI tool to help, read [AI-Assisted Authoring](/wasm/ai-assisted-authoring/) and use the [Prompt Builder](/wasm/prompt-builder/).

### Concepts

| Page | Covers |
| --- | --- |
| [API Conventions](/wasm/api-conventions/) | Method-style API, namespaces, naming. |
| [Architecture](/wasm/architecture/) | Wasmtime wiring, the world and prop linkers, one Store per content root. |
| [Runtime Lifecycle](/wasm/runtime-lifecycle/) | Load, instantiate, event dispatch, teardown. |
| [Authoring](/wasm/authoring/) | Subclass `WasmBehaviour`, event detection, `CCKWasmProjectDescriptor`. |
| [Events](/wasm/events/) | Unity, physics and game events. |
| [Permissions](/wasm/permissions/) | Linker split, owner and scope checks. |
| [World Permissions](/wasm/world-permissions/) | User-approved capabilities (identity, storage, HTTP domains). |
| [Serialization](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]`, defaults. |
| [Limits](/wasm/limits/) | Compute budget, guards, quotas. |
| [Unity Events Rewiring](/wasm/unity-events-rewiring/) | How `Button.onClick` reaches your script. |

When something goes wrong, [Troubleshooting](/wasm/troubleshooting/), [Compiler Errors and Debugging](/wasm/errors-and-debugging/) and the [Validator](/wasm/validator/) are the places to look. Coming from VRChat, read [UdonSharp Mapping](/wasm/udonsharp-mapping/).

### Build

[Build Pipeline](/wasm/build-pipeline/) explains the generated `WasmModule.csproj`, the `dotnet publish` step and how the tools are installed on demand.

### IO

[Networking](/wasm/networking/) explains `SendType`, batching, budgets and probes, and [File Storage](/wasm/file-storage/) explains the per-world key-value files and their quotas.

### Performance

[Performance](/wasm/performance/) is about interop cost, caching, batching and keeping allocations down.

### API reference

Start at the [API Overview](/wasm/api/).

| Page | Covers |
| --- | --- |
| [Bindings Surface](/wasm/api/bindings-surface/) | Every bound Unity type, with world-only types marked. |
| [CVR Host Functions](/wasm/api/cvr-bindings/) | The `CVR` import module (`Player_fn_GetUserId_1` and friends). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movement and physics of the local player. |
| [UnityEngine Surface](/wasm/api/unity-surface/) | How the Unity bindings are generated, split and guarded. |
| [Not Exposed](/wasm/api/not-exposed/) | What the sandbox does not offer, and what to use instead. |

### Examples

The [Examples index](/wasm/examples/) has context packs for [avatars](/wasm/examples/avatar/), [props](/wasm/examples/prop/) and [worlds](/wasm/examples/world/), plus [UdonSharp ports](/wasm/examples/ports/). Scripts written by other creators are collected under [Community Examples](/wasm/community-examples/).

## Reference sources

On the game side, the host runtime lives in the `WasmScripting` namespace of `Assembly-CSharp.dll` (the VM, bindings and guards) and in `ABI_RC.Systems.WasmScripting` (the content-load bridge and the permissions page). The generated Unity bindings are under `WasmScripting.Bindings.*`.

In the CCK, the editor and build code compiles into `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). The runtime mirror, attributes, enums, stubs and bindings compile into `Assembly-CSharp.dll`, mostly in the `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` and `CVR` namespaces.

Wasmtime ships with the CCK in `Assets/CVR.CCK.Wasm/Wasmtime/`, as `CVR.Wasmtime.dll` plus native runtimes for `win-x64` and `android-aarch64`.
