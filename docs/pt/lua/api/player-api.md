---
title: "PlayerAPI"
description: "A variável global PlayerAPI e o objeto Player permitem consultar jogadores, parâmetros principais do Animator e posições, além de controlar o movimento, o teletransporte e a IK do jogador local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` lista os jogadores da instância e retorna objetos [Player](#player). Para cada jogador, você pode consultar a identidade, os valores dos parâmetros principais do Animator e as posições. Para o jogador local, você também pode controlar o movimento, o teletransporte, o voo, a troca de avatar e os pesos da IK. A maioria dessas operações depende de quem é o proprietário do conteúdo e das configurações de movimento do jogador. Para callbacks de entrada e saída, veja [Eventos de jogadores](./events#player-events).

## Funções estáticas

| Nome | Descrição |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Jogador com esse nome de usuário, ou `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Jogador com esse ID de usuário, ou `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Jogador mais próximo de `position`, seja local ou remoto. |
| `IsFriendsWith(string userId) : bool` | Indica se o jogador local tem esse usuário na lista de amigos. |

## Propriedades estáticas

| Nome | Descrição |
| --- | --- |
| `LocalPlayer : Player` | Jogador local. |
| `AllPlayers : List<Player>` | Todos os jogadores, inclusive o jogador local. |
| `RemotePlayers : List<Player>` | Todos os jogadores remotos. |
| `PlayerCount : int` | Número de jogadores, incluindo o jogador local. |

## Player

Um `Player` pode representar tanto o jogador local quanto um jogador remoto. Os membros desta seção funcionam nos dois casos. Se você guardou uma referência a um jogador, chame `IsValid(player)` antes de usá-la, pois a referência perde a validade quando o jogador sai da instância.

### Propriedades

| Nome | Descrição |
| --- | --- |
| `IsLocal : bool` | Indica se este é o jogador local. |
| `IsRemote : bool` | Indica se este é um jogador remoto. |
| `Username : string` | Nome de usuário do jogador. |
| `UserID : string` | ID de usuário do jogador. Use esse ID para identificar jogadores em vez do nome de usuário. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) do jogador. |
| `Spawnables : List<Spawnable>` | Props que o jogador colocou na cena (veja [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Parâmetros principais](#core-parameters) do jogador. |
| `IsNameplateActive : bool` | Indica se a placa de identificação desse jogador aparece, conforme a configuração para placas locais ou remotas. |

### Parâmetros principais

`Player.Core` dá acesso de somente leitura aos valores dos parâmetros principais do Animator do avatar. O jogo calcula esses valores para animar o avatar, então eles podem diferir da entrada bruta do jogador. [Parâmetros do Animator](/avatars/animator-parameters/) explica como o jogo obtém cada valor.

| Nome | Descrição |
| --- | --- |
| `Core.MovementX : float` | Valor do movimento horizontal, de `-1.0` a `1.0`. |
| `Core.MovementY : float` | Valor do movimento para a frente, de `-1.0` a `1.0`. |
| `Core.GestureLeft : float` | Gesto da mão esquerda, de `-1.0` a `6.0`. De `0.0` a `1.0`, representa o grau de fechamento gradual do punho. Veja [valores dos gestos](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gesto da mão esquerda arredondado para o inteiro mais próximo. |
| `Core.GestureRight : float` | Gesto da mão direita, na mesma faixa de valores. |
| `Core.GestureRightIdx : float` | Gesto da mão direita arredondado para o inteiro mais próximo. |
| `Core.Crouching : bool` | O jogador está agachado. |
| `Core.Prone : bool` | O jogador está deitado de bruços. |
| `Core.Flying : bool` | O jogador está voando ou usando controles de gravidade zero. |
| `Core.Sitting : bool` | O jogador está sentado. |
| `Core.Swimming : bool` | O jogador está nadando. |
| `Core.Grounded : bool` | O jogador está no chão. Também vale quando ele está nadando, sentado ou em pausa. |
| `Core.AFK : bool` | O jogador está ausente porque tirou o headset de VR com a detecção de ausência ativa ou acionou a opção de ficar AFK. |
| `Core.Toggle : int` | Estado de alternância selecionado, de `0` a `7`. |
| `Core.Emote : int` | Emote a reproduzir, de `0` (nenhum) a `8`. No jogador local, o valor volta para `0` em até 0,1 s após ser definido. |
| `Core.CancelEmote : bool` | Indica que o emote deve parar, por exemplo quando o jogador se move. |
| `Core.VisemeIdx : int` | Índice do visema atual, de `0` a `14`. Veja [valores dos visemas](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensidade do visema, de `0.0` a `1.0`. |
| `Core.DistanceTo : float` | Distância até o jogador local, em metros. Para o próprio jogador local, o valor é sempre `0.0`. |

:::note[Coming in public-nightly]
Desde a build 27075534 (2026-12-02), `Core.GestureLeftIdx` e `Core.GestureRightIdx` acompanham o valor arredondado do gesto mesmo quando o controlador do Animator do avatar não tem um parâmetro com o nome correspondente. Antes, só eram atualizados se esse parâmetro existisse. Para jogadores remotos, `Core.CancelEmote` normalmente fica em `true` apenas enquanto um emote está em execução e o jogador está se movendo, e em `false` nas demais situações. Quando o avatar volta a aparecer ou durante a transição de uma animação de morte em combate, o jogo ainda pode forçar o valor a `true` até a próxima atualização normal.
:::

#### Valores dos gestos

Os valores correspondem aos do enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` do CCK em `Assembly-CSharp.dll`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mão aberta |
| `0` | Neutro |
| `0` a `1` | Punho (fechamento gradual, com `1` para o punho totalmente fechado) |
| `2` | Polegar para cima |
| `3` | Pistola com a mão |
| `4` | Apontar com o indicador |
| `5` | Sinal de vitória (paz) |
| `6` | Sinal de rock |

Veja como cada dispositivo de entrada produz esses valores em [Gestos da mão](/avatars/hand-gestures/).

#### Valores dos visemas

| Índice | Visema | Índice | Visema | Índice | Visema |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posição e orientação

| Nome | Descrição |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Posição atual do jogador no espaço do mundo. |
| `GetRotation() : Quaternion` | Rotação atual do jogador no espaço do mundo. |
| `GetForward(): Vector3` | Vetor que aponta para a frente do jogador. |

### Pontos de vista e de voz

| Nome | Descrição |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Posição do ponto de vista no espaço do mundo. |
| `GetViewPointRotation() : Quaternion` | Rotação do ponto de vista no espaço do mundo. |
| `GetVoicePointPosition() : Vector3` | Posição do ponto de voz no espaço do mundo. |
| `GetVoicePointRotation() : Quaternion` | Rotação do ponto de voz no espaço do mundo. |

### Gravidade

| Nome | Descrição |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vetor da gravidade que atua no jogador no momento. |
| `GetGravityDirection() : Vector3` | Direção da gravidade que atua no jogador. |

### Imagem do perfil

O jogo precisa baixar a imagem primeiro. Por isso, `RequestProfileImage` não retorna nenhum valor e chama sua função quando a solicitação termina. O [exemplo de imagens do perfil e do avatar](../examples/player-profile-picture) mostra o fluxo completo.

| Nome | Descrição |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Solicita a imagem do perfil do jogador. Passe `true` como segundo argumento para receber uma `Texture` em vez de uma `Texture2D`, como exige `Material.SetTexture`. |
| `callback(texture, userId)` | Recebe a textura (ou `nil` se o download falhar) e o ID de usuário do jogador. |

### Placa de identificação

| Nome | Descrição |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posição no espaço do mundo, acima do jogador, onde fica a placa de identificação. |

## Jogador local

Os membros abaixo só retornam valores para o jogador local. Em um jogador remoto, as funções de leitura retornam `nil` e os métodos não têm efeito.

### Permissões de chamada

Além das [regras de contexto](./context-and-permissions), há duas verificações.

Os métodos reservados ao proprietário (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) exigem que o proprietário do conteúdo do script seja local. Isso vale para qualquer script de mundo, para scripts de avatar executados no avatar em uso pelo jogador local (`IsWornByMe`) e para scripts de props que o jogador local colocou na cena (`IsSpawnedByMe`). Os demais scripts recebem um erro de acesso.

Qualquer script pode chamar os métodos de movimento (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), mas o jogo só aplica o movimento quando a configuração do jogador para *movimento sem entrada do usuário* permite chamadas daquela origem. Scripts de mundo e de props que o mundo colocou na cena têm permissão sempre. Para scripts de avatar ou prop, a configuração permite por padrão conteúdo usado ou colocado na cena pelo jogador local ou por um amigo. Além disso, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` e a maioria das sobrecargas de `TeleportPlayerTo` só funcionam em avatares e props quando o mundo permite voo. Se uma chamada de movimento no script do seu avatar parecer não ter efeito, confira primeiro essas duas configurações.

### Propriedades

| Nome | Descrição |
| --- | --- |
| `IsAuthenticated : bool` | Indica se o jogador está autenticado. |
| `IsUsingVR : bool` | Indica se o jogador está no modo VR. |
| `ImmersionDepth : float` | Profundidade de imersão do jogador na água, de `0` (fora da água) a `1` (totalmente submerso). |
| `IsImmobilized : bool` | Indica se o jogador está imobilizado. |
| `IsFlying : bool` | Indica se o jogador está voando. |
| `IsFlyingWithNoClip : bool` | Indica se o jogador está voando sem colisão. |
| `IsFlightAllowed : bool` | Indica se o mundo atual permite voo. |

### Métodos

| Nome | Descrição |
| --- | --- |
| `GetHeadingOffset() : float` | Ângulo entre a direção para a frente da área de jogo e a direção para a qual o jogador está voltado. |
| `GetPlaySpaceScale() : float` | Razão entre a altura do avatar e a altura real do jogador. |
| `GetPlaySpaceOffset() : Vector3` | Deslocamento no espaço local do centro da área de jogo até a posição do jogador. |
| `GetControllerVelocity() : Vector3` | Velocidade atual do controle de movimento do jogador. |

### Movimento

| Nome | Descrição |
| --- | --- |
| `Respawn() : void` | Faz o jogador reaparecer. Só o proprietário pode chamar. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Ativa ou desativa o voo e a opção de voar sem colisão. Só o proprietário pode chamar. |
| `SetImmobilized(bool isImmobilized) : void` | Imobiliza o jogador ou restaura seus movimentos. Só o proprietário pode chamar. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Aplica uma força ao jogador. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lança o jogador com a velocidade indicada. |
| `ResetAllForces() : void` | Cancela todas as forças que atuam no jogador. |
| `PauseGroundConstraint() : void` | Suspende por 0,1 s a restrição que mantém o jogador no chão, permitindo que ele saia do solo. |
| `SetControllerVelocity(Vector3 velocity) : void` | Define a velocidade do controle de movimento do jogador. |
| `SetPosition(Vector3 worldPosition) : void` | Move o jogador sem interpolar, sem ajustar a posição ao chão e sem preservar a velocidade. Para controlar essas opções, use o [teletransporte](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Gira o jogador nas mesmas condições. |

### Teletransporte

| Nome | Descrição |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teletransporta para uma posição, com a opção de aplicar uma diferença de rotação. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta para uma posição com uma rotação em ângulos de Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta para uma posição com a rotação indicada. Esta sobrecarga ignora a verificação da permissão de voo no mundo. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta para a posição e a orientação de um transform. |

### Gerenciamento de avatares

| Nome | Descrição |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Carrega um avatar para o jogador local. Retorna `false` durante o intervalo compartilhado de 3 segundos entre trocas de avatar. Só o proprietário pode chamar. |

### Controle de IK

#### Propriedades

| Nome | Descrição |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Eixo local do osso da mão esquerda que aponta do pulso para a palma. |
| `IKLeftPalmToThumbAxis : Vector3` | Eixo local do osso da mão esquerda que aponta da palma para o polegar. |
| `IKRightWristToPalmAxis : Vector3` | Eixo correspondente na mão direita. |
| `IKRightPalmToThumbAxis : Vector3` | Eixo correspondente na mão direita. |

#### Métodos

Todos os pesos vão de `0.0` a `1.0`, e só o proprietário pode chamar esses métodos.

| Nome | Descrição |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Peso da cabeça no sistema de controle corporal. |
| `SetBodyControlPelvisWeight(float value) : void` | Peso da pelve no sistema de controle corporal. |
| `SetBodyControlLeftArmWeight(float value) : void` | Peso do braço esquerdo no sistema de controle corporal. |
| `SetBodyControlRightArmWeight(float value) : void` | Peso do braço direito no sistema de controle corporal. |
| `SetBodyControlLeftLegWeight(float value) : void` | Peso da perna esquerda no sistema de controle corporal. |
| `SetBodyControlRightLegWeight(float value) : void` | Peso da perna direita no sistema de controle corporal. |
| `SetBodyControlLocomotionWeight(float value) : void` | Peso da locomoção no sistema de controle corporal. |
