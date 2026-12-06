---
title: Serialización
description: "Campos de WasmBehaviour que conservan los valores del Inspector durante la ejecución y atributos para incluirlos o excluirlos de la serialización."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

La serialización permite que el script reciba los valores asignados a un `WasmBehaviour` en el Inspector de Unity. Durante la compilación se guardan esos valores iniciales, que el módulo WASM deserializa al crear la instancia del comportamiento. De forma predeterminada se incluyen los campos públicos de tipos compatibles, pero se puede usar `[WasmSerialized]` para incluir campos privados o clases personalizadas, y `[NonWasmSerialized]` para excluir un campo público.

## Serialización predeterminada [#default-behavior]

Sin atributos, solo se serializan los campos públicos de instancia que pertenecen a una subclase de `WasmBehaviour` o a una cadena de clases que también admiten la serialización, siempre que el tipo del campo corresponda a una de las categorías de la tabla. Las categorías proceden del comentario de documentación de `WasmSerializedAttribute`.

| Categoría | Tipos |
| --- | --- |
| Tipos primitivos de C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Objetos de Unity | Subclases de `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, recursos) |
| Contenedores | `T[]`, `IList<T>`, `IDictionary<K,V>`, siempre que `T`/`K`/`V` también admitan la serialización |

Las estructuras de Unity (`Vector3`, `Quaternion`, `Color`, `Bounds`, entre otras) se serializan por la misma vía que el resto de los tipos de Unity, siempre que estén enlazadas a la API de WASM, como ocurre con las estructuras habituales.

## Atributos [#the-attributes]

En el espacio de nombres `WasmScripting` se definen los dos atributos de serialización, `WasmScripting.WasmSerializedAttribute` y `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` en un campo [#wasmserialized-on-a-field]

Este atributo permite serializar un campo no público cuando se aplica al propio campo.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` en una clase [#wasmserialized-on-a-class]

Para que se serialicen los campos de una clase personalizada ajena a Unity, la propia clase debe llevar el atributo. Si falta, el serializador llega hasta la referencia y omite todos los datos de la clase.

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

### `[NonWasmSerialized]` en un campo público [#nonwasmserialized-on-a-public-field]

Este atributo deja fuera de la serialización el estado temporal de la interfaz o el que solo se usa para depurar.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Fases de serialización y deserialización [#when-serialization-happens]

1. Durante la compilación, `WasmBuildProcessor.BuildScripts` llama a `WasmSerializer.SerializeBehaviour(component, eventContext)` para cada `WasmBehaviour` de la escena. El estado del Inspector queda guardado como un `WasmSerializedObject`, formado por `references[]` y un bloque de datos binarios, en `WasmRuntimeBehaviour.serializationData` del componente que lo sustituye.
2. Durante la ejecución, al configurar la VM, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` asigna a cada comportamiento una referencia de WASM. A continuación, `MarshalSerializedObject(vmData)` copia el bloque serializado en la memoria del módulo y devuelve un puntero que `_deserializeInstance(handle, ptr)` pasa al módulo para que reconstruya el estado de los campos a partir de esos datos.

Los datos serializados también incluyen `references[]`, un arreglo de referencias a objetos de Unity. Gracias a él, los campos de tipo GameObject y Component siguen apuntando durante la ejecución a los objetos referenciados al compilar.

## Datos excluidos de la serialización [#what-does-not-survive-serialization]

| Datos excluidos | Efecto de la exclusión |
| --- | --- |
| Campos de tipos no compatibles sin `[WasmSerialized]` | Tras la deserialización, el valor del campo siempre es nulo. |
| Variables locales de los métodos | Solo existen mientras se ejecuta el script. |
| Campos estáticos | Pertenecen al estado global del módulo, de modo que se conservan entre comportamientos y se pierden si se reinicia la VM. |
| Delegados, punteros a funciones y punteros nativos sin procesar | No se transfieren al módulo. |

## UnityEvents [#unityevents]

El proceso de compilación reescribe las llamadas persistentes configuradas en el Inspector de Unity, como las de `Button.onClick`, para que invoquen `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. La reconexión solo cambia el destino de la llamada y conserva el estado serializado original de `m_Arguments`/`m_Mode`. El proceso se detalla en [Reconexión de eventos de Unity](unity-events-rewiring.md).

## Interfaz de marcado [#interface]

El serializador identifica los tipos que participan en la serialización mediante la interfaz de marcado `IWasmSerialized`, tanto en su forma `WasmScripting.IWasmSerialized` como en `IWasmSerialized`. La clase `WasmBehaviour` implementa la interfaz de forma implícita.

## Criterios para serializar campos [#practical-guidance]

| Datos | Configuración del campo |
| --- | --- |
| Valores que deben aparecer en el Inspector | Los campos públicos permiten conservar los valores y editarlos en el Inspector. |
| Campos auxiliares privados que deben conservarse entre sesiones de juego | Atributo `[WasmSerialized]` en el campo. |
| Cachés o estado de la interfaz que se reconstruyen en `Start` u `OnEnable` | Campo público con `[NonWasmSerialized]` o campo privado sin `[WasmSerialized]`. |
| Tipos de datos personalizados | La clase debe llevar `[WasmSerialized]`. Para sus campos se aplican las reglas habituales de visibilidad y atributos. |

## Temas relacionados [#related]

[Creación de scripts](authoring.md) explica en qué punto del flujo de trabajo se aplican estos atributos, y [Ciclo de vida del script](runtime-lifecycle.md) muestra el recorrido de la llamada a `_deserializeInstance`. Para transformar el estado antes de guardarlo o después de recuperarlo, [Eventos](events.md) describe los métodos `OnBeforeSerialize` / `OnAfterDeserialize`.
