---
title: Entrada de CVR
description: "CVR.CVRInput permite leer el movimiento, la orientación de la cámara y el estado de los botones del jugador local desde cualquier script. Los scripts de mundo también pueden sustituir esos valores."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Con `CVR.CVRInput` puedes consultar cómo usa los controles el jugador local. Puedes leer el movimiento, la entrada de cámara, los valores de interacción y agarre, el estado de los botones, los valores del fotograma anterior y sus diferencias. La lectura funciona en mundos, objetos generables y avatares. Un script de mundo también puede sustituir las entradas con los métodos `Set*`. Para que los cambios lleguen al juego, el script debe ejecutarse en la VM del mundo y el mundo debe definir `OnInputReady`.

Esta API prescinde de las funciones del anfitrión. En cada fotograma de entrada, el anfitrión copia una estructura `CVRInputStruct` en la memoria del módulo. Leer sus valores no tiene costo.

## Cómo funciona

En cada fotograma, `CVRInputModuleWasm` toma los valores del gestor de entradas en `Update_Interaction`, construye una estructura `CVRInputStruct` y dispara el evento `OnInputReady`. Cada `WasmVM` atiende el evento en `CallOnInputReady` siguiendo estos pasos.

1. Al inicializarse, la VM llama una vez a la función exportada por el módulo `CVR_Input_GetInputPointer()` para localizar el estado de las entradas.
2. En cada fotograma de entrada, si la VM sigue funcionando y tiene comportamientos activos, el anfitrión mueve la estructura anterior al espacio reservado justo después de la estructura actual y luego escribe la nueva.
3. Si alguno de los comportamientos de la VM define `OnInputReady`, el anfitrión llama a `CVR_WasmBehaviour_OnInputReady` para todos los comportamientos activos.
4. Después de la llamada, y solo en la VM del mundo (`ScriptContext.RunningInWorld`), el anfitrión vuelve a leer la estructura y la asigna a `CVRInputModuleWasm.Instance.Input`. El módulo escribe esos valores en el gestor de entradas y así los cambios pasan a controlar al jugador.

En las VM de objetos generables y avatares solo se ejecutan los pasos 1 a 3. Lo que escribas se queda en la memoria de la VM. Puedes seguir leyendo las entradas. Así es como un script de un objeto generable detecta clics, ya que `UnityEngine.Input` carece de enlaces para este tipo de contenido y siempre devuelve `0` o `false`.

## Correspondencia de botones

| Campo y bit del botón | Escritorio (asignaciones predeterminadas) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Botón izquierdo del mouse (acción Interact) | Gatillo del mando derecho |
| `GripRight`, `CVRButton.GripRight` | Botón derecho del mouse (acción Grab) | Botón de agarre del mando derecho |
| `InteractLeft`, `GripLeft` | Sin asignación en el mouse | Gatillo y botón de agarre del mando izquierdo |

En modo escritorio, `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` actualiza los campos de interacción y agarre del gestor de entradas a partir de las acciones `Interact` y `Grab` de `DesktopControls`, asignadas a `<Mouse>/leftButton` y `<Mouse>/rightButton`. Todo ello está en `Assembly-CSharp.dll`. En escritorio los valores son `0` o `1`. En VR son analógicos.

`CVRInput` carece de indicadores para saber si hay un menú abierto o si el jugador está escribiendo. Aún queda por confirmar si el juego pone a cero los valores de interacción y agarre mientras un menú tiene el foco. Si tu objeto generable debe ignorar los clics destinados a un menú, consulta la [Guía de scripts para objetos generables](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Lectura de entradas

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

| Valor actual | Fotograma anterior | Diferencia |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Los valores corresponden al fotograma de entrada más reciente, así que están actualizados cuando se ejecutan `Update` y los eventos posteriores.

## Particularidades del módulo 0.0.86

Los métodos auxiliares de la versión 0.0.86 del módulo WASM del CCK devuelven los valores de la tabla, aunque sus nombres sugieran otro comportamiento.

| Miembro | Valor que devuelve |
| --- | --- |
| `GetButtonDown(b)` | `true` en todos los fotogramas en los que el botón está pulsado, incluido el de la pulsación inicial |
| `WasButtonDown(b)` | `true` si el botón estaba pulsado en el fotograma de entrada anterior |
| `WasPressedThisFrame(b)` | `true` si el estado del botón cambió en este fotograma, tanto al pulsarlo como al soltarlo |
| `WasReleasedThisFrame(b)` | El mismo valor que `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` y los demás deltas | El valor anterior menos el actual, con el signo inverso al de un delta habitual |

Para detectar cuándo se pulsa o se suelta un botón, compara el estado actual con el anterior.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Botones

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

El tipo `CVRButton` del juego usa los mismos valores.

## Sustitución de entradas (scripts de mundo)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Los métodos de escritura modifican la estructura en la memoria del módulo. Para que el juego aplique los cambios, el script debe ejecutarse en la VM del mundo y al menos un comportamiento del mundo debe definir `OnInputReady`. El anfitrión solo vuelve a leer la estructura después de despachar ese evento.

Asigna los valores dentro de `OnInputReady`. El anfitrión sobrescribe la estructura con las entradas nuevas antes de cada despacho, por lo que los cambios que hagas en `Update` se pierden al llegar el siguiente fotograma de entrada.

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

El módulo de entrada detecta las pulsaciones y liberaciones de los botones de interacción y agarre a partir de sus cambios de estado. Si fuerzas el estado de un botón a pulsado en un fotograma y a suelto en el siguiente, el juego registra una pulsación seguida de una liberación.

## OnInputReady

`void OnInputReady()` se ejecuta en cada fotograma de entrada para todos los comportamientos que lo definen, en todas las VM. Haz que termine rápido. Se ejecuta durante la actualización de la entrada y tiene el mismo presupuesto de cómputo por llamada que los demás eventos (consulta [Límites](../limits.md)).

## CVRInputStruct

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

El anfitrión copia la estructura con esta disposición en la memoria del módulo y coloca la copia del fotograma anterior justo después. Para consultar los valores, normalmente basta con leer las propiedades de `CVRInput`.

## Véase también

[Eventos](../events.md) explica `OnInputReady` y cómo se despacha. Para ajustar la física del movimiento, usa [LocalPlayer.CharacterController](character-controller.md). En [Enlaces de la API](bindings-surface.mdx) puedes comprobar que `UnityEngine.Input` solo tiene enlaces para scripts de mundo.
