---
title: "StateMachineCallbackSender"
description: "Comportamento de estado que encaminha eventos de entrada e saída de estados do Animator a um CVR Interactable ou script Lua encontrado por um caminho relativo ao Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

O StateMachineCallbackSender permite que um estado do Animator acione lógica externa ao Animator. Quando ocorre a entrada ou a saída do estado, o comportamento notifica um receptor abaixo do Animator na hierarquia, que pode ser um [CVR Interactable](/cck/components/cvr-interactable) ou um script Lua. Use-o para executar ações do componente interativo ou código Lua em um momento específico da animação, como quando uma porta termina de abrir ou um estado de temporização chega ao fim.

## Campos [#fields]

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Omite o callback nas cópias remotas de um avatar e nos props colocados na cena por outros jogadores. Consulte [Regras de sincronização](#sync-rules). |
| `receiverPath` | `string` | vazio | Caminho do GameObject do Animator até o receptor, localizado por `Transform.Find`. |

O Inspector apresenta um campo para selecionar um objeto ao lado do caminho. Arraste o objeto receptor para esse campo e o CCK preenche o caminho relativo. Por ser relativo, o caminho continua funcionando independentemente de como o controlador é compartilhado entre objetos.

## Receptores [#receivers]

O receptor precisa ser um dos dois componentes do CCK descritos a seguir. Qualquer `MonoBehaviour` personalizado é removido quando o conteúdo é carregado, e scripts WASM da build com suporte a scripts não recebem eventos de máquina de estados. Para reagir a um estado em um script de mundo ou prop, consulte o estado em `Update` com `Animator.GetCurrentAnimatorStateInfo`, ou use um [Animator Driver](/cck/state-behaviours/animator-driver) para definir um parâmetro que o script leia com `GetBool` ou `GetFloat`.

| Receptor | Comportamento |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | As ações com o gatilho On State Machine Enter ou On State Machine Exit são executadas. O campo State Tag da ação filtra pela tag do estado. Deixe-o vazio para reagir a qualquer estado. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | O comportamento chama a função de evento `OnStateMachineEnter(animator, stateInfo, layerIndex)` ou `OnStateMachineExit(...)` do script. Consulte [Eventos Lua](/lua/api/events). |

O emissor usa o primeiro componente receptor encontrado no objeto de destino.

## Entrada e saída [#enter-and-exit]

O emissor busca o receptor uma única vez, no primeiro evento de entrada ou saída do estado. Se não houver um CVR Interactable ou CVR Lua Client Behaviour em `receiverPath` nesse momento, o emissor deixa de enviar eventos para esse Animator e não repete a busca. Garanta que o receptor exista antes da primeira execução do estado, mesmo que esteja inativo. A partir da busca, todos os eventos de entrada e saída seguem para o mesmo receptor.

## Regras de sincronização [#sync-rules]

O emissor encaminha as chamadas de forma independente em cada cliente, sem enviar dados pela rede. O encaminhamento depende do tipo de Animator (consulte [Comportamentos de estado](/cck/state-behaviours/)) e da opção Local Only.

| Animator | Local Only ativado (padrão) | Local Only desativado |
| --- | --- | --- |
| Animator principal do avatar local | encaminha | encaminha |
| Animator principal do avatar de outro jogador | omite | encaminha |
| Animator do prop no cliente de quem o colocou na cena | encaminha | encaminha |
| Animator do prop nos demais clientes | omite | encaminha |
| Componentes Animator de mundos e secundários de avatares | encaminha | encaminha |

O receptor precisa sincronizar pela rede os resultados que devem chegar aos demais jogadores. As ações de CVR Interactable em props sempre têm execução local, por isso, para que todos vejam o resultado de uma ação em um prop, altere um valor sincronizado. Os componentes interativos de mundos podem usar os tipos de execução em rede descritos na página do CVR Interactable.

## Avatares, props e mundos [#avatars-props-and-worlds]

| Conteúdo | Compatibilidade |
| --- | --- |
| Avatares | Com um script Lua como receptor. O CVR Interactable não é permitido em avatares e o jogo remove o componente. |
| Props | Sim, com qualquer um dos receptores. As ações do componente interativo são executadas localmente. |
| Mundos | Sim, com qualquer um dos receptores. Local Only não tem efeito nos componentes Animator de mundos. |
