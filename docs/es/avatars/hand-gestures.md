---
title: "Gestos de las manos"
description: "Valores de GestureLeft y GestureRight en ChilloutVR: cada mando de VR, escritorio, mando de juego y representación de manos en un Lookalike."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

El juego escribe el gesto de cada mano en `GestureLeft` y `GestureRight` como un valor de coma flotante de `-1` a `6`. El valor `-1` corresponde a la mano abierta, `0` a la posición neutra y el intervalo de `0` a `1` al cierre gradual del puño. Los valores de `2` a `6` corresponden, en ese orden, al pulgar hacia arriba, la mano en forma de pistola, el índice extendido, la señal de victoria y los cuernos del rock. Los botones y el grado de flexión de los dedos que producen cada valor dependen del tipo de mando.

## Valores de los gestos [#gesture-values]

Estos son los valores y los nombres que utiliza el CCK:

| Valor | Gesto |
| --- | --- |
| `-1` | Hand open (mano abierta) |
| `0` | Neutral (posición neutra) |
| De `0` a `1` | Fist, analog (cierre gradual del puño, `1` corresponde al puño completamente cerrado) |
| `2` | Thumbs up (pulgar hacia arriba) |
| `3` | Hand gun (mano en forma de pistola) |
| `4` | Finger point (índice extendido) |
| `5` | Victory (peace) (señal de victoria o de paz) |
| `6` | Rock and roll (cuernos del rock) |

`GestureLeftIdx` y `GestureRightIdx` contienen los mismos valores redondeados a un entero (véase [Parámetros del Animator](/avatars/animator-parameters/)). En Lua se pueden leer a través de `Player.Core` (véase [PlayerAPI](/lua/api/player-api#gesture-values)).

## Comportamiento según el dispositivo [#per-device-behaviour]

En VR, el juego selecciona uno de tres esquemas de entrada según el tipo de mando de cada mano. Los mandos Valve Index y el seguimiento de manos en XR se basan en la flexión de los dedos, los mandos Vive y Windows Mixed Reality utilizan el panel táctil y los demás mandos (por ejemplo, los de tipo Touch) emplean el esquema predeterminado.

### Esquema predeterminado (mandos tipo Touch) [#default-touch-style-controllers]

El esquema predeterminado se aplica a los mandos que no se identifican como Index, seguimiento de manos, Vive o Mixed Reality. El juego comprueba si el pulgar está en contacto con la palanca analógica o con alguno de los dos botones frontales del mando, y si hay algún contacto o presión en el gatillo y en el agarre.

| Contacto del pulgar | Gatillo | Agarre | Gesto |
| --- | --- | --- | --- |
| no | no | no | `-1` mano abierta |
| sí | sí | sí | cierre gradual del puño según el valor del agarre |
| no | sí | `> 0.5` | `2` pulgar hacia arriba |
| no | no | `> 0.5` | `3` mano en forma de pistola |
| sí | no | `> 0.5` | `4` índice extendido |
| sí | no | no | `5` señal de victoria |
| sí | `> 0.5` | no | `6` cuernos del rock |

Cualquier otra combinación da `0`. El cierre gradual del puño requiere que estén activas las tres entradas y su valor lo determina el eje de agarre con independencia del gatillo.

### Vive y Windows Mixed Reality [#vive-and-windows-mixed-reality]

El juego interpreta como un ángulo el valor del panel táctil (`Primary2DAxis`). El gesto depende del sector del panel en el que se apoya el pulgar. Dentro de la zona muerta del centro del panel (el 30 % de su radio), el valor del gatillo determina el grado de cierre del puño. Si se aprieta el agarre por encima de `0.5` sin pulsar el panel táctil, el gesto toma el valor `-1`.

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

El juego compara el grado de flexión de cada uno de los cinco dedos (de `0` para un dedo extendido a `1` para un dedo completamente flexionado) con los umbrales `0.5` y `0.75`.

| Flexión de los dedos | Gesto |
| --- | --- |
| Los cinco por debajo de `0.5` | `-1` mano abierta |
| Pulgar por debajo de `0.5` y los otros cuatro en `0.75` o más | `2` pulgar hacia arriba |
| Pulgar e índice por debajo de `0.5` y los otros tres en `0.75` o más | `3` mano en forma de pistola |
| Índice por debajo de `0.5` y los otros cuatro en `0.75` o más | `4` índice extendido |
| Índice y medio por debajo de `0.5`, pulgar, anular y meñique en `0.75` o más | `5` señal de victoria |
| Medio por debajo de `0.5` y los otros cuatro en `0.75` o más | `6` |
| Índice y meñique por debajo de `0.75`, medio en `0.5` o más, pulgar y anular en `0.75` o más | `6` cuernos del rock |
| Cualquier otra posición con algún dedo en `0.75` o más | valor del gatillo (cierre gradual del puño) |
| Cualquier otra posición | se conserva el valor anterior |

Con los mandos Index, el gesto se determina según esta tabla si está activada la opción Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, activada de forma predeterminada) o la entrada de gestos por seguimiento esquelético. Esta última se puede activar y desactivar, y empieza desactivada con los mandos Index. Se alterna con el botón principal del mando izquierdo (si el modo de una sola mano está desactivado) o con la asignación de entrada `ControllerToggleGestures` en SteamVR. Al activarla también se desactiva el seguimiento individual de los dedos. El HUD muestra una notificación cada vez que se cambia esta opción, salvo que se haya desactivado Skeletal Input Change en Settings > User Interface > HUD Notifications. Si ambas funciones están desactivadas, el gesto conserva el último valor.

Con el seguimiento de manos en XR, el gesto se determina según la tabla mientras estén activadas la entrada de gestos por seguimiento esquelético y la opción Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, activada de forma predeterminada). En este caso, la entrada de gestos por seguimiento esquelético empieza activada y se alterna mediante una pinza con el meñique de la mano derecha, con la palma orientada hacia el visor. El gesto también conserva su último valor mientras la palma de esa mano esté orientada hacia el visor o se mantenga una pinza iniciada en esa posición, ya que el juego interpreta esas pinzas como pulsaciones de botones.

En SteamVR también se puede asignar `ControllerLockGestures`, que congela los gestos de ambas manos hasta que se vuelve a pulsar el control asignado.

### Modo escritorio y gamepad [#desktop-and-gamepad]

Con las asignaciones de teclas predeterminadas, se mantiene pulsada la tecla Left Shift para la mano izquierda o Right Shift para la derecha y se pulsa una tecla numérica del 1 al 8. El valor del gesto es el número de la tecla menos dos: 1 para la mano abierta (`-1`), 2 para la posición neutra (`0`), 3 para el puño cerrado (`1`), 4 para el pulgar hacia arriba, 5 para la mano en forma de pistola, 6 para el índice extendido, 7 para la señal de victoria y 8 para los cuernos del rock. El gesto se mantiene hasta que se selecciona otro, por lo que Shift y 2 devuelven la mano a la posición neutra. Con un gamepad se mantiene pulsado el botón lateral superior izquierdo o derecho y se pulsa una dirección de la cruceta. Las ocho direcciones, en sentido horario desde arriba, corresponden a los números del 1 al 8. Es la forma más rápida de probar animaciones de gestos sin visor.

## Gestos de los avatares ocultos [#when-a-viewer-doesnt-see-your-avatar]

Cuando otro jugador no ve un avatar (porque está bloqueado, filtrado, todavía se está cargando o está oculto por distancia), ve en su lugar el [Lookalike](/avatars/lookalikes) o la figura de sustitución. Ninguno de los dos lee `GestureLeft` ni `GestureRight`. Ambos copian la pose de los dedos del avatar a partir de los datos de cinemática inversa (IK) recibidos por la red, por lo que reproducen los movimientos de los dedos que generan las animaciones de gestos o el seguimiento de dedos, siempre que el cliente del espectador reciba esos datos. Para ello, quien lleva el avatar debe estar dentro del campo de visión del espectador y lo bastante cerca. Si un jugador está oculto por distancia o por su posición en la clasificación y se representa mediante un Lookalike, el cliente del espectador solo solicita datos del cuerpo, de modo que los dedos dejan de seguir su pose.
