---
title: "Referencia de la API de Lua"
description: "Índice de la API de Lua de ChilloutVR. Incluye variables globales, eventos, API del juego, almacenamiento, enlaces y el modelo de permisos."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Aquí puedes consultar todo lo que un script de Lua puede usar en ChilloutVR. Si estás empezando, lee primero [Variables globales](./globals) para saber qué tiene disponible cada script sin usar `require`, y luego [Eventos](./events) para ver qué funciones llama el juego en tu script. Si una llamada lanza una excepción y no sabes por qué, consulta [Contexto y permisos](./context-and-permissions).

## Fundamentos de los scripts

| Página | Contenido |
| --- | --- |
| [Variables globales](./globals) | Variables globales que se registran de antemano, módulos y funciones auxiliares. |
| [Eventos](./events) | Funciones de eventos de Unity y CVR. |
| [Lua Behaviour](./lua-behaviour) | La variable global `Script` y cómo llamar a funciones de otros scripts. |
| [Contexto y permisos](./context-and-permissions) | Comprobación de acceso en cuatro ejes para cada miembro que se expone a Lua. |

## API del juego

| Página | Contenido |
| --- | --- |
| [PlayerAPI](./player-api) | Jugadores, parámetros básicos, movimiento y control de la IK. |
| [AvatarAPI](./avatar-api) | Avatares, huesos, parámetros del Animator e imágenes. |
| [InstancesAPI](./instances-api) | La instancia actual. |
| [SpawnableAPI](./spawnable-api) | Objetos generables. |
| [WorldAPI](./world-api) | El mundo actual. |
| [DebugAPI](./debug-api) | Gizmos durante la ejecución. |
| [Almacenamiento](./storage) | Persistencia local. |

## Enlaces de la API

| Página | Contenido |
| --- | --- |
| [Catálogo de enlaces de la API](./bindings) | Cómo funcionan las clases envolventes, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` y las funciones auxiliares para buscar componentes. |
| [Enlaces de UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` y `UnityEngine.UI`. |
| [Enlaces de CCK y RCC](./bindings-cck) | `CVR.CCK` y `RCC`. |
