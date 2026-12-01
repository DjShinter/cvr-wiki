---
title: "Globals"
description: "Every global the game registers for a ChilloutVR Lua script: require, helper functions, context flags, the script's own objects and the game APIs."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
---

Every script starts with the same set of read-only globals, set up by `LuaScriptFactory.ForLuaBehaviour`. You get `require`, `cast`, `typeof` and `IsValid`, the `Running*` context flags, `IsWornByMe` / `IsSpawnedByMe`, the script's own `gameObject` / `transform` / `BoundObjects` / `Script`, `Storage`, and six API objects. Anything beyond that comes from `require(...)`.

## Modules

`require(moduleName)` returns a module object and registers its wrapped types with the interpreter. Calling it a second time returns the same object.

| Module name | Contents | Reference |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindings Catalog](./bindings#system) |
| `UnityEngine` | Core Unity types, math structs, physics, rendering, audio, particles | [UnityEngine Bindings](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` and related | [UnityEngine Bindings](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI components | [UnityEngine Bindings](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindings Catalog](./bindings#cvr) |
| `CVR.CCK` | CCK components and their enums | [CCK and RCC Bindings](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindings Catalog](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK and RCC Bindings](./bindings-cck#rcc-realistic-car-controller) |

Any other name returns `nil`, and that includes `CVR.Network`. When a `BoundObjects` entry needs a module (a bound `AudioSource`, for example), the game loads that module for you, but you still need `require` to reach the module's static members and constructors.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Helper functions

| Function | Description |
| --- | --- |
| `IsValid(object) : bool` | `false` for `nil`, destroyed Unity objects, and API objects that are no longer valid (for example a [Player](./player-api#player) who left). Uses Unity's null check for Unity objects. |
| `typeof(object) : string` | Full .NET type name of the wrapped value, for example `"UnityEngine.Transform"`. Returns `nil` for destroyed Unity objects and invalid API objects. |
| `cast(wrapper, typeName) : value` | Re-wraps a value as another type, for example `cast(component, "UnityEngine.Collider")`. `typeName` is the full type name. |
| `print(...)` | Writes `print: <text>` to the game log and the script console. |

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

## The script's own objects

| Global | Description |
| --- | --- |
| `gameObject` | The GameObject the `CVRLuaClientBehaviour` is on (scope `SELF`). |
| `transform` | That GameObject's transform. |
| `name` | The behaviour's name. |
| `Hash` | SHA-512 hash of the script text, Base64 encoded. |
| `BoundObjects` | Read-only table of the Bound Objects set on the component in the editor, keyed by the names you gave them. See below. |
| [`Script`](./lua-behaviour) | The running `CVRLuaClientBehaviour`. For example `Script.Destroy("done")`. |
| [`Storage`](./storage) | Local persistence for this content. |

### Bound Objects

An entry can be a GameObject, a component or another Unity object such as a material or texture. Entries with empty names are skipped with a warning. An entry comes through as `nil` in four cases: the reference is empty, it points outside the script's own content (for example something outside your avatar or prop), it is a prefab and the script is not in a world (only world scripts can bind prefabs), or there are no Lua bindings for its type. When that happens, the script log tells you which case applied.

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

Scripts get these MoonSharp core modules: basic functions, global constants, table iterators, metatables, `string`, `table`, `math`, `coroutine`, `bit32` and the `os` time functions. The load functions (`load`, `loadstring`, `dofile`), the error-handling functions (`pcall`, `xpcall`, `error`), `io`, the rest of `os`, `debug` and `json` are not loaded. In place of the standard `require` you get the CVR module loader described above.
