---
title: "Lua Scripting"
description: "ChilloutVR runs Lua scripts on avatars, props and worlds through a modified MoonSharp interpreter, attached with the CVRLuaClientBehaviour component."
tags: [lua, overview]
---

TL;DR: ChilloutVR runs [Lua](https://lua.org/about.html) through a modified [MoonSharp](https://moonsharp.org) interpreter. You attach a script to an avatar, prop or world with the `CVRLuaClientBehaviour` component, and it runs on every client that loads the content.

## What a script can do

A script gets Unity-style events (`Start`, `Update`, collisions and so on), CVR game events (players joining, avatars loading, instance connection changes), a set of global APIs (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), local persistence through `Storage`, and wrapped Unity and CCK types that you load with `require(...)`. Every wrapped member is gated by the four-axis permission model in [Context & Permissions](/lua/api/context-and-permissions/).

Scripts are client-side only. Each player runs their own copy, and the current game build has no Lua networking module.

The name is spelled *Lua*, the Portuguese word for moon. It is not an acronym.

## Start here

| Page | What it covers |
| --- | --- |
| [Getting Started](/lua/getting-started/) | Set up VSCode for a CCK project. |
| [Your First Script](/lua/hello-world/) | Write and upload a "Hello, world!" prop. |
| [API Reference](/lua/api/) | Globals, events, bindings and permissions. |
| [Security Guidance](/lua/security/) | What a client-side script can and cannot protect. |
| [AI-assisted Authoring](/lua/ai-assisted-authoring/) | Keep LLM-written scripts inside the real API. |

## Examples and recipes

[Examples](/lua/examples/) has complete scripts such as raycasts, persistence and runtime mesh generation. [Recipes](/lua/recipes/) has short snippets for common tasks. The [Changelog](/lua/changelog/) lists API changes between game versions.
