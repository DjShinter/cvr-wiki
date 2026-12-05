---
title: Serialização
description: "Quais campos de WasmBehaviour mantêm os valores do Inspector durante a execução do script e como incluir ou excluir campos com atributos."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Os valores que você define no Inspector do Unity para um `WasmBehaviour` chegam ao script por meio da serialização. A build serializa o estado e grava esses valores iniciais. Quando o comportamento é instanciado, o módulo WASM desserializa o estado. Por padrão, a serialização inclui campos públicos de tipos compatíveis. Use `[WasmSerialized]` para incluir campos privados ou classes personalizadas e `[NonWasmSerialized]` para excluir um campo público.

## Comportamento padrão

Sem atributos, um campo só é serializado se atender a duas condições. Ele deve ser um campo de instância público em uma subclasse de `WasmBehaviour` (ou em uma cadeia de classes que também possam ser serializadas), e seu tipo deve se encaixar em uma das categorias da tabela. A lista vem do comentário de documentação de `WasmSerializedAttribute`.

| Categoria | Tipos |
| --- | --- |
| Tipos primitivos do C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Objetos do Unity | Subclasses de `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject` e recursos) |
| Contêineres | `T[]`, `IList<T>`, `IDictionary<K,V>` em que `T`, `K` e `V` também podem ser serializados |

As estruturas do Unity (`Vector3`, `Quaternion`, `Color`, `Bounds`, entre outras) seguem o mesmo caminho de serialização dos outros tipos do Unity. Para isso, o tipo precisa ter um binding no WASM, como já acontece com as estruturas padrão.

## Atributos

Os dois ficam no namespace `WasmScripting`, com os nomes `WasmScripting.WasmSerializedAttribute` e `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` em um campo

Ao aplicar esse atributo a um campo que não é público, você o inclui na serialização.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` em uma classe

Para serializar os campos de uma classe personalizada que não seja um tipo do Unity, aplique o atributo à própria classe. Sem ele, o serializador chega à referência, mas ignora os campos do objeto.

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

### `[NonWasmSerialized]` em um campo público

Use esse atributo para deixar de fora o estado temporário da interface ou da depuração.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Quando a serialização acontece

1. Durante a build, `WasmBuildProcessor.BuildScripts` chama `WasmSerializer.SerializeBehaviour(component, eventContext)` para cada `WasmBehaviour` na cena. A chamada captura o estado do Inspector em um `WasmSerializedObject`, que contém `references[]` e um bloco de dados binários. O resultado fica em `WasmRuntimeBehaviour.serializationData` no componente que substitui o original.
2. Em tempo de execução, durante a inicialização da máquina virtual, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` atribui um identificador interno do WASM a cada comportamento. Em seguida, `MarshalSerializedObject(vmData)` copia o bloco serializado para a memória do módulo e devolve um ponteiro. A chamada `_deserializeInstance(handle, ptr)` pede ao módulo que use esses dados para restaurar os valores dos campos.

Como o bloco também carrega `references[]`, um array de referências a objetos do Unity, os campos do tipo GameObject ou Component continuam apontando para os objetos correspondentes da build até a execução.

## O que a serialização deixa de fora

| O que fica de fora | Motivo |
| --- | --- |
| Campos de tipos fora da lista de tipos compatíveis e sem `[WasmSerialized]` | O valor sempre fica nulo após a desserialização. |
| Variáveis locais em métodos | Só existem em tempo de execução. |
| Campos estáticos | São compartilhados entre as instâncias. Fazem parte do estado global do módulo e persistem entre comportamentos até a máquina virtual reiniciar. |
| Delegates, ponteiros de função e ponteiros nativos brutos | Seus valores não são transferidos. |

## UnityEvents

As chamadas persistentes que você adiciona no Inspector do Unity (por exemplo, em `Button.onClick`) são reescritas durante a build para chamar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. O estado original serializado em `m_Arguments` e `m_Mode` é preservado. A build redireciona apenas o alvo da chamada. Veja os detalhes em [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

## Interface

O serializador usa a interface marcadora `IWasmSerialized` para identificar os tipos que participam da serialização, tanto em `WasmScripting.IWasmSerialized` quanto em `IWasmSerialized`. A classe `WasmBehaviour` implementa essa interface implicitamente.

## Orientações práticas

| Dados | O que fazer |
| --- | --- |
| Valores que você quer mostrar no Inspector | Use um campo público para manter o valor e facilitar a edição pelo Inspector. |
| Campos auxiliares privados que você precisa manter entre sessões | Use `[WasmSerialized]`. |
| Caches ou estado da interface que você recria em `Start` ou `OnEnable` | Use `[NonWasmSerialized]` se o campo for público ou deixe-o privado sem `[WasmSerialized]`. |
| Tipos de dados personalizados | Marque a classe com `[WasmSerialized]`. Para os campos, valem as regras de visibilidade e de atributos. |

## Leia também

[Criação de um script WASM](authoring.md) mostra onde esses atributos entram no fluxo de trabalho. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) acompanha o caminho da chamada a `_deserializeInstance`. Se você precisa transformar o estado antes de serializar ou depois de desserializar, veja os callbacks `OnBeforeSerialize` e `OnAfterDeserialize` em [Eventos](events.md).
