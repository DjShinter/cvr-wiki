---
title: Avatar Context Examples
description: "Scripting patterns that run on avatars: capabilities, limits, dos and don'ts."
tags: [wasm, examples, avatar]
---

TL;DR: An avatar script runs on every client that loads the avatar, not only the wearer's. Avatar modules use the same binding set as props, so `FileStorage`, `WorldPermissions`, `WorldSettings` and `World` are empty stubs there. On the current game build, avatar roots also get no script context, so every call that runs an access check throws; read the section below before you build on avatars.

## Current state on 4.0.2 Preview.3-Wasm.44

In the current game build, `CVRScriptContext` assigns contexts only for `CVRSpawnable` roots (prop) and `CVRWorld` roots (world). An avatar root (`CVRAvatar`) gets `None` for both the object and the owner context. As a result, every binding that runs an access check throws `WasmAccessDeniedException`, because `None` matches no required owner, not even `Any`. That is every Unity member except `Debug.Log*`, `Object.ToString` and `Object.GetHashCode` (so `transform.position`, `Time.time` and `GetComponent` all throw), and the checked CVR calls such as `Player.GetUsername`, `LocalPlayer.Respawn` and `Avatar.SetCollisionExcludeLayers`. Objects inside the avatar are not recognised as `Self` scope, so writes such as `GameObject.SetActive` on the avatar's own children are rejected. `WasmUtils.GetOwnerContext()` returns `None`, not `Self` or `Other`.

Calls that run no access check still work: `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, the other `Player`, `Avatar`, `AvatarPoint`, `Prop` and `Portal` getters, `LocalPlayer.PlayerObject`, the `LocalPlayer.CharacterController` getters and reading `CVRInput`. To tell the wearer apart, compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject`; both skip the access check.

`Networking` calls run, but the wearer's copy of the avatar gets a different network ID from every other copy, because the ID comes from the root object's name and the wearer's player object is `_PLAYERLOCAL` while everyone else sees it under the wearer's user ID. Messages the wearer sends never reach the other copies, and messages to the wearer's copy never arrive. See [Networking](/wasm/networking/#batching-and-flushing).

Each [Type Reference](/wasm/api/types/) page marks which members run in avatars. Test avatar scripts on the current client before you rely on them; the rest of this page and the examples describe the intended pattern for when avatar contexts are wired up, not what runs today.

## What avatar scripts are meant to do

This section describes the design. In the current game build the hierarchy calls below throw and `WasmUtils.GetOwnerContext()` returns `None` on every client. An avatar script reads and writes its own hierarchy: `transform`, child `GameObject`s and their components. It responds to Unity lifecycle events (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) and to trigger and collision events on its own colliders. It can listen to CVR game events such as `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` and `OnInputReady`.

It tells the wearer apart from everyone else with `WasmUtils.GetOwnerContext()`: `Self` on the wearer's client, `Other` on remote viewers. It sends and receives network messages with `WasmScripting.Networking`, which in the current game build does not connect the wearer's copy with the others.

It reads input with `CVR.CVRInput`. The values are always the local user's input, and writes through `CVRInput.Set*` only take effect in world VMs.

## What avatar scripts cannot do

Avatar scripts cannot use `FileStorage`, `WorldPermissions`, `WorldSettings` or `World`. They are not bound for avatars, so the calls silently do nothing. They also cannot use the world-only Unity types (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`).

They cannot mutate objects outside the avatar's own root (the scope check fails), and they never receive `OnWorldPermissionsChanged`, which only fires on world VMs.

## Dos

**Find the wearer without the owner context.** In the current game build `WasmUtils.GetOwnerContext()` is `None` in an avatar, so a `== Self` gate never passes. Compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject` once in `Start` and cache the result.

**Move visible or networked logic to a prop.** A prop attached to the avatar with `CVR Attachment` can call `SetActive` on its own children and sync between clients. For plain toggles, use the avatar's Advanced Settings, which need no script.

**Gate expensive or authoritative code on the owner check.** Cosmetic code runs on every client; logic that should happen once belongs to the wearer.

**Treat `CVRInput` as the local user's input.** On a remote viewer's client it describes that viewer, not the wearer, so only the wearer should act on it.

**Wire UI through persistent UnityEvents** to `public`, `[ExternallyVisible]` methods. **Use `[WasmSerialized]`** on private fields that hold inspector-set state (toggle status, accessory index).

## Don'ts

**Don't try to change world state** from an avatar script. Scope checks fail.

**Don't assume your script only runs on the wearer.** Gate authoritative code on the wearer check above.

**Don't expect persistence.** There is no avatar storage API; state lives only as long as the avatar is loaded.

**Don't hold references to other content's transforms** and expect to write them. Even reads depend on each binding's scope mask.

**Don't use `OnApplicationQuit`, `OnGUI` or `OnApplicationFocus`.** They are not dispatched (see [Events](/wasm/events/)).

## Included in this book

[Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) toggles accessories in the current game build, with an Advanced Settings toggle that needs no script, or with a scripted prop attached to the avatar that keeps every viewer in sync.

## Related

See [Permissions](/wasm/permissions/) for the access model, [Events](/wasm/events/) for what you can hook from an avatar, [Networking](/wasm/networking/) for reaching other clients and [CVR Input](/wasm/api/cvr-input/) for input read and write rules.
