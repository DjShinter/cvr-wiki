---
title: "Comportamentos de estado"
description: "Comportamentos de estado do Animator incluídos no CCK, Animator Driver, BodyControl e StateMachineCallbackSender, e as regras que eles compartilham."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Comportamentos de estado são scripts associados a um estado ou a uma submáquina de estados de um Animator Controller. Eles executam na entrada ou na saída do estado e servem para ações que precisam ocorrer uma vez por transição. Como fazem parte do controlador, esses scripts dispensam a associação a um GameObject.

Para adicionar um comportamento, abra o controlador na janela Animator do Unity, selecione um estado e clique em Add Behaviour no Inspector. Um comportamento associado a uma submáquina se aplica a todos os estados dela.

## Comportamentos do CCK [#behaviours-in-the-cck]

O CCK inclui três comportamentos de estado. Todos pertencem ao namespace `ABI.CCK.Components` e são compilados em `Assembly-CSharp.dll`.

| Comportamento | Função | Avatares | Props | Mundos |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Define, copia, sorteia ou calcula parâmetros do Animator na entrada e na saída. | sim | sim | sim |
| [BodyControl](/cck/state-behaviours/body-control) | Ativa ou desativa o IK da cabeça, da pelve, dos braços, das pernas e da locomoção do jogador local. | apenas para quem usa o avatar | não | não |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Encaminha eventos de entrada e saída a um CVR Interactable ou script Lua. | receptores Lua | sim | sim |

O componente [CVR Animator Driver](/cck/components/cvr-animator-driver) fica em um GameObject e copia 16 valores animados de ponto flutuante para outros componentes Animator a cada quadro. Já o comportamento de estado Animator Driver fica em um estado e executa uma lista de tarefas de parâmetros uma vez na entrada e uma vez na saída.

## Entrada e saída [#enter-and-exit]

O jogo usa os callbacks `OnStateEnter` e `OnStateExit` do Unity. O Unity chama a entrada assim que começa a transição para o novo estado e só chama a saída quando a transição termina. Portanto, durante a transição, a entrada do novo estado já ocorreu, mas a saída do anterior ainda está pendente. Considere essa ordem quando dois estados escrevem no mesmo parâmetro.

## Classificação do Animator [#which-animator-is-running]

Na primeira execução, Animator Driver e StateMachineCallbackSender identificam o tipo de Animator ao qual estão associados. Os dois fazem as verificações na mesma ordem.

| Tipo | Critério do jogo |
| --- | --- |
| Avatar local | Animator principal do avatar do jogador local. |
| Avatar remoto | Animator principal da cópia do avatar de outro jogador no cliente local. |
| Prop | Animator em qualquer ponto da hierarquia abaixo de um `CVRSpawnable`. |
| Outro | Demais componentes Animator, incluindo os de mundos e os secundários de avatares. |

A opção Local Only só se aplica aos tipos avatar remoto e prop. Com a opção ativada, o comportamento associado ao Animator principal de um avatar só roda no cliente de quem usa o avatar, e o de um prop só roda no cliente de quem colocou o prop na cena. Nos demais componentes Animator, inclusive os de mundos e os secundários de avatares, o comportamento ignora Local Only e roda em todos os clientes que têm esse Animator.

O BodyControl só atua quando o Animator está na hierarquia do jogador local.

## Tópicos relacionados [#related]

A página [Escrita de parâmetros](/avatars/parameter-setters) descreve os outros mecanismos que escrevem nos parâmetros do avatar. A página [Parâmetros do Animator](/avatars/animator-parameters) lista os parâmetros principais que o jogo mantém como somente leitura.
