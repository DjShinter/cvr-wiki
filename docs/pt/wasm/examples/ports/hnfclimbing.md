---
title: Adaptação de HnFClimbing
description: Adaptação de HnFClimbing, de HeroesNFools (VRChat Udon), para CVR WASM. Usa os eixos de empunhadura de CVRInput e o ponto de vista da cabeça para escalar paredes.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

No HnFClimbing, jogadores em VR escalam paredes apertando a empunhadura do controle. O script detecta a entrada e usa a mão que iniciou a pega como âncora para o movimento do jogador. CVR WASM expõe os eixos de empunhadura (`CVRInput.GripLeft`, `CVRInput.GripRight`), mas não os transforms das mãos. Por isso, a adaptação usa o ponto de vista da cabeça (`Player.GetViewPoint()`) como aproximação da posição da mão e move o jogador com `LocalPlayer.CharacterController`. A opção de agarrar outro jogador ficou de fora porque exige acesso aos ossos de jogadores remotos.

## O que pode ser adaptado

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

## Estratégia de adaptação

`OnPlayerTriggerEnter(Player player)` é disparado no comportamento da parede quando qualquer jogador entra no gatilho. O script só considera o jogador local (`LocalPlayer.PlayerObject`) e registra a entrada em `insideTrigger`. Em `Update`, enquanto `insideTrigger` está ativo e um eixo de empunhadura está acima do limiar, o script mede o deslocamento do ponto de vista da cabeça em relação a `LocalPlayer.CharacterController.GetPosition()`. Em seguida, move o jogador na direção oposta à variação desse deslocamento, pela mesma distância. Como a medição é relativa ao jogador, o movimento causado pelo próprio script fica fora do cálculo.

A cada quadro em que você segura a parede, o script zera a velocidade para evitar que a gravidade puxe você para baixo. Depois, chama `LocalPlayer.CharacterController.SetPosition(..., false)` e `SignalDiscontinuity()`. A resistência diminui enquanto você segura a parede e se recupera quando você solta.

O HUD (`HnFStaminaBar`) acompanha a cabeça a cada `LateUpdate` com `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. A opção `renderOnLeftHand` do original ficou de fora porque não há um transform de mão ao qual prender o HUD.

## Configuração

1. Na parede escalável, coloque um collider com `IsTrigger = true` e adicione `HnFClimbing`.
2. Crie uma raiz separada para o HUD com `HnFStaminaBar`. Atribua `currentStaminaOutput` e `maxStaminaOutput` (componentes `Text` no espaço do mundo) e, se houver, `staminaGraphicAnimator`. Em seguida, atribua o HUD a `HnFClimbing.staminaBar`.
3. Ajuste `GripThreshold` (0,75 é um bom valor inicial), `MaxStamina` (segundos que o jogador pode segurar a parede sem soltar) e `StaminaRecoveryRate`.

## Código-fonte

A adaptação usa os scripts [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) e [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
