---
title: "Globals"
description: "Every global a ChilloutVR Lua script starts with: require, helper functions, context flags, the script's own objects, Bound Objects, the game APIs and the standard library."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
---

Every script starts with the same set of globals: `require`, the helpers `cast`, `typeof` and `IsValid`, flags that tell you where the script runs, the script's own `gameObject`, `transform`, `BoundObjects` and `Script`, local persistence in `Storage`, and six game API objects. Don't reuse their names for your own variables. Everything else comes from `require(...)`.

## Modules

`require(moduleName)` loads a module and returns it. Calling it again returns the same module.

| Module name | Contents | Reference |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindings Catalog](./bindings#system) |
| `UnityEngine` | Core Unity types, math structs, physics, rendering, audio, particles | [UnityEngine Bindings](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` and related | [UnityEngine Bindings](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI components | [UnityEngine Bindings](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Bindings Catalog](./bindings#cvr) |
| `CVR.CCK` | CCK components and their enums | [CCK and RCC Bindings](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindings Catalog](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK and RCC Bindings](./bindings-cck#rcc-realistic-car-controller) |

Any other name returns `nil`, and that includes `CVR.Network` and every standard Lua library that isn't loaded. When a `BoundObjects` entry needs a module (a bound `AudioSource`, for example), the game loads that module for you, but you still need `require` to reach the module's static members, enums and constructors.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Helper functions

| Function | Description |
| --- | --- |
| `IsValid(object) : bool` | `false` for `nil`, destroyed Unity objects, and API objects that are no longer valid (for example a [Player](./player-api#player) who left). Use it before you touch something you stored earlier. |
| `typeof(object) : string` | Full type name of the value, for example `"UnityEngine.Transform"`. `nil` for destroyed Unity objects and invalid API objects. |
| `cast(object, typeName) : value` | The same object as another type, for example `cast(component, "UnityEngine.Collider")`. `typeName` is the full type name. |
| `print(...)` | Writes `print: <text>` to the script's log (see below). Line breaks and other control characters are removed, so each `print` is one line. |
| `error(message)`, `assert(value, message)` | Raise a Lua error. Scripts can't catch errors, so inside an event this stops the script; see [Events](./events#when-something-goes-wrong). |

Your `print` output, warnings from the game and your script's errors go to two places: the game's `Player.log`, where each line starts with `[Lua]`, the path of the object the script sits on and the object's name, and the Lua console in the game's main menu, which lists every running script by the name of its script asset. [Game Logs](/logs/) explains where to find `Player.log`.

## Context flags

| Global | Description |
| --- | --- |
| `RunningOnClient` | `true` when the script runs on a client. Always `true` today. |
| `RunningOnServer` | `true` when the script runs on a server. Always `false` today. |
| `RunningInAvatar` | The script is on an avatar. |
| `RunningInProp` | The script is on a prop. |
| `RunningInWorld` | The script is in a world. |
| `IsWornByMe` | On avatars, `true` for the wearer and `false` for everyone else. `nil` outside avatars. |
| `IsSpawnedByMe` | On props, `true` for the spawner and `false` for everyone else. `nil` outside props. |

With the component's run toggle on (the default), only the wearer or spawner runs an avatar or prop script, so `IsWornByMe` and `IsSpawnedByMe` are always `true` there. They start to matter when you turn the toggle off; [Context & Permissions](./context-and-permissions#which-players-run-your-script) explains the toggle.

## The script's own objects

| Global | Description |
| --- | --- |
| `gameObject` | The GameObject the `CVR Lua ClientBehaviour` is on. It is part of your content, so you can change it. |
| `transform` | That GameObject's transform. |
| `name` | The GameObject's name. |
| `Hash` | SHA-512 hash of the script text, Base64 encoded. |
| `BoundObjects` | Read-only table of the Bound Objects set on the component, keyed by the names you gave them. See below. |
| [`Script`](./lua-behaviour) | The running `CVRLuaClientBehaviour`. For example `Script.Destroy("done")`. |
| [`Storage`](./storage) | Local persistence for this content. |

### Bound Objects

Bound Objects are how your script reaches other objects in your content. On the component, press Add Bound Object, type a name in the left column and drag the object into the right column; the C button next to a GameObject lets you pick one of its components instead of the GameObject itself. In the script the entry is `BoundObjects.<name>`.

An entry can be a GameObject, a component or another Unity object such as a material, texture or audio clip. A bound component comes through as that component type, so bind the `MeshRenderer` itself when you want to call renderer members. If two entries share a name, the last one wins.

Some entries come through as `nil`, and the script log says which case applied:

| Case | What the log says |
| --- | --- |
| The name is empty or only spaces. | The entry is ignored with a warning. |
| The reference is empty. | `Found a null reference assigned to BoundObjects.<name>` |
| The GameObject or component is outside your avatar or prop. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| It is a prefab and the script is not on a world. | Only world scripts can bind prefabs; the game log notes the skipped prefab. |
| Lua has no support for the object's type. | `There are currently no bindings for <type>.` |

Check an entry before you use it, for example `if not BoundObjects.Door then return end`, so a missing binding doesn't stop the script with an error.

## Game APIs

| Global | Description | Example |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Players in the instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | The local avatar and the script's own avatar. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | The current instance. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props in the instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | The current world. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Runtime gizmos. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standard library

Scripts run in MoonSharp, a Lua 5.2 interpreter, with part of the standard library:

| Available | Functions |
| --- | --- |
| Basic functions | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatables | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Libraries | `string`, `table`, `math`, `coroutine`, `bit32` |
| Time | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Constants | `_G`, `_VERSION` |

Not available are `pcall` and `xpcall`, the load functions (`load`, `loadstring`, `loadfile`, `dofile`), `io`, the rest of `os`, `debug` and `json`. The standard `require` is replaced by the module loader described above. Without `pcall` you can't catch an error, so check values with `IsValid` or `nil` tests before you use them.
