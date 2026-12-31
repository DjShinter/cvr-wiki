---
title: "Mga Global"
description: "Lahat ng global na magagamit sa simula ng isang Lua script sa ChilloutVR, kasama ang require, mga helper function, context flag, sariling mga object ng script, Bound Objects, mga API ng laro at standard library."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Iisang hanay ng mga global ang magagamit sa simula ng bawat script. Kasama rito ang `require`, mga helper na `cast`, `typeof` at `IsValid`, mga flag na nagsasaad kung saan tumatakbo ang script, sariling `gameObject`, `transform`, `BoundObjects` at `Script` ng script, lokal na pagpapanatili ng data sa pagitan ng mga session gamit ang `Storage`, at anim na API object ng laro. Huwag gamitin ang mga pangalan ng mga ito para sa ibang variable ng script. Mula sa `require(...)` ang lahat ng iba pa.

## Mga module [#modules]

Nilo-load ng `require(moduleName)` ang module at ibinabalik ito. Parehong module ang ibinabalik sa muling pagtawag dito.

| Pangalan ng module | Nilalaman | Reperensiya |
| --- | --- | --- |
| `System` | `System.ValueType` | [Katalogo ng mga Binding](./bindings#system) |
| `UnityEngine` | Mga pangunahing type ng Unity, mga struct para sa matematika, physics, rendering, audio, mga particle | [Mga Binding ng UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` at mga kaugnay na type | [Mga Binding ng UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Mga component ng uGUI | [Mga Binding ng UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Katalogo ng mga Binding](./bindings#cvr) |
| `CVR.CCK` | Mga component ng CCK at mga enum ng mga ito | [Mga Binding ng CCK at RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Katalogo ng mga Binding](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Mga Binding ng CCK at RCC](./bindings-cck#rcc-realistic-car-controller) |

Para sa anumang ibang pangalan, `nil` ang ibinabalik, kabilang ang `CVR.Network` at lahat ng standard library ng Lua na hindi naka-load. Kapag nangangailangan ng module ang entry sa `BoundObjects` (halimbawa, isang naka-bind na `AudioSource`), awtomatikong nilo-load ng laro ang module. Kailangan pa rin ng `require` para ma-access ang mga static na member, enum at constructor ng module.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Mga helper function [#helper-functions]

| Function | Paglalarawan |
| --- | --- |
| `IsValid(object) : bool` | `false` para sa `nil`, mga Unity object na na-destroy na at mga API object na hindi na valid (halimbawa, isang [Player](./player-api#player) na umalis na). Gamitin ito bago i-access ang isang object na naunang itinago ng script. |
| `typeof(object) : string` | Buong pangalan ng type ng value, halimbawa `"UnityEngine.Transform"`. `nil` para sa mga Unity object na na-destroy na at mga API object na hindi valid. |
| `cast(object, typeName) : value` | Parehong object bilang ibang type, halimbawa `cast(component, "UnityEngine.Collider")`. Buong pangalan ng type ang `typeName`. |
| `print(...)` | Isinusulat ang `print: <text>` sa log ng script (tingnan sa ibaba). Inaalis ang mga line break at iba pang control character, kaya isang linya lamang ang bawat `print`. |
| `error(message)`, `assert(value, message)` | Naglalabas ng Lua error. Hindi kayang saluhin ng mga script ang mga error, kaya humihinto ang script kapag nangyari ito sa loob ng event. Tingnan ang [Mga Event](./events#when-something-goes-wrong). |

Napupunta sa dalawang lugar ang output ng `print`, mga warning mula sa laro at mga error ng script. Una, sa `Player.log` ng laro, kung saan nagsisimula ang bawat linya sa `[Lua]`, path ng object na kinalalagyan ng script at pangalan ng object. Ikalawa, sa console ng Lua sa pangunahing menu ng laro, na naglilista ng bawat tumatakbong script ayon sa pangalan ng script asset nito. Nasa [Mga log ng laro](/logs/) ang lokasyon ng `Player.log`.

## Mga context flag [#context-flags]

| Global | Paglalarawan |
| --- | --- |
| `RunningOnClient` | `true` kapag tumatakbo ang script sa client. Palaging `true` sa kasalukuyan. |
| `RunningOnServer` | `true` kapag tumatakbo ang script sa server. Palaging `false` sa kasalukuyan. |
| `RunningInAvatar` | Nasa avatar ang script. |
| `RunningInProp` | Nasa prop ang script. |
| `RunningInWorld` | Nasa world ang script. |
| `IsWornByMe` | Sa mga avatar, `true` para sa gumagamit ng avatar at `false` para sa lahat ng iba pang manlalaro. `nil` sa labas ng avatar. |
| `IsSpawnedByMe` | Sa mga prop, `true` para sa nag-spawn at `false` para sa lahat ng iba pang manlalaro. `nil` sa labas ng prop. |

Kapag naka-on ang toggle sa component para sa pagpapatakbo ng script (ang default), sa gumagamit lamang ng avatar o sa nag-spawn ng prop tumatakbo ang script, kaya palaging `true` ang `IsWornByMe` at `IsSpawnedByMe` sa kani-kanilang uri ng content. Nagiging mahalaga ang mga flag na ito kapag naka-off ang toggle. Ipinaliliwanag ang toggle sa [Context at mga Pahintulot](./context-and-permissions#which-players-run-your-script).

## Mga object ng mismong script [#the-scripts-own-objects]

| Global | Paglalarawan |
| --- | --- |
| `gameObject` | Ang GameObject na may `CVR Lua ClientBehaviour`. Bahagi ito ng content na kinabibilangan ng script, kaya puwedeng baguhin ng script ang GameObject. |
| `transform` | Transform ng GameObject na iyon. |
| `name` | Pangalan ng GameObject. |
| `Hash` | SHA-512 hash ng teksto ng script, na naka-encode sa Base64. |
| `BoundObjects` | Read-only na table ng mga Bound Object na itinakda sa component, gamit ang mga pangalang ibinigay sa mga ito bilang key. Nasa ibaba ang mga detalye. |
| [`Script`](./lua-behaviour) | Ang tumatakbong `CVRLuaClientBehaviour`. Halimbawa, `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal na pagpapanatili ng data ng content na ito sa pagitan ng mga session. |

### Bound Objects [#bound-objects]

Sa Bound Objects naa-access ng script ang ibang object sa content nito. Sa component, pindutin ang Add Bound Object, maglagay ng pangalan sa kaliwang kolum at i-drag ang object sa kanang kolum. Gamit ang button na C sa tabi ng isang GameObject, puwedeng piliin ang isa sa mga component nito sa halip na ang mismong GameObject. Sa script, ang entry ay `BoundObjects.<name>`.

Puwedeng tumukoy ang entry sa GameObject, component o ibang Unity object gaya ng material, texture o audio clip. Ang naka-bind na component ay dumarating sa script bilang mismong type ng component na iyon, kaya i-bind ang mismong `MeshRenderer` kung kailangang tawagin ang mga member ng renderer. Kung magkapareho ang pangalan ng dalawang entry, ang huli ang ginagamit.

May mga entry na nagiging `nil`, at nakasaad sa log ng script kung alin sa mga sumusunod ang nangyari.

| Sitwasyon | Nakasaad sa log |
| --- | --- |
| Walang laman ang pangalan o mga space lamang ang laman nito. | Nilalaktawan ang entry at naglalabas ng warning. |
| Walang laman ang reference. | `Found a null reference assigned to BoundObjects.<name>` |
| Nasa labas ng avatar o prop ng script ang GameObject o component. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Prefab ang object at wala sa world ang script. | Mga script sa world lamang ang puwedeng mag-bind ng prefab. Nakatala sa log ng laro ang prefab na nilaktawan. |
| Hindi sinusuportahan ng Lua ang type ng object. | `There are currently no bindings for <type>.` |

Suriin muna ang entry bago gamitin, halimbawa `if not BoundObjects.Door then return end`, upang hindi huminto ang script dahil sa error kapag may nawawalang binding.

## Mga API ng laro [#game-apis]

| Global | Paglalarawan | Halimbawa |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Mga manlalaro sa instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Lokal na avatar at avatar na kinabibilangan ng script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Kasalukuyang instance. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Mga prop sa instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Kasalukuyang world. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Mga runtime gizmo. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standard library [#standard-library]

Sa MoonSharp, isang interpreter ng Lua 5.2, tumatakbo ang mga script gamit ang ilang bahagi ng standard library.

| Magagamit | Mga function |
| --- | --- |
| Mga pangunahing function | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Mga metatable | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Mga library | `string`, `table`, `math`, `coroutine`, `bit32` |
| Oras | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Mga constant | `_G`, `_VERSION` |

Hindi magagamit ang `pcall` at `xpcall`, mga function para sa pag-load (`load`, `loadstring`, `loadfile`, `dofile`), `io`, natitirang bahagi ng `os`, `debug` at `json`. Ang module loader na inilalarawan sa itaas ang pumapalit sa karaniwang `require`. Dahil walang `pcall`, hindi kayang saluhin ng script ang mga error, kaya suriin muna ang mga value gamit ang `IsValid` o mga pagsusuri para sa `nil`.
