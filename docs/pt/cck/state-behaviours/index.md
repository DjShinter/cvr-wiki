---
title: "Comportamentos de estado"
description: "Os StateMachineBehaviours que o CCK fornece para estados do Animator: Animator Driver, BodyControl e StateMachineCallbackSender, com as regras que têm em comum."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Comportamentos de estado são scripts associados a um estado ou a uma submáquina de estados de um Animator Controller, em vez de um GameObject. A execução ocorre quando o Animator entra ou sai desse estado, o que permite implementar ações que devem ocorrer uma vez por transição, em vez de a cada quadro.

Para adicionar um comportamento, abra o controlador na janela Animator do Unity, selecione um estado e clique em Add Behaviour no Inspector. Quando associado a uma submáquina, o comportamento se aplica a todos os estados que ela contém.

## Comportamentos do CCK [#behaviours-in-the-cck]

O CCK oferece três comportamentos de estado.

| Comportamento | Função | Avatares | Props | Mundos |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Atribui, copia, sorteia ou calcula valores de parâmetros do Animator na entrada e na saída. | sim | sim | sim |
| [BodyControl](/cck/state-behaviours/body-control) | Ativa ou desativa o IK da cabeça, da pelve, dos braços, das pernas e da locomoção do jogador local. | apenas para quem usa o avatar | não | não |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Encaminha os eventos de entrada e saída para um CVR Interactable ou script Lua. | receptores Lua | sim | sim |

O comportamento de estado Animator Driver é diferente do componente [CVR Animator Driver](/cck/components/cvr-animator-driver). O componente fica em um GameObject e copia os valores de 16 slots animados de ponto flutuante para outros componentes Animator a cada quadro. O comportamento fica em um estado do Animator e executa uma lista de tarefas de parâmetros uma vez na entrada e outra na saída.

## Entrada e saída [#enter-and-exit]

Os comportamentos são executados quando o Unity entra e sai do estado. A entrada ocorre no início da transição para o estado, e a saída ocorre ao terminar a transição para fora dele. Assim, durante uma transição, o evento de entrada do estado novo já ocorreu, mas o de saída do estado anterior ainda não. Considere essa ordem quando dois estados alteram o mesmo parâmetro.

## Classificação do Animator [#which-animator-is-running]

Quando são acionados pela primeira vez, Animator Driver e StateMachineCallbackSender identificam o tipo de Animator ao qual estão associados, seguindo esta ordem.

| Tipo | Componentes Animator correspondentes |
| --- | --- |
| Avatar local | Animator principal do avatar do jogador local. |
| Avatar remoto | Animator principal de um avatar de outro jogador no cliente local. |
| Prop | Animator em qualquer ponto abaixo de um `CVRSpawnable` na hierarquia. |
| Outro | Todos os demais, incluindo os componentes Animator de mundos e os secundários de qualquer avatar. |

A opção Local Only só tem efeito nos tipos avatar remoto e prop. No caso de um avatar remoto, impede a execução do comportamento nos clientes dos demais jogadores, permitindo-a apenas para quem usa o avatar. No caso de um prop, permite a execução apenas no cliente de quem colocou o prop na cena. Em qualquer outro Animator, incluindo os de mundos e os secundários de avatares, a opção Local Only é ignorada e o comportamento é executado em todos os clientes que têm o Animator.

O BodyControl verifica apenas se o Animator está abaixo do jogador local na hierarquia e só atua nesse caso.

## Tópicos relacionados [#related]

Consulte [Escrita de parâmetros](/avatars/parameter-setters) para conhecer os demais mecanismos de alteração de parâmetros de avatar e [Parâmetros do Animator](/avatars/animator-parameters) para consultar os parâmetros principais que o jogo mantém como somente leitura.
