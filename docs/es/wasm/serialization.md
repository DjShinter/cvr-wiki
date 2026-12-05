---
title: Serialización
description: "Qué campos de WasmBehaviour conservan los valores del Inspector al ejecutar el script y cómo incluir o excluir campos mediante atributos."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Los valores que asignas a un `WasmBehaviour` en el Inspector de Unity llegan a tu script mediante la serialización. Al compilar se guardan los valores iniciales y, cuando se crea la instancia del comportamiento, el módulo WASM los deserializa. Los campos públicos de tipos compatibles se incluyen de forma predeterminada. Añade `[WasmSerialized]` para incluir campos privados o clases personalizadas y `[NonWasmSerialized]` para excluir un campo público.

## Comportamiento predeterminado

Sin atributos, un campo se serializa si cumple dos condiciones. Debe ser un campo público de instancia de una subclase de `WasmBehaviour` o de una cadena de clases que también se puedan serializar. Además, debe ser de uno de los tipos de la tabla. La lista procede del comentario de documentación de `WasmSerializedAttribute`.

| Categoría | Tipos |
| --- | --- |
| Tipos primitivos de C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Objetos de Unity | Subclases de `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, recursos) |
| Contenedores | `T[]`, `IList<T>`, `IDictionary<K,V>` si `T`/`K`/`V` también se pueden serializar |

Las estructuras de Unity (`Vector3`, `Quaternion`, `Color`, `Bounds`, etc.) se serializan por la misma vía que los demás tipos de Unity si están enlazadas a la API de WASM. Las estructuras habituales ya están enlazadas.

## Atributos

Ambos pertenecen al espacio de nombres `WasmScripting`. Sus nombres completos son `WasmScripting.WasmSerializedAttribute` y `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` en un campo

Aplica este atributo a un campo no público para incluirlo en la serialización.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` en una clase

Para serializar los campos de una clase personalizada (ajena a Unity), aplica el atributo a la propia clase. Sin el atributo, el serializador encuentra la referencia, pero omite todos los campos de la clase.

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

### `[NonWasmSerialized]` en un campo público

Usa este atributo para excluir el estado temporal de la interfaz o de depuración.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Cuándo se serializan los datos

1. Al compilar, `WasmBuildProcessor.BuildScripts` llama a `WasmSerializer.SerializeBehaviour(component, eventContext)` para cada `WasmBehaviour` de la escena. Guarda el estado del Inspector como un `WasmSerializedObject` (`references[]` y un bloque de datos binarios) en `WasmRuntimeBehaviour.serializationData` del componente de reemplazo.
2. Durante la ejecución, al configurar la VM, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` da a cada comportamiento una referencia de WASM. Luego `MarshalSerializedObject(vmData)` copia el bloque serializado a la memoria del módulo y devuelve un puntero. `_deserializeInstance(handle, ptr)` le pide al módulo que reconstruya a partir de esos datos el estado de sus campos.

Como los datos serializados también incluyen `references[]` (un arreglo de referencias a objetos de Unity), los campos de tipo GameObject y Component siguen apuntando a esos objetos durante la ejecución.

## Qué queda fuera de la serialización

| Qué queda fuera | Qué ocurre |
| --- | --- |
| Campos de tipos no compatibles sin `[WasmSerialized]` | Su valor siempre es nulo después de deserializar. |
| Variables locales de los métodos | Solo existen durante la ejecución. |
| Campos estáticos | Son parte del estado global del módulo. Se comparten entre comportamientos y se pierden al reiniciar la VM. |
| Delegados, punteros a funciones y punteros nativos sin procesar | Se descartan. |

## UnityEvents

Al compilar, las llamadas persistentes que añades en el Inspector de Unity (por ejemplo, en `Button.onClick`) se reescriben para llamar a `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Se conserva el estado serializado original de `m_Arguments`/`m_Mode` y solo cambia el destino. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md) para ver cómo funciona.

## Interfaz

El serializador reconoce los tipos que participan por la interfaz marcadora `IWasmSerialized` (tanto en `WasmScripting.IWasmSerialized` como en `IWasmSerialized`), que `WasmBehaviour` implementa de forma implícita.

## Cómo elegir qué serializar

| Datos | Qué hacer |
| --- | --- |
| Valores que quieres mostrar en el Inspector | Guárdalos en campos públicos para que se conserven y puedas editarlos en el Inspector. |
| Campos auxiliares privados que quieres conservar entre sesiones de juego | `[WasmSerialized]`. |
| Cachés o estado de la interfaz que reconstruyes en `Start` u `OnEnable` | Usa `[NonWasmSerialized]` si el campo es público o déjalo privado y sin `[WasmSerialized]`. |
| Tipos de datos personalizados | Marca la clase con `[WasmSerialized]`. Dentro de ella se aplican las reglas habituales para campos públicos y atributos. |

## Temas relacionados

[Creación de scripts](authoring.md) muestra cuándo usar estos atributos en tu proyecto y [Ciclo de vida durante la ejecución](runtime-lifecycle.md) sigue el recorrido de la llamada a `_deserializeInstance`. Si necesitas transformar el estado al guardarlo o recuperarlo, consulta los métodos `OnBeforeSerialize` / `OnAfterDeserialize` en [Eventos](events.md).
