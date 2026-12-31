---
title: WASM Scripting
description: What ChilloutVR WASM scripting is, what world, prop and avatar scripts can do, the answers to the questions people get wrong most often, and where to find the guides, API reference and examples.
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
---

WASM scripting lets you add C# scripts to worlds, props and avatars. You write a `WasmBehaviour` much like a Unity `MonoBehaviour`, the CCK compiles all scripts of the content into a WebAssembly module when you build, and the game runs that module in a sandbox on every client that loads the content.

Everything in this section is written against CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86) and the game build public-scripting 2026-12-31 (build 27800895).

> Status: WASM content already runs on the public-scripting branch, which follows the stable release, and on public-nightly, but the WASM CCK that builds it is still in closed testing. The plan is for it to replace CVR's Lua scripting, and both the API and the toolchain still change between CCK releases.

## World, prop and avatar scripts

| | World | Prop | Avatar |
| --- | --- | --- | --- |
| Longest single call | 200 ms | 50 ms | 50 ms |
| Change objects inside your own content | Yes | Yes | No, it throws in the current game build |
| Read other objects, players and props | Yes | Yes | Only through CVR getters without an access check |
| Create objects (`Instantiate`, `new GameObject`, `new Material`, Unity `AddComponent`) | Yes | No | No |
| Add your own script classes with `AddComponent<T>()` | No, it throws in the current game build | No, it throws | No |
| Global settings (render, physics, time, quality), `Input`, compute shaders | Yes | No | No |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Yes | No | No |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Yes | Yes | Most getters and `Networking` only |
| `WasmUtils.GetOwnerContext()` | `Any` on every client | `Self` on the spawner's client, `Other` elsewhere | `None` |

A world-only call made from a prop or avatar compiles and loads, then does nothing and returns a default value. Avatar scripts are stricter still: in the current game build every member with an access check throws for them, which is nearly every Unity member, even `transform.position` and `Time.deltaTime`. [How Scripts Run](architecture.md) and [What a Script Can Touch](permissions.md) explain the rules.

If you are writing a prop script, start with the [Prop Scripting Guide](/wasm/prop-scripting/). It covers what a prop can call, how to aim and raycast from the player's view, how to read clicks, and which calls silently do nothing.

## Before you write code

Not every Unity member is available, and the gaps fail in two ways. A member the CCK module does not have fails the build, usually with `CS1061`, `CS0117`, `CS0103` or `CS0246`. A member that compiles but does not run for your content type, such as a world-only call in a prop, fails silently: it returns `0`, `false`, a zero vector, `null`, or an object reference that is not `null` but fails the first time you use it, and none of these log an error. Check each member on its page in the [Type Reference](/wasm/api/types/) or the [Bindings Surface](/wasm/api/bindings-surface/) before you rely on it. The table lists what people and AI assistants get wrong most often.

| Question | Answer in the current game build |
| --- | --- |
| Can a prop read the mouse or keyboard? | Not through `UnityEngine.Input`, which is world-only. Read `CVR.CVRInput`: on desktop the left mouse button is `InteractRight` and the right mouse button is `GripRight`. See [CVR Input](/wasm/api/cvr-input/). |
| Do `OnMouseDown` and the other `OnMouse*` events fire? | No, in no content type. See [Events](/wasm/events/#mouse-events). |
| Can a prop raycast? | Yes. Every `Physics` query is bound for props, including the `Ray` overloads and `QueryTriggerInteraction`. Only setting `Physics.gravity` is world-only. |
| Where does a prop aim from? | `Camera.main` (readable, not writable), or `LocalPlayer.PlayerObject.GetViewPoint()` as a fallback. |
| Who runs the input code? | Every client that runs the script: all of them for a world, and for a prop those whose Scripts content filter allows it. In a prop, gate input on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, which is only true for the spawner. In a world `GetOwnerContext()` is `Any` on every client, so let each client read its own player's input and send the other clients what they need. |
| Can a prop create objects or add components? | No Unity objects: `Instantiate`, `AddComponent` for Unity components, `new GameObject()`, `new Material(...)`, `new Mesh()` and the texture constructors do nothing in a prop. Build everything into the prop and toggle it. Small value objects such as `new MaterialPropertyBlock()` and `new Keyframe(...)` work, and so do `new PhysicMaterial()` and the eight-argument `new Texture2D(...)`. Adding one of your own script classes with `AddComponent<T>()` throws as well in the current game build (it only works in the CCK's test mode in the editor), so put the script on the object in Unity, disabled if needed, and switch it on with `enabled`. |
| What can an avatar script call? | Only members without an access check: the CVR getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, the `CharacterController` getters), `Networking`, `WasmUtils.GetOwnerContext` and `Debug.Log*`. Everything else throws, including `transform.position`, `SetActive`, `Time.deltaTime` and `Player.GetUsername()`. Put visible or networked logic in an attached prop. See [Avatar scripts](/wasm/permissions/#avatar-scripts) and [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/). |
| Can I catch `WasmAccessDeniedException`? | No. Every error from the game reaches your script as a `WasmScripting.WasmRemoteException` with the game's message. Catch `Exception` and read the message. See [When your script throws](/wasm/architecture/#when-your-script-throws). |
| Does `[WasmSerialized]` keep a value between sessions? | No. It only carries a value from the editor into the build. Nothing a script changes at run time is saved; a world can save data with `FileStorage`. See [Serialization](/wasm/serialization/). |
| Does `Rigidbody.velocity` work? | Yes, in worlds and props, under its Unity 2022 name. Write `velocity`, `drag` and `angularDrag`: the CCK module does not have the Unity 6 names `linearVelocity`, `linearDamping` and `angularDamping`, so they fail with `CS1061`. The game passes the old names on to the Unity 6 members, and `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` and about 60 more members work the same way. As with any setter, writing them needs the target inside your own content. See [Not Exposed](/wasm/api/not-exposed/#unity-2022-names). |
| Can a script drive a CVR Wheel Hub Controller? | Not directly: the CCK vehicle components have no WASM binding. Drive their inputs through an animator, read speed through a CVR Parameter Stream, or drive `WheelCollider` yourself. See [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Can a prop set an `AudioSource`'s `priority` or `spatialize`? | No. Both setters are world-only and do nothing in a prop, though reading them works. `SetSpatializerFloat` does nothing in any content type and returns `false`. Shape a prop's sound with `spatialBlend`, `spread`, `minDistance` and `maxDistance`. See [Not Exposed](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Can a world save files? | Yes, with `FileStorage` once the player allows `FileStorageApiAllowed`. In the current game build, creating a file also needs `FileStorageReadRawFiles`, and test mode in the editor runs newer storage code that hides the problem. See [File Storage](/wasm/file-storage/#differences-in-the-current-game-build). |
| Do late joiners get earlier network messages? | No. Ask the client in charge for the current state in `Start`. See [Networking](/wasm/networking/). |

## Reading these pages as plain text

Every page has a Markdown copy at its address plus `.md`, for example https://cvr.wiki/wasm/events.md or https://cvr.wiki/wasm/prop-scripting.md. Requesting the normal address with `Accept: text/markdown` returns the same copy. https://cvr.wiki/llms.txt lists every page, and https://cvr.wiki/wasm/llms-full.txt and https://cvr.wiki/wasm/api/llms-full.txt put whole sections in one file. These help when a tool only returns a summary of the rendered page or drops the code blocks.

## How this section is organized

### Start here

[Quickstart](/wasm/quickstart/) gets a "Hello, world!" script running in a few minutes. If you want an AI tool to help, read [AI-Assisted Authoring](/wasm/ai-assisted-authoring/) and use the [Prompt Builder](/wasm/prompt-builder/).

### Concepts

| Page | Covers |
| --- | --- |
| [API Conventions](/wasm/api-conventions/) | Get and Set methods, namespaces to import, lists that are copies, renamed members. |
| [How Scripts Run](/wasm/architecture/) | One module per content, object references, the time budget, exceptions. |
| [Script Lifecycle](/wasm/runtime-lifecycle/) | Load order, frame events, which clients run your code, removal and reloads. |
| [Authoring](/wasm/authoring/) | Rules for script classes, scripts working together, compile defines. |
| [Events](/wasm/events/) | Every event with signature, timing and the clients it fires on. |
| [What a Script Can Touch](/wasm/permissions/) | Your own content, the owner-only call, refused calls, avatar limits. |
| [World Permissions](/wasm/world-permissions/) | The prompt where players allow user ids, file storage and web requests. |
| [Serialization](/wasm/serialization/) | Which inspector values reach your fields, supported types, UnityEvent fields. |
| [Limits](/wasm/limits/) | Time budget, guards, quotas. |
| [Calling Scripts from Unity Events](/wasm/unity-events-rewiring/) | Buttons, toggles, sliders and CVR Interactables calling your methods. |

When something goes wrong, [Troubleshooting](/wasm/troubleshooting/), [Compiler Errors and Debugging](/wasm/errors-and-debugging/) and the [Validator](/wasm/validator/) are the places to look. Coming from VRChat, read [UdonSharp Mapping](/wasm/udonsharp-mapping/).

### Build

[Building](/wasm/build-pipeline/) explains what happens when you press Build & Test or Build & Upload, what the first build installs, how to read build errors, and the project descriptor settings.

### IO

[Networking](/wasm/networking/) explains `SendType`, batching, budgets and probes, and [File Storage](/wasm/file-storage/) explains the per-world files and their quotas.

### Performance

[Performance](/wasm/performance/) is about the cost of calls into the game, caching, batching and keeping allocations down.

### API reference

Start at the [API Overview](/wasm/api/).

| Page | Covers |
| --- | --- |
| [Bindings Surface](/wasm/api/bindings-surface/) | Every bound Unity type, with world-only types marked. |
| [CVR API](/wasm/api/cvr-bindings/) | Every CVR API call with the content types it works in and its access rule. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movement and physics of the local player. |
| [UnityEngine Surface](/wasm/api/unity-surface/) | Which Unity members are bound and which are world-only. |
| [Not Exposed](/wasm/api/not-exposed/) | What the sandbox does not offer, and what to use instead. |

### Examples

The [Examples index](/wasm/examples/) has context packs for [avatars](/wasm/examples/avatar/), [props](/wasm/examples/prop/) and [worlds](/wasm/examples/world/), plus [UdonSharp ports](/wasm/examples/ports/). Scripts written by other creators are collected under [Community Examples](/wasm/community-examples/).
