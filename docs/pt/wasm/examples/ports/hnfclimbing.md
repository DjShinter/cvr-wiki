---
title: Adaptação do HnFClimbing
description: Adaptação para CVR WASM do HnFClimbing, de HeroesNFools (VRChat Udon), que usa os eixos de empunhadura de CVRInput e o ponto de vista da cabeça para controlar a escalada em VR.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

No HnFClimbing, é possível escalar paredes em VR pressionando o botão de empunhadura do controle. Ao detectar o acionamento, o script usa a mão que começou a segurar a parede como referência para o movimento do jogador. Como o CVR WASM disponibiliza os eixos de empunhadura (`CVRInput.GripLeft`, `CVRInput.GripRight`), mas não os transforms das mãos, a adaptação usa o ponto de vista da cabeça (`Player.GetViewPoint()`) como aproximação para a mão e move o jogador com `LocalPlayer.CharacterController`. A interação que permite agarrar outro jogador ficou de fora porque depende do acesso aos ossos de jogadores remotos.

## Compatibilidade dos recursos [#what-ports-and-what-doesnt]

| Recurso | Compatibilidade |
| --- | --- |
| Detecção da empunhadura | Sim, com `CVRInput.GripLeft` / `GripRight` |
| Detecção do gatilho na parede | Sim, com `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Movimento do jogador enquanto segura a parede | Parcial. Usa o ponto de vista da cabeça para aproximar a posição da mão e move o jogador com `LocalPlayer.CharacterController.SetPosition`. |
| Barra de resistência e recuperação | Sim, só depende de cálculos numéricos. |
| HUD preso à mão | Parcial. O HUD fica preso à cabeça, pois a API não expõe os transforms das mãos. |
| Sincronização da escala do jogador | Parcial. O CVR não tem evento de mudança de escala do avatar. |
| Agarrar outros jogadores pelos ossos | Indisponível. A API não dá acesso aos ossos de jogadores remotos. |
| Ajuste da altura do pulo | Possível com `LocalPlayer.CharacterController.SetJumpImpulse`. Ficou de fora da adaptação. |

## Estratégia de adaptação [#port-strategy]

Quando um jogador entra no volume de gatilho da parede, `OnPlayerTriggerEnter(Player player)` é disparado no comportamento associado à parede. O script só considera o jogador local (`LocalPlayer.PlayerObject`) e registra a entrada em `insideTrigger`. Em `Update`, se `insideTrigger` estiver ativo e um dos eixos de empunhadura estiver acima do limiar, o script calcula o deslocamento do ponto de vista da cabeça em relação à posição retornada por `LocalPlayer.CharacterController.GetPosition()`. Em seguida, move o jogador na direção oposta à variação desse deslocamento, pela mesma distância. Como a medição é relativa à posição do jogador, ela não inclui o movimento que o próprio script aplica.

A cada quadro em que o jogador segura a parede, o script zera a velocidade para impedir que a gravidade o faça cair e, em seguida, chama `LocalPlayer.CharacterController.SetPosition(..., false)` e `SignalDiscontinuity()`. A resistência diminui enquanto o jogador segura a parede e se recupera quando ele a solta.

O HUD (`HnFStaminaBar`) acompanha a cabeça a cada `LateUpdate` com `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Como a API não expõe um transform de mão ao qual prender o HUD, a adaptação dispensa a opção `renderOnLeftHand` do original.

## Configuração [#wiring]

1. Adicione à parede de escalada um collider com `IsTrigger = true` e o componente `HnFClimbing`.
2. Crie um GameObject raiz separado para o HUD e adicione `HnFStaminaBar`. Atribua a `currentStaminaOutput` e `maxStaminaOutput` os componentes `Text` no espaço do mundo e, se houver um Animator para o indicador, atribua-o a `staminaGraphicAnimator`. Em seguida, vincule o HUD ao campo `HnFClimbing.staminaBar`.
3. Ajuste `GripThreshold` (0,75 é um bom valor padrão), `MaxStamina` (tempo, em segundos, durante o qual o jogador pode segurar a parede sem soltar) e `StaminaRecoveryRate`.

## Código-fonte [#source]

O código-fonte da adaptação está nos arquivos [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) e [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
