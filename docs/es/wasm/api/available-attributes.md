---
title: Atributos disponibles
description: Qué atributos de C# puedes usar para serializar datos y hacer llamadas desde UnityEvent en scripts de WASM de CVR, y cuáles de Unity ignora el entorno de ejecución.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR añade cuatro atributos propios en el espacio de nombres `WasmScripting`. Los tres primeros, `[WasmSerialized]`, `[NonWasmSerialized]` y `[ExternallyVisible]`, controlan qué se serializa en el módulo y qué métodos puede llamar por nombre el anfitrión. El cuarto, `[WasmRuntimeInitializeOnLoadMethod]`, está reservado y aún no tiene implementación. Los atributos del inspector de Unity siguen funcionando en el editor, aunque el entorno de ejecución de CVR nunca los lee. Este comportamiento se mantiene en CCK 4.0.3-Preview.2-WASM.

## Atributos de CVR

El CCK define estos atributos en el espacio de nombres `WasmScripting` (Assembly-CSharp.dll). El juego tiene sus propias copias en su espacio de nombres `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Atributo | Se aplica a | Para qué sirve |
| --- | --- | --- |
| `[WasmSerialized]` | campo, clase | Incluye un campo privado en la serialización. Si lo aplicas a una clase, permite serializar los campos de ese tipo. |
| `[NonWasmSerialized]` | campo | Excluye un campo público de la serialización. |
| `[ExternallyVisible]` | método | Permite que el anfitrión llame a un método por su nombre, por ejemplo desde UnityEvent o desde un evento de script. |
| `[WasmRuntimeInitializeOnLoadMethod]` | sin restricciones | Reservado. El código deja pendiente su implementación con un TODO y nadie lo lee. |

### `[WasmSerialized]`

Se define en `WasmScripting.allow`. Según el comentario de documentación, los tipos básicos de C# (`int`, `bool`, `string`, entre otros), los objetos de Unity, los arreglos, `IList` e `IDictionary` se serializan de forma predeterminada. Si el tipo de un campo es una clase personalizada sin `[WasmSerialized]`, el serializador omite el campo y el valor que asignes en el inspector nunca llega al módulo.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

El serializador (`WasmScripting.Serialization.WasmSerializer`) se ejecuta durante la compilación y escribe los valores de cada comportamiento en su `WasmRuntimeBehaviour`. Consulta [Serialización](../serialization.md).

### `[NonWasmSerialized]`

También se define en `WasmScripting.allow`. Aplícalo a los campos públicos que deban quedar fuera del módulo, como los que guardan el estado de depuración o el estado que solo usa el editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Se define en `WasmScripting.ExternallyVisibleAttribute` como `[AttributeUsage(AttributeTargets.Method)]`.

Pon este atributo en cada método que el anfitrión llame por su nombre. Esto incluye los métodos asociados a escuchas persistentes de UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, eventos de animación) y a cualquier evento de script que el anfitrión active por el nombre del método. El procesador de compilación vuelve a conectar la escucha aunque falte el atributo. Si falta, el despachador del módulo no tiene ninguna entrada para ese nombre y la llamada no hace nada. El botón parece bien conectado en el inspector, pero al pulsarlo no ocurre nada.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Puedes omitirlo en los métodos del ciclo de vida y de física de Unity (`Start`, `Update`, `OnTriggerEnter`, entre otros), en los eventos del juego de CVR (`OnPlayerJoined`, `OnPlayerLeft`, entre otros), en las suscripciones a delegados como `Networking.OnReceiveMessage` y en las llamadas directas entre tus propios comportamientos. Consulta [Reconexión de eventos de Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` solo declara la clase y deja pendiente su implementación con un TODO. El atributo nunca se activa porque el proceso de compilación del CCK y el juego lo ignoran.

## Atributos de Unity

| Atributo | Efecto en un script de WASM |
| --- | --- |
| `[SerializeField]` | Muestra un campo privado en el inspector. Para que su valor llegue al módulo, añade `[WasmSerialized]`, ya que de forma predeterminada solo se serializan los campos públicos. |
| `[Serializable]` | Permite editar una clase personalizada en el inspector. Combínalo con `[WasmSerialized]` para que se serialicen sus valores. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Solo afectan al editor. Cambian cómo se muestra el inspector al configurar el `WasmBehaviour`. |
| `[ContextMenu]` | Solo se ejecuta en el editor. |
| `[DefaultExecutionOrder]` | No cambia cuándo se ejecuta la máquina virtual con respecto a los sistemas de Unity o CVR. El anfitrión envía cada `Update`, `LateUpdate` y `FixedUpdate` en una sola llamada por máquina virtual, con las referencias de todos los comportamientos activos. El orden entre comportamientos se decide en el entorno de ejecución del módulo, que no forma parte del código fuente de referencia. Evita depender de ese orden. |
| `[RuntimeInitializeOnLoadMethod]` | El entorno de ejecución de WASM nunca invoca la versión de Unity. |
| `[DllImport]` | Un módulo solo puede importar lo que define el enlazador de CVR, así que este atributo no funciona. |
| `[Preserve]` | No afecta al recorte de código de NativeAOT. |

## Páginas relacionadas

En [Creación de scripts](../authoring.md) puedes ver cuándo usar estos atributos. [Serialización](../serialization.md) explica qué se serializa y cómo, y [Reconexión de eventos de Unity](../unity-events-rewiring.md) explica por qué hace falta `[ExternallyVisible]`.
