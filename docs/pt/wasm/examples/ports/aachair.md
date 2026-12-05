---
title: Adaptação de AAChair
description: Adaptação de AAChair, de Kamishiro (VRChat Udon), para CVR WASM. Usa assentos do CCK e ajusta a posição do assento pela altura do avatar.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair é uma cadeira do VRChat que ajusta a altura do assento ao avatar com base na posição dos ossos do pé, da perna e da coxa. CVR WASM não tem API para estações nem acesso aos ossos de jogadores remotos. A adaptação usa um `CVRSeat` do CCK, configurado por meio dos UnityEvents do componente, e calcula um deslocamento linear com a altura do jogador local obtida por `Player.GetCurrentHeight()`.

## O que o original faz

1. O jogador clica na cadeira e `Interact()` dispara `UseAttachedStation()`.
2. `OnStationEntered` assume a propriedade, envia a todos um comando para desativar o collider e ativa um parâmetro booleano do `Animator`.
3. A cada `LateUpdate` enquanto o jogador está sentado, o script calcula o menor `y` entre quatro ossos da parte inferior das pernas e o menor `z` entre quatro ossos dos pés. Com esses valores, calcula o deslocamento do assento e define o ponto de entrada da estação.
4. `[UdonSynced]` envia o deslocamento aos jogadores remotos para que vejam o assento na mesma posição.

## Estratégia de adaptação

| Original | Adaptação |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | `CVRSeat` do CCK, com `onEnterSeat` / `onExitSeat` chamando `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (só o valor escalar) |
| Ajuste por osso | Ajuste linear com `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` para sincronizar de novo | Mesmo nome de evento em WASM (um método comum) |

## Configuração

1. Adicione `AutoAdjustSeat` à raiz da cadeira.
2. Adicione um `CVRSeat` do CCK ao mesmo GameObject. Configure o UnityEvent **On Enter Seat** para chamar `AutoAdjustSeat.OnSitClicked` e **On Exit Seat** para chamar `OnStandClicked`. O `CVRSeat` dispara esses eventos apenas no cliente do jogador que se senta ou se levanta. Esse cliente calcula o deslocamento e o envia a todos.
3. Atribua o `Animator` e o transform `enterPoint` (o objeto filho que serve de âncora para o assento).
4. Defina `referenceHeight` com a altura de referência do avatar sentado. `verticalGain` controla quanto o assento desce para avatares mais baixos.

## Código-fonte

O script está em [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Em `OnPlayerJoined`, o jogador com autoridade reenvia o estado atual do assento para sincronizar quem chegou depois. Como `Networking.GetInstanceOwner()` não retorna um jogador real na build atual, cada cliente escolhe por conta própria o jogador com o menor ID de rede em `Player.GetAllPlayers()`. Todos chegam ao mesmo jogador.
