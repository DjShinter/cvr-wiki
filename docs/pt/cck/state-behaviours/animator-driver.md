---
title: "Animator Driver (comportamento de estado)"
description: "Comportamento de estado que define, copia, sorteia ou calcula parâmetros do Animator ao entrar ou sair de um estado."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

O comportamento de estado Animator Driver executa uma lista de tarefas sobre parâmetros na entrada de um estado do Animator e outra na saída. Cada tarefa grava um parâmetro com base em uma constante, em outro parâmetro, em um número aleatório ou em um cálculo simples. Use esse comportamento para contadores, animações de repouso aleatórias, lógica de menus e outras ações que precisam ocorrer uma vez a cada mudança de estado.

O comportamento Animator Driver fica associado a um estado do Animator. O componente [CVR Animator Driver](/cck/components/cvr-animator-driver), por sua vez, fica em um GameObject e copia valores animados de ponto flutuante de seus slots para outros componentes Animator a cada quadro.

## Campos [#fields]

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | vazia | As tarefas são executadas na ordem da lista ao entrar no estado. Exibida como On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | vazia | As tarefas são executadas na ordem da lista ao sair do estado. Exibida como On Exit Tasks. |
| `localOnly` | `bool` | `false` | Impede a execução das tarefas em cópias remotas de avatares e em props colocados na cena por outros jogadores. Consulte [Regras de sincronização](#sync-rules). |

O Inspector apresenta cada tarefa como uma fórmula, por exemplo `Counter = Counter + 1`, e oferece opções de menu para transferir uma tarefa ou todas elas entre as listas de entrada e saída. A edição do comportamento fica indisponível no modo Play.

## Campos das tarefas [#task-fields]

Cada entrada das duas listas tem os campos a seguir.

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Tipo do parâmetro a gravar: `None`, `Float`, `Int`, `Bool` ou `Trigger`. Ao selecionar o parâmetro, o editor preenche o campo com o tipo definido no controlador. |
| `targetName` | `string` | vazio | Nome do parâmetro a gravar. |
| `op` | `Operator` | `Set` | Operação a executar, conforme a tabela abaixo. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Origem de cada operando: `Static`, `Parameter` ou `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante para `Static` ou valor mínimo para `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Valor máximo para `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Tipo do parâmetro de origem para `Parameter`. |
| `aName`, `bName`, `cName` | `string` | vazio | Nome do parâmetro de origem para `Parameter`. |

Um operando `Random` usa `Random.Range(min, max)` com valores de ponto flutuante. Um operando `Parameter` lê Bool como `1` ou `0`, Int com `GetInteger` e Float com `GetFloat`. Uma origem Trigger ou `None` fornece `0`.

## Operadores [#operators]

O operando A é sempre lido. A leitura do operando B ocorre em todos os operadores, exceto `Set`, `IPart` e `FPart`, e a de C ocorre apenas em `Conditional`. Todos os resultados permanecem em ponto flutuante até a escrita.

| Operador | Resultado |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (resto da divisão de ponto flutuante em C#, conserva o sinal de A) |
| `Power` | A elevado a B |
| `Log` | Logaritmo de A na base B |
| `Equal`, `NotEqual` | `1` ou `0`, com comparação por `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` ou `0` |
| `IPart` | Maior inteiro menor ou igual a A |
| `FPart` | A menos o maior inteiro menor ou igual a A |
| `LogicalAnd`, `LogicalOr` | `1` ou `0`, considerando verdadeiros os valores a partir de `0.5` |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A e B truncados para `int` e combinados com a operação bit a bit |
| `LeftShift`, `RightShift` | A truncado para `int`, com deslocamento de B bits |
| `RotateLeft`, `RotateRight` | A truncado para `int`, com rotação de B módulo 32 bits |
| `Conditional` | B se A for maior ou igual a `0.5`, ou C nos demais casos |

Na build do jogo, dois operadores recebem os nomes `LessThen` e `MoreThen`. Como os operadores são armazenados por número, essa grafia não afeta o controlador do Animator.

Na escrita do resultado, um parâmetro Bool recebe o valor verdadeiro a partir de `0.5`, e um parâmetro Int recebe o inteiro mais próximo (quando o resultado está exatamente entre dois inteiros, como `2.5`, prevalece o inteiro par). Um parâmetro Trigger dispara quando o resultado é maior ou igual a `0.5`. Um resultado menor não tem efeito nos componentes Animator de props e mundos ou nos componentes Animator secundários de avatares. No Animator principal de um avatar (local ou cópia de um avatar remoto), porém, esse resultado redefine o Trigger, cancelando um disparo que ainda não tenha sido consumido por uma transição.

## Entrada e saída [#enter-and-exit]

Ao entrar no estado, o comportamento executa todas as tarefas de entrada na ordem da lista. Depois, só volta a agir ao sair do estado, quando executa todas as tarefas de saída em ordem. Cada tarefa lê os parâmetros no momento da execução. Assim, uma tarefa posterior da mesma lista tem acesso ao valor gravado por uma tarefa anterior, desde que a escrita tenha ocorrido diretamente no Animator. No modo Play do Unity com o CCK, o comportamento escreve diretamente no Animator sem aplicar regras de sincronização.

## Regras de sincronização [#sync-rules]

Na primeira execução, o comportamento identifica o tipo de Animator ao qual está associado (consulte [Comportamentos de estado](/cck/state-behaviours/)). Esse tipo determina tanto se as tarefas serão executadas quanto a forma de escrita do resultado.

| Animator | Quando executa | Modo de escrita |
| --- | --- | --- |
| Animator principal do avatar local | Sempre | Da mesma forma que o menu Advanced Settings. Os parâmetros sincronizados são enviados aos outros jogadores normalmente, e os parâmetros de somente leitura são ignorados (consulte [Escrita de parâmetros](/avatars/parameter-setters)). |
| Animator principal do avatar de outro jogador | Apenas com Local Only desativado | Somente na cópia local do avatar do outro jogador. A escrita fica restrita ao cliente local. |
| Animator de prop, no cliente de quem o colocou na cena | Sempre | Se um valor sincronizado do [CVR Spawnable](/cck/components/cvr-spawnable) usar o mesmo nome do parâmetro, o comportamento atualiza esse valor e o sincroniza com os demais jogadores. Caso contrário, escreve diretamente no Animator. |
| Animator de prop, nos demais clientes | Apenas com Local Only desativado | Diretamente no Animator. A escrita fica restrita ao cliente que a fez. |
| Componentes Animator de mundos e componentes Animator secundários de avatares | Sempre, ignora Local Only | Diretamente no Animator, em todos os clientes. |

Na prática, ative Local Only quando o comportamento gravar um parâmetro sincronizado. O proprietário calcula o valor uma única vez e os demais jogadores recebem o resultado pela sincronização, evitando que os clientes remotos disputem o valor. Mantenha a opção desativada quando cada cliente precisar calcular o próprio valor, como no caso de um parâmetro local de avatar com prefixo `#`. Cada cliente que executa a tarefa sorteia os operandos aleatórios de forma independente. Portanto, um valor aleatório só será igual para todos os jogadores se o proprietário sortear o valor e gravá-lo em um parâmetro sincronizado.

Os componentes Animator secundários de avatares entram na categoria dos demais componentes Animator. Neles, o comportamento é executado em todos os clientes independentemente de Local Only e nunca passa pela sincronização de parâmetros de avatar.

## Avatares, props e mundos [#avatars-props-and-worlds]

| Conteúdo | Observações |
| --- | --- |
| Avatares | Funciona no Animator principal, com sincronização completa para quem usa o avatar. Consulte [Escrita de parâmetros](/avatars/parameter-setters) para entender como o valor gravado chega aos outros jogadores. |
| Props | Quem colocou o prop na cena controla os valores sincronizados pelo nome do parâmetro. Nos demais clientes, o comportamento só é executado com Local Only desativado e as escritas permanecem locais. |
| Mundos | Executa em todos os clientes. Como o comportamento em si não sincroniza valores, use como entrada valores que já coincidam em todos os clientes. |

## Tópicos relacionados [#related]

O mesmo tipo também está disponível em Lua. Consulte [Bindings do CCK](/lua/api/bindings-cck).
