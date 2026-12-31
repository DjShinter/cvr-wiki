---
title: Prop Context Examples
description: "What a WASM script on a prop can and cannot do, and the patterns that work well there."
tags: [wasm, examples, prop]
---

A prop script runs on every client that has the prop loaded and lets its scripts run (by default the spawner and their friends), not only on the spawner's. It can change objects inside its own prop but nothing outside it, it can tell whether it runs on the spawner's client, and all its state is gone when the prop is deleted.

## What prop scripts can do

A prop script can read and write objects under its own prop root. It receives the Unity lifecycle and physics events, game events such as `OnPlayerJoined`, `OnPropSpawned` and `OnPropDespawned`, and `OnPlayerTriggerEnter(Player)` with the other player trigger and collision events on its own colliders.

To find the spawner, call `Prop.GetCurrentProp().GetSpawner()`. To know whether this copy runs on the spawner's client, check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`: it is `Self` on the spawner's client and `Other` everywhere else. The spawner's copy can delete its own prop with `Prop.Destroy()`.

`LocalPlayer` and `LocalPlayer.CharacterController` are available to props too, so a prop such as a jump pad can launch the local player. A prop can send and receive network messages with `Networking`, and every copy of the same spawned prop receives what the others send. It can read `CVR.CVRInput`, whose values always describe the input of the player at this client. The [Prop Scripting Guide](../../prop-scripting.md) goes through each capability and shows how to aim, read clicks and raycast.

## What prop scripts cannot do

`FileStorage`, `WorldPermissions`, `WorldSettings` and `World` are world-only. In a prop the calls compile but do nothing and return default values, with no error. Creating objects is world-only too: `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` and most `Texture2D` constructors do nothing in a prop, and a call that should hand back an object returns one that is not `null` but is not the object you asked for. Build everything the prop needs into it in Unity and switch parts on and off with `SetActive`. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` and the `Graphics` calls are world-only as well, so read the player's controls with `CVRInput` instead of `Input`. The exceptions that do run in props are `new PhysicMaterial(...)`, the eight-argument `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` and the twelve-argument `Graphics.DrawMeshInstanced` that ends with a `LightProbeProxyVolume`; each [Type Reference](/wasm/api/types/) page marks which members run in props.

`Prop.Destroy()` only works on the spawner's client. On any other client it throws an exception whose message says it requires the `Self` owner context. A prop script also cannot change objects outside its own prop (the world, avatars or other props), and `CVRInput.Set*` has no effect in a prop, since only world scripts can change the player's input.

## Patterns that work

Read `WasmUtils.GetOwnerContext()` once in `Start` to know whether you are the spawner. Put `[SerializeField]` on private fields you want to set in the inspector. With `[WasmSerialized]` alone the field keeps the value from your code, because Unity does not show or save it. Cache `prop.GetRootTransform()` and `prop.GetRootObject()` in `Start` instead of asking every frame.

For state everyone should see, make the spawner the authority and have other copies apply incoming messages only after checking the sender. A viewer's copy of the prop can load long after the spawner's, so have it ask the spawner for the current state from its own `Start`.

## Common mistakes

Prop state does not survive deleting the prop. A prop spawned again starts from scratch, and props have no storage API.

`OnPropSpawned` does not mean "I just spawned". It runs for every prop that spawns while your script is running, so use `Start` for your own prop coming alive.

World-only calls don't throw in a prop. They quietly return defaults, which can hide a bug, so check the [World Context](../world/index.md) list before you port world code. And `[DefaultExecutionOrder]` builds but has no effect in the current CCK, so call one script from another when order matters.

## Test it

Build & Test does not spawn props in the current game build: ChilloutVR shows "Loading local test prop" and nothing appears. Upload the prop and spawn it instead; on your own client that is enough for logic that only the spawner sees. Anything synced needs a second client: join the same instance from another client, spawn the prop on one and check what the other sees, including after the other client rejoins. Use an account that is your friend, or set that client's Scripts filter for props to Show, or the second client won't run the prop's script at all.

## Examples in this section

In the [Dice Roller](/wasm/examples/prop/dice-roller/) the spawner rolls, everyone sees the same result, and late viewers ask for the current face.

## Related

[Permissions](/wasm/permissions/) covers the access model, [Events](/wasm/events/#prop-events) the prop event signatures, [Networking](/wasm/networking/) spawner-authoritative patterns, and [CVR API](/wasm/api/cvr-bindings/#prop) the `Prop` members.
