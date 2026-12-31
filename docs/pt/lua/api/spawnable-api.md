---
title: "SpawnableAPI"
description: "A variável global SpawnableAPI e o objeto Spawnable dão acesso às listas de props, à identidade e às imagens de cada prop e a quem o colocou na cena."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` fornece as listas de props da instância. Cada [Spawnable](#spawnable) contém os IDs do prop, a referência ao jogador que o colocou na cena e o objeto raiz, além de um método para solicitar a imagem. A API não permite colocar props na cena, mas é possível reagir à entrada e à remoção deles por meio dos [eventos de objetos colocados na cena](./events#spawnable-events).

Um script de prop pode remover o próprio prop. Carregue o módulo do CCK com `require("CVR.CCK")`, localize o componente `CVRSpawnable` do prop com `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` e chame `Delete()` no componente. No cliente de quem colocou o prop na cena, a chamada remove o prop para todos. Nos demais clientes, apenas o oculta para o jogador local.

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Lista de todos os props da instância. |
| `MySpawnables : List<Spawnable>` | Props colocados na cena pelo jogador local. |
| `OthersSpawnables : List<Spawnable>` | Props colocados na cena por jogadores remotos. |

## Spawnable [#spawnable]

O script pode obter um objeto `Spawnable` por meio de `SpawnableAPI` ou de `Player.Spawnables` em um objeto [Player](./player-api#player).

### Propriedades [#properties]

| Propriedade | Descrição |
| --- | --- |
| `SpawnableID : string` | ID do recurso correspondente ao prop. |
| `SpawnableInstanceID : string` | ID da instância do prop colocada na cena, que permite distinguir várias cópias do mesmo prop. |
| `IsSpawnedByMe : bool` | Indica se foi o jogador local quem colocou o prop na cena. |
| `Spawner : Player` | Objeto [Player](./player-api#player) correspondente a quem colocou o prop na cena. |
| `RootGameObject : GameObject` | GameObject raiz do prop. |
| `RootTransform : Transform` | Transform raiz do prop. |

Os objetos raiz dos props de outros jogadores são considerados conteúdo externo, portanto o script pode consultá-los, mas não alterá-los. Essa regra é detalhada em [Contexto e permissões](./context-and-permissions).

### Imagem do prop [#spawnable-picture]

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do prop. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, spawnableId)` | O jogo chama a função com a textura (ou `nil` se o download falhar) e o ID do prop. |

O funcionamento é igual ao demonstrado no [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture).
