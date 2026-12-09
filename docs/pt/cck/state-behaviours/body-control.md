---
title: "BodyControl"
description: "Comportamento de estado que ativa ou desativa o IK da cabeça, da pelve, dos braços, das pernas e da locomoção do jogador local na entrada ou na saída de um estado do Animator."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

O BodyControl permite que a animação de um avatar assuma o controle de uma parte do corpo. Na entrada ou na saída de um estado, ele ajusta o peso de IK dessa parte no jogador local, de modo que um emote possa mover os braços, uma pose sentada possa manter as pernas no lugar ou uma dança possa suspender os passos da locomoção procedural. Restaure o peso em um estado posterior ou nas tarefas de saída para devolver o controle ao rastreamento.

## Campos [#fields]

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | vazia | Tarefas executadas em `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | vazia | Tarefas executadas em `OnStateExit`. |

Cada parte do corpo pode aparecer uma única vez por lista. O editor só oferece partes que ainda não estão na lista, e `OnValidate` remove duplicatas.

## Campos das tarefas [#task-fields]

Cada entrada é do tipo `ABI.CCK.Components.BodyControlTask`.

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Parte do corpo controlada. Pode ser `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` ou `Locomotion`. |
| `targetWeight` | `float` (0 a 1) | `1` | Peso de IK a aplicar. No menu do Inspector, Enabled grava `1` e Disabled grava `0`. |
| `transitionDuration` | `float` | `0` | A build atual do jogo ignora o campo. |
| `isBlend` | `bool` | `false` | Reservado a um modo de mesclagem oculto no editor. Na build atual, tarefas com `isBlend` ativado não produzem efeito. |

## Efeitos por parte do corpo [#what-each-part-controls]

Os pesos ficam armazenados para o jogador local e são lidos pelo sistema de IK a cada quadro. Uma parte só acompanha o rastreador quando o rastreamento correspondente está ativo e o peso é maior que zero. Com peso `0`, a animação assume o controle.

| Alvo | Efeito com peso `0` |
| --- | --- |
| `Head` | A cabeça deixa de acompanhar o headset por IK. |
| `Pelvis` | A pelve deixa de acompanhar seu rastreador. |
| `LeftArm`, `RightArm` | O braço deixa de acompanhar o controle correspondente. |
| `LeftLeg`, `RightLeg` | A perna deixa de acompanhar o rastreador do pé. |
| `Locomotion` | Os passos procedurais são desativados, de modo que os pés permanecem nas posições definidas pela animação. |

## Entrada e saída [#enter-and-exit]

Na entrada ou na saída de um estado, as tarefas executam na ordem da lista e aplicam os pesos imediatamente. O fim do estado não restaura os pesos automaticamente, por isso uma parte desativada permanece assim até que outra tarefa ou um script a reative. Quando o jogo descarrega o avatar, por exemplo durante uma troca, todos os pesos voltam a `1`, sem afetar o próximo avatar.

Scripts Lua podem escrever nos mesmos pesos com os métodos `SetBodyControl...Weight` da [Player API](/lua/api/player-api). Prevalece o último valor gravado.

## Regras de sincronização [#sync-rules]

O BodyControl só atua quando o Animator está na hierarquia do jogador local, ou seja, no avatar local e no próprio cliente. Em cópias remotas, o comportamento verifica essa condição na primeira execução e fica inativo. Os outros jogadores veem o resultado porque recebem pela rede a pose produzida no cliente local. Como o comportamento é sempre local, ele dispensa a opção Local Only.

## Avatares, props e mundos [#avatars-props-and-worlds]

| Conteúdo | Compatibilidade |
| --- | --- |
| Avatares | Sim, no cliente de quem usa o avatar, no Animator principal ou em qualquer outro Animator do avatar. |
| Props | O Animator de um prop fica fora da hierarquia do jogador local e não atende ao requisito. |
| Mundos | Para alterar esses pesos a partir de um mundo, use a [Player API](/lua/api/player-api) em Lua. |
