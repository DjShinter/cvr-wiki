---
title: "SpawnableAPI"
description: "A variável global SpawnableAPI e o objeto Spawnable permitem listar props e consultar seus IDs, suas imagens e quem os colocou na cena."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` lista os props da instância. Com cada [Spawnable](#spawnable), você pode consultar os IDs do prop, quem o colocou na cena e o objeto raiz, além de solicitar uma imagem. A API de Lua permite reagir à criação e à remoção de props com os [eventos de objetos colocados na cena](./events#spawnable-events), mas não oferece funções para colocar ou remover props da cena.

## Propriedades estáticas

| Nome | Descrição |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Todos os props da instância. |
| `MySpawnables : List<Spawnable>` | Props que o jogador local colocou na cena. |
| `OthersSpawnables : List<Spawnable>` | Props que jogadores remotos colocaram na cena. |

## Spawnable

Você pode obter um `Spawnable` de `SpawnableAPI` ou da propriedade `Player.Spawnables` de um [Player](./player-api#player).

### Propriedades

| Propriedade | Descrição |
| --- | --- |
| `SpawnableID : string` | ID do recurso do prop. |
| `SpawnableInstanceID : string` | ID desta instância do prop na cena. Use esse ID para distinguir cópias do mesmo prop. |
| `IsSpawnedByMe : bool` | Indica se o jogador local colocou o prop na cena. |
| `Spawner : Player` | [Player](./player-api#player) que colocou o prop na cena. |
| `RootGameObject : GameObject` | GameObject raiz do prop. |
| `RootTransform : Transform` | Transform raiz do prop. |

Os objetos raiz dos props de outras pessoas são considerados conteúdo externo, então você só tem acesso de leitura a eles. Veja a regra em [Contexto e permissões](./context-and-permissions).

### Imagem do prop

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do prop. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, spawnableId)` | Recebe a textura (ou `nil` se o download falhar) e o ID do prop. |

O fluxo é o mesmo do [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture).
