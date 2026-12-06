---
title: Adaptação do AAChair
description: Adaptação para CVR WASM do AAChair, de Kamishiro (VRChat Udon), que substitui as estações por assentos do CCK e usa a altura do avatar para ajustar o assento.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

A cadeira AAChair, do VRChat, ajusta a altura do assento ao avatar com base na posição dos ossos do pé, da parte inferior da perna e da coxa. Como o CVR WASM não oferece uma API para estações nem acesso aos ossos de jogadores remotos, a adaptação usa um `CVRSeat` do CCK no lugar da estação e configura a interação por meio dos UnityEvents do componente. Para ajustar o assento, calcula um deslocamento linear a partir da altura do jogador local, obtida com `Player.GetCurrentHeight()`.

## Funcionamento do AAChair original [#what-the-original-does]

1. Quando o jogador clica na cadeira, `Interact()` chama `UseAttachedStation()`.
2. Em `OnStationEntered`, o script assume a propriedade, envia a todos o comando para desativar o collider e ativa um parâmetro booleano do `Animator`.
3. Enquanto o jogador permanece sentado, a cada `LateUpdate` o script calcula o menor valor de `y` entre quatro ossos da parte inferior das pernas e o menor valor de `z` entre quatro ossos dos pés. A partir desses valores, o script calcula o deslocamento do assento e ajusta o ponto de entrada da estação.
4. Por meio de `[UdonSynced]`, os clientes remotos recebem o deslocamento e exibem o assento na mesma posição.

## Estratégia de adaptação [#port-strategy]

| Original | Adaptação |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | `CVRSeat` do CCK, com `onEnterSeat` / `onExitSeat` chamando `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (só o valor escalar) |
| Ajuste por osso | Ajuste linear com `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` para sincronizar de novo | Mesmo nome de evento em WASM (um método comum) |

## Configuração [#wiring]

1. No GameObject raiz da cadeira, adicione `AutoAdjustSeat`.
2. No mesmo GameObject, adicione um `CVRSeat` do CCK e configure os UnityEvents para que **On Enter Seat** chame `AutoAdjustSeat.OnSitClicked` e **On Exit Seat** chame `OnStandClicked`. Como o `CVRSeat` só dispara esses eventos no cliente do jogador que se senta ou se levanta, cabe a esse cliente calcular o deslocamento e enviá-lo a todos.
3. Atribua as referências ao `Animator` e ao transform `enterPoint`, que corresponde ao GameObject filho usado como âncora do assento.
4. Em `referenceHeight`, informe a altura considerada ideal para o avatar sentado. O valor de `verticalGain` determina quanto o assento desce para avatares mais baixos.

## Código-fonte [#source]

O script [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs) faz o jogador com autoridade reenviar o estado atual do assento em `OnPlayerJoined`, para que quem entra depois veja o assento na mesma posição. Como `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo, cada cliente determina a autoridade por conta própria. Todos escolhem o mesmo jogador, aquele com o menor ID de rede em `Player.GetAllPlayers()`.
