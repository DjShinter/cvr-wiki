---
title: "Gestos de las manos"
description: "Valores que el juego asigna a GestureLeft y GestureRight según el tipo de mando de VR y su correspondencia con los blendshapes de los avatares bloqueados."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

El juego guarda el gesto de la mano izquierda en `GestureLeft` y el de la derecha en `GestureRight`. Ambos son valores de coma flotante que van de `-1` a `6`. El valor `-1` corresponde a la mano abierta, `0` a la posición neutra y el intervalo de `0` a `1` indica el grado de cierre del puño. Los valores de `2` a `6` corresponden, en ese orden, al pulgar hacia arriba, la mano en forma de pistola, el índice extendido, la señal de victoria y los cuernos del rock. Los botones y la flexión de los dedos que dan lugar a cada valor dependen del tipo de mando.

## Valores de los gestos [#gesture-values]

Los nombres que el CCK asigna a estos gestos se definen en `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mano abierta |
| `0` | Posición neutra |
| De `0` a `1` | Cierre gradual del puño (`1` corresponde al puño completamente cerrado) |
| `2` | Pulgar hacia arriba |
| `3` | Mano en forma de pistola |
| `4` | Índice extendido |
| `5` | Señal de victoria (o de paz) |
| `6` | Cuernos del rock |

`GestureLeftIdx` y `GestureRightIdx` guardan esos mismos valores redondeados a un entero, como se detalla en [Parámetros del Animator](/avatars/animator-parameters/). Los scripts de Lua pueden leerlos a través de `Player.Core`, descrito en [PlayerAPI](/lua/api/player-api#gesture-values).

## Comportamiento según el dispositivo [#per-device-behaviour]

`CVRXRModule.Update_Gestures()` distingue tres esquemas de entrada en función del tipo de mando.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Esquema predeterminado (mandos tipo Touch) [#default-touch-style-controllers]

El juego aplica el esquema predeterminado a los dispositivos que no identifica como Index, seguimiento de manos, Vive o Mixed Reality. Para determinar el gesto, comprueba si el pulgar está en contacto con algún control (cualquiera de `Primary2DAxisTouch`, `PrimaryTouch` o `SecondaryTouch`) y si se activan el gatillo (`TriggerTouch` o `Trigger > 0`) y el agarre (`GripTouch` o `Grip > 0`).

| Contacto del pulgar | Gatillo | Agarre | Gesto |
| --- | --- | --- | --- |
| no | no | no | `-1` mano abierta |
| sí | sí | sí | cierre gradual del puño según el valor del agarre |
| no | sí | `> 0.5` | `2` pulgar hacia arriba |
| no | no | `> 0.5` | `3` mano en forma de pistola |
| sí | no | `> 0.5` | `4` índice extendido |
| sí | no | no | `5` señal de victoria |
| sí | `> 0.5` | no | `6` cuernos del rock |

El resto de las combinaciones da `0`. El cierre gradual del puño requiere que estén activas las tres entradas, pero el grado de cierre lo determina el eje de agarre independientemente del valor del gatillo.

### Vive y Windows Mixed Reality [#vive-and-windows-mixed-reality]

El gesto depende del sector del panel táctil en el que se apoya el pulgar. Para determinarlo, el juego interpreta como un ángulo el valor del panel (`Primary2DAxis`, o el valor que lo sustituye mientras se mantiene pulsado un emote). Dentro de `VrViveGestureDeadZone`, el valor del gatillo determina el grado de cierre del puño. Si se aprieta el agarre por encima de `0.5` sin pulsar el panel táctil, el gesto toma el valor `-1`.

| Sector del panel táctil | Mano izquierda | Mano derecha |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` y `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dentro de la zona muerta, sin pulsar el panel | valor del gatillo | valor del gatillo |
| agarre `> 0.5`, sin pulsar el panel | `-1` | `-1` |

### Index y seguimiento de manos en XR [#index-and-xr-hand-tracking]

`Update_Gestures_Index` compara el valor normalizado de flexión de cada uno de los cinco dedos con dos umbrales. La flexión se considera baja si el valor queda por debajo de `VrIndexLowerBound` y alta si iguala o supera `VrIndexUpperBound`.

| Pulgar | Índice | Medio | Anular | Meñique | Gesto |
| --- | --- | --- | --- | --- | --- |
| bajo | bajo | bajo | bajo | bajo | `-1` mano abierta |
| algún dedo con flexión alta | | | | | valor del gatillo (cierre gradual del puño), salvo que se cumpla una de las condiciones de las filas siguientes |
| bajo | alto | alto | alto | alto | `2` pulgar hacia arriba |
| bajo | bajo | alto | alto | alto | `3` mano en forma de pistola |
| alto | bajo | alto | alto | alto | `4` índice extendido |
| alto | bajo | bajo | alto | alto | `5` señal de victoria |
| alto | alto | bajo | alto | alto | `6` |
| alto | por debajo del umbral superior | al menos el umbral inferior | alto | por debajo del umbral superior | `6` cuernos del rock |

El juego guarda el resultado en `GestureRaw`. Con mandos Index, se usa ese valor si está activada la opción de seguimiento esquelético o la de inferir gestos a partir del seguimiento de los dedos. Con el seguimiento de manos en XR, el gesto toma el valor de `GestureRaw` si está activada la opción de seguimiento esquelético y la mano no interactúa con ningún botón.

## Avatares bloqueados [#blocked-avatars]

Para un avatar bloqueado, `CVRBlockedAvatarController` muestra una malla de la mano con siete blendshapes. La anima convirtiendo los valores de `GestureLeft` y `GestureRight` en índices de blendshape según la tabla.

| Gesto | Índice del blendshape |
| --- | --- |
| `-1` mano abierta | `0` |
| `4` índice extendido | `1` |
| `3` mano en forma de pistola | `2` |
| `5` señal de victoria | `3` |
| cualquier otro valor distinto de cero (por ejemplo, el cierre gradual del puño) | `4` |
| `2` pulgar hacia arriba | `5` |
| `6` cuernos del rock | `6` |
