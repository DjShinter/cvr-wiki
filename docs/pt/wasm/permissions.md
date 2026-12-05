---
title: Permissões e controle de acesso
description: Como o CVR limita o que um script WASM pode acessar por meio dos linkers de mundos e de props, do contexto de proprietário, do escopo e das verificações de acesso de cada binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

O acesso de um script WASM é definido em duas camadas. Primeiro, o tipo de conteúdo determina qual linker será usado. As APIs exclusivas de mundos ficam disponíveis só no linker de mundos. Depois, dentro de cada binding, `WasmAccessManager.CheckAccess` compara o contexto de proprietário do script e o escopo do objeto alvo com as máscaras fixadas naquele binding. Se a comparação falhar, o método lança `WasmAccessDeniedException`.

## Camada 1 (linker)

Desde o CCK 4.0.2 Preview.3, o contexto do objeto deixou de ser verificado em tempo de execução. Mundos são instanciados com o linker de mundos. Props e avatares usam o linker de props (veja [Arquitetura](architecture.md#two-linkers-world-and-prop)). Uma função exclusiva de mundos, como `Object.Instantiate`, `FileStorage.WriteFile` ou `RenderSettings.fog = ...`, fica de fora do linker de props. No carregamento, o jogo preenche a importação com uma implementação vazia. Por isso, em um prop ou avatar, a chamada retorna um valor padrão sem lançar exceção, o que pode dificultar o diagnóstico.

| Conteúdo | Linker | Tem acesso a APIs exclusivas de mundos |
| --- | --- | --- |
| Mundo | Linker de mundos | Sim |
| Prop | Linker de props | Não |
| Avatar | Linker de props | Não |

Para escolher o código na hora da compilação, use os símbolos do pré-processador `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` e `CVR_SCRIPTING_CONTEXT_AVATAR` (veja [Criação de um script WASM](authoring.md#compile-defines)).

## Camada 2 (contexto do script)

`CVRScriptContext` classifica a VM de acordo com o componente `ICleanableContent` da raiz.

| Componente da raiz | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` colocado na cena pelo jogador local | `Prop` | `Self` |
| `CVRSpawnable` colocado na cena por outro jogador | `Prop` | `Other` |
| Qualquer outro, incluindo `CVRAvatar` | `None` | `None` |

Os enums são `CVRScriptObjectContext` e os demais enums de contexto. O CCK mantém suas cópias em `WasmScripting.CVRScriptObjectContext` e nos tipos correspondentes.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` deixou de ser um valor de `CVRScriptObjectContext`. O contexto do objeto ainda determina o limite de processamento (veja [Limites](limits.md#compute-budget)).

:::caution[Scripts de avatar nesta build]
A raiz de um avatar recebe o contexto de proprietário `None`. Nenhuma máscara de proprietário aceita `None`, nem mesmo `Any`. Por isso, na build public-scripting de 2026-11-28 (build 27001621), todo binding que chama `CheckAccess` falha em scripts de avatar. Esses scripts ainda podem usar os bindings que pulam a verificação, incluindo a maioria dos métodos de consulta do CVR, como `Player.GetAllPlayers` e `Avatar.GetWearer`, além das chamadas de rede. Nos bindings gerados do Unity, até leituras simples como `Transform.position` lançam `WasmAccessDeniedException`. O modo de teste do CCK no editor sempre usa `Self` / `Any`, então você só vai ver esse comportamento ao testar no cliente.
:::

## Escopo do objeto alvo

Quando o host cria um identificador interno para um objeto, `WasmAccessManager.GetWrappedObjectScope` registra o escopo pela primeira regra que se aplica.

1. Se faz parte de um recurso de prefab, recebe `None`. Nenhuma máscara aceita esse escopo.
2. Se é um objeto interno do CVR (`ContentTools.IsInternalObject`), recebe `ExternalContent`.
3. Se a VM é de um prop e o objeto é filho da raiz do prop, recebe `Self`.
4. Se a VM é de um mundo e o objeto está na cena do mundo (fora de `DontDestroyOnLoad`), recebe `Self`.
5. Todos os demais objetos, como outros jogadores, avatares e props, recebem `ExternalContent`.

O host sempre fornece ao seu script os identificadores internos de comportamentos com escopo `Self`. `GameInternal` aparece no enum e nas mensagens de erro, mas nenhum trecho do código atribui esse escopo nesta build.

No script, consulte o escopo de um objeto com `WasmUtils.GetScopeContext(obj)` e o contexto de proprietário do próprio script com `WasmUtils.GetOwnerContext()`.

## CheckAccess

A verificação fica em `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

O método verifica primeiro o escopo e lança uma exceção se `scopeContextMask & targetScopeContext` for zero. Em seguida, verifica o proprietário e lança uma exceção se `ownerContextMask & OwnerContext` for zero. Uma falha de escopo gera uma mensagem como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` e uma falha de proprietário gera uma como `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Os bindings chamam o método por meio de `WasmBindingUtils.CheckAccess`. O binding captura a exceção e a repassa ao módulo com `WasmBindingUtils.RaiseException`, então você pode tratá-la com `try`/`catch`. O host também registra como erro cada exceção que repassa.

## Exemplos práticos

### Transform.position

Em `TransformLinks`, a leitura e a escrita usam máscaras de escopo diferentes.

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

Você pode ler a posição de qualquer transform para o qual consiga obter um identificador interno, com exceção de recursos de prefab. Você só pode mover os transforms que ficam dentro do seu conteúdo.

### Prop.Destroy

`PropBindings` exige o contexto de proprietário `Self` e aceita qualquer escopo. Scripts de mundo (proprietário `Any`) podem chamar o método. Em um prop, a chamada só funciona no cliente de quem o colocou na cena.

### LocalPlayer.Respawn

`LocalPlayerBindings` verifica `(Any, Any, Any)` e a função está disponível nos dois linkers. Scripts de mundos e de props podem fazer o jogador local reaparecer.

## Regras gerais

A tabela vale para a maioria dos bindings gerados. Alguns bindings têm regras próprias.

| Tipo de chamada | Proprietário | Escopo |
| --- | --- | --- |
| Métodos de consulta de instância | `Any` | `Self` ou `ExternalContent` |
| Métodos de escrita e métodos de instância que alteram o estado | `Any` | `Self` |
| Parâmetros que são wrappers de objetos | `Any` | Geralmente seguem a mesma máscara do alvo |
| Métodos auxiliares estáticos de tipos por valor (`Vector3`, `Mathf`, `Quaternion`) | Sem verificação | Sem verificação, pois rodam dentro do módulo |
| Métodos de consulta do CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Geralmente sem verificação | Geralmente sem verificação |
| Métodos do CVR que alteram o estado (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, ou `Self` para `Prop.Destroy` | `Any` ou o escopo do alvo |

Em geral, você pode consultar objetos livremente e só pode alterar o que está dentro do seu conteúdo. Quando uma chamada falha, use o sintoma para descobrir qual restrição se aplica.

| Sintoma | Causa e correção |
| --- | --- |
| "requires Self scope" | Você acessou um objeto fora da raiz do seu conteúdo. Referencie um filho da sua própria raiz. |
| "requires Self owner context" | A chamada só funciona no cliente que é proprietário do conteúdo. Verifique `WasmUtils.GetOwnerContext()` antes de chamar a função. |
| A chamada não lança exceção e nada acontece | A função é exclusiva de mundos e você está em um prop ou avatar. |

## Código de referência

| Tipo | Função |
| --- | --- |
| `CVRScriptContext` | Obtém o contexto do objeto e o contexto de proprietário a partir do componente da raiz. |
| `WasmAccessManager` | Tabela de identificadores internos, `GetWrappedObjectScope` e `CheckAccess`. |
| `WasmBindingUtils` | Wrapper de `CheckAccess`, `RaiseException` e nomes de escopos e contextos de proprietário. |
| `WasmAccessDeniedException` | Tipo da exceção. |
| `WasmScripting.CVRScriptContext` | Cópia do CCK, que inclui os valores de reserva `Self` / `Any` exclusivos do editor. |

## Veja também

[Permissões de mundos](world-permissions.md) apresenta os recursos que dependem da autorização do usuário além dessas verificações. [Arquitetura](architecture.md) explica a divisão dos linkers. [Funções do host do CVR](api/cvr-bindings.md) lista as máscaras de cada função.
