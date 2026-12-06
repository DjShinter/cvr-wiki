---
title: "WorldAPI"
description: "Consulta del ID y de la imagen del mundo actual mediante la variable global WorldAPI y el objeto World."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` representa el mundo en el que se encuentra el jugador local. La API se limita a proporcionar el ID de ese mundo y a permitir que se solicite su imagen.

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `CurrentWorld : World` | Objeto [World](#world) que representa el mundo actual. |

## World [#world]

### Propiedades [#properties]

| Propiedad | Descripción |
| --- | --- |
| `WorldID : string` | ID del recurso que corresponde al mundo. |

### Imagen del mundo [#world-picture]

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del mundo. Si el segundo argumento es `true`, el callback recibe una `Texture` en vez de una `Texture2D`. |
| `callback(texture, worldId)` | Recibe la textura (o `nil` si falla la descarga) y el ID del mundo. |

La imagen se solicita del mismo modo que en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).
