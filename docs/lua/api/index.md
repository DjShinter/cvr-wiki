---
title: "Lua API Reference"
description: "Index of the ChilloutVR Lua API: globals, events, game APIs, storage, bindings and the permission model."
tags: [lua, api]
---

TL;DR: Start with [Globals](./globals) for what every script gets without `require`, [Events](./events) for the functions CVR calls, and [Context & Permissions](./context-and-permissions) for why a call might throw.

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
