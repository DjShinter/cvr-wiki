---
title: Serialização
description: "Campos de WasmBehaviour que levam ao script os valores configurados no Inspector e atributos para incluir ou excluir campos da serialização."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

A serialização permite que os valores configurados no Inspector do Unity cheguem ao script. Durante a build, o estado do `WasmBehaviour` é serializado com esses valores iniciais, que o módulo WASM recupera quando o comportamento é instanciado. A serialização inclui por padrão os campos públicos de tipos compatíveis. Use `[WasmSerialized]` para incluir campos privados ou classes personalizadas e `[NonWasmSerialized]` para excluir um campo público.

## Comportamento padrão [#default-behavior]

Sem atributos, o serializador só inclui campos de instância públicos de tipos compatíveis. O campo também precisa pertencer a uma subclasse de `WasmBehaviour` ou a uma cadeia de classes que possam ser serializadas. A tabela reúne os tipos descritos no comentário de documentação de `WasmSerializedAttribute`.

| Categoria | Tipos |
| --- | --- |
| Tipos primitivos do C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Objetos do Unity | Subclasses de `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject` e assets) |
| Coleções | `T[]`, `IList<T>` e `IDictionary<K,V>`, desde que `T`, `K` e `V` também possam ser serializados |

O serializador aplica às estruturas do Unity (`Vector3`, `Quaternion`, `Color`, `Bounds`, entre outras) o mesmo tratamento que dá aos demais tipos do Unity, desde que o tipo tenha um binding no WASM, como é o caso das estruturas padrão.

## Atributos [#the-attributes]

No namespace `WasmScripting` ficam os atributos `WasmScripting.WasmSerializedAttribute` e `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` em um campo [#wasmserialized-on-a-field]

O atributo permite incluir na serialização um campo de visibilidade restrita.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` em uma classe [#wasmserialized-on-a-class]

Para serializar os campos de uma classe personalizada externa ao Unity, aplique o atributo à própria classe, pois, sem ele, o serializador visita apenas a referência ao objeto e ignora o conteúdo da instância.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` em um campo público [#nonwasmserialized-on-a-public-field]

Use esse atributo para excluir da serialização o estado temporário da interface ou da depuração.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Etapas da serialização [#when-serialization-happens]

1. Durante a build, `WasmBuildProcessor.BuildScripts` chama `WasmSerializer.SerializeBehaviour(component, eventContext)` para cada `WasmBehaviour` da cena. A chamada reúne os valores configurados no Inspector em um `WasmSerializedObject` com `references[]` e um bloco de dados binários. O componente substituto armazena esse objeto em `WasmRuntimeBehaviour.serializationData`.
2. Em tempo de execução, ao inicializar a máquina virtual, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` atribui a cada comportamento um identificador interno do WASM. Em seguida, `MarshalSerializedObject(vmData)` copia o bloco de dados binários para a memória do módulo e devolve um ponteiro, usado na chamada `_deserializeInstance(handle, ptr)` para que o módulo reconstitua os valores dos campos.

Como `references[]`, o array de referências a objetos do Unity, acompanha o bloco de dados binários, os campos dos tipos GameObject e Component mantêm em tempo de execução as referências registradas na build.

## Dados excluídos da serialização [#what-does-not-survive-serialization]

| Dados excluídos | Comportamento |
| --- | --- |
| Campos de tipos fora da lista de compatibilidade e sem `[WasmSerialized]` | O valor é sempre nulo após a desserialização. |
| Variáveis locais em métodos | Existem apenas em tempo de execução. |
| Campos estáticos | Pertencem ao estado global do módulo, compartilhado entre os comportamentos, e persistem apenas até a reinicialização da máquina virtual. |
| Delegates, ponteiros de função e ponteiros nativos brutos | A serialização deixa de fora esses valores. |

## UnityEvents [#unityevents]

Durante a build, as chamadas persistentes configuradas no Inspector do Unity, como as de `Button.onClick`, passam a chamar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. A build altera somente o destino da chamada e preserva o estado original serializado em `m_Arguments` e `m_Mode`. O processo está descrito em [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

## Interface [#interface]

O serializador identifica os tipos que participam da serialização pela interface de marcação `IWasmSerialized`, nas formas `WasmScripting.IWasmSerialized` e `IWasmSerialized`, que a classe `WasmBehaviour` implementa implicitamente.

## Orientações práticas [#practical-guidance]

| Dados | Configuração |
| --- | --- |
| Valores exibidos no Inspector | Declare um campo público para preservar o valor e permitir a edição no Inspector. |
| Campos auxiliares privados cujos valores precisam persistir entre sessões de jogo | Aplique `[WasmSerialized]` ao campo. |
| Caches ou estado da interface recriados em `Start` ou `OnEnable` | Aplique `[NonWasmSerialized]` a um campo público ou mantenha o campo privado sem `[WasmSerialized]`. |
| Tipos de dados personalizados | Aplique `[WasmSerialized]` à classe. A inclusão de cada campo segue as regras usuais de visibilidade e de atributos. |

## Tópicos relacionados [#related]

O guia de [criação de um script WASM](authoring.md) mostra em que etapa do fluxo de trabalho se usam esses atributos, e [Ciclo de vida em tempo de execução](runtime-lifecycle.md) detalha o caminho da chamada a `_deserializeInstance`. Para transformar o estado antes da serialização ou depois da desserialização, consulte os callbacks `OnBeforeSerialize` e `OnAfterDeserialize` em [Eventos](events.md).
