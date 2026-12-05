---
title: "AvatarAPI"
description: "Consulte a identidade, a altura, os ossos e os parâmetros do Animator de um avatar e solicite sua imagem com a variável global AvatarAPI e o objeto Avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Com `AvatarAPI`, você acessa o avatar do jogador local por `AvatarAPI.LocalAvatar` e o avatar em que o script roda por `AvatarAPI.CurrentAvatar`. De um [Avatar](#avatar), você pode ler o ID, a altura, os ossos humanoides e os parâmetros do Animator, além de solicitar a imagem. Veja os callbacks de carregamento e descarregamento em [Eventos de avatar](./events#avatar-events).

## Propriedades estáticas

| Nome | Descrição |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar do jogador local. |
| `CurrentAvatar : Avatar` | Avatar em que o script roda. Só está disponível em scripts de avatar. Outros scripts recebem um erro de acesso. |

## Avatar

Você pode obter um `Avatar` por `AvatarAPI` ou pela propriedade `Player.Avatar` de um [Player](./player-api#player).

### Propriedades

| Propriedade | Descrição |
| --- | --- |
| `AvatarID : string` | ID do recurso do avatar. |
| `Wearer : Player` | [Player](./player-api#player) que está usando o avatar. |
| `IsLoaded : bool` | Indica se há um avatar carregado. |
| `IsHuman : bool` | Indica se o Animator do avatar é humanoide. |

### Altura

| Método | Descrição |
| --- | --- |
| `GetHeight() : float` | Altura do avatar. Se nenhum avatar estiver carregado, retorna a altura do ponto de vista. |
| `GetInitialHeight() : float` | Altura inicial do avatar. Retorna `1.6` se nenhum avatar estiver carregado. |

### Ossos

| Método | Descrição |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indica se o avatar tem o osso humanoide indicado. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Posição do osso no espaço do mundo ou `nil` caso o osso não exista. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotação do osso no espaço do mundo ou `nil` caso o osso não exista. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Posição e rotação do osso, ou `nil` caso o osso não exista. |

Você encontra `HumanBodyBones` no módulo `UnityEngine`, por exemplo em `UnityEngine.HumanBodyBones.Head`.

### Parâmetros do Animator

| Método | Descrição |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indica se o Animator do avatar tem o parâmetro indicado. |
| `GetParameterAsBool(string parameterName) : bool` | Valor do parâmetro como bool, ou `nil` caso o parâmetro não exista. |
| `GetParameterAsInt(string parameterName) : int` | Valor do parâmetro como int, ou `nil` caso o parâmetro não exista. |
| `GetParameterAsFloat(string parameterName) : float` | Valor do parâmetro como float, ou `nil` caso o parâmetro não exista. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Define o parâmetro e converte o valor para o tipo do parâmetro. |

`SetParameter` segue as mesmas regras dos outros [mecanismos de escrita de parâmetros](/avatars/parameter-setters/). Por isso, o jogo ignora, sem emitir aviso, tentativas de escrever em [parâmetros principais](/avatars/animator-parameters/) de somente leitura, como `MovementX` ou `GestureLeft`. No avatar do jogador local, a chamada passa por `PlayerSetup.ChangeAnimatorParam`, então os parâmetros sincronizados chegam aos demais jogadores e o menu de AAS é atualizado. No avatar de outro jogador, o valor muda apenas no seu cliente.

:::note[Coming in public-nightly]
Desde a build 27075534 (2026-12-02), `SetParameter` não altera um parâmetro float, int ou bool quando o valor coincide com o último que o jogo gravou nele. Isso vale mesmo que o Animator tenha sido alterado diretamente nesse intervalo, por exemplo com um método de escrita de `Animator` em Lua. Parâmetros do tipo Trigger disparam a cada chamada. Se você precisa que uma nova gravação do mesmo valor tenha efeito, use só um dos mecanismos de escrita para aquele parâmetro. Veja [Escrita de parâmetros](/avatars/parameter-setters/) para mais detalhes.
:::

A verificação de permissões aceita qualquer tipo de script e qualquer proprietário. Assim, scripts de mundo e de prop também podem definir parâmetros no avatar local.

### Imagem do avatar

Como a imagem precisa ser baixada primeiro, `RequestImage` chama a sua função ao concluir a solicitação e não retorna nenhum valor. Veja como usar o método no [exemplo de perfil do jogador e imagem do avatar](../examples/player-profile-picture).

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do avatar. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, avatarId)` | O método chama a função com a textura (ou `nil` se o download falhar) e o ID do avatar. |
