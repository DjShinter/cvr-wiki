---
title: "WorldAPI"
description: "A variável global WorldAPI e o objeto World dão acesso ao ID e à imagem do mundo atual."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` representa o mundo em que o jogador está. A API permite apenas consultar o ID desse mundo e solicitar sua imagem.

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `CurrentWorld : World` | [World](#world) atual. |

## World [#world]

### Propriedades [#properties]

| Propriedade | Descrição |
| --- | --- |
| `WorldID : string` | ID do recurso do mundo. |

### Imagem do mundo [#world-picture]

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do mundo. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, worldId)` | Recebe a textura (ou `nil` se o download falhar) e o ID do mundo. |

A solicitação segue o mesmo processo mostrado no [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture).
