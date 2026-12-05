---
title: "02: Contador de clics"
description: Un botón de la interfaz incrementa un contador que se muestra en una etiqueta de TextMeshPro mediante la reconexión de eventos persistentes de Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Este ejemplo muestra cómo un botón de la interfaz llama a un script de WASM. La llamada persistente de `UnityEngine.UI.Button.onClick` apunta a un método `public` marcado con `[ExternallyVisible]` en el comportamiento `ClickCounter`. Al compilar, el CCK reescribe la llamada para que el clic llegue al módulo de WASM como `TriggerScriptEvent("OnClicked")`. El recuento aparece en una etiqueta `TextMeshProUGUI`.

## Configuración de la escena (contexto de mundo)

Crea un `Canvas` que se renderice en el espacio del mundo y agrega dos hijos, un `Button` (`UnityEngine.UI.Button`) y un `TextMeshProUGUI` para mostrar el recuento. Puedes agregar otro `Button` para reiniciarlo.

Agrega un GameObject con el componente `ClickCounter` y arrastra el texto del recuento al campo `Display`. En la lista **OnClick ()** del botón, apunta al componente `ClickCounter` y elige `OnClicked`. En la lista del botón de reinicio, selecciona `OnResetClicked`. Agrega un `CCKWasmProjectDescriptor` a la raíz de contenido del mundo.

El script funciona sin guardar ninguna referencia al botón. Los enlaces de la API de Unity no incluyen `UnityEngine.UI.Button`, así que toda la conexión pasa por el sistema de llamadas persistentes.

## Código

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

El código está en `examples/02_ClickCounter.cs`.

## Qué pasa durante la compilación

Por cada `PersistentCall` de `Button.onClick` que apunta a un `WasmBehaviour`, el CCK redirige `m_Target` al `WasmRuntimeBehaviour` que lo reemplaza en el mismo GameObject. Para las funciones de devolución de llamada sin valor de retorno, como `OnClicked`, sustituye `m_MethodName` por `TriggerScriptEvent` y guarda el nombre original del método, `"OnClicked"`, como `m_StringArgument`.

Durante la ejecución, un clic invoca `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, que pasa el nombre del método a la función `scripting_call_trigger_script_event` que exporta el módulo. El despachador generado busca `OnClicked` en ese comportamiento y lo invoca. Como el despachador solo expone métodos marcados con `[ExternallyVisible]`, agrega ese atributo a cada método al que apunte un UnityEvent.

En [Reconexión de eventos de Unity](../unity-events-rewiring.md) se explica todo el mecanismo, incluida la variante de dos llamadas para argumentos con tipo.

## Ejemplos de argumentos con tipo

| Método | Reconexión |
| --- | --- |
| `AddAmount(int)` | Asígnalo en el Inspector con un argumento entero estático. El procesador inserta dos llamadas, `set__InternalEventIntArg(42)` y `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Funciona igual, con `set__InternalEventStringArg` y `TriggerScriptEventString`. |

Si el método recibe argumentos, solo puedes reconectarlo si recibe uno. Consulta [Eventos](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) para ver las reglas.

## Modelo de permisos

La entrada de Unity llega a `Button.onClick` y pasa por la llamada persistente, `WasmRuntimeBehaviour` y la función que exporta el módulo antes de llegar a tu método. Para escribir en `TextMeshProUGUI.text`, la etiqueta debe estar dentro de tu propio contenido (alcance `Self`). Basta con que esté en el mismo mundo.

## Qué puedes probar

Puedes añadir un segundo `TextMeshProUGUI` que muestre el tiempo transcurrido desde el último clic. Calcula la diferencia de `Time.time` en `Update`. También puedes usar un control deslizante. Haz que su `onValueChanged(float)` apunte a un método `public` marcado con `[ExternallyVisible]` y con la firma `void SetStep(float)`, ya que puedes reconectar una llamada con un único argumento de coma flotante. Para conservar el recuento entre sesiones, combina este ejemplo con [05: Bloc de notas con almacenamiento de archivos](05-file-storage-notepad.md).

[Eventos](../events.md) enumera los tipos de argumentos que acepta un método de script.
