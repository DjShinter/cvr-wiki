---
title: "Mga Global"
description: "Lahat ng global na nirerehistro ng ChilloutVR para sa Lua script, kasama ang require, mga helper function, context flag, sariling mga object ng script at mga API ng laro."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Pare-pareho ang mga read-only na global na inihahanda ng `LuaScriptFactory.ForLuaBehaviour` para sa bawat script. Kasama rito ang `require`, `cast`, `typeof` at `IsValid`, ang mga context flag na `Running*`, ang `IsWornByMe` at `IsSpawnedByMe`, ang sariling `gameObject`, `transform`, `BoundObjects` at `Script` ng script, ang `Storage` at anim na API object. Gamitin ang `require(...)` para makuha ang iba pang kailangan mo.

## Mga module

Ibinabalik ng `require(moduleName)` ang module object at nirerehistro nito sa interpreter ang mga type na may wrapper. Parehong object ang ibabalik sa ikalawang tawag.

| Pangalan ng module | Nilalaman | Reperensiya |
| --- | --- | --- |
| `System` | `System.ValueType` | [Katalogo ng mga Binding](./bindings#system) |
| `UnityEngine` | Mga pangunahing type ng Unity, math struct, physics, rendering, audio at mga particle | [Mga Binding ng UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` at mga kaugnay na type | [Mga Binding ng UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Mga uGUI component | [Mga Binding ng UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Katalogo ng mga Binding](./bindings#cvr) |
| `CVR.CCK` | Mga CCK component at mga enum ng mga ito | [Mga Binding ng CCK at RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Katalogo ng mga Binding](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Mga Binding ng CCK at RCC](./bindings-cck#rcc-realistic-car-controller) |

Magbabalik ng `nil` ang anumang ibang pangalan, kasama ang `CVR.Network`. Kapag kailangan ng isang entry sa `BoundObjects` ng module (halimbawa, may naka-bind na `AudioSource`), ilo-load iyon ng laro para sa iyo. Kailangan mo pa ring gamitin ang `require` para ma-access ang mga static na miyembro at constructor ng module.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Helper functions

| Function | Paglalarawan |
| --- | --- |
| `IsValid(object) : bool` | `false` para sa `nil`, mga na-destroy na Unity object at mga API object na hindi na valid (halimbawa, isang [Player](./player-api#player) na umalis na). Ginagamit nito ang null check ng Unity para sa mga Unity object. |
| `typeof(object) : string` | Buong pangalan ng .NET type ng value na may wrapper, halimbawa `"UnityEngine.Transform"`. Nagbabalik ng `nil` para sa mga na-destroy na Unity object at mga API object na hindi valid. |
| `cast(wrapper, typeName) : value` | Nilalagyan ulit ng wrapper ang value bilang ibang type, halimbawa `cast(component, "UnityEngine.Collider")`. Ang `typeName` ay ang buong pangalan ng type. |
| `print(...)` | Isinusulat ang `print: <text>` sa log ng laro at sa console ng script. |

## Mga context flag

| Global | Paglalarawan |
| --- | --- |
| `RunningOnClient` | `true` kapag sa client tumatakbo ang script. Laging `true` sa kasalukuyang build. |
| `RunningOnServer` | `true` kapag sa server tumatakbo ang script. Laging `false` sa kasalukuyang build. |
| `RunningInAvatar` | Nasa avatar ang script. |
| `RunningInProp` | Nasa prop ang script. |
| `RunningInWorld` | Nasa world ang script. |
| `IsWornByMe` | Sa avatar, `true` para sa nagsusuot at `false` para sa lahat ng iba pa. `nil` kapag wala sa avatar. |
| `IsSpawnedByMe` | Sa prop, `true` para sa nag-spawn at `false` para sa lahat ng iba pa. `nil` kapag wala sa prop. |

## Sariling mga object ng script

| Global | Paglalarawan |
| --- | --- |
| `gameObject` | Ang GameObject na kinalalagyan ng `CVRLuaClientBehaviour` (saklaw na `SELF`). |
| `transform` | Ang transform ng GameObject na iyon. |
| `name` | Pangalan ng behaviour. |
| `Hash` | SHA-512 hash ng text ng script, naka-encode sa Base64. |
| `BoundObjects` | Read-only na table ng Bound Objects na inilagay mo sa component sa editor. Mga key nito ang mga pangalang ibinigay mo. Tingnan ang seksiyon sa ibaba. |
| [`Script`](./lua-behaviour) | Ang tumatakbong `CVRLuaClientBehaviour`. Halimbawa, `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal na pagpapanatili ng data ng content na ito sa pagitan ng mga session. |

### Bound Objects

Ang isang entry ay puwedeng GameObject, component o ibang Unity object gaya ng material o texture. Nilalaktawan ang mga entry na walang pangalan at naglalabas ng warning. Magiging `nil` ang entry sa apat na sitwasyon. Puwedeng walang laman ang reference, nasa labas ng sariling content ng script ang tinutukoy nito (halimbawa, nasa labas ng avatar o prop mo), prefab ito at wala sa world ang script (world script lang ang puwedeng mag-bind ng prefab), o walang Lua binding para sa type nito. Kapag nangyari iyon, makikita mo sa log ng script kung alin ang dahilan.

## Mga API ng laro

| Global | Paglalarawan | Halimbawa |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Mga manlalaro sa instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Ang lokal na avatar at ang sariling avatar ng script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Ang kasalukuyang instance. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Mga prop sa instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Ang kasalukuyang world. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Mga runtime gizmo. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standard library

Kasama sa mga pangunahing module ng MoonSharp na makukuha ng script ang mga basic function, global constant, table iterator at metatable, pati ang `string`, `table`, `math`, `coroutine`, `bit32` at mga function sa oras mula sa `os`. Hindi nilo-load ang mga function sa pag-load (`load`, `loadstring`, `dofile`), ang mga function para sa pag-handle ng error (`pcall`, `xpcall`, `error`), ang `io`, ang iba pang bahagi ng `os`, ang `debug` at ang `json`. Ang CVR module loader na inilalarawan sa itaas ang pumapalit sa karaniwang `require`.
