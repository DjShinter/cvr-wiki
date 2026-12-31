---
title: "02: Contador de clics"
description: Botón de la interfaz que incrementa un contador visible en una etiqueta de TextMeshPro y que se conecta al script mediante la lista On Click del botón.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

En este ejemplo se crea un botón en el espacio del mundo que cuenta los clics y muestra el total en una etiqueta de TextMeshPro. Sirve para ver cómo un botón de la interfaz, o cualquier otro UnityEvent, llama a un método del script. El método se selecciona en la lista On Click del botón y debe ser `public` y llevar el atributo `[ExternallyVisible]`. El ejemplo está pensado para un mundo, pero también funciona en props.

## Configuración de la escena [#scene-setup]

1. Crear un `Canvas` en el mundo y establecer el modo de renderizado en World Space.
2. Añadir un `Button` (`UnityEngine.UI.Button`) y una etiqueta `TextMeshProUGUI` como hijos. Se puede añadir un segundo `Button` para reiniciar el contador.
3. Crear un GameObject, añadir el componente `ClickCounter` y arrastrar la etiqueta al campo `Display`.
4. En la lista On Click () del botón, añadir una entrada, arrastrar el GameObject que tiene el componente `ClickCounter` y seleccionar `ClickCounter > OnClicked`. Repetir el procedimiento en el botón de reinicio con `OnResetClicked`.

El script no guarda ninguna referencia al botón. Como `UnityEngine.UI.Button` no está disponible para los scripts, no se pueden añadir escuchas desde el código. La conexión se configura en el Inspector.

## Código [#code]

Este script se ejecuta en mundos y props.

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

También se puede descargar desde [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Llamada al método al pulsar el botón [#how-the-click-reaches-your-method]

Al compilar, el CCK reconecta todas las entradas de UnityEvent que apuntan a un script para que el juego pueda llamar al método por su nombre. La consola de Unity muestra una línea con `[RewireUnityEvents]` por cada entrada que ha procesado. En el juego, el clic ejecuta el método como cualquier otro evento.

Para que funcione hay dos requisitos. El método debe ser `public`, ya que de lo contrario Unity no lo muestra en el menú desplegable. También debe llevar `[ExternallyVisible]`, porque el CCK solo permite llamar desde eventos a los métodos con ese atributo. Si se pulsa un botón cuya entrada apunta a un método sin el atributo, no ocurre nada.

| Método | Configuración de la conexión |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Sin argumentos. Se selecciona el método en la lista On Click (). |
| `AddAmount(int)` | Se selecciona y se escribe un número en la entrada (argumento fijo), por ejemplo `5`. |
| `SetLabel(string)` | Del mismo modo, con una cadena como argumento fijo. |

Un método puede recibir cero argumentos o uno de tipo `int`, `float`, `string`, `bool` o `UnityEngine.Object`. Además de usar un valor fijo escrito en la entrada, se puede recibir un argumento del propio evento, como el `float` de On Value Changed de un `Slider` o el `string` de un campo de entrada. En [Eventos](../events.md#calling-your-methods-from-unity-events) se detallan todas las reglas.

## Compatibilidad por tipo de contenido [#where-it-works]

En un mundo, la etiqueta forma parte de la escena del mundo, así que el script puede modificarla. En un prop funciona igual, siempre que la etiqueta esté dentro del prop. Al escribir en `text` de una etiqueta que pertenece a otro contenido, se lanza una excepción que indica que el destino no pertenece al contenido del script. En un avatar, la escritura en la etiqueta lanza una excepción en la versión actual del juego ([Ejemplos de avatar](avatar/index.md)).

El recuento es independiente en cada cliente. Cada jugador tiene su propio contador y los demás no ven sus clics. En [06: Contador sincronizado en red](06-networked-counter.md) se comparte el recuento.

## Prueba del script [#test-it]

Para probarlo se usa Build & Test en el panel de compilación del CCK. En el juego, al pulsar el botón con el láser o el ratón, la etiqueta muestra cómo aumenta el recuento, y al pulsar el botón de reinicio vuelve a cero. Si el clic no tiene efecto, conviene comprobar que la entrada de On Click () sigue apuntando a `ClickCounter` y que el método lleva `[ExternallyVisible]`, y después buscar alguna excepción en el registro del juego ([Registros del juego](/logs/)).

## Variantes del ejemplo [#things-to-try]

Se puede añadir un segundo `TextMeshProUGUI` que muestre el tiempo transcurrido desde el último clic, calculado a partir de `Time.time` en `Update`. También se puede conectar On Value Changed (Single) de un `Slider` a un nuevo método `public` con `[ExternallyVisible]` y firma `void SetStep(float)`, seleccionando la entrada dinámica para que reciba el valor del deslizador. Para mantener el recuento entre sesiones, se puede combinar este ejemplo con [05: Bloc de notas con almacenamiento de archivos](05-file-storage-notepad.md).

[Reconexión de eventos de Unity](../unity-events-rewiring.md) explica con más detalle lo que ocurre durante la compilación.
