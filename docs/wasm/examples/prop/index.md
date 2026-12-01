---
title: Prop Context Examples
description: "Scripting patterns that run on props: capabilities, limits, dos and don'ts."
tags: [wasm, examples, prop]
---

TL;DR: A prop script runs on every client that loads the prop. Writes inside the prop's own hierarchy pass the scope check; writes to the world, avatars or other props do not. The spawner's client runs with owner context `Self` and can destroy its own prop. State resets when the prop despawns.

## What prop scripts can do

A prop script can read and write its own hierarchy. It receives Unity lifecycle and physics events, plus game events such as `OnPlayerJoined`, `OnPropSpawned` and `OnPropDespawned`, and it receives `OnPlayerTriggerEnter(Player)` and the other player trigger and collision events on its own colliders.

It can identify the spawner with `Prop.GetCurrentProp().GetSpawner()`, or check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` to know whether this client is the spawner. From the spawner's client it can call `Prop.Destroy()` on its own prop.

It can use `LocalPlayer` and `LocalPlayer.CharacterController`. Both are bound on the shared prop and world binding set, so a prop such as a jump pad can launch the local player. It can send and receive network messages with `WasmScripting.Networking`, and it can read `CVR.CVRInput`. The values describe the input of the user at this client. The [Prop Scripting Guide](../../prop-scripting.md) lists every prop capability member by member and shows how to aim, read clicks and raycast.

## What prop scripts cannot do

A prop script cannot use `FileStorage`, `WorldPermissions`, `WorldSettings` or `World`. They are only bound for worlds; in a prop module the calls are empty stubs that do nothing. It also cannot use the world-only Unity types (`Graphics` apart from the twelve argument `DrawMeshInstanced` overload, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) or create objects: `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` and nearly every texture constructor are stubs in a prop.

It cannot call `Prop.Destroy()` from a viewer's client. The binding requires owner context `Self`, so only the spawner's VM (and world scripts) may call it.

It cannot mutate transforms outside the prop's root, and it cannot write input. `CVRInput.Set*` only takes effect in world VMs.

## Dos

Use the owner context for "am I the spawner". `WasmUtils.GetOwnerContext()` is `Self` on the spawner's client and `Other` everywhere else. Use `[WasmSerialized]` for per-prop state you want to carry from the inspector into the runtime.

Cache hierarchy lookups. `prop.GetRootTransform()` and `prop.GetRootObject()` are host calls; cache them in `Start`.

Make the spawner authoritative for networked state. Other clients apply incoming messages after checking the sender. Let late viewers ask for state: a viewer's copy of the prop can load long after the spawner's, so have it request the current state from the spawner in `Start`.

## Don'ts

Don't assume prop state survives a despawn. A respawned prop gets a fresh VM, and props have no storage API.

Don't expect `OnPropSpawned` to mean "I just spawned". It fires for every prop that spawns on this client. Use `Start` for your own prop coming alive.

Don't expect world-only calls to throw. They silently return defaults in a prop, which can hide a bug; check the [World Context](../world/index.md) list before porting world code.

Don't rely on `[DefaultExecutionOrder]` to order against Unity. It only orders WASM behaviours within the same VM.

## Included in this book

[Dice Roller](/wasm/examples/prop/dice-roller/): the spawner rolls, everyone sees the same result, and late viewers request the current face.

## Related

See [Permissions](/wasm/permissions/) for the access model, [Events](/wasm/events/#prop-events) for the prop event signatures, [Networking](/wasm/networking/) for owner-authoritative patterns, and [CVR Host Functions](/wasm/api/cvr-bindings/#prop) for the exact binding names.
