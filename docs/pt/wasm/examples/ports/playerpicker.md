---
title: Adaptação de PlayerPicker
description: Adaptação de PickingAvatarsUp (VRChat Udon), de Reimajo, para CVR WASM. O jogador que foi pego recebe mensagens de rede e se move sozinho para acompanhar quem o pegou.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

O original pega outro jogador verificando a distância da mão até os ossos do avatar dele e teletransporta a origem desse jogador a cada quadro. No CVR WASM, cada cliente só pode mover o próprio jogador local, então a adaptação inverte a lógica. Quem pega envia a todos uma mensagem avisando que está segurando o alvo. O script do alvo o move em direção a quem o pegou, no próprio cliente do alvo. Assim, o efeito de pegar outro jogador respeita os limites de segurança.

## O que pôde ser adaptado

| Recurso | Foi adaptado? |
| --- | --- |
| Encontrar o jogador mais próximo dentro do raio | Sim, com `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Mover o jogador que foi pego | Sim, por mensagem. O alvo se move com `LocalPlayer.CharacterController.SetPosition()` |
| Lista de permissões | Sim, com uma lista de IDs de usuário separados por vírgulas |
| Verificar a distância da mão até os ossos | Não. A API não expõe os ossos de jogadores remotos. A adaptação usa o ponto de vista como aproximação |
| Suporte legado a chão simulado | Não é necessário no CVR |
| Geração excessiva de logs e eventos | Ficou de fora |

## Estratégia de adaptação

A adaptação usa duas mensagens de rede.

| Marcador | Pacote de dados | Direção | Efeito no destinatário |
| --- | --- | --- | --- |
| `MSG_HOLD` | ID de rede do alvo | De quem pega para o alvo | O alvo define `beingHeld = true` e passa a se mover por conta própria |
| `MSG_RELEASE` | ID de rede do alvo | De quem pega para o alvo | O alvo define `beingHeld = false` e deixa de se mover por conta própria |

No cliente do alvo, `LateUpdate` move o próprio jogador até o transform de quem o pegou a cada quadro. Primeiro zera a velocidade, depois chama `SetPosition` e `SignalDiscontinuity`. Só o cliente do alvo faz isso, então nenhum cliente precisa de autoridade sobre outro.

## Por que inverter a lógica

No original, o movimento parte do cliente de quem pegou o jogador. No CVR, `LocalPlayer.CharacterController` só move o jogador do cliente que executa a chamada. Sempre que um jogador precisar mover outro, inverta a lógica do mesmo jeito. A página [Rede](../../networking.md) explica como essas mensagens funcionam.

## Como conectar os componentes

1. Adicione `PlayerPicker` a um volume de gatilho para pegar jogadores ou à raiz de um prop de mão.
2. Conecte um botão do CCK (ou o volume de gatilho) a `OnGrabClicked()` e `OnReleaseClicked()`.
3. No lado de quem recebe, nenhuma configuração extra é necessária. O script de mundo roda em todos os clientes, então a cópia de `PlayerPicker` do alvo recebe a mensagem e move o próprio jogador.
4. Deixe `whitelist` vazio para permitir todos os jogadores ou preencha o campo com IDs de usuário separados por vírgulas. A verificação da lista de permissões chama `GetUserId()`, que retorna um GUID composto só de zeros se o usuário ainda não concedeu a permissão de mundo `AccessUserIdentity`. Você pode solicitar essa permissão uma vez na inicialização (veja [Permissões de mundo](../../world-permissions.md)) ou deixar a lista vazia.

## Código-fonte

O script completo está em [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
