---
title: Llamadas a scripts desde eventos de Unity
description: "Llamadas a métodos WASM de ChilloutVR desde UI Button, Toggle, Slider, CVR Interactable u otro UnityEvent: tipos de argumento admitidos y depuración."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

En un mundo o prop se puede vincular un componente de interfaz `Button`, `Toggle`, `Slider`, `Dropdown` o un campo de entrada, un CVR Interactable o cualquier otro componente con un UnityEvent a un método del script desde el Inspector, igual que con un script normal de Unity. El método debe ser `public`, llevar el atributo `[ExternallyVisible]` y no recibir argumentos o recibir uno de tipo `int`, `float`, `string`, `bool` o `UnityEngine.Object`. Los eventos de animación no pueden llamarlo directamente (véase [Origen de las llamadas](#where-the-call-can-come-from)).

## Configuración [#setting-it-up]

1. Escribir un método `public` sin parámetros o con un parámetro de un tipo admitido y añadirle `[ExternallyVisible]`.
2. Seleccionar el componente con el evento, por ejemplo el `Button`, y pulsar + debajo de su evento (On Click).
3. Arrastrar el GameObject que contiene el script al campo de objeto y seleccionar el script y su método en la lista de funciones. Para un método con un parámetro, seleccionar la entrada de Dynamic para recibir el valor del componente (el valor del deslizador, el estado de la casilla, el texto) o la de Static para introducir un valor fijo.
4. Compilar. El CCK redirige cada llamada al script durante la compilación y deja una línea `[RewireUnityEvents]` por llamada en la ventana Console de Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Requisito del atributo `[ExternallyVisible]` [#externallyvisible-is-required]

El juego invoca el método por nombre y solo puede localizar así los métodos marcados con `[ExternallyVisible]`. Si falta el atributo, no aparece ningún aviso. El Inspector muestra el método, la compilación termina correctamente y, durante la ejecución, la llamada no tiene efecto ni genera errores. El atributo también funciona en métodos privados, pero la lista de funciones de Unity solo ofrece métodos públicos, por lo que el método debe ser `public`.

Cada método que se invoque de esta forma debe tener un nombre propio. El módulo solo reconoce un método por nombre, el primero que se declara en la clase. Las demás sobrecargas nunca se invocan y vincular un nombre con sobrecargas a un valor dinámico puede provocar un error de compilación.

Los métodos que el juego invoca automáticamente no necesitan el atributo. Es el caso de los eventos de Unity y del juego, como `Update` u `OnPlayerJoined`, los métodos que se suscriben a `Networking.OnReceiveMessage` y las llamadas entre scripts propios.

## Tipos de argumentos [#argument-types]

| Tipo de parámetro | Valor fijo del Inspector | Valor dinámico del evento |
| --- | --- | --- |
| Ninguno | Sí | No aplicable |
| `int` | Sí | Sí, por ejemplo de `Dropdown.onValueChanged` |
| `float` | Sí | Sí, por ejemplo de `Slider.onValueChanged` |
| `string` | Sí, salvo una cadena vacía | Sí, salvo una cadena vacía |
| `bool` | Sí | Sí, por ejemplo de `Toggle.onValueChanged` |
| `UnityEngine.Object` o cualquier subclase, como `GameObject`, `Transform` o `Material` | Sí, salvo None | Sí, salvo None |
| Cualquier otro, como `Vector2` de `ScrollRect.onValueChanged` | Unity no lo ofrece | No |

Hay tres casos que fallan durante la ejecución, cada uno con un error en el registro del juego y sin llegar a invocar el método. Una cadena vacía, introducida como valor fijo o enviada por un campo de entrada que se ha vaciado, provoca una `ArgumentNullException`. Un argumento de objeto con el valor None provoca una `NullReferenceException`. Si el tipo del valor dinámico no está admitido, el argumento se descarta durante la compilación, de modo que el juego intenta invocar el método sin él y la llamada falla con una `IndexOutOfRangeException` antes de que se ejecute el método. En estos eventos se puede usar un método sin parámetros y leer el valor desde el propio componente.

Además de invocar métodos del script, un UnityEvent puede activarlo y desactivarlo mediante su casilla `enabled`. Durante la compilación se desactivan las llamadas heredadas que no tienen sentido en el juego: `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` y `StopAllCoroutines`.

## Origen de las llamadas [#where-the-call-can-come-from]

| Origen | Configuración de la llamada |
| --- | --- |
| Componentes de interfaz (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, campos de entrada), en mundos y props | Mediante su evento en el Inspector, según el procedimiento anterior. Los avatares no pueden utilizarlos, ya que el juego elimina todos sus objetos de interfaz al cargarlos. |
| CVR Interactable, en mundos y props | Se añade una acción con la operación Method Call y se vincula el método en su evento. |
| Eventos de animación, en mundos y props | No directamente. Al cargar el contenido, el juego elimina todos los eventos de animación cuya función no figura en su lista reducida de funciones de componentes de CVR, por lo que el script nunca recibe un evento de animación con el nombre de su método. La única vía es el activador personalizado de CVR Interactable. La función del evento de animación debe llamarse `CustomTrigger`, debe haber un CVR Interactable en el mismo GameObject que el `Animator` y este componente debe tener una acción On Custom Trigger con un Method Call que invoque el método. |
| Otros componentes del contenido | Cualquier UnityEvent de un componente que el juego conserve para ese tipo de contenido. [Componentes permitidos](/cck/allowed-components) indica qué componentes se conservan en cada tipo de contenido y qué llamadas de eventos se mantienen. |

## Cliente que ejecuta el método [#which-client-runs-the-method]

Un UnityEvent se ejecuta en el cliente donde se invoca, sin enviar nada a los demás clientes. Al pulsar un botón de la interfaz, el método solo se ejecuta para el jugador que lo pulsó. Para que todos perciban el resultado, el script debe enviar un mensaje de red y reaccionar a él en cada cliente:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` entrega el mensaje también a la copia del propio remitente, de modo que el jugador que pulsó el botón escucha la campana a través del mismo código. [Comunicación en red](networking.md) explica los límites de tamaño y frecuencia de los mensajes.

El sentido inverso, un campo `UnityEvent` del script que se invoca desde el código, se describe en [Campos UnityEvent](serialization.md#unityevent-fields). Sus escuchas nunca se ejecutan en el CCK actual.

## ¿Por qué no tiene efecto la llamada? [#when-the-call-does-nothing]

La ventana Console de Unity después de compilar y el registro del juego después de pulsar el botón permiten identificar el problema. Durante la compilación se registra una línea por cada llamada redirigida, como `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` o `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Síntoma | Causa y solución |
| --- | --- |
| No hay ninguna línea `[RewireUnityEvents]` para la llamada | El destino del evento no es un script de este contenido o falta el destino. Se debe comprobar el campo de objeto del evento. |
| La línea aparece, pero no hay nada en el registro del juego | Al método le falta `[ExternallyVisible]` o se cambió su nombre después de vincularlo (en ese caso, Unity muestra que falta el destino). Se debe añadir el atributo o volver a seleccionar el método. |
| `-> no-op (disabled)` | El evento invoca uno de los métodos heredados desactivados, como `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` para un método con parámetro | El tipo de valor del evento no está admitido. En el registro del juego aparece una `IndexOutOfRangeException`. |
| Advertencia `Unhandled argument mode` | La llamada usa un modo de argumento que el CCK no redirige. Se debe volver a vincular con un tipo admitido. |
| `ArgumentNullException` o `NullReferenceException` en el registro del juego | Se pasó una cadena vacía o un objeto con el valor None. |
| `... threw ..., dispatching to the wasm module to handle.` | El método se ejecutó, pero se rechazó una llamada de su interior (véase [Permisos de acceso de los scripts](permissions.md)). |
| Funciona para el jugador local, pero los demás no perciben el resultado | Es el comportamiento previsto de los eventos de interfaz. Se debe enviar un mensaje de red como en el ejemplo anterior. |

Si se añade un `Debug.Log` con una etiqueta en la primera línea del método, el registro del juego permite comprobar si el método llegó a ejecutarse.

## Páginas relacionadas [#related]

[Eventos](events.md) enumera los eventos que el juego invoca por nombre, [Creación de scripts](authoring.md) recoge las reglas de las clases de scripts y [Errores de compilación y depuración](errors-and-debugging.md) indica dónde encontrar el registro del juego.
