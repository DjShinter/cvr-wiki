---
title: Adaptação do PlayerPicker
description: "Adaptação do PickingAvatarsUp de Reimajo de VRChat Udon para ChilloutVR WASM, em que o jogador segurado acompanha quem o pegou por mensagens de rede."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

No script original, um jogador pode pegar outro após uma verificação da distância da mão até os ossos do avatar. A origem do jogador pego é então teletransportada a cada quadro. Como o CVR WASM só permite que cada cliente mova o próprio jogador local, a adaptação inverte esse processo. Quem pega o jogador envia a todos uma mensagem indicando que o alvo está sendo segurado. O script do alvo o move em direção a quem o pegou, no cliente do próprio alvo. Assim, a interação continua parecendo que um jogador pegou o outro e respeita os limites de segurança.

## Escopo da adaptação [#what-ports-and-what-doesnt]

| Recurso | Pode ser adaptado? |
| --- | --- |
| Localizar o jogador mais próximo dentro do raio | Sim, com `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Mover o jogador pego | Sim, por mensagem. O alvo se move com `LocalPlayer.CharacterController.SetPosition()` |
| Lista de permissões | Sim, com uma lista de IDs de usuário separados por vírgulas |
| Verificação da distância entre a mão e os ossos | Não, os ossos de jogadores remotos não estão disponíveis. O ponto de vista serve como aproximação |
| Suporte legado a chão simulado | Não, é desnecessário no CVR |
| Geração excessiva de logs e eventos | Não, ficou de fora da adaptação |

## Estratégia de adaptação [#port-strategy]

A adaptação usa duas mensagens de rede.

| Marcador | Dados da mensagem | Direção | Efeito no destinatário |
| --- | --- | --- | --- |
| `MSG_HOLD` | ID de rede do alvo | De quem pega para o alvo | O alvo define `beingHeld = true` e começa a se mover por conta própria |
| `MSG_RELEASE` | ID de rede do alvo | De quem pega para o alvo | O alvo define `beingHeld = false` e para de se mover por conta própria |

No cliente do alvo, `LateUpdate` move o jogador local até a posição do objeto `PlayerPicker` a cada quadro, zerando a velocidade antes de chamar `SetPosition` e `SignalDiscontinuity`. Como só esse cliente aplica o movimento, não há autoridade de um cliente sobre o outro.

## Controle do movimento pelo cliente do alvo [#why-the-inversion-matters]

O original move o jogador segurado a partir do cliente de quem o pegou. No CVR, porém, `LocalPlayer.CharacterController` só move o jogador do cliente que executa a chamada. A mesma inversão é necessária em qualquer mecânica em que um jogador mova outro. A página [Rede](../../networking.md) explica em detalhes o modelo de troca de mensagens.

## Configuração dos componentes [#wiring]

1. Adicione `PlayerPicker` a um objeto do mundo que o jogador possa carregar, como um `CVR Pickup Object` com um `CVR Object Sync`. O jogador segurado é movido até a posição desse objeto no próprio cliente a cada quadro. Por isso, o objeto precisa se mover em todos os clientes, o que o Object Sync garante enquanto alguém o segura.
2. Adicione um `CVR Interactable` ao mesmo objeto (ou use um `Button` da interface) e configure a operação Method Call de uma ação para chamar `PlayerPicker.OnGrabClicked` e a de outra para chamar `OnReleaseClicked`, por exemplo, nos gatilhos On Pickup Use Down e On Pickup Use Up. Mantenha Broadcast Type em Local Not Networked para que só o cliente de quem pega execute as ações.
3. Não é necessária nenhuma configuração adicional para o destinatário. O script de mundo é executado em todos os clientes, de modo que a cópia de `PlayerPicker` do alvo recebe a mensagem e move o jogador local.
4. Deixe `whitelist` vazio para permitir que qualquer jogador use a interação ou preencha o campo com IDs de usuário separados por vírgulas. A verificação da lista de permissões chama `GetUserId()`, que retorna um GUID zerado enquanto o usuário não conceder a permissão de mundo `AccessUserIdentity`. Solicite essa permissão uma vez na inicialização (consulte [Permissões de mundo](../../world-permissions.md)) ou deixe a lista vazia.

## Teste [#test-it]

O PlayerPicker é um script de mundo e precisa de dois jogadores. Envie o mundo e entre na mesma instância com dois clientes. Segure o objeto `PlayerPicker` a uma distância da cabeça do outro jogador que esteja dentro do valor de `Grab Radius` (1 m por padrão) e pressione o botão para pegá-lo. A distância é medida a partir do objeto. No outro cliente, o jogador é movido até o objeto a cada quadro, acompanhando-o enquanto ele é carregado. Acione o botão para soltá-lo e o movimento cessa. Caso `whitelist` esteja preenchido, confirme que um jogador fora da lista não consegue pegar ninguém.

## Código-fonte [#source]

O script completo está em [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
