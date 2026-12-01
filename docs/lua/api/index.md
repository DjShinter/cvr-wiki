---
title: "Lua API Reference"
description: "Index of the ChilloutVR Lua API: globals, events, game APIs, storage, bindings and the permission model."
tags: [lua, api]
---

This is the reference for everything a ChilloutVR Lua script can call. If you are new to it, read [Globals](./globals) first for what every script gets without `require`, then [Events](./events) for the functions CVR calls on your script. When a call throws and you are not sure why, [Context & Permissions](./context-and-permissions) usually has the answer.

## Script basics

| Page | Covers |
| --- | --- |
| [Globals](./globals) | Pre-registered globals, modules and helper functions. |
| [Events](./events) | Unity and CVR event functions. |
| [Lua Behaviour](./lua-behaviour) | The `Script` global and calling into other scripts. |
| [Context & Permissions](./context-and-permissions) | The four-axis access check on every wrapped member. |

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
| [Bindings Catalog](./bindings) | How wrappers work, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` and the component helpers. |
| [UnityEngine Bindings](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` and `UnityEngine.UI`. |
| [CCK and RCC Bindings](./bindings-cck) | `CVR.CCK` and `RCC`. |
