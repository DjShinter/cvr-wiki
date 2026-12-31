---
title: "Lua API Reference"
description: "Index of the ChilloutVR Lua API: globals, events, game APIs, storage, bindings and the permission model."
tags: [lua, api]
---

This is the reference for everything a ChilloutVR Lua script can call. If you are new to it, read [Globals](./globals) first for what every script gets without `require`, then [Events](./events) for the functions the game calls on your script. When a call raises an error and your script stops, [Context & Permissions](./context-and-permissions) usually has the answer.

## Script basics

| Page | Covers |
| --- | --- |
| [Globals](./globals) | The globals every script starts with, Bound Objects, the modules and the standard library. |
| [Events](./events) | Unity and game event functions, startup order, time limits and errors. |
| [Lua Behaviour](./lua-behaviour) | The `Script` global and calling into other scripts. |
| [Context & Permissions](./context-and-permissions) | Which players run your script, what it may change, owner-only calls and access errors. |

## Game APIs

| Page | Covers |
| --- | --- |
| [PlayerAPI](./player-api) | Players, core parameters, movement and IK control. |
| [AvatarAPI](./avatar-api) | Avatars, bones, animator parameters and pictures. |
| [InstancesAPI](./instances-api) | The current instance. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | The current world. |
| [DebugAPI](./debug-api) | Runtime gizmos. |
| [Storage](./storage) | Local persistence. |

## Bindings

| Page | Covers |
| --- | --- |
| [Bindings Catalog](./bindings) | How Unity types behave in Lua, the game API objects, component lookups, and the `System`, `CVR` and `TextMeshPro` modules. |
| [UnityEngine Bindings](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` and `UnityEngine.UI`. |
| [CCK and RCC Bindings](./bindings-cck) | `CVR.CCK` and `RCC`. |
