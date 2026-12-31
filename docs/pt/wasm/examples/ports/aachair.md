---
title: Adaptação do AAChair
description: Adaptação do AAChair de Kamishiro (VRChat Udon) para CVR WASM. Usa assentos do CCK no lugar das estações e ajusta o assento pela altura do avatar em vez da posição dos ossos.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair é uma cadeira do VRChat que ajusta a altura do assento ao avatar a partir da posição dos ossos do pé, da parte inferior da perna e da coxa. Como o CVR WASM não oferece uma API para estações nem acesso aos ossos de jogadores remotos, a adaptação usa uma ação Sit At Position do CVR Interactable no lugar da estação. Os eventos do assento chamam o script, que calcula um deslocamento linear com base na altura do jogador local, obtida por `Player.GetCurrentHeight()`, em vez de calcular a posição pelos ossos.

## Funcionamento do original [#what-the-original-does]

1. O jogador clica na cadeira e `Interact()` aciona `UseAttachedStation()`.
2. `OnStationEntered` assume a propriedade, envia a todos o comando "disable collider" e ativa um parâmetro booleano do `Animator`.
3. Enquanto o jogador está sentado, a cada `LateUpdate` o script calcula o menor valor de `y` entre quatro ossos da parte inferior das pernas e de `z` entre quatro ossos dos pés, converte os valores em um deslocamento do assento e ajusta o ponto de entrada da estação.
4. `[UdonSynced]` envia o deslocamento aos clientes remotos, para que todos vejam o assento na mesma posição.

## Estratégia de adaptação [#port-strategy]

| Original | Adaptação |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Ação Sit At Position do CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (apenas o valor escalar) |
| Ajuste por osso | Ajuste linear: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` para sincronizar novamente | Mesmo nome de evento em WASM (método comum) |

## Configuração [#wiring]

1. Adicione `AutoAdjustSeat` à raiz da cadeira.
2. Adicione um collider e um `CVR Interactable` à cadeira. Configure um gatilho On Interact Down com uma ação Sit At Position, defina Sitting Location da ação como o objeto filho `enterPoint` e vincule o evento On Enter Seat a `AutoAdjustSeat.OnSitClicked` e On Exit Seat a `OnStandClicked`. O assento acompanha Sitting Location, de modo que o jogador sentado se move junto com `enterPoint` quando o script o desloca. Os dois eventos só são executados no cliente do jogador que se senta ou se levanta. Esse cliente calcula o deslocamento e o envia a todos.
3. Atribua o `Animator` e o transform `enterPoint` (o objeto filho definido como Sitting Location).
4. Em `referenceHeight`, informe a altura considerada ideal para o avatar sentado. `verticalGain` controla quanto o assento desce para avatares mais baixos.

## Teste [#test-it]

O script da cadeira é destinado a mundos. Envie o mundo e entre nele com dois clientes, pois a posição do assento é enviada a todos.

1. Sente-se na cadeira com o primeiro cliente. O assento sobe ou desce conforme a altura do avatar, e o segundo cliente vê a mesma posição.
2. Levante-se. O assento volta à posição de repouso nos dois clientes.
3. Faça outro cliente entrar enquanto alguém estiver sentado. Ele recebe a posição atual do assento de quem tem autoridade.

## Código-fonte [#source]

O script está em [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Nele, quem tem autoridade reenvia o estado atual do assento a todos em `OnPlayerJoined`, de modo que quem entra depois veja a mesma posição. Como `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo, cada cliente escolhe por conta própria quem tem autoridade: o jogador com o menor ID de rede em `Player.GetAllPlayers()`, que é o mesmo em todos os clientes.
