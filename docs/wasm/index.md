---
title: WASM Scripting
description: CVR WASM scripting, a sandboxed C# runtime on Wasmtime, with architecture, authoring, permissions, API reference and examples.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
---

TL;DR: CVR runs your C# scripts as WebAssembly modules on an embedded Wasmtime runtime. The CCK compiles them with the .NET 10 preview NativeAOT toolchain and WASI SDK 25, and the client loads one module per content root (world, prop or avatar). Worlds get the full API surface; props and avatars get a smaller one without object creation, global settings and world services.

These pages track CCK 4.0.2 Preview.3-Wasm.44 (WASM module 0.0.86) and the game build public-scripting 2026-11-28 (build 27001621).

> Status: WASM content already runs on the public-scripting branch, but the WASM CCK that builds it is still in closed testing. The plan is to replace CVR's Lua scripting with it. The API surface and toolchain still change between CCK releases.

## World, prop and avatar scripts

| | World | Prop | Avatar |
| --- | --- | --- | --- |
| Host linker | World linker | Prop linker | Prop linker |
| Compute budget per call | 10 to 200 ms | 2 to 50 ms | 2 to 50 ms |
| Object creation: `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (all but one overload), `new RenderTexture` | Yes | No | No |
| Global render, physics, time and quality settings | Yes | No | No |
| `Input`, compute shaders, `Graphics` (props keep one `DrawMeshInstanced` overload) | Yes | No | No |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Yes | No | No |
| Player, Prop, Portal, Networking, LocalPlayer APIs | Yes | Yes | Only members without an access check (the getters and `Networking`) |
| Unity members with an access check (nearly all of them, including `transform.position`) | Yes | Yes, on targets the check allows | No, they throw |
| Owner context | `Any` | `Self` on the spawner, `Other` elsewhere | `None` in this build |

World-only calls made from a prop or avatar compile and load, but do nothing. In the current game build avatar scripts also throw on every member that runs an access check, which is every Unity member except `Debug.Log*`, `Object.ToString` and `Object.GetHashCode`; about 137 bound members, mostly CVR getters, run in an avatar. Details: [Architecture](architecture.md) and [Permissions](permissions.md).

Writing a prop script? Start with the [Prop Scripting Guide](/wasm/prop-scripting/): what a prop can call, how to aim and raycast from the player's view, how to read clicks and what silently does nothing.

## Before you write code

Not every Unity member is bound, and a missing or world-only member does not fail the build. It returns `0`, `false`, a zero vector or a handle that is not `null` but fails on first use, without an error. So check each member on its page in the [Type Reference](/wasm/api/types/) or the [Bindings Surface](/wasm/api/bindings-surface/) before you rely on it, and read the page for your content type rather than assuming standard Unity behaviour. These are the facts people and AI assistants most often get wrong:

| Question | Answer in the current game build |
| --- | --- |
| Can a prop read the mouse or keyboard? | Not through `UnityEngine.Input`, which is world-only. Read `CVR.CVRInput`: on desktop the left mouse button is `InteractRight` and the right mouse button is `GripRight`. See [CVR Input](/wasm/api/cvr-input/). |
| Do `OnMouseDown` and the other `OnMouse*` events fire? | No, in no content type. See [Events](/wasm/events/). |
| Can a prop raycast? | Yes. Every `Physics` query is bound for props, including the `Ray` overloads and `QueryTriggerInteraction`. Only setting `Physics.gravity` is world-only. |
| Where does a prop aim from? | `Camera.main` (readable, not writable), or `LocalPlayer.PlayerObject.GetViewPoint()` as a fallback. |
| Who runs the input code? | Every client runs the script. Gate input on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, which is only true for the spawner. |
| Can a prop create objects or add components? | No. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` and nearly every texture constructor are stubs in a prop. Build everything into the prop and toggle it. Small value objects such as `new MaterialPropertyBlock()` and `new Keyframe(...)` do work. |
| What can an avatar script call? | Only members without an access check: the CVR getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, the `CharacterController` getters), `Networking`, `WasmUtils.GetOwnerContext` and `Debug.Log*`. Everything else, including `transform.position` and `SetActive`, throws `WasmAccessDeniedException` in the current game build. `GetOwnerContext()` is `None`, and messages from the wearer's copy never reach other clients, so put visible or networked logic in an attached prop. See [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/). |
| Does `Rigidbody.velocity` work? | No. The current game build dropped the Unity 2022 names the CCK module still offers (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` and about 110 more), and the Unity 6 names such as `linearVelocity` are not bound either. The calls compile but do nothing and return defaults, in worlds too. Read velocity with `rb.GetPointVelocity(rb.worldCenterOfMass)` and change it with `AddForce(..., ForceMode.VelocityChange)`. See [Not Exposed](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Can a script drive a CVR Wheel Hub Controller? | Not directly: the CCK vehicle components have no WASM binding. Drive their inputs through an animator, read speed through a CVR Parameter Stream, or drive `WheelCollider` yourself. See [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Do late joiners get earlier network messages? | No. Ask the owner for the current state in `Start`. See [Networking](/wasm/networking/). |

## Reading these pages as plain text

Every page has a Markdown copy: add `.md` to its address, for example https://cvr.wiki/wasm/events.md or https://cvr.wiki/wasm/prop-scripting.md. A request with `Accept: text/markdown` to the normal address returns the same copy. https://cvr.wiki/llms.txt lists every page, and https://cvr.wiki/wasm/llms-full.txt and https://cvr.wiki/wasm/api/llms-full.txt hold whole sections in one file. Use these when a tool only returns summaries of the rendered page, or drops code blocks.

## How this section is organized

### Start here

[Quickstart](/wasm/quickstart/) gets a "Hello, world!" script running in five minutes. For help from AI tools, see [AI-Assisted Authoring](/wasm/ai-assisted-authoring/) and the [Prompt Builder](/wasm/prompt-builder/).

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

Also see [UdonSharp Mapping](/wasm/udonsharp-mapping/), [Troubleshooting](/wasm/troubleshooting/), [Compiler Errors and Debugging](/wasm/errors-and-debugging/) and the [Validator](/wasm/validator/).

### Build

[Build Pipeline](/wasm/build-pipeline/) covers the generated `WasmModule.csproj`, `dotnet publish` and the on-demand tool install.

### IO

[Networking](/wasm/networking/) covers `SendType`, batching, budgets and probes. [File Storage](/wasm/file-storage/) covers per-world key-value files and quotas.

### Performance

[Performance](/wasm/performance/) covers interop cost, caching, batching and allocation hygiene.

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

The [Examples index](/wasm/examples/) has context packs for [avatars](/wasm/examples/avatar/), [props](/wasm/examples/prop/) and [worlds](/wasm/examples/world/), and [UdonSharp ports](/wasm/examples/ports/). There are also [Community Examples](/wasm/community-examples/).

## Reference sources

The host runtime is the `WasmScripting` namespace in the game's `Assembly-CSharp.dll` (VM, bindings, guards) and `ABI_RC.Systems.WasmScripting` (content-load bridge, permissions page). The generated Unity bindings are `WasmScripting.Bindings.*`.

In the authoring package (CCK), the editor and build code compiles into `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). The runtime mirror, attributes, enums, stubs and bindings compile into `Assembly-CSharp.dll`, mostly in the `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` and `CVR` namespaces.

Wasmtime ships in `Assets/CVR.CCK.Wasm/Wasmtime/` (`CVR.Wasmtime.dll` and native runtimes for `win-x64` and `android-aarch64`).
