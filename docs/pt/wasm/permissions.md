---
title: Permissões e controle de acesso
description: Como o CVR usa o linker de mundos ou de props e verifica, em cada binding, o contexto de proprietário do script WASM e o escopo do objeto alvo.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

O controle de acesso de scripts WASM funciona em duas camadas. Na primeira, o tipo de conteúdo determina o linker, de modo que as APIs exclusivas de mundos ficam indisponíveis para props e avatares. Na segunda, `WasmAccessManager.CheckAccess` compara o contexto de proprietário do script e o escopo do objeto alvo com as máscaras fixadas no código de cada binding e lança `WasmAccessDeniedException` se alguma delas não permitir o acesso.

## Primeira camada (linker) [#layer-1-the-linker]

Desde o CCK 4.0.2 Preview.3, o jogo não verifica mais o contexto do objeto em tempo de execução. O jogo instancia os módulos de mundos com o linker de mundos e os de props e avatares com o linker de props, conforme descrito em [Arquitetura](architecture.md#two-linkers-world-and-prop). Quando o linker de props deixa uma chamada sem definição, como ocorre com `Object.Instantiate`, `FileStorage.WriteFile` ou `RenderSettings.fog = ...`, o jogo fornece uma implementação vazia para a importação durante o carregamento. Por isso, uma chamada exclusiva de mundos retorna um valor padrão sem lançar exceção em props e avatares, o que pode dificultar o diagnóstico na primeira ocorrência.

| Tipo de conteúdo | Linker | APIs exclusivas de mundos disponíveis |
| --- | --- | --- |
| Mundo | Linker de mundos | Sim |
| Prop | Linker de props | Não |
| Avatar | Linker de props | Não |

Para compilar trechos diferentes do código conforme o contexto, use os símbolos do pré-processador `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` e `CVR_SCRIPTING_CONTEXT_AVATAR`, descritos em [Criação de um script WASM](authoring.md#compile-defines).

## Segunda camada (contexto do script) [#layer-2-the-script-context]

`CVRScriptContext` determina o contexto da máquina virtual com base no componente `ICleanableContent` da raiz do conteúdo.

| Componente da raiz | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` colocado na cena pelo jogador local | `Prop` | `Self` |
| `CVRSpawnable` colocado na cena por outro jogador | `Prop` | `Other` |
| Qualquer outro componente, inclusive `CVRAvatar` | `None` | `None` |

O CCK inclui cópias dos enums de contexto abaixo, como a de `CVRScriptObjectContext` em `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Embora `Avatar` já não seja um valor de `CVRScriptObjectContext`, o contexto do objeto continua determinando o limite de processamento, conforme descrito em [Limites](limits.md#compute-budget).

:::caution[Verificações de acesso em scripts de avatar nesta build]
A raiz de um avatar recebe o contexto de proprietário `None`, e nenhuma máscara de proprietário aceita `None`, nem mesmo `Any`. Por isso, na build 27001621 da branch public-scripting, de 2026-11-28, qualquer binding que chame `CheckAccess` falha em scripts de avatar. Ainda é possível usar os bindings que dispensam a verificação, entre eles a maioria dos métodos de consulta do CVR, como `Player.GetAllPlayers` e `Avatar.GetWearer`, além das chamadas de rede. Nos bindings gerados para o Unity, até uma leitura simples como `Transform.position` lança `WasmAccessDeniedException`. Como o modo de teste do CCK no editor sempre usa `Self` / `Any`, a falha só aparece ao testar no cliente do jogo.
:::

## Escopo do objeto alvo [#scope-of-a-target-object]

Ao criar o identificador interno de um objeto, o host usa `WasmAccessManager.GetWrappedObjectScope` para registrar o escopo de acordo com a primeira regra aplicável na sequência abaixo.

1. Um objeto que faz parte de um asset de prefab recebe `None`, escopo que nenhuma máscara aceita.
2. Um objeto interno do CVR, identificado por `ContentTools.IsInternalObject`, recebe `ExternalContent`.
3. Na máquina virtual de um prop, um objeto filho da raiz do prop recebe `Self`.
4. Na máquina virtual de um mundo, um objeto que está na cena do mundo (fora de `DontDestroyOnLoad`) recebe `Self`.
5. Qualquer outro objeto, como outros jogadores, avatares e props, recebe `ExternalContent`.

Os identificadores internos dos comportamentos que o host passa ao script sempre recebem o escopo `Self`. Embora `GameInternal` conste do enum e apareça nas mensagens de erro, nenhum trecho do código atribui esse escopo nesta build.

No script, `WasmUtils.GetScopeContext(obj)` informa o escopo do objeto, enquanto `WasmUtils.GetOwnerContext()` informa o contexto de proprietário do script.

## CheckAccess [#checkaccess]

O método de verificação faz parte de `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

O método verifica primeiro o escopo e lança uma exceção se `scopeContextMask & targetScopeContext` resultar em zero. Se o escopo passar, o método verifica o contexto de proprietário e lança uma exceção se `ownerContextMask & OwnerContext` resultar em zero. Uma falha na primeira verificação gera uma mensagem como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Já uma falha na segunda gera uma mensagem como `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Cada binding chama o método por meio de `WasmBindingUtils.CheckAccess`. Se a verificação lançar uma exceção, o binding a captura e a encaminha ao módulo com `WasmBindingUtils.RaiseException`, para que o script possa tratá-la com `try`/`catch`. O host também registra como erro toda exceção encaminhada.

## Exemplos práticos [#worked-examples]

### Transform.position [#transformposition]

Em `TransformLinks`, os métodos que leem e alteram a posição usam máscaras de escopo diferentes.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

O script pode ler a posição de qualquer transform para o qual consiga obter um identificador interno, exceto no caso de assets de prefab. Só pode mover os transforms do conteúdo ao qual pertence.

### Prop.Destroy [#propdestroy]

`PropBindings` exige o contexto de proprietário `Self` e aceita qualquer escopo. Scripts de mundo, com contexto `Any`, podem chamar o método, enquanto um script de prop só pode chamá-lo no cliente de quem colocou o prop na cena.

### LocalPlayer.Respawn [#localplayerrespawn]

Como `LocalPlayerBindings` verifica `(Any, Any, Any)` e a função está disponível nos dois linkers, tanto scripts de mundos quanto scripts de props podem fazer o jogador local reaparecer.

## Regras gerais de acesso [#rules-of-thumb]

A maioria dos bindings gerados segue as regras da tabela, embora haja exceções.

| Tipo de chamada | Contexto de proprietário | Escopo |
| --- | --- | --- |
| Métodos de consulta em instâncias | `Any` | `Self` ou `ExternalContent` |
| Métodos de escrita e outros métodos de instância que alteram o estado | `Any` | `Self` |
| Parâmetros que recebem objetos encapsulados | `Any` | Em geral, aplica-se a mesma máscara usada para o alvo |
| Métodos auxiliares estáticos de tipos por valor (`Vector3`, `Mathf`, `Quaternion`) | Sem verificação | Sem verificação, pois são executados no módulo |
| Métodos de consulta do CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Em geral, sem verificação | Em geral, sem verificação |
| Métodos do CVR que alteram o estado (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, ou `Self` para `Prop.Destroy` | `Any` ou o escopo do alvo |

Em geral, o script pode consultar objetos livremente, mas só pode alterar os que pertencem ao mesmo conteúdo que ele. Se uma chamada falhar, o sintoma indica qual regra de acesso impediu a operação.

| Sintoma | Causa e ação corretiva |
| --- | --- |
| "requires Self scope" | O alvo está fora da hierarquia do conteúdo que contém o script. Use como alvo um objeto filho da raiz desse conteúdo. |
| "requires Self owner context" | A chamada só funciona no cliente do proprietário do conteúdo. Confira o contexto com `WasmUtils.GetOwnerContext()` antes de chamar a função. |
| A chamada não tem efeito nem lança exceção | O script é de um prop ou avatar, e a função só está disponível em mundos. |

## Tipos do controle de acesso [#source]

| Tipo | Responsabilidade |
| --- | --- |
| `CVRScriptContext` | Determina o contexto do objeto e o contexto de proprietário pelo componente da raiz. |
| `WasmAccessManager` | Mantém a tabela de identificadores internos e fornece `GetWrappedObjectScope` e `CheckAccess`. |
| `WasmBindingUtils` | Encapsula a chamada a `CheckAccess` e fornece `RaiseException` e os nomes de escopos e contextos de proprietário. |
| `WasmAccessDeniedException` | Representa a exceção de acesso negado. |
| `WasmScripting.CVRScriptContext` | É a cópia do CCK, com os valores alternativos `Self` / `Any` usados apenas no editor. |

## Tópicos relacionados [#related]

Além dessas verificações, alguns recursos dependem de autorização do usuário, como explica [Permissões de mundos](world-permissions.md). A página [Arquitetura](architecture.md) descreve a divisão entre os linkers, e a referência de [Funções do host do CVR](api/cvr-bindings.md) reúne as máscaras de cada função.
