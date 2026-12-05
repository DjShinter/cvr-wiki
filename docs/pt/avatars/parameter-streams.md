---
title: "Fluxos de parâmetros"
description: "Catálogo completo de CVRParameterStreamEntry.Type, com as fontes que um componente CVRParameterStream pode usar para alimentar um parâmetro do Animator, um buffer de variáveis, um float personalizado ou o Animator de um avatar em tempo de execução."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Um componente `CVRParameterStream` leva dados do jogo ao seu conteúdo, como a hora, o estado do headset, o ping, a velocidade ou a vida. Cada entrada lê uma das fontes abaixo e grava o resultado em um parâmetro do Animator, em um `CVRVariableBuffer`, em um float personalizado de um objeto que pode ser colocado na cena ou em um parâmetro do Animator de um avatar. As tabelas trazem todos os valores da enumeração `CVRParameterStreamEntry.Type` com seus IDs numéricos. A numeração tem lacunas porque o Unity serializa esses IDs.

## Como funciona uma entrada do fluxo

Cada entrada tem os campos abaixo.

| Campo | Função |
|-------|---------|
| `type` | Fonte de dados a ler. Consulte as tabelas abaixo. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` ou `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals` e outros modos. |
| `staticValue` (e campos até `staticValue4`) | Operandos dos modos de soma, multiplicação, comparação, limitação e remapeamento. |
| `parameterName`, `target` | Destino. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` roda a cada atualização do Unity, ou a cada atualização lenta para destinos do tipo `VariableBuffer`. O método lê a fonte em uma variável local `value` (ou `intValue` para fontes de sementes), aplica o modo escolhido e grava o resultado.

Cada tipo de destino tem suas próprias regras. `AvatarAnimator` só grava quando o fluxo pertence ao avatar do próprio jogador local. A gravação passa por `PlayerSetup.ChangeAnimatorParam`, que ignora os parâmetros principais e faz os parâmetros sincronizados chegarem aos outros jogadores. Veja [Escrita de parâmetros](/avatars/parameter-setters/). `Animator` grava diretamente em um `Animator` do Unity, e `CustomFloat` grava um valor em `syncValues` do objeto que pode ser colocado na cena.

## Catálogo de fontes

### Tempo

| ID | Fonte | Descrição |
|----|--------|-------------|
| `0` | `TimeSeconds` | Hora local do dia, em segundos. |
| `10` | `TimeSecondsUtc` | Hora do dia em UTC, em segundos. |
| `11` | `DateTimeSecondsUtc` | Segundos em UTC desde 1970-01-01 (formato Unix). |

### Headset, foco e zoom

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

### Olhos e visemas

| ID | Fonte | Descrição |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` do olho esquerdo. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Os mesmos valores, para o olho direito. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Medidas do avatar

| ID | Fonte | Descrição |
|----|--------|-------------|
| `400` | `AvatarHeight` | Altura do avatar calibrada automaticamente. |
| `401` | `AvatarUpright` | Produto escalar entre o vetor que aponta para cima no avatar e o que aponta para cima no mundo. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Estado do jogador local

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

### Gatilho, empunhadura e objeto segurado

| ID | Fonte | Descrição |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (o valor da esquerda só está disponível no modo VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (o valor da esquerda só está disponível no modo VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` se o jogador estiver segurando um objeto com a mão correspondente. |

### Transform

Estas fontes leem o Transform do GameObject definido em `target`.

| ID | Fonte | Descrição |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posição no espaço do mundo. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Ângulos de Euler no espaço do mundo. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Posição local. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Ângulos de Euler locais. |

### Volume de fluido

Com uma referência do tipo `Avatar`, estas fontes leem `BetterBetterCharacterController`. Com uma referência do tipo `Spawnable`, leem o `FluidInfluencer` associado.

| ID | Fonte | Descrição |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` se o avatar estiver submerso até os ombros ou se o objeto associado estiver dentro do fluido. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Segundos desde o evento de entrada. |
| `603` | `FluidVolumeTimeSinceExit` | Segundos desde o evento de saída. |

### Entrada

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Entradas de controle do veículo. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Valores brutos de `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Valor bruto do eixo de controle da visão. |
| `1120` | `InputJump` | `1` enquanto o comando de pulo estiver pressionado. |

### Instância

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Valor da enumeração `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` se a instância for privada. |
| `1402` | `IsPublicInstance` | `1` se a instância não for privada. |
| `1403` | `IsGroupInstance` | `1` se for uma instância de grupo. |

### Rigidbody

Estas fontes leem o Rigidbody associado em `stream.rigidBody`.

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Componentes da velocidade no espaço do mundo. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Velocidade no espaço local (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Componentes da aceleração no espaço do mundo. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Aceleração no espaço local. |

### Controladores de roda

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` se alguma roda estiver em contato com o chão. |
| `1720` | `WheelControllerGrounded` | Indica se a roda está em contato com o chão. |
| `1721` | `WheelControllerRPM` | RPM de cada roda. |

### Combate

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) ou `objectHealth.currentHealth` (objeto que pode ser colocado na cena). |
| `1801` | `CurrentArmor` | Segue a mesma lógica, mas para a armadura. |
| `1802` | `CurrentShield` | Segue a mesma lógica, mas para o escudo. |

### NavMesh Agent

| ID | Fonte | Descrição |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` se `hasPath` for verdadeiro. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` se o agente estiver em um Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Tipo do link ativo, quando válido. |

### Outras fontes

| ID | Fonte | Descrição |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Indica se cada pé está no chão, via `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Sementes estáveis e propriedade

| ID | Fonte | Descrição |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 do ID de usuário do proprietário. Para avatares remotos, usa `PlayerDescriptor.ownerId`. Para o avatar local, usa o `ownerId` local. Para objetos que podem ser colocados na cena, usa o `ownerId` do objeto. O valor é armazenado em `intValue` para que `Mod` opere com inteiros. |
| `90001` | `SeedInstance` | CRC32 do `instanceId` do objeto. Só vale para objetos que podem ser colocados na cena. |
| `90010` | `IsOwner` | `1` se quem vê for o proprietário do avatar ou do objeto que pode ser colocado na cena. |

:::note[Coming in public-nightly]
Desde a build 27128313 (2026-12-03), nove fontes adicionais leem as cores do jogador proprietário em canais com valores de `0` a `1`. São `OwnerPrimaryColorR`, `G` e `B` (`90100` a `90102`), `OwnerSecondaryColorR`, `G` e `B` (`90103` a `90105`) e `OwnerEmissionColorR`, `G` e `B` (`90106` a `90108`). Para um avatar, o proprietário vem de `PlayerDescriptor.ownerId` ou, na falta dele, do `ownerId` local. Para um objeto que pode ser colocado na cena, vem do `ownerId` do objeto. A cor de emissão é a primária se o proprietário tiver escolhido usá-la na emissão. Caso contrário, é a secundária. Com uma referência do tipo `World`, essas fontes ficam em `0`. Se o proprietário estiver fora da instância, as fontes retornam as cores padrão do ChilloutVR.
:::

## Modos de aplicação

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
