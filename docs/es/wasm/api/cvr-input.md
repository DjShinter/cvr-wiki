---
title: Entrada de CVR
description: "CVR.CVRInput lee movimiento, entrada de cámara y botones del jugador local en scripts de mundo, prop y avatar. Los de mundo pueden sustituir las entradas."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Con `CVR.CVRInput`, un script puede consultar los controles del jugador en el equipo local. Incluye el movimiento, la entrada de cámara, la interacción, el agarre, el salto y la carrera, así como los valores del fotograma de entrada anterior. La lectura funciona en scripts de mundos, props y avatares sin costo alguno, ya que el juego proporciona los valores al script una vez por fotograma de entrada. Los scripts de mundo también pueden sustituir las entradas.

## Jugador al que corresponden las entradas [#whose-input-you-read]

`CVRInput` siempre informa de las entradas del jugador local. Un script de prop o avatar se ejecuta en todos los clientes que tienen cargado ese contenido y permiten ejecutar sus scripts. Por tanto, cada copia lee los controles de su jugador local, independientemente de quién haya generado el prop o lleve el avatar. Antes de reaccionar a las entradas, conviene determinar qué copia del script debe hacerlo.

| Ubicación del script | Jugador al que debe responder | Comprobación |
| --- | --- | --- |
| Un prop | Quien lo generó | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Un avatar | Quien lleva el avatar | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Un mundo | Cada jugador en su propio cliente | No hace falta ninguna comprobación |

Este script de prop cuenta únicamente los clics del gatillo del jugador que lo generó.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## Correspondencia de botones [#which-button-is-which]

| Campo y botón | Modo escritorio | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Botón izquierdo del mouse (Interact) | Gatillo del mando derecho |
| `GripRight`, `CVRButton.GripRight` | Botón derecho del mouse (Grab) | Botón de agarre del mando derecho |
| `InteractLeft`, `GripLeft` | Sin control mediante el mouse | Gatillo y botón de agarre del mando izquierdo |
| `CVRButton.Jump` | Barra espaciadora | Control del mando asignado al salto |
| `CVRButton.Sprint` | Shift | Control del mando asignado a la carrera |
| `Movement` | Teclas de movimiento | Palanca de movimiento |
| `Look` | Movimiento del mouse | Palanca de giro |

En modo escritorio, los valores de interacción y agarre son `0` o `1`. En VR son analógicos, de 0 a 1. La columna de modo escritorio recoge las asignaciones fijas de teclado y mouse del juego, que no se pueden cambiar en la versión actual. Si un jugador configura Keyboard Sprint Mode en Always, Sprint queda pulsado permanentemente, por lo que `CVRButton.Sprint` puede indicar una pulsación aunque no se pulse Shift. `CVRInput` no indica si hay un menú abierto ni si el jugador está escribiendo. La [Guía de scripts para props](../prop-scripting.md) explica cómo evitar que un prop responda a los clics destinados a un menú.

## Lectura de entradas [#reading]

Los valores corresponden al último fotograma de entrada, de modo que ya están actualizados cuando se ejecutan `Update` y los eventos posteriores.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| Valor actual | Fotograma de entrada anterior | Variación entre fotogramas |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Particularidades del módulo 0.0.86 [#caveats-in-module-0086]

En la versión 0.0.86 del módulo WASM del CCK, los métodos auxiliares de botones y las variaciones entre fotogramas tienen un comportamiento distinto del que sugieren sus nombres.

| Miembro | Valor que devuelve realmente |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` mientras el botón permanece pulsado, incluido el fotograma de la pulsación inicial |
| `bool WasButtonDown(CVRButton button)` | `true` si el botón estaba pulsado en el fotograma de entrada anterior |
| `bool WasPressedThisFrame(CVRButton button)` | `true` cuando cambia el estado del botón en el fotograma actual, tanto al pulsarlo como al soltarlo |
| `bool WasReleasedThisFrame(CVRButton button)` | El mismo valor que `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` y las demás variaciones entre fotogramas | El valor anterior menos el actual, por lo que el signo es el contrario del habitual |

Para detectar una pulsación o el momento en que se suelta el botón, se comparan los estados de pulsación de ambos fotogramas.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Botones [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

## Sustitución de entradas (scripts de mundo) [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

Los valores asignados sustituyen las entradas reales del jugador durante ese fotograma de entrada, tanto el movimiento y la entrada de cámara como el salto, la carrera, la interacción y el agarre. Se deben cumplir tres condiciones. El script debe ser de mundo, al menos un comportamiento del mundo debe definir `OnInputReady` y los valores se deben asignar dentro de `OnInputReady`. El juego actualiza las entradas antes de cada llamada y solo recoge los valores modificados justo después. En props y avatares, los métodos de escritura compilan, pero solo modifican la copia de los valores del propio script, sin que el juego llegue a aplicarlos.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

El juego detecta las pulsaciones y liberaciones de los botones de interacción y agarre a partir de sus cambios de estado. Así, forzar el estado pulsado durante un fotograma y soltar el botón en el siguiente equivale a un clic.

## OnInputReady [#oninputready]

`void OnInputReady()` se ejecuta una vez por fotograma de entrada en cada comportamiento activo que lo define, en todos los scripts de mundo, prop y avatar del cliente. Por tanto, a pesar de su nombre, no es un evento que se ejecute una sola vez durante la inicialización. Forma parte de la actualización de entradas del juego y dispone del mismo presupuesto de tiempo que los demás eventos (véase [Límites](../limits.md)), por lo que conviene que su ejecución sea breve.

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

Esta estructura contiene los datos de un fotograma de entrada. Lo habitual es leer dichos datos mediante las propiedades de `CVRInput`.

## Documentación relacionada [#related]

La página [Eventos](../events.md) describe `OnInputReady` junto con los demás eventos. Para modificar la física del movimiento en lugar de las entradas, se utiliza [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` solo funciona en scripts de mundo (véase [API de UnityEngine](unity-surface.md#input)).
