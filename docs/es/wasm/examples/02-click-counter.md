---
title: "02: Contador de clics"
description: Un botón de la interfaz incrementa un contador mediante la reconexión de eventos persistentes de Unity y el recuento aparece en una etiqueta de TextMeshPro.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Este ejemplo muestra cómo un botón de la interfaz llama a un script de WASM. La llamada persistente de `UnityEngine.UI.Button.onClick` apunta a un método `public` marcado con `[ExternallyVisible]` en el comportamiento `ClickCounter`. Durante la compilación, el CCK reconecta la llamada para que el clic llegue al módulo WASM como `TriggerScriptEvent("OnClicked")`. El valor del contador se muestra en una etiqueta `TextMeshProUGUI`.

## Configuración de la escena (contexto de mundo) [#scene-setup-world-context]

La escena requiere un `Canvas` en el espacio del mundo con dos elementos hijos, un `Button` (`UnityEngine.UI.Button`) y un `TextMeshProUGUI` que muestre el recuento. Se puede añadir un segundo `Button` para reiniciar el contador.

Se añade el componente `ClickCounter` a un GameObject y se arrastra la etiqueta del contador al campo `Display`. En la lista **OnClick ()** del botón se seleccionan el componente `ClickCounter` como destino y el método `OnClicked`. Si hay un botón de reinicio, su lista debe apuntar a `OnResetClicked`. El componente `CCKWasmProjectDescriptor` va en la raíz de contenido del mundo.

El script no guarda ninguna referencia al botón, ya que la API de Unity disponible para WASM no expone `UnityEngine.UI.Button`. La conexión se establece íntegramente mediante las llamadas persistentes.

## Código [#code]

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

El archivo de ejemplo es `examples/02_ClickCounter.cs`.

## Reconexión durante la compilación [#what-happens-at-build-time]

Por cada `PersistentCall` de `Button.onClick` cuyo destino sea un `WasmBehaviour`, el CCK redirige `m_Target` al `WasmRuntimeBehaviour` que lo sustituye en el mismo GameObject. Para un callback sin valor de retorno, como `OnClicked`, reemplaza `m_MethodName` por `TriggerScriptEvent` y guarda el nombre original del método, `"OnClicked"`, en `m_StringArgument`.

Durante la ejecución, el clic invoca `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, que pasa el nombre del método a la función exportada `scripting_call_trigger_script_event`. Con ese nombre, el despachador generado localiza `OnClicked` en el comportamiento y lo invoca. El despachador solo expone métodos marcados con `[ExternallyVisible]`, por lo que cada método al que apunte un UnityEvent debe llevar ese atributo.

El mecanismo completo, incluida la variante de dos llamadas para argumentos tipados, se describe en [Reconexión de eventos de Unity](../unity-events-rewiring.md).

## Ejemplos de argumentos tipados [#typed-argument-examples]

| Método | Reconexión |
| --- | --- |
| `AddAmount(int)` | Si se vincula en el panel Inspector con un argumento entero fijo, el procesador inserta dos llamadas, `set__InternalEventIntArg(42)` y `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Se aplica el mismo mecanismo con `set__InternalEventStringArg` y `TriggerScriptEventString`. |

En las llamadas con argumentos, solo se pueden reconectar métodos que reciban uno. Las reglas se recogen en [Eventos](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Modelo de permisos [#permission-model]

La entrada de Unity activa `Button.onClick`, y la invocación llega al método del script a través de la llamada persistente, de `WasmRuntimeBehaviour` y de la función que exporta el módulo WASM. Para escribir en `TextMeshProUGUI.text`, la etiqueta debe formar parte del mismo contenido que el script (alcance `Self`), como ocurre si ambos están en el mismo mundo.

## Variantes del ejemplo [#things-to-try]

Un segundo `TextMeshProUGUI` puede mostrar el tiempo transcurrido desde el último clic si se calcula la diferencia entre los valores de `Time.time` en `Update`. También se puede conectar un deslizador cuyo `onValueChanged(float)` apunte a un método `public` marcado con `[ExternallyVisible]` y con la firma `void SetStep(float)`, ya que es posible reconectar una llamada con un único argumento de coma flotante. El recuento se puede conservar entre sesiones combinando este ejemplo con [05: Bloc de notas con almacenamiento de archivos](05-file-storage-notepad.md).

Los tipos de argumentos que admite un método del script se enumeran en [Eventos](../events.md).
