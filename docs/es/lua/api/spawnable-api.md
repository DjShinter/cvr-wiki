---
title: "SpawnableAPI"
description: "Listas de props, identificadores, jugadores que los generaron e imágenes de los props mediante la variable global SpawnableAPI y los objetos Spawnable."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` enumera los props de la instancia. El objeto [Spawnable](#spawnable) de cada prop permite consultar sus identificadores, el jugador que lo generó y su objeto raíz, además de solicitar su imagen. Lua no ofrece funciones para generar ni eliminar props, pero ambos cambios se pueden detectar mediante los [eventos de props](./events#spawnable-events).

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Lista de todos los props de la instancia. |
| `MySpawnables : List<Spawnable>` | Props generados por el jugador local. |
| `OthersSpawnables : List<Spawnable>` | Props generados por los jugadores remotos. |

## Spawnable [#spawnable]

Se puede obtener un objeto `Spawnable` a través de `SpawnableAPI` o de la propiedad `Player.Spawnables` de un objeto [Player](./player-api#player).

### Propiedades [#properties]

| Propiedad | Descripción |
| --- | --- |
| `SpawnableID : string` | ID del recurso del que procede el prop. |
| `SpawnableInstanceID : string` | ID de la instancia generada, que permite distinguir entre copias del mismo prop. |
| `IsSpawnedByMe : bool` | Indica si el prop lo generó el jugador local. |
| `Spawner : Player` | Objeto [Player](./player-api#player) correspondiente al jugador que generó el prop. |
| `RootGameObject : GameObject` | El GameObject raíz del prop. |
| `RootTransform : Transform` | El Transform raíz del prop. |

Los objetos raíz de los props de otros jugadores se consideran contenido externo y solo admiten acceso de lectura, tal como se explica en [Contexto y permisos](./context-and-permissions).

### Imagen del prop [#spawnable-picture]

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del prop. Si el segundo argumento es `true`, el callback recibe una `Texture` en vez de una `Texture2D`. |
| `callback(texture, spawnableId)` | Recibe la textura (o `nil` si falla la descarga) y el ID del prop. |

La imagen se solicita del mismo modo que en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).
