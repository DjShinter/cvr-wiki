---
title: "Fluxos de parâmetros"
description: "Catálogo completo de CVRParameterStreamEntry.Type, com as fontes de dados que o CVRParameterStream pode usar em tempo de execução para atualizar um parâmetro do Animator, um buffer de variáveis, um valor de ponto flutuante personalizado ou um parâmetro do Animator do avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

O componente `CVRParameterStream` fornece ao conteúdo dados do jogo, como o horário, o estado do headset, o ping, a velocidade ou a vida. Cada entrada lê um valor de uma das fontes listadas nesta página e grava o resultado em um parâmetro do Animator, em um `CVRVariableBuffer`, em um valor de ponto flutuante personalizado de um objeto que pode ser colocado na cena ou em um parâmetro do Animator do avatar. As tabelas reúnem todos os valores da enumeração `CVRParameterStreamEntry.Type` e os respectivos IDs numéricos, cuja sequência tem lacunas porque o Unity os serializa.

## Estrutura e funcionamento das entradas [#how-a-stream-entry-works]

Os campos de cada entrada definem a fonte, o destino e a operação aplicada ao valor lido.

| Campo | Função |
|-------|---------|
| `type` | Fonte de dados a ler. Consulte as tabelas abaixo. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` ou `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` e outros modos. |
| `staticValue` (e campos até `staticValue4`) | Operandos dos modos de soma, multiplicação, comparação, limitação e remapeamento. |
| `parameterName`, `target` | Destino. |

O método `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` é executado a cada atualização do Unity ou, quando o destino é do tipo `VariableBuffer`, a cada atualização lenta. O método armazena o valor lido na variável local `value` (ou em `intValue` se a fonte fornecer uma semente) e aplica o modo selecionado antes de gravar o resultado.

O tipo de destino determina como o fluxo grava o resultado. Com `AvatarAnimator`, o fluxo só grava valores se pertencer ao avatar do jogador local. Nesse caso, chama `PlayerSetup.ChangeAnimatorParam`, que ignora os parâmetros principais e propaga os parâmetros sincronizados para os outros jogadores. Consulte [Escrita de parâmetros](/avatars/parameter-setters/). Já `Animator` grava diretamente em um `Animator` do Unity, enquanto `CustomFloat` grava um valor em `syncValues` do objeto que pode ser colocado na cena.

## Catálogo de fontes [#source-catalogue]

### Horário [#time]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `0` | `TimeSeconds` | Hora local do dia, em segundos. |
| `10` | `TimeSecondsUtc` | Hora do dia em UTC, em segundos. |
| `11` | `DateTimeSecondsUtc` | Segundos em UTC desde 1970-01-01 (formato Unix). |

### Headset, foco e zoom [#headset-focus-zoom]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` no modo VR, `0` no modo desktop. |
| `30` | `HeadsetOnHead` | `1` enquanto o sensor de proximidade estiver acionado. |
| `31` | `GameFocused` | `1` enquanto a janela do jogo estiver em foco. |
| `40` | `ZoomFactor` | Fator atual de ampliação da mira ou do zoom. |
| `50` | `ZoomFactorCurve` | Variante de `ZoomFactor` ajustada por uma curva. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, em segundos. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, em segundos. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` enquanto o jogador estiver ausente. Caso contrário, `0`. |

### Olhos e visemas [#vision-eye--viseme]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` do olho esquerdo. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Os mesmos valores, para o olho direito. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Medidas do avatar [#avatar-metrics]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `400` | `AvatarHeight` | Altura do avatar calibrada automaticamente. |
| `401` | `AvatarUpright` | Produto escalar entre o vetor que aponta para cima no avatar e o que aponta para cima no mundo. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Estado do jogador local [#local-player-state]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Fração do download concluída (`0..1`) durante o carregamento. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (inclui o próprio jogador). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Segundos desde a entrada no primeiro mundo da sessão ou no mundo atual, respectivamente. |
| `210` | `LocalPlayerMuted` | Indica se o microfone está silenciado, levando em conta a reprodução de texto para fala (TTS). |
| `220` | `LocalPlayerHudEnabled` | Configuração `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Valor da enumeração `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Gatilhos, empunhadura e objetos nas mãos [#trigger-grip-grabbed-object]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (o valor da esquerda só está disponível no modo VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (o valor da esquerda só está disponível no modo VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` se o jogador estiver segurando um objeto com a mão correspondente. |

### Transform [#transform]

Para obter a posição e a rotação, essas fontes consultam o transform do GameObject indicado em `target`.

| ID | Fonte | Descrição |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posição no espaço do mundo. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Ângulos de Euler no espaço do mundo. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Posição local. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Ângulos de Euler locais. |

### Volume de fluido [#fluid-volume]

Com uma referência do tipo `Avatar`, as fontes de volume de fluido consultam o `BetterBetterCharacterController`. Se a referência for do tipo `Spawnable`, a leitura vem do `FluidInfluencer` associado.

| ID | Fonte | Descrição |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` se o avatar estiver submerso até os ombros ou se o objeto associado estiver dentro do fluido. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Segundos desde o evento de entrada. |
| `603` | `FluidVolumeTimeSinceExit` | Segundos desde o evento de saída. |

### Comandos de entrada [#input]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Entradas de controle do veículo. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Valores brutos de `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Valor bruto do eixo de controle da visão. |
| `1120` | `InputJump` | `1` enquanto o comando de pulo estiver pressionado. |

### Instância [#instance]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Valor da enumeração `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` se a instância for privada. |
| `1402` | `IsPublicInstance` | `1` se a instância não for privada. |
| `1403` | `IsGroupInstance` | `1` se for uma instância de grupo. |

### Rigidbody [#rigidbody]

Os valores destas fontes vêm do corpo rígido associado em `stream.rigidBody`.

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Componentes da velocidade no espaço do mundo. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Velocidade no espaço local (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Componentes da aceleração no espaço do mundo. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Aceleração no espaço local. |

### Controladores de roda [#wheel-controllers]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` se alguma roda estiver em contato com o chão. |
| `1720` | `WheelControllerGrounded` | Indica se a roda está em contato com o chão. |
| `1721` | `WheelControllerRPM` | RPM de cada roda. |

### Combate [#combat]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) ou `objectHealth.currentHealth` (objeto que pode ser colocado na cena). |
| `1801` | `CurrentArmor` | Segue a mesma lógica, mas para a armadura. |
| `1802` | `CurrentShield` | Segue a mesma lógica, mas para o escudo. |

### NavMesh Agent [#navmesh-agent]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` se `hasPath` for verdadeiro. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` se o agente estiver em um Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Tipo do link ativo, quando válido. |

### Outras fontes [#misc]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Indica se cada pé está no chão, via `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Sementes estáveis e propriedade [#stable-seeds--ownership]

| ID | Fonte | Descrição |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 do ID de usuário do proprietário. Para avatares remotos, usa `PlayerDescriptor.ownerId`. Para o avatar local, usa o `ownerId` local. Para objetos que podem ser colocados na cena, usa o `ownerId` do objeto. O valor é armazenado em `intValue` para que `Mod` opere com inteiros. |
| `90001` | `SeedInstance` | CRC32 do `instanceId` do objeto. Só vale para objetos que podem ser colocados na cena. |
| `90010` | `IsOwner` | `1` se quem vê for o proprietário do avatar ou do objeto que pode ser colocado na cena. |

### Cores do jogador proprietário [#owner-player-colors]

Essas nove fontes leem as cores do jogador proprietário com valores de `0` a `1` por canal. Para avatares, as fontes identificam o proprietário por `PlayerDescriptor.ownerId` ou, na ausência desse valor, pelo `ownerId` local. Para um objeto que pode ser colocado na cena, usam o `ownerId` do objeto. Com uma referência do tipo `World`, as fontes retornam `0`. Se o proprietário não estiver na instância, retornam as cores padrão do ChilloutVR.

| ID | Fonte | Descrição |
|----|-------|-----------|
| `90100` a `90102` | `OwnerPrimaryColorR`, `G`, `B` | Canais da cor primária. |
| `90103` a `90105` | `OwnerSecondaryColorR`, `G`, `B` | Canais da cor secundária. |
| `90106` a `90108` | `OwnerEmissionColorR`, `G`, `B` | Canais da cor de emissão. Usam a cor primária quando o proprietário escolhe usá-la para emissão e a secundária nos demais casos. |

## Modos de aplicação [#application-modes]

| ID | Modo | Efeito |
|----|------|--------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (opera com inteiros para sementes) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Limita o valor e depois o remapeia com os quatro operandos `staticValue*`. |
