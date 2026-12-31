---
title: "Reperensiya ng Lua API"
description: "Talaan ng Lua API ng ChilloutVR na sumasaklaw sa mga global, event, API ng laro, storage, binding at modelo ng mga pahintulot."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Saklaw ng reperensiyang ito ang lahat ng puwedeng tawagin mula sa Lua script ng ChilloutVR. Sa pagsisimula, basahin muna ang [Mga Global](./globals) para sa mga magagamit agad sa bawat script kahit walang `require`, at pagkatapos ang [Mga Event](./events) para sa mga function na tinatawag ng laro sa script. Kapag naglabas ng error ang isang tawag at huminto ang script, karaniwang nasa [Context at mga Pahintulot](./context-and-permissions) ang paliwanag.

## Mga batayan ng script [#script-basics]

| Pahina | Saklaw |
| --- | --- |
| [Mga Global](./globals) | Mga global na magagamit sa simula ng bawat script, Bound Objects, mga module at standard library. |
| [Mga Event](./events) | Mga function ng event ng Unity at ng laro, pagkakasunod-sunod sa pagsisimula, limitasyon sa oras at mga error. |
| [Lua Behaviour](./lua-behaviour) | Ang global na `Script` at pagtawag sa mga function ng ibang script. |
| [Context at mga Pahintulot](./context-and-permissions) | Mga manlalarong nagpapatakbo ng script, mga puwede nitong baguhin, mga tawag na para lamang sa may-ari at mga error sa access. |

## Mga API ng laro [#game-apis]

| Pahina | Saklaw |
| --- | --- |
| [PlayerAPI](./player-api) | Mga manlalaro, core parameter, paggalaw at pagkontrol sa IK. |
| [AvatarAPI](./avatar-api) | Mga avatar, bone, parameter ng Animator at mga larawan. |
| [InstancesAPI](./instances-api) | Kasalukuyang instance. |
| [SpawnableAPI](./spawnable-api) | Mga prop. |
| [WorldAPI](./world-api) | Kasalukuyang world. |
| [DebugAPI](./debug-api) | Mga runtime gizmo. |
| [Storage](./storage) | Lokal na pagpapanatili ng data sa pagitan ng mga session. |

## Mga binding [#bindings]

| Pahina | Saklaw |
| --- | --- |
| [Katalogo ng mga Binding](./bindings) | Pag-andar ng mga type ng Unity sa Lua, mga API object ng laro, paghahanap ng component at mga module na `System`, `CVR` at `TextMeshPro`. |
| [Mga Binding ng UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` at `UnityEngine.UI`. |
| [Mga Binding ng CCK at RCC](./bindings-cck) | `CVR.CCK` at `RCC`. |
