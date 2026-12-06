---
title: "Mga Global"
description: "Mga global na nirerehistro ng ChilloutVR sa bawat Lua script, kabilang ang require, mga helper function, mga context flag, mga object ng script at mga API ng laro."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Sa pagsisimula ng bawat script, inihahanda ng `LuaScriptFactory.ForLuaBehaviour` ang iisang hanay ng mga read-only na global. Kabilang dito ang `require`, `cast`, `typeof` at `IsValid`, ang mga context flag na `Running*`, ang `IsWornByMe` at `IsSpawnedByMe`, at ang `gameObject`, `transform`, `BoundObjects` at `Script` na tumutukoy sa mismong script at sa mga object nito. Kasama rin ang `Storage` at anim na API object. Nagmumula sa `require(...)` ang lahat ng iba pang magagamit sa script.

## Mga module [#modules]

Nirerehistro ng `require(moduleName)` sa interpreter ang mga type ng module na may wrapper at ibinabalik ang object ng module. Iyon ding object ang ibinabalik kapag tinawag muli ang function para sa parehong module.

| Pangalan ng module | Nilalaman | Reperensiya |
| --- | --- | --- |
| `System` | `System.ValueType` | [Katalogo ng mga Binding](./bindings#system) |
| `UnityEngine` | Mga pangunahing type ng Unity, mga struct para sa matematika, physics, rendering, audio at mga particle | [Mga Binding ng UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` at mga kaugnay na type | [Mga Binding ng UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Mga component ng uGUI | [Mga Binding ng UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Katalogo ng mga Binding](./bindings#cvr) |
| `CVR.CCK` | Mga component ng CCK at ang mga kaugnay na enum | [Mga Binding ng CCK at RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Katalogo ng mga Binding](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Mga Binding ng CCK at RCC](./bindings-cck#rcc-realistic-car-controller) |

Ibinabalik ng function ang `nil` para sa ibang pangalan ng module, kabilang ang `CVR.Network`. Kapag may entry sa `BoundObjects` na nangangailangan ng module, gaya ng naka-bind na `AudioSource`, awtomatikong nilo-load ng laro ang module. Kailangan pa ring tawagin ang `require` upang magamit ang mga static na member at constructor nito.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Mga helper function [#helper-functions]

| Function | Paglalarawan |
| --- | --- |
| `IsValid(object) : bool` | Ibinabalik ang `false` para sa `nil`, mga Unity object na na-destroy na at mga API object na hindi na valid, gaya ng [Player](./player-api#player) na umalis na. Para sa mga Unity object, ginagamit ang null check ng Unity. |
| `typeof(object) : string` | Ibinabalik ang buong pangalan ng .NET type ng value na may wrapper, gaya ng `"UnityEngine.Transform"`, o `nil` kung na-destroy na ang Unity object o hindi valid ang API object. |
| `cast(wrapper, typeName) : value` | Binibigyan ang parehong value ng wrapper para sa ibang type, gaya sa `cast(component, "UnityEngine.Collider")`. Buong pangalan ng type ang `typeName`. |
| `print(...)` | Isinusulat sa log ng laro at sa console ng script ang `print: <text>`. |

## Mga context flag [#context-flags]

| Global | Paglalarawan |
| --- | --- |
| `RunningOnClient` | `true` kung sa client tumatakbo ang script, kaya laging `true` sa kasalukuyang build. |
| `RunningOnServer` | `true` kung sa server tumatakbo ang script. Sa kasalukuyang build, laging `false` ang value. |
| `RunningInAvatar` | Sa avatar tumatakbo ang script. |
| `RunningInProp` | Sa prop tumatakbo ang script. |
| `RunningInWorld` | Sa world tumatakbo ang script. |
| `IsWornByMe` | Para sa script ng avatar, `true` sa client ng gumagamit ng avatar at `false` sa lahat ng iba pang client. `nil` kapag wala sa avatar ang script. |
| `IsSpawnedByMe` | Para sa script ng prop, `true` sa client ng nag-spawn ng prop at `false` sa lahat ng iba pang client. `nil` kapag wala sa prop ang script. |

## Mga object ng mismong script [#the-scripts-own-objects]

| Global | Paglalarawan |
| --- | --- |
| `gameObject` | GameObject na may `CVRLuaClientBehaviour` (saklaw na `SELF`). |
| `transform` | Transform ng GameObject na iyon. |
| `name` | Pangalan ng behaviour. |
| `Hash` | SHA-512 hash ng teksto ng script, na naka-encode sa Base64. |
| `BoundObjects` | Read-only na table ng mga entry na itinakda sa Bound Objects ng component sa editor. Ang mga pangalang ibinigay sa mga entry ang nagsisilbing key sa table. Nasa ibaba ang mga detalye. |
| [`Script`](./lua-behaviour) | Ang tumatakbong `CVRLuaClientBehaviour`. Halimbawa, `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal na pagpapanatili ng data ng content na ito sa pagitan ng mga session. |

### Bound Objects [#bound-objects]

Puwedeng tumukoy ang isang entry sa GameObject, component o ibang Unity object gaya ng material o texture. Kapag walang pangalan ang entry, nilalaktawan ito ng laro at naglalabas ng warning. Sa apat na sitwasyon nagiging `nil` ang entry. Maaaring walang laman ang reference, nasa labas ng content ng script ang tinutukoy na object (halimbawa, nasa labas ito ng avatar o prop kung saan tumatakbo ang script), prefab ang object at wala sa world ang script, o walang Lua binding para sa type ng object. Mga script sa world lamang ang maaaring mag-bind ng prefab. Nakasaad sa log ng script kung alin sa apat ang dahilan.

## Mga API ng laro [#game-apis]

| Global | Paglalarawan | Halimbawa |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Mga manlalaro sa instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Lokal na avatar at avatar na kinalalagyan ng script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Ang kasalukuyang instance. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Mga prop sa instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Ang kasalukuyang world. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Mga runtime gizmo. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Mga module ng standard library [#standard-library]

Mula sa mga pangunahing module ng MoonSharp, magagamit ng script ang mga pangunahing function, mga global na constant, mga iterator ng table at mga metatable, pati ang `string`, `table`, `math`, `coroutine`, `bit32` at mga function ng `os` para sa oras. Hindi nilo-load ang mga function na pang-load (`load`, `loadstring`, `dofile`), ang mga function para sa paghawak ng error (`pcall`, `xpcall`, `error`), ang `io`, ang natitirang bahagi ng `os`, ang `debug` at ang `json`. Ang module loader ng CVR na inilalarawan sa itaas ang ginagamit kapalit ng karaniwang `require`.
