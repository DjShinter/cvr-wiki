---
title: "Lua Scripting"
description: "ChilloutVR runs Lua scripts on avatars, props and worlds through a modified MoonSharp interpreter, attached with the CVR Lua ClientBehaviour component."
tags: [lua, overview]
---

ChilloutVR runs [Lua](https://lua.org/about.html) scripts through a modified [MoonSharp](https://www.moonsharp.org/) interpreter. You write a `.lua` file, attach it to an avatar, prop or world with the `CVR Lua ClientBehaviour` component, and upload the content with the CCK. Use Lua for small behaviours that react to players and events, such as a door that opens for its owner, a prop that follows the player, or a world that remembers a setting.

## Where scripts run

Scripts only run for players on the opt-in Steam branches public-scripting, which follows the stable release, and public-nightly. The default public branch removes Lua components from all content, so make sure your content still works without its script.

Every player runs their own copy of a script on their own computer, and the current game build has no Lua networking, so copies on different computers can't talk to each other. Which players run it depends on the content:

| Content | Who runs the script |
| --- | --- |
| Avatar | By default only the wearer. Turn off "Run only for Avatar's Wearer" on the component to run it on every client that loads the avatar. |
| Prop | By default only the spawner. Turn off "Run only for Prop's Spawner" to run it on every client that loads the prop. |
| World | Every player in the world. |

Players can also block avatar and prop scripts with the Scripts filter in their content filter settings. By default it runs scripts only on content worn or spawned by friends, and your own content counts as a friend's. World scripts can't be blocked this way. [Context & Permissions](/lua/api/context-and-permissions/) has the details.

## What a script can do

A script defines functions that the game calls: Unity events such as `Start`, `Update` and collisions, and game events such as a player joining, an avatar loading or the instance connection changing. Inside them it uses the global game APIs (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), local persistence through `Storage`, and Unity and CCK types that you load with `require(...)`.

A script can read almost anything in the scene. It can set properties only on objects inside its own content, and most methods that change things have the same limit, but a few also work on other content, such as `AudioSource.Play`, `Rigidbody.AddForce`, material changes through `renderer.material` and calls into another script. Some calls only work for the content's owner or on one content type. A call that isn't allowed raises an error that stops the script, and players never see a message about it; you find it in the game log or the Lua console in the main menu.

Scripts can't catch errors, because `pcall` and `xpcall` are not available, so check values (for example with `IsValid`) before you use them. A stopped script stays stopped until the content loads again. The interpreter follows Lua 5.2, so use the `bit32` library instead of the Lua 5.3 bitwise operators; [Globals](/lua/api/globals#standard-library) lists the standard library you get.

The name is spelled *Lua*, the Portuguese word for moon. It is not an acronym.

## Start here

| Page | What it covers |
| --- | --- |
| [Getting Started](/lua/getting-started/) | Set up VSCode for a CCK project. |
| [Your First Script](/lua/hello-world/) | Write, upload and test a "Hello, world!" prop. |
| [API Reference](/lua/api/) | Globals, events, game APIs, bindings and permissions. |
| [Security Guidance](/lua/security/) | What a client-side script can and cannot protect. |
| [AI-assisted Authoring](/lua/ai-assisted-authoring/) | Keep LLM-written scripts inside the real API. |

## Examples and recipes

[Examples](/lua/examples/) are complete scripts with their setup, from raycasts and persistence to runtime mesh generation, while [Recipes](/lua/recipes/) are short snippets for common tasks. API changes between game versions are listed in the [Changelog](/lua/changelog/).
