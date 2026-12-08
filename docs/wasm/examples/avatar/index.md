---
title: Avatar Context Examples
description: "What a WASM script on an avatar can and cannot do in the current game build, and the patterns to use instead."
tags: [wasm, examples, avatar]
---

An avatar script runs on every client that loads the avatar, not only on the wearer's. Avatar modules use the same binding set as props, so `FileStorage`, `WorldPermissions`, `WorldSettings` and `World` are empty stubs there. More importantly, in the current game build avatar roots get no script context at all, so every call that runs an access check throws. Read the next section before you build anything on an avatar.

## Current state on 4.0.3-Preview.2-WASM

In the current game build (public-scripting 2026-12-08, build 27217775, the 2026.4.0 stable release with scripting), `CVRScriptContext` assigns contexts only for `CVRSpawnable` roots (prop) and `CVRWorld` roots (world). An avatar root (`CVRAvatar`) gets `None` for both the object and the owner context. Every binding that runs an access check therefore throws `WasmAccessDeniedException`, because `None` matches no required owner, not even `Any`.

That covers every Unity member except `Debug.Log*`, `Object.ToString` and `Object.GetHashCode` (so `transform.position`, `Time.time` and `GetComponent` all throw), plus the checked CVR calls such as `Player.GetUsername`, `LocalPlayer.Respawn` and `Avatar.SetCollisionExcludeLayers`. Objects inside the avatar are not recognised as `Self` scope, so writes such as `GameObject.SetActive` on the avatar's own children are rejected, and `WasmUtils.GetOwnerContext()` returns `None` rather than `Self` or `Other`.

Calls that run no access check still work. These are `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, the other `Player`, `Avatar`, `AvatarPoint`, `Prop` and `Portal` getters, `LocalPlayer.PlayerObject`, the `LocalPlayer.CharacterController` getters and reading `CVRInput`. Since both skip the access check, you can tell the wearer apart by comparing `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject`.

`Networking` calls run, but they don't get you far. The network ID comes from the root object's name, and the wearer's player object is `_PLAYERLOCAL` while everyone else sees it under the wearer's user ID, so the wearer's copy of the avatar ends up with a different ID from every other copy. Messages the wearer sends never reach the other copies, and messages to the wearer's copy never arrive. [Networking](/wasm/networking/#batching-and-flushing) explains how the ID is used.

Each [Type Reference](/wasm/api/types/) page marks which members run in avatars. Test avatar scripts on the current client before you rely on them. The rest of this page and the examples describe the intended pattern for when avatar contexts are wired up, not what runs today.

## What avatar scripts are meant to do

This is the design, not current behaviour: in the current game build the hierarchy calls below throw and `WasmUtils.GetOwnerContext()` returns `None` on every client.

An avatar script reads and writes its own hierarchy, meaning `transform`, child `GameObject`s and their components. It responds to Unity lifecycle events (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) and to trigger and collision events on its own colliders, and it can listen to CVR game events such as `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (which fires on a change of instance owner, though `Networking.GetInstanceOwner()` returns no real player in the current game build) and `OnInputReady`.

It tells the wearer apart from everyone else with `WasmUtils.GetOwnerContext()`, which is meant to return `Self` on the wearer's client and `Other` on remote viewers. It sends and receives network messages with `WasmScripting.Networking`, which in the current game build does not connect the wearer's copy with the others. It reads input with `CVR.CVRInput`; the values are always the local user's input, and writes through `CVRInput.Set*` only take effect in world VMs.

## What avatar scripts cannot do

`FileStorage`, `WorldPermissions`, `WorldSettings` and `World` are not bound for avatars, so calls to them silently do nothing. The world-only Unity types (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) are unavailable too. The one `Graphics.DrawMeshInstanced` overload and `RenderParams.lightProbeProxyVolume` that the prop linker does carry run an access check, so they throw in an avatar like the Unity 2022 names (`Rigidbody.velocity`, `PhysicMaterial` and the rest) that now work in props.

An avatar script also cannot change objects outside the avatar's own root, because the scope check fails, and it never receives `OnWorldPermissionsChanged`, which only fires on world VMs.

## Working with these limits

In the current game build `WasmUtils.GetOwnerContext()` is `None` in an avatar, so a `== Self` gate never passes. To find the wearer, compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject` once in `Start` and cache the result.

Anything visible or networked is better off in a prop. A prop attached to the avatar with `CVR Attachment` can call `SetActive` on its own children and sync between clients. For plain toggles you don't need a script at all: the avatar's Advanced Settings handle them.

Remember that cosmetic code runs on every client, while logic that should happen once belongs to the wearer, so gate expensive or authoritative code on the wearer check above. The same goes for input. `CVRInput` on a remote viewer's client describes that viewer, not the wearer, so only the wearer should act on it.

Wire UI through persistent UnityEvents to `public`, `[ExternallyVisible]` methods, and put `[WasmSerialized]` on private fields that hold inspector-set state such as a toggle status or accessory index.

## Common mistakes

Changing world state from an avatar script does not work, since the scope checks fail. Holding references to other content's transforms and expecting to write them fails for the same reason, and even reads depend on each binding's scope mask.

There is no avatar storage API, so don't expect anything to persist: state lives only as long as the avatar is loaded. `OnApplicationQuit`, `OnGUI` and `OnApplicationFocus` are not dispatched either ([Events](/wasm/events/) lists what you can hook from an avatar).

## Included in this book

[Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) shows how to toggle accessories in the current game build, either with an Advanced Settings toggle that needs no script or with a scripted prop attached to the avatar that keeps every viewer in sync.

## Related

[Permissions](/wasm/permissions/) covers the access model, [Networking](/wasm/networking/) reaching other clients, and [CVR Input](/wasm/api/cvr-input/) the input read and write rules.
