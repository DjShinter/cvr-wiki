---
title: "PlayerAPI"
description: "A variável global PlayerAPI e o objeto Player oferecem acesso aos jogadores, aos valores dos parâmetros principais do Animator e às posições, além de controle de movimento, teletransporte e IK do jogador local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` lista os jogadores da instância na forma de objetos [Player](#player). Cada objeto fornece a identidade, os valores dos parâmetros principais do Animator e as posições do jogador. No caso do jogador local, também é possível controlar o movimento, o teletransporte, o voo, a troca de avatar e os pesos de IK. Algumas dessas operações são reservadas ao proprietário do conteúdo, e o movimento também depende das configurações do próprio jogador. Cada cliente só consegue mover o jogador local, de modo que um script não pode empurrar outros jogadores. Para os callbacks de entrada e saída da instância, consulte [Eventos de jogadores](./events#player-events).

## Funções estáticas [#static-functions]

| Nome | Descrição |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Jogador com o nome de usuário exato, com distinção entre maiúsculas e minúsculas, ou `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Jogador com o ID de usuário indicado, ou `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Jogador local ou remoto mais próximo de `position`, ou `nil` caso não haja ninguém em um raio de aproximadamente 3 km. |
| `IsFriendsWith(string userId) : bool` | Indica se o jogador local é amigo desse usuário. Também retorna `true` para o ID do próprio jogador local. |

## Propriedades estáticas [#static-properties]

| Nome | Descrição |
| --- | --- |
| `LocalPlayer : Player` | Jogador local. |
| `AllPlayers : List<Player>` | Lista de todos os jogadores, incluindo o local. |
| `RemotePlayers : List<Player>` | Lista de todos os jogadores remotos. |
| `PlayerCount : int` | Quantidade de jogadores, incluindo o local. |

## Player [#player]

Um objeto `Player` representa o jogador local ou um jogador remoto, e os membros desta seção funcionam nos dois casos. Antes de usar uma referência armazenada anteriormente, verifique `IsValid(player)`, pois a referência deixa de ser válida quando o jogador sai da instância.

### Propriedades [#properties]

| Nome | Descrição |
| --- | --- |
| `IsLocal : bool` | Indica se o objeto representa o jogador local. |
| `IsRemote : bool` | Indica se o objeto representa um jogador remoto. |
| `Username : string` | Nome de usuário do jogador. |
| `UserID : string` | ID de usuário do jogador. Para identificar jogadores, use o ID em vez do nome de usuário. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) em uso pelo jogador. |
| `Spawnables : List<Spawnable>` | Props colocados na cena pelo jogador (consulte [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Parâmetros principais](#core-parameters) do jogador. |
| `IsNameplateActive : bool` | Indica se a placa de identificação do jogador está visível, conforme a configuração de exibição de placas locais ou remotas. |

### Parâmetros principais [#core-parameters]

`Player.Core` permite consultar os valores dos parâmetros principais do Animator do avatar. O acesso é de somente leitura. Como o jogo controla os valores para animar o avatar, eles podem diferir dos dados brutos de entrada do jogador. Consulte [Parâmetros do Animator](/avatars/animator-parameters/) para entender como o jogo calcula cada valor.

| Nome | Descrição |
| --- | --- |
| `Core.MovementX : float` | Valor do movimento horizontal, entre `-1.0` e `1.0`. |
| `Core.MovementY : float` | Valor do movimento para a frente, entre `-1.0` e `1.0`. |
| `Core.GestureLeft : float` | Gesto da mão esquerda, entre `-1.0` e `6.0`. O intervalo de `0.0` a `1.0` representa o fechamento gradual do punho. Consulte [valores dos gestos](#gesture-values). |
| `Core.GestureLeftIdx : float` | Valor do gesto esquerdo arredondado para o inteiro mais próximo. |
| `Core.GestureRight : float` | Gesto da mão direita, com o mesmo intervalo de valores. |
| `Core.GestureRightIdx : float` | Valor do gesto direito arredondado para o inteiro mais próximo. |
| `Core.Crouching : bool` | Jogador agachado. |
| `Core.Prone : bool` | Jogador deitado de bruços. |
| `Core.Flying : bool` | Jogador em voo ou usando controles em gravidade zero. |
| `Core.Sitting : bool` | Jogador sentado. |
| `Core.Swimming : bool` | Jogador nadando. |
| `Core.Grounded : bool` | Jogador no chão. Também tem valor verdadeiro durante a natação, quando o jogador está sentado ou em pausa. |
| `Core.AFK : bool` | Jogador ausente (retirou o headset de VR com a detecção de AFK ativada ou acionou a opção de AFK). |
| `Core.Toggle : int` | Estado de alternância selecionado, entre `0` e `7`. |
| `Core.Emote : int` | Emote a reproduzir, entre `0` (nenhum) e `8`. Para o jogador local, volta a `0` em até 0,1 s após a atribuição. |
| `Core.CancelEmote : bool` | Valor verdadeiro enquanto for necessário interromper um emote, por exemplo, quando o jogador se move. |
| `Core.VisemeIdx : int` | Índice do visema atual, entre `0` e `14`. Consulte [valores dos visemas](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensidade do visema, entre `0.0` e `1.0`. |
| `Core.DistanceTo : float` | Distância em metros em relação ao jogador local. Para o jogador local, é sempre `0.0`. |

`Core.GestureLeftIdx` e `Core.GestureRightIdx` refletem o valor arredondado do gesto mesmo quando o controlador do Animator do avatar não contém parâmetros com esses nomes. Em jogadores remotos, `Core.CancelEmote` normalmente só vale `true` quando o jogador se move durante um emote e vale `false` nas demais situações. O jogo ainda pode forçar o valor a `true` até a próxima atualização regular quando o avatar volta a aparecer ou por ocasião da animação de morte em combate. Antes da versão 2026.4.0, os dois valores `Idx` só eram atualizados se o controlador declarasse os parâmetros correspondentes.

#### Valores dos gestos [#gesture-values]

Os valores correspondem ao enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` do CCK em `Assembly-CSharp.dll`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mão aberta |
| `0` | Neutro |
| `0` a `1` | Punho (fechamento gradual, com `1` para a mão totalmente fechada) |
| `2` | Polegar para cima |
| `3` | Pistola com a mão |
| `4` | Indicador apontado |
| `5` | Sinal de vitória (paz) |
| `6` | Sinal de rock |

A produção desses valores por cada dispositivo de entrada é descrita em [Gestos da mão](/avatars/hand-gestures/).

#### Valores dos visemas [#viseme-values]

| Índice | Visema | Índice | Visema | Índice | Visema |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posição e orientação [#position-and-orientation]

| Nome | Descrição |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Posição atual do jogador no espaço do mundo. |
| `GetRotation() : Quaternion` | Rotação atual do jogador no espaço do mundo. |
| `GetForward(): Vector3` | Vetor frontal do jogador. |

### Pontos de vista e de voz [#view-and-voice-points]

| Nome | Descrição |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Posição do ponto de vista no mundo. |
| `GetViewPointRotation() : Quaternion` | Rotação do ponto de vista no mundo. |
| `GetVoicePointPosition() : Vector3` | Posição do ponto de voz no mundo. |
| `GetVoicePointRotation() : Quaternion` | Rotação do ponto de voz no mundo. |

Enquanto o cliente local exibe um jogador remoto na forma de Lookalike ou de figura substituta, os quatro métodos consultam os pontos de vista e de voz dessa representação, acompanhando o movimento da cabeça.

### Gravidade [#gravity]

| Nome | Descrição |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vetor atual da gravidade que atua sobre o jogador. |
| `GetGravityDirection() : Vector3` | Direção da gravidade que atua sobre o jogador. |

### Imagem do perfil [#profile-picture]

O jogo precisa baixar a imagem antes de disponibilizá-la. Por isso, `RequestProfileImage` não retorna valor e executa o callback fornecido quando a solicitação termina. O [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture) demonstra todo o processo.

| Nome | Descrição |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do perfil. Passe `true` no segundo argumento para receber uma `Texture` em vez de uma `Texture2D` (necessário para `Material.SetTexture`). |
| `callback(texture, userId)` | O jogo chama a função com a textura (ou `nil` se o download falhar) e o ID de usuário do jogador. |

### Placa de identificação [#nameplate]

| Nome | Descrição |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posição da placa de identificação acima do jogador, no espaço do mundo. |

## Jogador local [#local-player]

Os membros a seguir só fornecem valores para o jogador local. Se a chamada for feita em um jogador remoto, as consultas retornam `nil` e os métodos de ação não produzem efeito.

### Permissões de chamada [#who-can-call-what]

Além das [regras de contexto](./context-and-permissions), o jogo aplica duas verificações.

Os métodos reservados ao proprietário (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) só funcionam quando o jogador local é o proprietário do conteúdo que contém o script. Isso inclui qualquer script de mundo, scripts de avatar no cliente de quem usa o avatar (`IsWornByMe`) e scripts de prop no cliente de quem colocou o prop na cena (`IsSpawnedByMe`). Nos demais casos, a chamada gera o erro `Access to method Respawn denied in a OTHER owner context.` e interrompe o script.

Qualquer script pode chamar os métodos de movimento (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), mas o jogo só executa o movimento quando a configuração do jogador para *movimento sem acionamento dos controles* permite a origem do script. Scripts de mundos e de props colocados na cena pelo mundo sempre têm permissão. Nos outros scripts de avatares e props, a configuração determina a permissão e, por padrão, permite conteúdo usado ou colocado na cena pelo jogador local ou por um amigo. Além disso, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` e a maioria das sobrecargas de `TeleportPlayerTo` só funcionam em avatares e props se o mundo permitir voo. Se uma chamada de movimento de um avatar parecer não funcionar, comece verificando essas duas configurações.

### Propriedades [#properties-1]

| Nome | Descrição |
| --- | --- |
| `IsAuthenticated : bool` | Indica se o jogador passou pela autenticação. |
| `IsUsingVR : bool` | Indica se o jogador está em VR. |
| `ImmersionDepth : float` | Profundidade de imersão do jogador na água, entre `0` (sem imersão) e `1` (totalmente submerso). |
| `IsImmobilized : bool` | Indica se o jogador está imobilizado. |
| `IsFlying : bool` | Indica se o jogador está em voo. |
| `IsFlyingWithNoClip : bool` | Indica se o jogador está voando sem colisão. |
| `IsFlightAllowed : bool` | Indica se há permissão de voo no mundo atual. |

### Métodos [#methods]

| Nome | Descrição |
| --- | --- |
| `GetHeadingOffset() : float` | Ângulo entre a direção frontal da área de jogo e a direção frontal atual do jogador. |
| `GetPlaySpaceScale() : float` | Proporção entre a altura do avatar e a altura real do jogador. |
| `GetPlaySpaceOffset() : Vector3` | Deslocamento local do centro da área de jogo até a posição do jogador. |
| `GetControllerVelocity() : Vector3` | Velocidade atual do controlador de movimento do jogador. |

### Movimento [#movement]

| Nome | Descrição |
| --- | --- |
| `Respawn() : void` | Faz o jogador reaparecer. Reservado ao proprietário. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Ativa ou desativa o voo e a opção de voar sem colisão. Reservado ao proprietário. |
| `SetImmobilized(bool isImmobilized) : void` | Imobiliza o jogador ou libera seus movimentos. Reservado ao proprietário. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Aplica uma força ao jogador. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lança o jogador com determinada velocidade. |
| `ResetAllForces() : void` | Elimina todas as forças que atuam sobre o jogador. |
| `PauseGroundConstraint() : void` | Libera por 0,1 s a restrição de contato com o chão, permitindo que o jogador saia do solo. |
| `SetControllerVelocity(Vector3 velocity) : void` | Define a velocidade do controlador de movimento do jogador. |
| `SetPosition(Vector3 worldPosition) : void` | Move o jogador sem interpolação, sem ajuste ao chão e sem preservar a velocidade. Para ter mais controle, use o [teletransporte](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Altera a rotação do jogador da mesma forma. |

### Teletransporte [#teleportation]

| Nome | Descrição |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teletransporta o jogador para uma posição, com a opção de aplicar uma diferença de rotação. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta para uma posição com rotação em ângulos de Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta para uma posição e rotação. Esta sobrecarga dispensa a verificação da permissão de voo no mundo. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta para a posição e orientação de um transform. |

### Gerenciamento de avatares [#avatar-management]

| Nome | Descrição |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Carrega um avatar para o jogador local. Retorna `false` enquanto vigora o intervalo compartilhado de 3 segundos entre trocas de avatar. Reservado ao proprietário. |

### Controle de IK [#ik-control]

#### Propriedades [#properties-2]

| Nome | Descrição |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Eixo local do osso da mão esquerda orientado do pulso para a palma. |
| `IKLeftPalmToThumbAxis : Vector3` | Eixo local do osso da mão esquerda orientado da palma para o polegar. |
| `IKRightWristToPalmAxis : Vector3` | Equivalente para a mão direita. |
| `IKRightPalmToThumbAxis : Vector3` | Equivalente para a mão direita. |

#### Métodos [#methods-1]

Todos os pesos variam de `0.0` a `1.0`, e apenas o proprietário pode chamar os métodos a seguir.

| Nome | Descrição |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Peso da cabeça no sistema de controle corporal. |
| `SetBodyControlPelvisWeight(float value) : void` | Peso da pelve no sistema de controle corporal. |
| `SetBodyControlLeftArmWeight(float value) : void` | Peso do braço esquerdo no sistema de controle corporal. |
| `SetBodyControlRightArmWeight(float value) : void` | Peso do braço direito no sistema de controle corporal. |
| `SetBodyControlLeftLegWeight(float value) : void` | Peso da perna esquerda no sistema de controle corporal. |
| `SetBodyControlRightLegWeight(float value) : void` | Peso da perna direita no sistema de controle corporal. |
| `SetBodyControlLocomotionWeight(float value) : void` | Peso da locomoção no sistema de controle corporal. |
