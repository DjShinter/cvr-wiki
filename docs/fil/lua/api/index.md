---
title: "Reperensiya ng Lua API"
description: "Talaan ng ChilloutVR Lua API na sumasaklaw sa mga global, event, API ng laro, storage, binding at mga patakaran sa pahintulot."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Dito mo makikita ang lahat ng puwedeng tawagin ng Lua script sa ChilloutVR. Kung nagsisimula ka pa lang, basahin muna ang [Mga Global](./globals) para malaman kung ano ang kasama na sa bawat script kahit walang `require`. Pagkatapos, tingnan ang [Mga Event](./events) para sa mga function na tinatawag ng CVR sa script mo. Kung may call na nag-throw ng exception at gusto mong malaman kung bakit, karaniwang nasa [Context at mga Pahintulot](./context-and-permissions) ang sagot.

## Mga batayan ng pag-script

| Page | Saklaw |
| --- | --- |
| [Mga Global](./globals) | Mga nakarehistro nang global, mga module at mga helper function. |
| [Mga Event](./events) | Mga event function ng Unity at CVR. |
| [Lua Behaviour](./lua-behaviour) | Ang global na `Script` at pagtawag sa ibang script. |
| [Context at mga Pahintulot](./context-and-permissions) | Pagsusuri ng access ayon sa apat na axis para sa bawat miyembrong may wrapper. |

## Mga API ng laro

| Page | Saklaw |
| --- | --- |
| [PlayerAPI](./player-api) | Mga manlalaro, core parameter, galaw at kontrol sa IK. |
| [AvatarAPI](./avatar-api) | Mga avatar, bone, parameter ng Animator at larawan. |
| [InstancesAPI](./instances-api) | Kasalukuyang instance. |
| [SpawnableAPI](./spawnable-api) | Mga prop. |
| [WorldAPI](./world-api) | Kasalukuyang world. |
| [DebugAPI](./debug-api) | Mga runtime gizmo. |
| [Storage](./storage) | Lokal na pagpapanatili ng data sa pagitan ng mga session. |

## Mga binding

| Page | Saklaw |
| --- | --- |
| [Katalogo ng mga Binding](./bindings) | Paano gumagana ang mga wrapper, kasama ang `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` at mga component helper. |
| [Mga Binding ng UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` at `UnityEngine.UI`. |
| [Mga Binding ng CCK at RCC](./bindings-cck) | `CVR.CCK` at `RCC`. |
