---
title: Atributos disponibles
description: "Atributos de C# relevantes para WASM de ChilloutVR: campos que llegan al script, métodos que pueden invocar los botones y atributos que impiden compilar."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

En un script de WASM, los atributos determinan qué valores de los campos del Inspector llegan al script en el juego y qué métodos puede invocar un botón u otro UnityEvent. CVR añade `[WasmSerialized]`, `[NonWasmSerialized]` y `[ExternallyVisible]` en el espacio de nombres `WasmScripting`. También funcionan varios atributos de Unity, aunque algunos de uso habitual provocan errores de compilación.

## Campos cuyos valores llegan al script [#which-fields-reach-your-script]

Los valores configurados en el Inspector se guardan al compilar y los campos ya contienen esos valores antes de que se ejecute `Awake`. Se guardan los siguientes campos.

| Campo | Se guarda |
| --- | --- |
| `public` | Sí, salvo si lleva `[NonWasmSerialized]` o `[NonSerialized]` |
| `private` con `[WasmSerialized]` o `[SerializeField]` | Sí |
| Cualquier otro campo `private` | No, comienza con su valor predeterminado |

| Tipo de campo | Se guarda |
| --- | --- |
| Números, `bool`, enumeraciones y estructuras de Unity como `Vector3`, `Color` o `LayerMask` | Sí |
| `string` | Sí |
| Referencias a objetos de Unity, como componentes, GameObjects, materiales, clips de audio y otros recursos | Sí |
| `UnityEvent` | Sí |
| Clases propias marcadas con `[WasmSerialized]` o `[Serializable]`, declaradas `partial` y que no sean genéricas | Sí, campo por campo, siempre que todos los campos de instancia de la clase se guarden según estas reglas. Si hay uno que no se guarda (un campo privado sin `[SerializeField]` ni `[WasmSerialized]`, un campo con `[NonSerialized]` o `[NonWasmSerialized]`, un diccionario o una propiedad automática), se omiten todos los campos de ese tipo de clase sin emitir ninguna advertencia |
| Arreglos y `List<T>` de los tipos anteriores | Sí |
| Diccionarios, campos declarados con un tipo de interfaz como `IList<T>` y clases sin ninguno de los dos atributos | No |

El comentario de `[WasmSerialized]` indica que `IList` e `IDictionary` se guardan de forma predeterminada. En el CCK actual se guarda un campo de tipo `List<T>`, pero se omiten los campos declarados con un tipo de interfaz como `IList<T>` y todos los diccionarios. La página de [Serialización](../serialization.md) explica los detalles.

## Atributos de CVR [#cvr-attributes]

| Atributo | Se aplica a | Función |
| --- | --- | --- |
| `[WasmSerialized]` | Campo o clase | Si se aplica a un campo privado, guarda su valor. Si se aplica a una clase, permite guardar los campos de ese tipo |
| `[NonWasmSerialized]` | Campo | Excluye un campo público |
| `[ExternallyVisible]` | Método | Permite que un UnityEvent, como el evento `onClick` de un botón, invoque el método por su nombre |

### `[WasmSerialized]` en una clase [#wasmserialized-on-a-class]

Una clase que se utiliza como tipo de campo debe llevar `[WasmSerialized]` o `[Serializable]` y declararse como `partial`, ya que el CCK agrega el código de guardado a la propia clase. Sin `partial`, el CCK lanza una excepción `InvalidCastException` al compilar siempre que el campo contenga un valor, y Unity asigna un valor a todos los campos `[Serializable]` que muestra en el Inspector. Para editar los valores en el Inspector hace falta `[Serializable]`, ya que Unity solo muestra allí las clases con `[Serializable]`.

Todos los campos de instancia de la clase deben guardarse según las reglas anteriores. Basta con un campo auxiliar privado, un campo con `[NonSerialized]` o `[NonWasmSerialized]`, o una propiedad automática para que el CCK omita todos los campos de ese tipo de clase sin emitir ninguna advertencia, aunque Unity siga mostrando una clase `[Serializable]` en el Inspector. Los datos auxiliares pueden mantenerse en el comportamiento. Los métodos, los campos `static` y los campos `const` no plantean problemas (véase [Serialización](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

El atributo es necesario en todos los métodos que invoca un UnityEvent, incluidas las escuchas persistentes de `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` y los demás UnityEvent del contenido. Al compilar, el CCK reconecta cada escucha para llamar al método por su nombre incluso si falta el atributo, pero en el juego solo se pueden localizar por su nombre los métodos que lo llevan. Sin el atributo, el botón parece estar bien conectado en el Inspector, pero al pulsarlo no ocurre nada ni aparece ningún error. [Reconexión de eventos de Unity](../unity-events-rewiring.md) enumera los tipos de argumentos que puede recibir un método.

El atributo no hace falta en los mensajes de Unity (`Start`, `Update`, `OnTriggerEnter` y los demás), los eventos de CVR (`OnPlayerJoined`, `OnInputReady` y los demás), las suscripciones a delegados como `Networking.OnReceiveMessage` ni las llamadas entre comportamientos propios.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

La versión del CCK que usa Unity declara este atributo como marcador reservado. Ningún código lo consulta y la API de la build no lo incluye, por lo que un script que lo utilice no compila y produce el error CS0246.

## Atributos de Unity [#unity-attributes]

| Atributo | En un script de WASM |
| --- | --- |
| `[SerializeField]` | Muestra un campo privado en el Inspector y guarda su valor, al igual que `[WasmSerialized]` |
| `[Serializable]` | Muestra la clase en el Inspector y, con `partial`, permite guardarla (según lo explicado antes) |
| `[NonSerialized]` | Excluye un campo público, al igual que `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Compilan y solo tienen efecto en el editor de Unity. Un campo público con `[HideInInspector]` se guarda igualmente, con el valor que haya conservado Unity |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Solo existen en Unity, por lo que provocan un error de compilación. Se deben incluir dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`, como en el ejemplo |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | No están disponibles en la build, de modo que la compilación falla. Tampoco habría ningún código que los invocara |
| `[DefaultExecutionOrder]` | Compila, pero no tiene efecto en el juego. Todos los comportamientos reciben el mismo orden de ejecución y no hay un orden fijo entre los comportamientos del mismo contenido |
| `[DllImport]` | Compila, pero en el juego no hay código nativo que cargar. Al llamar al método se produce una excepción `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Si un comportamiento debe ejecutarse antes que otro, puede invocar al segundo directamente, sin depender del orden de ejecución. Por ejemplo, en el `Update` de un comportamiento se puede llamar a un método del otro.

## Páginas relacionadas [#related]

[Serialización](../serialization.md) explica qué se guarda y cuándo, [Reconexión de eventos de Unity](../unity-events-rewiring.md) detalla por qué hace falta `[ExternallyVisible]` y [Creación de scripts](../authoring.md) sitúa estos atributos en el proceso de trabajo.
