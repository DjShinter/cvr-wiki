---
title: Atributos disponibles
description: Atributos de C# para serializar datos y llamar a métodos desde UnityEvent en scripts de WASM de CVR, y atributos de Unity que el entorno de ejecución ignora.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR añade cuatro atributos propios al espacio de nombres `WasmScripting`. Con `[WasmSerialized]`, `[NonWasmSerialized]` y `[ExternallyVisible]` se determina qué datos se serializan en el módulo y a qué métodos puede llamar el anfitrión por su nombre. El cuarto, `[WasmRuntimeInitializeOnLoadMethod]`, está reservado y su implementación sigue pendiente. Los atributos del Inspector de Unity siguen funcionando en el editor, aunque el entorno de ejecución de CVR nunca los consulta. El comportamiento de estos atributos se mantiene en CCK 4.0.3-Preview.2-WASM.

## Atributos de CVR [#cvr-attributes]

En el CCK, los atributos se definen en el espacio de nombres `WasmScripting` de Assembly-CSharp.dll. El juego incluye definiciones equivalentes en su propio espacio de nombres `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Atributo | Destinos | Función |
| --- | --- | --- |
| `[WasmSerialized]` | campo, clase | Permite serializar un campo privado o, si se aplica a una clase, los campos que sean de ese tipo. |
| `[NonWasmSerialized]` | campo | Impide que se serialice un campo público. |
| `[ExternallyVisible]` | método | Permite al anfitrión llamar al método por su nombre, tanto desde un UnityEvent como desde un evento de script. |
| `[WasmRuntimeInitializeOnLoadMethod]` | sin restricciones | Atributo reservado. Un comentario TODO indica que su implementación sigue pendiente y ningún código lo consulta. |

### `[WasmSerialized]` [#wasmserialized]

El atributo se define en `WasmScripting.allow`, cuyo comentario de documentación indica que, de forma predeterminada, se serializan los tipos básicos de C# (`int`, `bool`, `string`, entre otros), los objetos de Unity, los arreglos, `IList` e `IDictionary`. Si un campo es de una clase personalizada que carece de `[WasmSerialized]`, el serializador omite el campo por completo, de modo que el valor asignado en el Inspector nunca llega al módulo.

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

Durante la compilación, el serializador (`WasmScripting.Serialization.WasmSerializer`) escribe los valores de cada comportamiento en el `WasmRuntimeBehaviour` correspondiente. El proceso se describe en [Serialización](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Este atributo también se define en `WasmScripting.allow` y se aplica a los campos públicos que deben quedar fuera del módulo, como los que guardan el estado de depuración o datos de estado que solo usa el editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

La declaración de `WasmScripting.ExternallyVisibleAttribute` especifica `[AttributeUsage(AttributeTargets.Method)]`.

Todo método al que el anfitrión llame por su nombre debe llevar este atributo. Se incluyen los métodos a los que apuntan las escuchas persistentes de UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, eventos de animación) y los asociados a cualquier evento de script que el anfitrión dispare por el nombre del método. Aunque falte el atributo, el procesador de compilación reconecta la escucha, pero el despachador del módulo carece de una entrada para ese nombre y la llamada no tiene efecto. Por eso un botón puede parecer bien conectado en el Inspector y aun así no responder al pulsarlo.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

El atributo es innecesario en los métodos de ciclo de vida y de física de Unity (`Start`, `Update`, `OnTriggerEnter`, entre otros), en los eventos del juego de CVR (`OnPlayerJoined`, `OnPlayerLeft`, entre otros), en las suscripciones a delegados como `Networking.OnReceiveMessage` y en las llamadas directas entre comportamientos propios. La [reconexión de eventos de Unity](../unity-events-rewiring.md) explica estas diferencias.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` se limita a declarar la clase y a señalar con un comentario TODO que queda por implementar. Ni el proceso de compilación del CCK ni el juego consultan este atributo, por lo que nunca se ejecuta el método que lo lleva.

## Atributos de Unity [#unity-attributes]

| Atributo | Efecto en un script de WASM |
| --- | --- |
| `[SerializeField]` | Hace visible un campo privado en el Inspector. Como de forma predeterminada solo se serializan los campos públicos, también hace falta `[WasmSerialized]` para que el valor llegue al módulo. |
| `[Serializable]` | Permite editar una clase personalizada en el Inspector. Para serializar sus valores se combina con `[WasmSerialized]`. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Solo tienen efecto en el editor, donde determinan cómo presenta el Inspector los campos al configurar el `WasmBehaviour`. |
| `[ContextMenu]` | El método se ejecuta únicamente en el editor, nunca en CVR. |
| `[DefaultExecutionOrder]` | No altera el momento en que se ejecuta la máquina virtual respecto de los sistemas de Unity o CVR. El anfitrión envía las referencias de todos los comportamientos activos en una sola llamada por máquina virtual para cada `Update`, `LateUpdate` y `FixedUpdate`, por lo que el orden entre comportamientos se decide dentro del entorno de ejecución del módulo. Ese entorno no forma parte del código fuente de referencia y conviene evitar toda dependencia de este atributo para fijar el orden. |
| `[RuntimeInitializeOnLoadMethod]` | El entorno de ejecución de WASM nunca invoca los métodos marcados con este atributo de Unity. |
| `[DllImport]` | El atributo no funciona, ya que el módulo solo puede importar lo que define el enlazador de CVR. |
| `[Preserve]` | No influye en el recorte de código que realiza NativeAOT. |

## Páginas relacionadas [#related]

[Creación de scripts](../authoring.md) sitúa estos atributos en el proceso de trabajo y [Serialización](../serialization.md) detalla qué datos se serializan y cómo. En [Reconexión de eventos de Unity](../unity-events-rewiring.md) se explica por qué hace falta `[ExternallyVisible]`.
