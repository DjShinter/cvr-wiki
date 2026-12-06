---
title: "Reperensiya ng Lua API"
description: "Talaan ng Lua API ng ChilloutVR, kasama ang mga global, event, API ng laro, storage, binding at modelo ng mga pahintulot."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Saklaw ng reperensiyang ito ang lahat ng maaaring tawagin mula sa Lua script sa ChilloutVR. Sa pagsisimula, unang sanggunian ang [Mga Global](./globals) para sa mga global na magagamit agad sa bawat script kahit walang `require`. Nasa [Mga Event](./events) naman ang mga function na tinatawag ng CVR sa script. Kung hindi malinaw kung bakit naglabas ng exception ang isang tawag, karaniwang nasa [Context at mga Pahintulot](./context-and-permissions) ang paliwanag.

## Mga batayan ng Lua script [#script-basics]

| Pahina | Saklaw |
| --- | --- |
| [Mga Global](./globals) | Mga global, module at helper function na nakarehistro na bago tumakbo ang script. |
| [Mga Event](./events) | Mga function na tinatawag sa mga event ng Unity at CVR. |
| [Lua Behaviour](./lua-behaviour) | Ang global na `Script` at mga tawag sa ibang script. |
| [Context at mga Pahintulot](./context-and-permissions) | Pagsusuri sa apat na axis ng access sa bawat member na may wrapper. |

## Mga API ng laro [#game-apis]

| Pahina | Saklaw |
| --- | --- |
| [PlayerAPI](./player-api) | Mga manlalaro, core parameter, paggalaw at pagkontrol sa IK. |
| [AvatarAPI](./avatar-api) | Mga avatar, bone, parameter ng Animator at mga larawan. |
| [InstancesAPI](./instances-api) | Ang kasalukuyang instance. |
| [SpawnableAPI](./spawnable-api) | Mga prop. |
| [WorldAPI](./world-api) | Ang kasalukuyang world. |
| [DebugAPI](./debug-api) | Mga gizmo sa runtime. |
| [Storage](./storage) | Lokal na pagpapanatili ng data sa pagitan ng mga session. |

## Mga binding [#bindings]

| Pahina | Saklaw |
| --- | --- |
| [Katalogo ng mga Binding](./bindings) | Pag-andar ng mga wrapper at reperensiya para sa `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` at mga helper para sa component. |
| [Mga Binding ng UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` at `UnityEngine.UI`. |
| [Mga Binding ng CCK at RCC](./bindings-cck) | `CVR.CCK` at `RCC`. |
