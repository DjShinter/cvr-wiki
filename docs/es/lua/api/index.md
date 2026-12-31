---
title: "Referencia de la API de Lua"
description: "Índice de la API de Lua de ChilloutVR: variables globales, eventos, API del juego, almacenamiento, enlaces de la API y modelo de permisos."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Esta referencia reúne todas las llamadas disponibles para los scripts de Lua de ChilloutVR. Como primera lectura, [Variables globales](./globals) presenta lo que está disponible en cada script sin necesidad de usar `require`. A continuación, [Eventos](./events) explica qué funciones del script invoca el juego. Cuando una llamada produce un error y el script se detiene, la causa suele estar explicada en [Contexto y permisos](./context-and-permissions).

## Fundamentos de los scripts [#script-basics]

| Página | Contenido |
| --- | --- |
| [Variables globales](./globals) | Variables globales iniciales de cada script, Bound Objects, módulos y biblioteca estándar. |
| [Eventos](./events) | Funciones de evento de Unity y del juego, orden de inicio, límites de tiempo y errores. |
| [Comportamiento de Lua](./lua-behaviour) | Variable global `Script` y llamadas a otros scripts. |
| [Contexto y permisos](./context-and-permissions) | Qué jugadores ejecutan un script, qué puede modificar, llamadas reservadas al propietario y errores de acceso. |

## API del juego [#game-apis]

| Página | Contenido |
| --- | --- |
| [PlayerAPI](./player-api) | Jugadores, parámetros básicos, movimiento y control de la cinemática inversa (IK). |
| [AvatarAPI](./avatar-api) | Avatares, huesos, parámetros del Animator e imágenes de avatar. |
| [InstancesAPI](./instances-api) | Instancia actual. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Mundo actual. |
| [DebugAPI](./debug-api) | Gizmos durante la ejecución. |
| [Almacenamiento](./storage) | Persistencia local. |

## Enlaces de la API [#bindings]

| Página | Contenido |
| --- | --- |
| [Catálogo de enlaces de la API](./bindings) | Funcionamiento de los tipos de Unity en Lua, objetos de la API del juego, búsqueda de componentes y módulos `System`, `CVR` y `TextMeshPro`. |
| [Enlaces de UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` y `UnityEngine.UI`. |
| [Enlaces de CCK y RCC](./bindings-cck) | `CVR.CCK` y `RCC`. |
