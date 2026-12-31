---
title: "BodyControl"
description: "Comportamento de estado que ativa ou desativa o IK da cabeça, da pelve, dos braços, das pernas e da locomoção do jogador local ao entrar ou sair de um estado do Animator."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

O BodyControl permite que a animação do avatar controle uma parte do corpo em vez do rastreamento. Ao entrar ou sair de um estado, o comportamento define o peso de IK de uma parte do corpo do jogador local. Assim, um emote pode movimentar os braços, uma pose sentada pode manter as pernas no lugar e uma dança pode impedir que a locomoção movimente os pés para dar passos. Restaure o peso em um estado posterior ou nas tarefas de saída para devolver o controle ao rastreamento.

## Campos [#fields]

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | vazia | Tarefas executadas ao entrar no estado. |
| `ExitTasks` | `List<BodyControlTask>` | vazia | Tarefas executadas ao sair do estado. |

Cada parte do corpo pode aparecer no máximo uma vez em cada lista. O editor oferece apenas as partes ainda ausentes da lista e remove entradas duplicadas.

## Campos das tarefas [#task-fields]

Cada entrada das duas listas tem os seguintes campos.

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Parte do corpo: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` ou `Locomotion`. |
| `targetWeight` | `float` (0 a 1) | `1` | Peso de IK a aplicar. O Inspector apresenta um menu de seleção no qual Enabled grava `1` e Disabled grava `0`. |
| `transitionDuration` | `float` | `0` | A build atual do jogo não usa este campo. |
| `isBlend` | `bool` | `false` | Reservado para um modo de mesclagem que o editor mantém oculto. Na build atual do jogo, uma tarefa com `isBlend` ativado não tem efeito. |

## Efeitos por parte do corpo [#what-each-part-controls]

O sistema de IK lê a cada quadro os pesos armazenados para o jogador local. Uma parte do corpo só acompanha o rastreador quando o rastreamento dessa parte está ativo e o peso é maior que zero. Com peso `0`, a animação assume o controle.

| Alvo | Efeito com peso `0` |
| --- | --- |
| `Head` | A cabeça deixa de seguir o headset por IK. |
| `Pelvis` | A pelve deixa de seguir o rastreador correspondente. |
| `LeftArm`, `RightArm` | O braço deixa de se posicionar de acordo com o controle físico correspondente. |
| `LeftLeg`, `RightLeg` | A perna deixa de acompanhar o rastreador do pé. |
| `Locomotion` | Os passos procedurais ficam desativados, de modo que os pés permanecem onde a animação os posiciona. |

## Entrada e saída [#enter-and-exit]

Ao entrar ou sair do estado, o jogo executa as tarefas na ordem da lista e define os pesos imediatamente. O encerramento do estado não restaura os pesos por conta própria. Uma parte desativada continua assim até que outra tarefa ou um script a reative. Quando o jogo descarrega o avatar, por exemplo em uma troca de avatar, todos os pesos voltam a `1`, evitando que um peso alterado permaneça no próximo avatar.

Scripts Lua também podem alterar esses pesos pelos métodos `SetBodyControl...Weight` da [Player API](/lua/api/player-api). Vale o último valor gravado.

## Regras de sincronização [#sync-rules]

O BodyControl só atua quando o Animator está abaixo do jogador local na hierarquia, ou seja, no avatar local em seu próprio cliente. Nos clientes dos demais jogadores, o comportamento verifica essa condição na primeira execução e depois não faz nada. Mesmo assim, os outros jogadores veem o resultado, pois a pose do avatar muda no cliente de quem o usa e eles recebem essa pose. O comportamento é sempre local, por isso não há opção Local Only.

## Avatares, props e mundos [#avatars-props-and-worlds]

| Conteúdo | Compatibilidade |
| --- | --- |
| Avatares | Sim, para quem usa o avatar, no Animator principal ou em qualquer outro Animator do avatar. |
| Props | Não. O Animator de um prop não está abaixo do jogador local na hierarquia. |
| Mundos | Não. Para alterar esses pesos a partir de um mundo, use a [Player API](/lua/api/player-api) em Lua. |
