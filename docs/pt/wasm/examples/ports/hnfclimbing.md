---
title: Adaptação do HnFClimbing
description: Adaptação do HnFClimbing de HeroesNFools (VRChat Udon) para CVR WASM, com escalada pelo botão de empunhadura, controlada pelos eixos de empunhadura de CVRInput e pelo ponto de vista da cabeça.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing permite que jogadores em VR escalem paredes segurando-as. O script detecta o acionamento da empunhadura do controle e usa a mão que começou a segurar a parede como referência para o movimento do jogador. O CVR WASM expõe os eixos de empunhadura (`CVRInput.GripLeft`, `CVRInput.GripRight`), mas não os transforms das mãos. A adaptação usa o ponto de vista da cabeça (`Player.GetViewPoint()`) como aproximação da posição da mão e move o jogador por meio de `LocalPlayer.CharacterController`. O recurso que permite agarrar outros jogadores ficou de fora porque requer acesso aos ossos de jogadores remotos.

## Compatibilidade dos recursos [#what-ports-and-what-doesnt]

| Recurso | Compatibilidade |
| --- | --- |
| Detecção da empunhadura | Sim, com `CVRInput.GripLeft` / `GripRight` |
| Detecção do gatilho da parede | Sim, com `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Movimento do jogador enquanto segura a parede | Parcial. Usa o ponto de vista da cabeça como referência no lugar da mão e move o jogador com `LocalPlayer.CharacterController.SetPosition`. |
| Barra de resistência e recuperação | Sim. Depende apenas de cálculos numéricos. |
| HUD preso à mão | Parcial. Fica preso à cabeça, pois os transforms das mãos não estão disponíveis. |
| Sincronização da escala do jogador | Parcial. O CVR não tem um evento de alteração da escala do avatar. |
| Agarrar outros jogadores pelos ossos | Não. Não há acesso aos ossos de jogadores remotos. |
| Ajuste da altura do pulo | Possível com `LocalPlayer.CharacterController.SetJumpImpulse`, mas não incluído na adaptação. |

## Estratégia de adaptação [#port-strategy]

`OnPlayerTriggerEnter(Player player)` é disparado no comportamento da parede quando qualquer jogador entra no volume de gatilho. O script considera apenas o jogador local (`LocalPlayer.PlayerObject`) e registra a entrada em `insideTrigger`. Em `Update`, enquanto `insideTrigger` estiver ativo e um eixo de empunhadura estiver acima do limite, o script mede a posição do ponto de vista da cabeça em relação a `LocalPlayer.CharacterController.GetPosition()` e move o jogador no sentido oposto à variação desse deslocamento, pela mesma distância. A medição relativa à posição do jogador exclui da diferença o movimento aplicado pelo próprio script.

A cada quadro em que o jogador segura a parede, o script zera a velocidade para impedir que a gravidade o faça cair e chama `LocalPlayer.CharacterController.SetPosition(..., false)` e `SignalDiscontinuity()`. A resistência diminui enquanto o jogador segura a parede e se recupera quando ele a solta.

O HUD (`HnFStaminaBar`) acompanha a cabeça a cada `LateUpdate` com `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. A opção `renderOnLeftHand` do original ficou de fora porque não há um transform de mão ao qual prender o HUD.

## Configuração [#wiring]

1. Adicione à parede de escalada um collider com `IsTrigger = true` e o componente `HnFClimbing`.
2. Crie uma raiz separada para o HUD com `HnFStaminaBar`. Atribua `currentStaminaOutput` e `maxStaminaOutput` (componentes `Text` no espaço do mundo) e, se houver um Animator para o indicador, atribua-o a `staminaGraphicAnimator`. Em seguida, arraste o HUD para `HnFClimbing.staminaBar`.
3. Ajuste `GripThreshold` (0,75 é um bom valor padrão), `MaxStamina` (tempo em segundos durante o qual é possível segurar a parede sem soltar) e `StaminaRecoveryRate`.

## Teste [#test-it]

O script de escalada é destinado a mundos. Use Build & Test no builder do CCK e teste em VR. Entre no volume de gatilho da parede, pressione a empunhadura do controle acima do limite e mova a cabeça para baixo. O jogador sobe pela parede. A barra de resistência diminui enquanto a parede é segurada e se recupera ao soltá-la. Quando a resistência acaba, o jogador cai.

## Código-fonte [#source]

A adaptação está em [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) e [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
