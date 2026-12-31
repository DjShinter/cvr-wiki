---
title: "SpawnableAPI"
description: "La variable global SpawnableAPI y el objeto Spawnable permiten consultar listas de props, identificadores, quién los generó e imágenes de los props."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` enumera los props de la instancia. Cada objeto [Spawnable](#spawnable) permite consultar los identificadores del prop, quién lo generó y su objeto raíz, además de solicitar su imagen. La API no permite generar props, pero los [eventos de props](./events#spawnable-events) permiten reaccionar cuando se generan o se eliminan.

Un script de prop puede eliminar el propio prop. Para ello, se carga el módulo del CCK con `require("CVR.CCK")`, se busca el componente `CVRSpawnable` del prop con `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` y se llama a su método `Delete()`. En el cliente de quien generó el prop, esta llamada lo elimina para todos los jugadores. En cualquier otro cliente, solo lo oculta para ese jugador.

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Todos los props de la instancia. |
| `MySpawnables : List<Spawnable>` | Props que ha generado el jugador local. |
| `OthersSpawnables : List<Spawnable>` | Props que han generado los jugadores remotos. |

## Spawnable [#spawnable]

Los objetos `Spawnable` se obtienen de `SpawnableAPI` o de la propiedad `Player.Spawnables` de un objeto [Player](./player-api#player).

### Propiedades [#properties]

| Propiedad | Descripción |
| --- | --- |
| `SpawnableID : string` | ID del recurso del prop. |
| `SpawnableInstanceID : string` | ID de la instancia generada, que distingue varias copias de un mismo prop. |
| `IsSpawnedByMe : bool` | Indica si el jugador local ha generado el prop. |
| `Spawner : Player` | Objeto [Player](./player-api#player) de quien generó el prop. |
| `RootGameObject : GameObject` | GameObject raíz del prop. |
| `RootTransform : Transform` | Transform raíz del prop. |

Los objetos raíz de los props de otros jugadores se consideran contenido externo, por lo que se pueden consultar pero no modificar. En [Contexto y permisos](./context-and-permissions) se explica esta restricción.

### Imagen del prop [#spawnable-picture]

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del prop. Con `true` como segundo argumento se recibe una `Texture` en lugar de una `Texture2D`. |
| `callback(texture, spawnableId)` | Se llama con la textura (o `nil` si falla la descarga) y el ID del prop. |

La solicitud funciona igual que en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).
