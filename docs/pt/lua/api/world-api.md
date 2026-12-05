---
title: "WorldAPI"
description: "Consulte o ID e a imagem do mundo atual com a variável global WorldAPI e o objeto World."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` representa o mundo em que você está. Essa API dá acesso apenas ao ID e à imagem do mundo.

## Propriedades estáticas

| Nome | Descrição |
| --- | --- |
| `CurrentWorld : World` | [World](#world) atual. |

## World

### Propriedades

| Propriedade | Descrição |
| --- | --- |
| `WorldID : string` | ID do recurso do mundo. |

### Imagem do mundo

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do mundo. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, worldId)` | Recebe a textura (ou `nil` se o download falhar) e o ID do mundo. |

O fluxo é o mesmo do [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture).
