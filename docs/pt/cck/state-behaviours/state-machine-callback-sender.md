---
title: "StateMachineCallbackSender"
description: "Comportamento de estado que encaminha a entrada e a saída de um estado do Animator a um CVR Interactable ou script Lua localizado por um caminho relativo ao Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender permite que um estado dispare ações fora do Animator. Na entrada ou na saída do estado, o comportamento chama `OnStateMachineEnter` ou `OnStateMachineExit` em um objeto receptor na hierarquia do Animator. Use o comportamento para executar ações interativas ou código Lua em um ponto da animação, por exemplo, quando uma porta termina de abrir ou um estado de temporização termina.

## Campos [#fields]

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Ignora o callback em cópias remotas de avatares e em props que outro jogador colocou na cena. Consulte [Regras de sincronização](#sync-rules). |
| `receiverPath` | `string` | vazio | Caminho do GameObject do Animator até o receptor, localizado com `Transform.Find`. |

O Inspector exibe um campo de objeto ao lado do caminho. Arraste o objeto receptor até esse campo para que o CCK preencha o caminho relativo. Como o caminho é relativo, ele continua funcionando quando o controlador é compartilhado entre objetos.

## Receptores [#receivers]

O receptor pode ser qualquer componente que implemente `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Dois componentes implementam a interface.

| Receptor | Comportamento |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Executa as ações com gatilho On State Machine Enter ou On State Machine Exit. O campo State Tag da ação filtra pela tag do estado. Deixe o campo vazio para reagir a qualquer estado. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Chama a função de evento `OnStateMachineEnter(animator, stateInfo, layerIndex)` ou `OnStateMachineExit(...)` do script. Consulte [Eventos Lua](/lua/api/events). |

O emissor usa o primeiro componente receptor que encontra no objeto de destino.

## Entrada e saída [#enter-and-exit]

O emissor procura o receptor uma única vez, na primeira entrada ou saída do estado. Se nenhum componente em `receiverPath` implementar a interface nesse momento, o emissor deixa de enviar callbacks para esse Animator e não repete a busca. Configure o receptor antes da primeira execução do estado. Ele pode estar inativo. Depois da busca, cada entrada chama `OnStateMachineEnter` e cada saída chama `OnStateMachineExit` no mesmo receptor.

## Regras de sincronização [#sync-rules]

O emissor encaminha as chamadas em cada cliente de forma independente, sem enviar dados pela rede. O encaminhamento depende do tipo de Animator e da opção Local Only. Consulte [Comportamentos de estado](/cck/state-behaviours/).

| Animator | Local Only ativado (padrão) | Local Only desativado |
| --- | --- | --- |
| Animator principal do avatar local | encaminha | encaminha |
| Animator principal do avatar de outro jogador | ignora | encaminha |
| Animator do prop no cliente de quem o colocou na cena | encaminha | encaminha |
| Animator do prop nos demais clientes | ignora | encaminha |
| Componentes Animator de mundos e secundários de avatares | encaminha | encaminha |

O receptor precisa sincronizar pela rede qualquer resultado que deva chegar a outros jogadores. As ações de CVR Interactable em props são sempre locais. Para que todos vejam o resultado, use um valor sincronizado do prop. Em mundos, o componente CVR Interactable pode usar os tipos de execução em rede descritos na página do componente.

## Avatares, props e mundos [#avatars-props-and-worlds]

| Conteúdo | Compatibilidade |
| --- | --- |
| Avatares | Funciona com um script Lua como receptor. O jogo remove CVR Interactable de avatares. |
| Props | Funciona com ambos os receptores. As ações de CVR Interactable são executadas localmente. |
| Mundos | Funciona com ambos os receptores. Local Only não afeta os componentes Animator de mundos. |
