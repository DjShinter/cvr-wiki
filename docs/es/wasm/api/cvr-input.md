---
title: Entrada de CVR
description: "Con CVR.CVRInput, cualquier script puede leer las entradas de movimiento y de cámara y el estado de los botones del jugador local. Los scripts de mundo también pueden sustituir esas entradas."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput` permite a los scripts de mundos, props y avatares leer las entradas de movimiento, de cámara, de interacción y de agarre del jugador local, además del estado de los botones, los valores del fotograma anterior y las variaciones entre fotogramas. Los scripts de mundo también pueden sustituir las entradas mediante los métodos `Set*`, aunque el juego solo aplica los cambios si proceden de la VM del mundo y el mundo define `OnInputReady`.

Esta API prescinde de las funciones del anfitrión. En cada fotograma de entrada, el anfitrión copia una estructura `CVRInputStruct` en la memoria del módulo, de modo que el script puede leer los valores directamente, sin el costo de una llamada.

## Actualización de las entradas [#how-it-works]

En cada fotograma, el módulo `CVRInputModuleWasm` del juego recoge los valores del gestor de entradas en `Update_Interaction`, construye con ellos una estructura `CVRInputStruct` y emite el evento `OnInputReady`. Cada `WasmVM` procesa el evento en `CallOnInputReady` según la siguiente secuencia.

1. Durante la inicialización, la VM llama una sola vez a `CVR_Input_GetInputPointer()`, que el módulo exporta, para averiguar en qué posición de la memoria guarda el estado de las entradas.
2. En cada fotograma de entrada, siempre que la VM esté operativa y tenga comportamientos activos, el anfitrión desplaza la estructura anterior al espacio reservado justo después de la estructura actual y escribe la nueva en la posición que ha quedado libre.
3. Si algún comportamiento de la VM define `OnInputReady`, el anfitrión llama a `CVR_WasmBehaviour_OnInputReady` para todos los comportamientos activos.
4. Tras esa llamada, el anfitrión vuelve a leer la estructura solo en la VM del mundo (`ScriptContext.RunningInWorld`) y la asigna a `CVRInputModuleWasm.Instance.Input`. El módulo transfiere los valores al gestor de entradas, de modo que las entradas modificadas pasan a controlar al jugador.

Las VM de props y avatares solo pasan por los pasos 1 a 3, así que los cambios se quedan en la memoria de cada VM y el juego nunca llega a aplicarlos. Los scripts siguen teniendo acceso de lectura a las entradas, lo que permite detectar clics en los props, donde `UnityEngine.Input` carece de enlaces y siempre devuelve `0` o `false`.

## Correspondencia de botones [#which-button-is-which]

| Campo y bit del botón | Modo escritorio (asignaciones predeterminadas) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Botón izquierdo del mouse (acción Interact) | Gatillo del mando derecho |
| `GripRight`, `CVRButton.GripRight` | Botón derecho del mouse (acción Grab) | Botón de agarre del mando derecho |
| `InteractLeft`, `GripLeft` | Sin control mediante el mouse | Gatillo y botón de agarre del mando izquierdo |

En modo escritorio, `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` actualiza los campos de interacción y agarre del gestor de entradas con las acciones `Interact` y `Grab` de `DesktopControls`, asignadas respectivamente a `<Mouse>/leftButton` y `<Mouse>/rightButton`. El módulo, las acciones y sus asignaciones están en `Assembly-CSharp.dll`. En modo escritorio, cada campo vale `0` o `1`, mientras que en VR los valores son analógicos.

`CVRInput` no indica si hay un menú abierto ni si el jugador está escribiendo, y queda por confirmar si el juego pone a cero los valores de interacción y agarre mientras un menú tiene el foco. La [Guía de scripts para props](../prop-scripting.md#read-clicks-on-desktop-and-in-vr) explica cómo hacer que un prop ignore los clics destinados a un menú.

## Lectura de entradas [#reading]

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| Valor actual | Valor del fotograma anterior | Variación entre fotogramas |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Cuando se ejecutan `Update` y los eventos posteriores, los valores ya corresponden al fotograma de entrada más reciente.

## Particularidades del módulo 0.0.86 [#caveats-in-module-0086]

En la versión 0.0.86 del módulo WASM del CCK, los métodos auxiliares devuelven los valores que figuran en la tabla, aunque sus nombres den a entender otra cosa.

| Miembro | Valor que devuelve |
| --- | --- |
| `GetButtonDown(b)` | `true` en cada fotograma en que el botón permanece pulsado, incluido el de la pulsación inicial |
| `WasButtonDown(b)` | `true` si el botón estaba pulsado en el fotograma de entrada anterior |
| `WasPressedThisFrame(b)` | `true` si el botón se pulsó o se soltó en el fotograma actual |
| `WasReleasedThisFrame(b)` | El mismo valor que `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` y las demás variaciones entre fotogramas | El valor del fotograma anterior menos el del actual, por lo que el signo es el contrario del habitual |

Para detectar una pulsación o el momento en que se suelta el botón, se compara su estado actual con el del fotograma anterior.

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

El tipo `CVRButton` del juego define los mismos valores que esta enumeración.

## Sustitución de entradas (scripts de mundo) [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Los métodos de escritura modifican la estructura en la memoria del módulo. El juego solo aplica esos cambios si el script se ejecuta en la VM del mundo y al menos un comportamiento del mundo define `OnInputReady`, ya que el anfitrión solo vuelve a leer la estructura después de despachar ese evento.

Los valores se asignan dentro de `OnInputReady`, porque el anfitrión sobrescribe la estructura con las entradas nuevas antes de cada despacho del evento y los cambios hechos en `Update` se pierden en el siguiente fotograma de entrada.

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

El módulo de entrada determina cuándo se pulsan o se sueltan los botones de interacción y agarre a partir de los cambios de estado. Por eso, forzar el estado pulsado en un fotograma y el estado suelto en el siguiente equivale a pulsar y soltar el botón.

## OnInputReady [#oninputready]

Aunque el nombre sugiera un evento de inicialización, `void OnInputReady()` se ejecuta una vez por fotograma de entrada para cada comportamiento que lo define, en todas las VM. Conviene que su ejecución sea breve, pues forma parte de la actualización de las entradas y dispone del mismo presupuesto de cómputo por llamada que los demás eventos (véase [Límites](../limits.md)).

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

El anfitrión copia los datos en la memoria del módulo con la disposición que muestra la estructura y coloca justo después la copia del fotograma anterior. Para leer estos valores, lo habitual es acceder a las propiedades de `CVRInput` en lugar de consultar la estructura directamente.

## Documentación relacionada [#related]

La página [Eventos](../events.md) describe `OnInputReady` y su despacho. Para modificar la física del movimiento en vez de sustituir las entradas, se utiliza [LocalPlayer.CharacterController](character-controller.md). El catálogo de [enlaces de la API](bindings-surface.mdx) indica que `UnityEngine.Input` solo está enlazado para scripts de mundo.
