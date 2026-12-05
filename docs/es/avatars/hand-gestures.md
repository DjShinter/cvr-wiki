---
title: "Gestos de las manos"
description: "Valores que el juego escribe en GestureLeft y GestureRight, cómo se obtienen con cada tipo de mando de VR y cómo se usan en los avatares bloqueados."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

El juego escribe el gesto de cada mano en `GestureLeft` y `GestureRight` como valor de tipo float entre `-1` y `6`. El valor `-1` corresponde a la mano abierta, `0` a la posición neutra, y el intervalo de `0` a `1` indica cuánto se cierra el puño. Los valores de `2` a `6` corresponden al pulgar arriba, la pistola con la mano, el gesto de señalar, el de victoria y los cuernos del rock. Los botones y la flexión de los dedos que producen cada valor dependen del tipo de mando.

## Valores de los gestos

El CCK recoge los nombres de los gestos en `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mano abierta |
| `0` | Posición neutra |
| De `0` a `1` | Puño analógico (`1` es el puño totalmente cerrado) |
| `2` | Pulgar arriba |
| `3` | Pistola con la mano |
| `4` | Señalar con el índice |
| `5` | Victoria (paz) |
| `6` | Cuernos del rock |

`GestureLeftIdx` y `GestureRightIdx` contienen los mismos valores redondeados a un entero (consulta [Parámetros del Animator](/avatars/animator-parameters/)). En Lua, puedes leerlos mediante `Player.Core` (consulta [PlayerAPI](/lua/api/player-api#gesture-values)).

## Comportamiento según el dispositivo

`CVRXRModule.Update_Gestures()` elige uno de tres esquemas según el tipo de mando.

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

### Esquema predeterminado (mandos tipo Touch)

El juego usa el esquema predeterminado si el dispositivo no corresponde a Index, al seguimiento de manos, a Vive ni a Mixed Reality. Comprueba si hay contacto con el pulgar (cualquiera de `Primary2DAxisTouch`, `PrimaryTouch` o `SecondaryTouch`), si el gatillo está activo (`TriggerTouch` o `Trigger > 0`) y si está activo el agarre (`GripTouch` o `Grip > 0`).

| Contacto del pulgar | Gatillo | Agarre | Gesto |
| --- | --- | --- | --- |
| no | no | no | `-1` mano abierta |
| sí | sí | sí | puño analógico según el valor del agarre |
| no | sí | `> 0.5` | `2` pulgar arriba |
| no | no | `> 0.5` | `3` pistola con la mano |
| sí | no | `> 0.5` | `4` señalar con el índice |
| sí | no | no | `5` victoria |
| sí | `> 0.5` | no | `6` cuernos del rock |

Cualquier otra combinación da `0`. El puño analógico requiere las tres entradas activas y su grado de cierre depende del eje de agarre.

### Vive y Windows Mixed Reality

El juego interpreta como ángulo la entrada del panel táctil (`Primary2DAxis`, o el valor que la sustituye mientras mantienes pulsado un emote). El gesto depende del sector en el que tengas el pulgar. Dentro de `VrViveGestureDeadZone`, el gatillo controla el cierre del puño analógico. Si aprietas el agarre por encima de `0.5` sin hacer clic en el panel táctil, el valor es `-1`.

| Sector del panel táctil | Mano izquierda | Mano derecha |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` y `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dentro de la zona muerta, sin clic | valor del gatillo | valor del gatillo |
| agarre `> 0.5`, sin clic | `-1` | `-1` |

### Index y seguimiento de manos en XR

`Update_Gestures_Index` compara el valor normalizado de flexión de cada dedo con dos umbrales. Si el valor está por debajo de `VrIndexLowerBound`, cuenta como bajo. Si es igual o superior a `VrIndexUpperBound`, cuenta como alto.

| Pulgar | Índice | Medio | Anular | Meñique | Gesto |
| --- | --- | --- | --- | --- | --- |
| bajo | bajo | bajo | bajo | bajo | `-1` mano abierta |
| algún dedo con valor alto | | | | | valor del gatillo (puño analógico), salvo que se cumpla una de las filas siguientes |
| bajo | alto | alto | alto | alto | `2` pulgar arriba |
| bajo | bajo | alto | alto | alto | `3` pistola con la mano |
| alto | bajo | alto | alto | alto | `4` señalar con el índice |
| alto | bajo | bajo | alto | alto | `5` victoria |
| alto | alto | bajo | alto | alto | `6` |
| alto | por debajo del umbral superior | igual o superior al umbral inferior | alto | por debajo del umbral superior | `6` cuernos del rock |

El resultado se guarda en `GestureRaw`. En los mandos Index, el gesto toma ese valor si está activa la opción de seguimiento esquelético o si el juego tiene habilitada la deducción de gestos a partir del seguimiento de dedos. Con el seguimiento de manos en XR, el gesto toma el valor de `GestureRaw` si la opción de seguimiento esquelético está activa y la mano no está interactuando con un botón.

## Avatares bloqueados

Cuando se bloquea un avatar, `CVRBlockedAvatarController` muestra una malla de mano con siete blendshapes y la anima con `GestureLeft` y `GestureRight`. A cada valor de gesto le corresponde un índice de blendshape según esta tabla.

| Gesto | Índice del blendshape |
| --- | --- |
| `-1` mano abierta | `0` |
| `4` señalar con el índice | `1` |
| `3` pistola con la mano | `2` |
| `5` victoria | `3` |
| cualquier otro valor distinto de cero (por ejemplo, el puño analógico) | `4` |
| `2` pulgar arriba | `5` |
| `6` cuernos del rock | `6` |
