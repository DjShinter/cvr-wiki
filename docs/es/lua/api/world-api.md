---
title: "WorldAPI"
description: "La variable global WorldAPI y el objeto World permiten consultar el ID del mundo actual y solicitar su imagen."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` representa el mundo en el que estás. Esta API solo permite consultar el ID del mundo y solicitar su imagen.

## Propiedades estáticas

| Nombre | Descripción |
| --- | --- |
| `CurrentWorld : World` | El [World](#world) actual. |

## World

### Propiedades

| Propiedad | Descripción |
| --- | --- |
| `WorldID : string` | ID del recurso del mundo. |

### Imagen del mundo

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del mundo. Pasa `true` para recibir una `Texture` en lugar de una `Texture2D`. |
| `callback(texture, worldId)` | Recibe la textura (o `nil` si la descarga falla) y el ID del mundo. |

La solicitud funciona igual que en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).
