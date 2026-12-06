---
title: "AvatarAPI"
description: "A variável global AvatarAPI e o objeto Avatar dão acesso à identidade, à altura, aos ossos, aos parâmetros do Animator e à imagem de um avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` dá acesso tanto ao avatar do jogador local, por `AvatarAPI.LocalAvatar`, quanto ao avatar em que o script é executado, por `AvatarAPI.CurrentAvatar`. O objeto [Avatar](#avatar) permite consultar o ID, a altura, os ossos humanoides e os parâmetros do Animator, além de solicitar a imagem do avatar. Os callbacks de carregamento e descarregamento estão descritos em [Eventos de avatar](./events#avatar-events).

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar em uso pelo jogador local. |
| `CurrentAvatar : Avatar` | Avatar em que o script é executado. A propriedade é exclusiva de scripts de avatar e gera um erro de acesso quando consultada por outros tipos de script. |

## Avatar [#avatar]

Um script pode obter um `Avatar` por meio de `AvatarAPI` ou da propriedade `Player.Avatar` de um objeto [Player](./player-api#player).

### Propriedades [#properties]

| Propriedade | Descrição |
| --- | --- |
| `AvatarID : string` | ID do recurso que corresponde ao avatar. |
| `Wearer : Player` | Objeto [Player](./player-api#player) que representa quem usa o avatar. |
| `IsLoaded : bool` | Indica se o avatar está carregado. |
| `IsHuman : bool` | Indica se o avatar usa um Animator humanoide. |

### Altura [#height]

| Método | Descrição |
| --- | --- |
| `GetHeight() : float` | Retorna a altura do avatar ou, se não houver um avatar carregado, a altura do ponto de vista. |
| `GetInitialHeight() : float` | Retorna a altura inicial do avatar ou `1.6` se não houver um avatar carregado. |

### Ossos [#bones]

| Método | Descrição |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indica se o osso humanoide informado está presente no avatar. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Retorna a posição do osso no espaço do mundo ou `nil` se o osso não existir. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Retorna a rotação do osso no espaço do mundo ou `nil` se o osso não existir. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Retorna a posição e a rotação do osso no espaço do mundo ou `nil` se o osso não existir. |

O tipo `HumanBodyBones` faz parte do módulo `UnityEngine`, como mostra o exemplo `UnityEngine.HumanBodyBones.Head`.

### Parâmetros do Animator [#animator-parameters]

| Método | Descrição |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indica se o parâmetro informado existe no Animator do avatar. |
| `GetParameterAsBool(string parameterName) : bool` | Retorna o valor do parâmetro como bool ou `nil` se o parâmetro não existir. |
| `GetParameterAsInt(string parameterName) : int` | Retorna o valor do parâmetro como int ou `nil` se o parâmetro não existir. |
| `GetParameterAsFloat(string parameterName) : float` | Retorna o valor do parâmetro como float ou `nil` se o parâmetro não existir. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Define o valor do parâmetro após convertê-lo para o tipo do parâmetro. |

`SetParameter` segue as mesmas regras dos demais [mecanismos de escrita de parâmetros](/avatars/parameter-setters/), por isso o jogo ignora, sem emitir aviso, tentativas de alterar [parâmetros principais](/avatars/animator-parameters/) de somente leitura, como `MovementX` ou `GestureLeft`. Quando a chamada se refere ao avatar do jogador local, ela passa por `PlayerSetup.ChangeAnimatorParam`, o que faz os parâmetros sincronizados chegarem aos demais jogadores e atualiza o menu AAS. Se o avatar for de um jogador remoto, a alteração só vale no cliente local.

:::note[Prévia na public-nightly]
Desde a build 27075534 (2026-12-02), uma chamada a `SetParameter` para um parâmetro float, int ou bool não tem efeito quando o valor informado coincide com o último que o jogo gravou no parâmetro, mesmo que o Animator tenha sido alterado diretamente nesse intervalo, por exemplo com um método de escrita de `Animator` em Lua. Parâmetros do tipo Trigger são exceção e voltam a disparar a cada chamada. Para que a gravação repetida de um mesmo valor tenha efeito, use um único mecanismo de escrita por parâmetro. Consulte [Escrita de parâmetros](/avatars/parameter-setters/) para mais detalhes.
:::

A verificação de permissões aceita qualquer tipo de script e qualquer proprietário, portanto scripts de mundo e de prop também podem alterar os parâmetros do avatar local.

### Imagem do avatar [#avatar-picture]

Como a imagem precisa ser baixada, `RequestImage` não retorna um valor e chama o callback informado assim que a solicitação termina. O [exemplo de perfil do jogador e imagem do avatar](../examples/player-profile-picture) mostra como usar o método.

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do avatar. Passe `true` para que o callback receba uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, avatarId)` | Recebe a textura (ou `nil` se o download falhar) e o ID do avatar. |
