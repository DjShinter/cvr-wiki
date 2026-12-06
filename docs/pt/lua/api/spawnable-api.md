---
title: "SpawnableAPI"
description: "A variável global SpawnableAPI lista os props, e o objeto Spawnable dá acesso aos IDs, à imagem e à identidade de quem colocou cada prop na cena."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` lista os props da instância. Cada [Spawnable](#spawnable) fornece os IDs do prop, identifica quem o colocou na cena e dá acesso ao objeto raiz, além de permitir solicitar a imagem do prop. A API de Lua não oferece funções para colocar props na cena ou retirá-los, mas permite reagir a essas ações com os [eventos de objetos colocados na cena](./events#spawnable-events).

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Todos os props da instância. |
| `MySpawnables : List<Spawnable>` | Props que o jogador local colocou na cena. |
| `OthersSpawnables : List<Spawnable>` | Props que jogadores remotos colocaram na cena. |

## Spawnable [#spawnable]

É possível obter um `Spawnable` pela variável global `SpawnableAPI` ou pela propriedade `Player.Spawnables` de um objeto [Player](./player-api#player).

### Propriedades [#properties]

| Propriedade | Descrição |
| --- | --- |
| `SpawnableID : string` | ID do recurso do prop. |
| `SpawnableInstanceID : string` | ID desta instância do prop na cena. Use esse ID para distinguir cópias do mesmo prop. |
| `IsSpawnedByMe : bool` | Indica se o jogador local colocou o prop na cena. |
| `Spawner : Player` | [Player](./player-api#player) que colocou o prop na cena. |
| `RootGameObject : GameObject` | GameObject raiz do prop. |
| `RootTransform : Transform` | Transform raiz do prop. |

Os objetos raiz dos props de outros jogadores contam como conteúdo externo e, por isso, só estão disponíveis para leitura. A página [Contexto e permissões](./context-and-permissions) explica essa regra.

### Imagem do prop [#spawnable-picture]

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do prop. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, spawnableId)` | Recebe a textura (ou `nil` se o download falhar) e o ID do prop. |

A solicitação segue o mesmo processo mostrado no [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture).
