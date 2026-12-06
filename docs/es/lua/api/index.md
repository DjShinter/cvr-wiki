---
title: "Referencia de la API de Lua"
description: "Índice de la API de Lua de ChilloutVR, con las variables globales, los eventos, las API del juego, el almacenamiento, los enlaces de la API y el modelo de permisos."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Esta referencia reúne todo lo que se puede invocar desde un script de Lua en ChilloutVR. Para empezar, [Variables globales](./globals) explica qué recibe cada script sin usar `require`, y [Eventos](./events) recoge las funciones del script que invoca CVR. Si una llamada lanza una excepción y la causa no está clara, [Contexto y permisos](./context-and-permissions) suele aclararla.

## Fundamentos de los scripts [#script-basics]

| Página | Contenido |
| --- | --- |
| [Variables globales](./globals) | Variables globales prerregistradas, módulos y funciones auxiliares. |
| [Eventos](./events) | Funciones que responden a los eventos de Unity y CVR. |
| [Comportamiento de Lua](./lua-behaviour) | Variable global `Script` y llamadas a funciones de otros scripts. |
| [Contexto y permisos](./context-and-permissions) | Los cuatro ejes que se comprueban al acceder a cada miembro expuesto a Lua. |

## API del juego [#game-apis]

| Página | Contenido |
| --- | --- |
| [PlayerAPI](./player-api) | Jugadores, parámetros básicos, movimiento y control de la cinemática inversa (IK). |
| [AvatarAPI](./avatar-api) | Avatares, huesos, parámetros del Animator e imágenes de avatar. |
| [InstancesAPI](./instances-api) | La instancia actual. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | El mundo actual. |
| [DebugAPI](./debug-api) | Gizmos durante la ejecución. |
| [Almacenamiento](./storage) | Persistencia local. |

## Enlaces de la API [#bindings]

| Página | Contenido |
| --- | --- |
| [Catálogo de enlaces de la API](./bindings) | Funcionamiento de las clases envolventes, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` y funciones auxiliares para buscar componentes. |
| [Enlaces de UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` y `UnityEngine.UI`. |
| [Enlaces de CCK y RCC](./bindings-cck) | `CVR.CCK` y `RCC`. |
