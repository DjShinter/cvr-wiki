---
title: Prop Context Examples
description: "What a WASM script on a prop can and cannot do, and the patterns that work well there."
tags: [wasm, examples, prop]
---

A prop script runs on every client that loads the prop. Writes inside the prop's own hierarchy pass the scope check, and writes to the world, avatars or other props do not. The spawner's client runs with owner context `Self` and is the one that can destroy the prop, and all script state resets when the prop despawns.

## What prop scripts can do

A prop script can read and write its own hierarchy. It receives Unity lifecycle and physics events, game events such as `OnPlayerJoined`, `OnPropSpawned` and `OnPropDespawned`, and `OnPlayerTriggerEnter(Player)` along with the other player trigger and collision events on its own colliders.

To find the spawner, call `Prop.GetCurrentProp().GetSpawner()`, or check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` to know whether this client is the spawner. From the spawner's client the script can call `Prop.Destroy()` on its own prop.

`LocalPlayer` and `LocalPlayer.CharacterController` are bound on the shared prop and world binding set, so a prop such as a jump pad can launch the local player. A prop can also send and receive network messages with `WasmScripting.Networking` and read `CVR.CVRInput`, whose values describe the input of the user at this client. The [Prop Scripting Guide](../../prop-scripting.md) lists every prop capability member by member and shows how to aim, read clicks and raycast.

## What prop scripts cannot do

`FileStorage`, `WorldPermissions`, `WorldSettings` and `World` are only bound for worlds, so in a prop module the calls are empty stubs that do nothing. The world-only Unity types are out as well (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), apart from one `Graphics.DrawMeshInstanced` overload (the twelve argument one ending in `LightProbeProxyVolume`) and `RenderParams.lightProbeProxyVolume`. Creating objects is out too: `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` and the texture constructors are stubs in a prop. The exceptions are `new PhysicMaterial(...)` and the eight argument `Texture2D` constructor, which props can call.

A viewer's client cannot call `Prop.Destroy()`, because the binding requires owner context `Self`; only the spawner's VM (and world scripts) may call it. A prop script also cannot change transforms outside the prop's root, and it cannot write input, since `CVRInput.Set*` only takes effect in world VMs.

## Patterns that work

`WasmUtils.GetOwnerContext()` answers "am I the spawner": it is `Self` on the spawner's client and `Other` everywhere else. Put `[WasmSerialized]` on per-prop state you want to carry from the inspector into the runtime. `prop.GetRootTransform()` and `prop.GetRootObject()` are host calls, so cache them in `Start`.

For networked state, make the spawner authoritative and have other clients apply incoming messages only after checking the sender. A viewer's copy of the prop can load long after the spawner's, so have it ask the spawner for the current state in `Start`.

## Common mistakes

Prop state does not survive a despawn. A respawned prop gets a fresh VM, and props have no storage API.

`OnPropSpawned` does not mean "I just spawned". It fires for every prop that spawns on this client, so use `Start` for your own prop coming alive.

World-only calls don't throw in a prop. They silently return defaults, which can hide a bug, so check the [World Context](../world/index.md) list before you port world code. And `[DefaultExecutionOrder]` won't order you against Unity, because it only orders WASM behaviours within the same VM.

## Included in this book

In the [Dice Roller](/wasm/examples/prop/dice-roller/) the spawner rolls, everyone sees the same result, and late viewers request the current face.

## Related

[Permissions](/wasm/permissions/) covers the access model, [Events](/wasm/events/#prop-events) the prop event signatures, [Networking](/wasm/networking/) owner-authoritative patterns, and [CVR Host Functions](/wasm/api/cvr-bindings/#prop) the exact binding names.
