---
title: "SpawnableAPI"
description: "La variable global SpawnableAPI y el objeto Spawnable permiten enumerar los objetos generables y consultar sus identificadores, quién los generó y su imagen."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` enumera los objetos generables de la instancia. Desde cada [Spawnable](#spawnable) puedes consultar sus ID, quién lo generó y cuál es su objeto raíz, además de solicitar su imagen. Para reaccionar cuando se genera o elimina un objeto, usa los [eventos de objetos generables](./events#spawnable-events). La API de Lua carece de funciones para generar o eliminar objetos.

## Propiedades estáticas

| Nombre | Descripción |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Todos los objetos generables de la instancia. |
| `MySpawnables : List<Spawnable>` | Objetos que generó el jugador local. |
| `OthersSpawnables : List<Spawnable>` | Objetos que generaron los jugadores remotos. |

## Spawnable

Puedes obtener un objeto `Spawnable` desde `SpawnableAPI` o mediante `Player.Spawnables` en un objeto [Player](./player-api#player).

### Propiedades

| Propiedad | Descripción |
| --- | --- |
| `SpawnableID : string` | ID del recurso del objeto generable. |
| `SpawnableInstanceID : string` | ID de esta instancia generada. Permite distinguir varias copias del mismo objeto. |
| `IsSpawnedByMe : bool` | Indica si el jugador local generó el objeto. |
| `Spawner : Player` | El [jugador](./player-api#player) que lo generó. |
| `RootGameObject : GameObject` | GameObject raíz del objeto generable. |
| `RootTransform : Transform` | Transform raíz del objeto generable. |

Los objetos raíz de los objetos generados por otros jugadores se consideran contenido externo. Puedes leerlos, pero no modificarlos. Consulta la regla en [Contexto y permisos](./context-and-permissions).

### Imagen del objeto generable

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del objeto generable. Pasa `true` para recibir una `Texture` en lugar de una `Texture2D`. |
| `callback(texture, spawnableId)` | Recibe la textura (o `nil` si la descarga falla) y el ID del objeto generable. |

La solicitud funciona igual que en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).
