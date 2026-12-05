---
title: "Lua Scripting"
description: "ChilloutVR runs Lua scripts on avatars, props and worlds through a modified MoonSharp interpreter, attached with the CVRLuaClientBehaviour component."
tags: [lua, overview]
---

ChilloutVR runs [Lua](https://lua.org/about.html) through a modified [MoonSharp](https://moonsharp.org) interpreter. You attach a script to an avatar, prop or world with the `CVRLuaClientBehaviour` component, and every client that loads the content runs it.

Scripts only run for players on the opt-in Steam branches public-scripting, which follows the stable release, and public-nightly. The default public branch does not run Lua or WASM scripts.

## What a script can do

A script receives Unity-style events (`Start`, `Update`, collisions and so on) and CVR game events such as players joining, avatars loading and instance connection changes. It also gets a set of global APIs (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), local persistence through `Storage`, and wrapped Unity and CCK types that you load with `require(...)`. Every wrapped member is gated by the four-axis permission model described in [Context & Permissions](/lua/api/context-and-permissions/).

Scripts only run on the client. Each player runs their own copy, and the current game build has no Lua networking module.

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

[Examples](/lua/examples/) are complete scripts, from raycasts and persistence to runtime mesh generation, while [Recipes](/lua/recipes/) are short snippets for common tasks. API changes between game versions are listed in the [Changelog](/lua/changelog/).
