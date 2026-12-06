---
title: Adaptação do PlayerPicker
description: Na adaptação do PickingAvatarsUp de Reimajo (VRChat Udon) para o CVR WASM, mensagens de rede fazem com que o jogador pego acompanhe quem o pegou por meio do próprio cliente.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Para pegar outro jogador, o script original mede a distância entre a mão e os ossos do avatar do alvo e teletransporta a origem desse jogador a cada quadro. Como o CVR WASM só permite que cada cliente mova o próprio jogador local, a adaptação inverte a lógica. Quem pega o jogador envia a todos uma mensagem indicando que o alvo está sendo segurado. Ao receber a mensagem, o script no cliente do alvo move o jogador local em direção a quem o pegou. A adaptação preserva o efeito visual da interação dentro dos limites de segurança do CVR WASM.

## Escopo da adaptação [#what-ports-and-what-doesnt]

| Recurso | Foi adaptado? |
| --- | --- |
| Encontrar o jogador mais próximo dentro do raio | Sim, com `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Mover o jogador que foi pego | Sim, por mensagem. O alvo se move com `LocalPlayer.CharacterController.SetPosition()` |
| Lista de permissões | Sim, com uma lista de IDs de usuário separados por vírgulas |
| Verificar a distância da mão até os ossos | Não. A API não expõe os ossos de jogadores remotos. A adaptação usa o ponto de vista como aproximação |
| Suporte legado a chão simulado | Não é necessário no CVR |
| Geração excessiva de logs e eventos | Ficou de fora |

## Estratégia de adaptação [#port-strategy]

O script usa duas mensagens de rede, uma para iniciar o movimento e outra para encerrá-lo.

| Marcador | Pacote de dados | Direção | Efeito no destinatário |
| --- | --- | --- | --- |
| `MSG_HOLD` | ID de rede do alvo | De quem pega para o alvo | O alvo define `beingHeld = true` e passa a se mover por conta própria |
| `MSG_RELEASE` | ID de rede do alvo | De quem pega para o alvo | O alvo define `beingHeld = false` e deixa de se mover por conta própria |

No cliente do alvo, `LateUpdate` move o jogador local até o transform de quem o pegou a cada quadro. Para isso, o método zera a velocidade, chama `SetPosition` e, em seguida, `SignalDiscontinuity`. Como o movimento só é aplicado no cliente do alvo, a operação dispensa autoridade entre clientes.

## Controle do movimento pelo cliente do alvo [#why-the-inversion-matters]

No original, o cliente de quem pega outro jogador também aplica o movimento. Como `LocalPlayer.CharacterController` só move o jogador local do cliente que executa a chamada no CVR, aplique a mesma inversão a qualquer mecânica em que um jogador mova outro. A página [Rede](../../networking.md) detalha o modelo de troca de mensagens.

## Configuração dos componentes [#wiring]

1. Adicione `PlayerPicker` a um volume de gatilho para pegar jogadores ou à raiz de um prop que o jogador segura na mão.
2. Vincule as ações de um botão do CCK ou do volume de gatilho a `OnGrabClicked()` e `OnReleaseClicked()`.
3. Como o script de mundo é executado em todos os clientes, a cópia de `PlayerPicker` no cliente do alvo já recebe a mensagem e move o jogador local, sem configuração adicional.
4. Deixe `whitelist` vazio para que qualquer jogador possa pegar outros jogadores ou informe os IDs de usuário autorizados, separados por vírgulas. A verificação da lista de permissões chama `GetUserId()`, que retorna um GUID zerado enquanto a permissão de mundo `AccessUserIdentity` não for concedida. Solicite a permissão uma vez na inicialização (consulte [Permissões de mundo](../../world-permissions.md)) ou deixe a lista vazia.

## Código-fonte [#source]

O arquivo [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs) contém o script completo.
