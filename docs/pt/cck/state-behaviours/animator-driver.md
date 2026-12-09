---
title: "Animator Driver (comportamento de estado)"
description: "Comportamento de estado que define, copia, sorteia ou calcula parâmetros do Animator na entrada ou na saída de um estado."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

O comportamento de estado Animator Driver executa uma lista de tarefas na entrada de um estado do Animator e outra na saída. Cada tarefa grava um parâmetro a partir de uma constante, de outro parâmetro, de um número aleatório ou de um cálculo simples. Use o comportamento para contadores, animações de repouso escolhidas ao acaso, lógica de menu e outras ações que precisam ocorrer uma vez por mudança de estado.

O Animator Driver é associado a um estado do Animator. Já o componente [CVR Animator Driver](/cck/components/cvr-animator-driver) fica em um GameObject e copia valores animados de ponto flutuante para outros componentes Animator a cada quadro.

## Campos [#fields]

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | vazia | Executa as tarefas na ordem da lista em `OnStateEnter`. Aparece como On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | vazia | Executa as tarefas na ordem da lista em `OnStateExit`. Aparece como On Exit Tasks. |
| `localOnly` | `bool` | `false` | Ignora as tarefas em cópias remotas de avatares e em props que outro jogador colocou na cena. Consulte [Regras de sincronização](#sync-rules). |

O Inspector mostra cada tarefa como uma fórmula, por exemplo `Counter = Counter + 1`, e oferece opções de menu para mover uma tarefa ou todas elas entre as listas de entrada e saída. A edição do comportamento fica indisponível no modo Play.

## Campos das tarefas [#task-fields]

Cada entrada é do tipo `ABI.CCK.Components.AnimatorDriverTask`.

| Nome | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Tipo do parâmetro a gravar. Pode ser `None`, `Float`, `Int`, `Bool` ou `Trigger`. Ao selecionar um parâmetro, o editor preenche o campo com o tipo definido no controlador. |
| `targetName` | `string` | vazio | Nome do parâmetro a gravar. |
| `op` | `Operator` | `Set` | Operação a executar, conforme a tabela a seguir. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Origem de cada operando. Pode ser `Static`, `Parameter` ou `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante de `Static` ou valor mínimo de `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Valor máximo de `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Tipo do parâmetro de origem em `Parameter`. |
| `aName`, `bName`, `cName` | `string` | vazio | Nome do parâmetro de origem em `Parameter`. |

O operando `Random` usa `Random.Range(min, max)` com valores de ponto flutuante. O operando `Parameter` lê Bool como `1` ou `0`, Int com `GetInteger` e Float com `GetFloat`. Uma origem Trigger ou `None` fornece `0`.

## Operadores [#operators]

A operação sempre lê o operando A. O operando B é lido em todas as operações, exceto `Set`, `IPart` e `FPart`, e C é lido apenas em `Conditional`. Cada resultado permanece em ponto flutuante até a escrita.

| Operador | Resultado |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (resto da divisão de ponto flutuante em C#, com o sinal de A) |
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

Na build do jogo, dois operadores se chamam `LessThen` e `MoreThen`. Como os operadores são armazenados pelo número, a grafia não afeta o controlador.

Na escrita, um destino Bool se torna verdadeiro a partir de `0.5`, e um destino Int é arredondado com `Mathf.RoundToInt`. Um destino Trigger dispara a partir de `0.5` e ignora valores menores.

## Entrada e saída [#enter-and-exit]

Na entrada do estado, todas as tarefas de entrada executam em ordem. A execução só é retomada na saída do estado, quando as tarefas da lista de saída também executam em ordem. Cada tarefa lê os parâmetros no momento em que roda, então uma tarefa posterior da mesma lista já consegue ler o valor gravado por uma anterior se a gravação tiver chegado diretamente ao Animator. No modo Play do Unity com o CCK, o comportamento grava diretamente no Animator e dispensa as regras de sincronização.

## Regras de sincronização [#sync-rules]

Na primeira execução, o comportamento identifica o tipo de Animator ao qual está associado. Essa classificação determina se as tarefas executam e como o resultado é gravado. Consulte [Comportamentos de estado](/cck/state-behaviours/).

| Animator | Quando executa | Modo de escrita |
| --- | --- | --- |
| Animator principal do avatar local | Sempre | Usa `PlayerSetup.ChangeAnimatorParam`, pelo mesmo caminho que o menu. Os parâmetros sincronizados chegam aos outros jogadores, e os de somente leitura são ignorados. |
| Animator principal do avatar de outro jogador | Apenas com Local Only desativado | Usa o gerenciador do Animator da cópia remota. A escrita fica restrita ao cliente que a fez. |
| Animator de prop no cliente de quem o colocou na cena | Sempre | Se um valor sincronizado do [CVR Spawnable](/cck/components/cvr-spawnable) usar o nome do parâmetro, o comportamento atualiza esse valor e o sincroniza com os outros jogadores. Caso contrário, a escrita ocorre diretamente no Animator. |
| Animator de prop nos demais clientes | Apenas com Local Only desativado | Escreve diretamente no Animator. A alteração fica restrita ao cliente que a fez. |
| Componentes Animator de mundos e secundários de avatares | Sempre, independentemente de Local Only | Escreve diretamente no Animator em todos os clientes. |

Ative Local Only quando o comportamento gravar um parâmetro sincronizado. O cliente do proprietário calcula o valor uma vez, e os demais recebem o resultado pela rede, sem disputas entre escritas. Mantenha a opção desativada quando cada cliente precisar calcular o próprio valor, por exemplo para um parâmetro local de avatar com prefixo `#`. Cada cliente que executa a tarefa sorteia os operandos aleatórios de forma independente. Para que o resultado seja igual para todos, o proprietário precisa sortear o valor e gravá-lo em um parâmetro sincronizado.

Componentes Animator secundários de avatares pertencem à categoria de outros componentes Animator. Neles, o comportamento executa em todos os clientes, independentemente de Local Only, sem passar pela sincronização de parâmetros de avatar.

## Avatares, props e mundos [#avatars-props-and-worlds]

| Conteúdo | Observações |
| --- | --- |
| Avatares | Funciona no Animator principal, com sincronização completa no cliente de quem usa o avatar. A página [Escrita de parâmetros](/avatars/parameter-setters) descreve como o valor chega aos outros jogadores. |
| Props | Quem coloca o prop na cena controla os valores sincronizados pelo nome do parâmetro. Para os outros jogadores, o comportamento só executa com Local Only desativado e as gravações ficam restritas ao respectivo cliente. |
| Mundos | Executa em todos os clientes. Como o comportamento não sincroniza valores, use como entrada valores que já coincidam em todos os clientes. |

## Tópicos relacionados [#related]

O mesmo tipo está disponível em Lua. Consulte [Bindings do CCK](/lua/api/bindings-cck).
