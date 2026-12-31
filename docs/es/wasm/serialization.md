---
title: Serialización
description: "Valores del Inspector que llegan a campos WASM de ChilloutVR: tipos admitidos, referencias a objetos y recursos, campos UnityEvent y datos no guardados."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Los valores asignados a un script en el Inspector de Unity se guardan al compilar. Cuando se carga el contenido, el juego los asigna a los campos antes de ejecutar `Awake`. La serialización se limita a trasladar los valores del editor al juego. Ningún cambio que haga el script durante la ejecución se guarda y cada carga parte de los valores del Inspector. Para conservar datos entre visitas, un script de mundo debe guardarlos mediante el [Almacenamiento de archivos](file-storage.md).

## Campos incluidos [#which-fields-are-included]

| Campo | Inclusión |
| --- | --- |
| Campo de instancia `public` de un tipo compatible | Sí, salvo si tiene `[NonWasmSerialized]` o `[System.NonSerialized]`. |
| Campo `private`, `protected` o `internal` con `[SerializeField]` | Sí, y Unity lo muestra en el Inspector. |
| Campo `private` con `[WasmSerialized]` | Sí, pero Unity no lo muestra ni lo guarda, por lo que solo se conserva el valor que tiene el campo en el editor al compilar. |
| Campos `static` y `const` | No. |
| Propiedades, incluidas las propiedades automáticas | No. |
| Campo `public readonly` | La compilación falla con `CS0192`. Se debe añadir `[NonWasmSerialized]` o quitar `readonly`. |

Para editar un campo privado en el Inspector se usa `[SerializeField]`, igual que en Unity. `[WasmSerialized]` solo sirve para valores calculados en el editor, por ejemplo en `OnBeforeSerialize`.

Un campo excluido de la serialización no queda vacío en el juego, sino que conserva el valor asignado por su inicializador o por el constructor, ya que el juego crea el script con `new` antes de aplicar los valores guardados.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Tipos compatibles [#supported-types]

| Categoría | Tipos |
| --- | --- |
| Valores de C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` y cualquier `enum` |
| Valores de Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Objetos de Unity | `GameObject`, cualquier componente, incluidos otros scripts propios, y recursos como `Material`, `Mesh`, `Texture2D` o `AudioClip` |
| Curvas | `AnimationCurve`, `Gradient` |
| Eventos | `UnityEvent` compila y conserva sus escuchas en el Inspector, pero nunca las ejecuta con el CCK actual (véase [Campos UnityEvent](#unityevent-fields)) |
| Tipos propios | Clases y estructuras marcadas con `[Serializable]` y `partial` (véase el siguiente apartado) |
| Colecciones | `T[]` y `List<T>` de cualquiera de los tipos anteriores |

Los siguientes tipos no son compatibles y sus campos se omiten sin advertencias: `decimal`, `Dictionary` y los demás tipos de colecciones, arreglos o listas de arreglos o listas (`int[][]`, `List<int[]>`), clases genéricas propias y campos cuyo tipo es una interfaz. `UnityEvent<T>` ni siquiera compila.

## Clases y estructuras propias [#your-own-classes-and-structs]

Las clases y estructuras deben marcarse con `[System.Serializable]` y `partial`. Unity necesita `[Serializable]` para mostrar el tipo en el Inspector y la compilación genera en la otra parte de la declaración `partial` el código que guarda sus datos. `[WasmSerialized]` aplicado a una clase también funciona durante la compilación, pero Unity no muestra ni guarda el campo en ese caso, y el atributo no puede aplicarse a una estructura.

Todos los campos de instancia del tipo deben cumplir las reglas de inclusión anteriores: ser públicos y de un tipo compatible, o estar marcados con `[SerializeField]`. Basta con un campo auxiliar privado, un campo marcado con `[NonSerialized]` o `[NonWasmSerialized]` o una propiedad automática para que el tipo entero deje de ser compatible y se omitan todos los campos de ese tipo sin advertencias. Conviene mantener el estado auxiliar en el propio script o en otro tipo que no se serialice. Los métodos y los campos `static` y `const` no plantean problemas.

## Referencias a objetos y recursos [#references-to-objects-and-assets]

Un campo de referencia contiene una referencia al objeto del juego (véase [Funcionamiento de los scripts](architecture.md#object-references-are-handles)). Las operaciones disponibles dependen de aquello a lo que apunta el campo.

| Destino del campo | En el juego |
| --- | --- |
| Un objeto o componente del propio contenido | Una referencia activa que permite leer y modificar el objeto o componente. |
| Otro script propio | El propio objeto de script, con sus campos y métodos. |
| Un recurso, como un material, una malla, una textura o un clip de audio | Una referencia que permite leer y modificar el recurso. |
| Un recurso prefab del proyecto | No se puede usar. Todas las llamadas que comprueban el acceso fallan, incluida `Instantiate`. Se debe referenciar una copia en la escena o en el prop. |
| Un ScriptableObject propio | No es compatible. El módulo carece de una copia de la clase y de los datos del recurso, por lo que conviene mantener los datos compartidos en un script. |

Los campos `AnimationCurve` y `Gradient` contienen referencias activas a las copias de esos objetos en el juego, de modo que `speedCurve.Evaluate(t)` es una llamada al juego. Si se evalúan con frecuencia, conviene guardar los resultados para reutilizarlos.

## Campos UnityEvent [#unityevent-fields]

Un campo `public UnityEvent` compila y muestra la lista habitual de eventos en el Inspector, pero con el CCK actual la compilación no conecta las escuchas que se añaden allí. Llamar a `Invoke()` en el campo no produce ningún efecto, independientemente de las escuchas configuradas, y ni la compilación ni el juego emiten advertencias. El script debe llamar directamente a los métodos necesarios, por ejemplo mediante un campo que haga referencia a otro script.

La comunicación en el sentido contrario, cuando un botón de la interfaz o un CVR Interactable llama al script, sí funciona con argumentos y se explica en [Llamadas a scripts desde eventos de Unity](unity-events-rewiring.md).

## Ejecución de código durante la serialización [#running-code-around-serialization]

Hay dos eventos que permiten intervenir en el proceso. `OnBeforeSerialize` se ejecuta en el editor de Unity durante la compilación, justo antes de leer los valores, por lo que permite calcular datos que se incluyen en la build. `OnAfterDeserialize` se ejecuta en el juego justo después de aplicar los valores y antes de `Awake`. Una excepción en `OnAfterDeserialize` detiene todo el módulo, por lo que conviene mantenerlo sencillo.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Atributos del Inspector [#inspector-attributes]

El módulo reconoce los siguientes atributos de Unity, que se pueden usar en los campos: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` y, en las clases, `[RequireComponent]` y `[DefaultExecutionOrder]` (que compila pero no tiene efecto, véase [Orden de ejecución](events.md#execution-order)). Otros atributos de Unity como `[TextArea]`, `[Min]`, `[ContextMenu]` o `[FormerlySerializedAs]` compilan en Unity, pero hacen que falle la compilación de WASM con `CS0246`. Si se necesitan en el editor, se pueden excluir de la compilación de WASM mediante `#if !CVR_SCRIPTING_ENVIRONMENT` (véase [Creación de scripts](authoring.md#compile-defines)).

## Datos que no se guardan [#what-is-not-saved]

| Datos | Resultado |
| --- | --- |
| Cambios que el script hace durante la ejecución | Se pierden al descargar el contenido. Los datos del mundo se pueden guardar mediante el [Almacenamiento de archivos](file-storage.md). |
| Estado en otros clientes | Cada cliente, incluidos los de los jugadores que entran más tarde, parte de los valores del Inspector. El estado se puede transmitir por [Red](networking.md). |
| Valores de los campos del original al llamar a `Instantiate` | Los scripts de la copia reciben los valores del Inspector guardados al compilar. Los valores necesarios se asignan a la copia después de `Instantiate`. |
| Campos `static` | Se comparten entre todos los scripts de un mismo contenido y se restablecen cada vez que se carga el contenido. |
| Campos de tipos no compatibles | El valor de su inicializador. |

## Temas relacionados [#related]

[Creación de scripts](authoring.md) explica cómo se usan estos atributos al escribir un script, [Ciclo de vida del script](runtime-lifecycle.md) indica cuándo se aplican los valores y [Eventos](events.md) contiene la lista completa de eventos.
