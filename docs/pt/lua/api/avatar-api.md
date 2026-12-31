---
title: "AvatarAPI"
description: "A variável global AvatarAPI e o objeto Avatar: identidade, altura, ossos, parâmetros do Animator e imagens de avatares."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` dá acesso a dois avatares. `AvatarAPI.LocalAvatar` corresponde ao avatar do jogador local, e `AvatarAPI.CurrentAvatar` ao avatar em que o script é executado. Com um objeto [Avatar](#avatar), é possível consultar o ID, a altura, os ossos humanoides e os parâmetros do Animator, além de solicitar a imagem do avatar. Os callbacks de carregamento e descarregamento estão descritos em [Eventos de avatar](./events#avatar-events).

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar do jogador local. |
| `CurrentAvatar : Avatar` | Avatar em que o script é executado. Disponível apenas em scripts de avatar. Em scripts de prop ou mundo, a leitura gera o erro `Access to property CurrentAvatar (get) denied in a PROP object context.` (ou `WORLD`) e interrompe a execução do script. |

## Avatar [#avatar]

É possível obter um `Avatar` por meio de `AvatarAPI` ou de `Player.Avatar` em um objeto [Player](./player-api#player).

### Propriedades [#properties]

| Propriedade | Descrição |
| --- | --- |
| `AvatarID : string` | ID do recurso do avatar ou uma string vazia enquanto não houver um avatar carregado. |
| `Wearer : Player` | Objeto [Player](./player-api#player) que representa quem usa o avatar. |
| `IsLoaded : bool` | Indica se o avatar do jogador está carregado no cliente local. Retorna `false` durante o carregamento, enquanto o cliente exibe o Lookalike ou a figura substituta devido a um bloqueio ou falha no carregamento, e após o descarregamento de um avatar oculto (consulte [Eventos de avatar](./events#avatar-events)). |
| `IsHuman : bool` | Indica se o Animator do avatar é humanoide. |

### Altura [#height]

| Método | Descrição |
| --- | --- |
| `GetHeight() : float` | Altura do avatar. Se não houver um avatar carregado, retorna a altura do ponto de vista. |
| `GetInitialHeight() : float` | Altura inicial do avatar. Retorna `1.6` se não houver um avatar carregado. |

### Ossos [#bones]

| Método | Descrição |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indica se o avatar tem o osso humanoide especificado. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Posição do osso no espaço do mundo ou `nil` se estiver ausente. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotação do osso no espaço do mundo ou `nil` se estiver ausente. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Retorna ambos os valores ou `nil` se o osso estiver ausente. |

O tipo `HumanBodyBones` faz parte do módulo `UnityEngine`, como em `UnityEngine.HumanBodyBones.Head`.

### Parâmetros do Animator [#animator-parameters]

| Método | Descrição |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indica se o Animator do avatar contém o parâmetro. |
| `GetParameterAsBool(string parameterName) : bool` | Valor do parâmetro como bool ou `nil` se não existir. |
| `GetParameterAsInt(string parameterName) : int` | Valor do parâmetro como int ou `nil` se não existir. |
| `GetParameterAsFloat(string parameterName) : float` | Valor do parâmetro como float ou `nil` se não existir. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Altera um parâmetro, convertendo o valor para o tipo efetivo do parâmetro. |

Como `SetParameter` segue as regras dos demais [mecanismos de escrita de parâmetros](/avatars/parameter-setters/), o jogo ignora sem aviso as tentativas de alterar [parâmetros principais](/avatars/animator-parameters/) de somente leitura, como `MovementX` ou `GestureLeft`. No avatar do jogador local, a alteração tem o mesmo efeito que pelo menu. Os parâmetros sincronizados chegam aos demais jogadores, e as Advanced Avatar Settings exibem o novo valor no menu rápido e no menu principal. No avatar de um jogador remoto, a alteração do valor ocorre apenas no cliente local.

Uma chamada a `SetParameter` para um parâmetro float, int ou bool não tem efeito se o valor coincidir com o último que o jogo gravou, mesmo que o Animator tenha sido alterado diretamente nesse intervalo (por exemplo, por um método de escrita de `Animator` em Lua). Os parâmetros do tipo Trigger são uma exceção e disparam a cada chamada. Se for necessário aplicar um mesmo valor repetidas vezes, evite combinar os dois mecanismos de escrita no mesmo parâmetro. Consulte [Escrita de parâmetros](/avatars/parameter-setters/) para mais detalhes.

Qualquer script pode chamar `SetParameter`, independentemente do conteúdo em que é executado ou de quem seja o proprietário. Assim, scripts de mundo ou prop também podem alterar parâmetros do avatar local. Com a opção de execução ativada, um script de avatar só é executado para quem usa o avatar. Portanto, `AvatarAPI.CurrentAvatar.SetParameter(...)` altera o próprio avatar dessa pessoa, e os parâmetros sincronizados chegam aos demais jogadores.

### Imagem do avatar [#avatar-picture]

Como é necessário baixar a imagem primeiro, `RequestImage` não retorna nenhum valor e chama a função informada quando a solicitação termina. O [exemplo de perfil do jogador e imagem do avatar](../examples/player-profile-picture) demonstra o uso do método.

| Método | Descrição |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do avatar. Passe `true` para receber uma `Texture` em vez de uma `Texture2D`. |
| `callback(texture, avatarId)` | O callback recebe a textura (ou `nil` se o download falhar) e o ID do avatar. |
