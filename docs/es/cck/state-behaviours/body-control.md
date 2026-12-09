---
title: "BodyControl"
description: "Comportamiento de estado que activa o desactiva la IK de la cabeza, la pelvis, los brazos, las piernas y la locomoción del jugador local al entrar en un estado del Animator o salir de él."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl permite que una animación del avatar controle una parte del cuerpo con independencia del seguimiento. Al entrar en un estado o salir de él, asigna un peso de IK a una parte del cuerpo del jugador local. Así, un emote puede mover los brazos, una pose sentada puede fijar las piernas o una animación de baile puede impedir los pasos de locomoción. Para devolver el control al seguimiento, se restablece el peso en un estado posterior o en una tarea de salida.

## Campos [#fields]

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | vacío | Tareas que se ejecutan en `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | vacío | Tareas que se ejecutan en `OnStateExit`. |

Cada parte del cuerpo puede aparecer una sola vez por lista. El editor ofrece únicamente las partes que aún no están en la lista y `OnValidate` elimina las entradas duplicadas.

## Campos de las tareas [#task-fields]

Cada entrada es de tipo `ABI.CCK.Components.BodyControlTask`.

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Parte del cuerpo: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` o `Locomotion`. |
| `targetWeight` | `float` (de 0 a 1) | `1` | Peso de IK que se asigna. El Inspector ofrece una lista desplegable: Enabled asigna `1` y Disabled asigna `0`. |
| `transitionDuration` | `float` | `0` | La versión actual del juego no usa este campo. |
| `isBlend` | `bool` | `false` | Reservado para un modo de mezcla que el editor oculta. En la versión actual del juego, una tarea con `isBlend` activado no produce ningún efecto. |

## Efectos por parte del cuerpo [#what-each-part-controls]

Los pesos se guardan para el jugador local y el sistema de IK los lee en cada fotograma. Una parte solo sigue a su dispositivo de seguimiento si este está activo y el peso es mayor que cero. Con `0`, la animación controla la parte del cuerpo.

| Destino | Efecto con peso `0` |
| --- | --- |
| `Head` | La cabeza deja de seguir al visor mediante IK. |
| `Pelvis` | La pelvis deja de seguir a su dispositivo de seguimiento. |
| `LeftArm`, `RightArm` | El brazo deja de seguir a su mando. |
| `LeftLeg`, `RightLeg` | La pierna deja de seguir al dispositivo de seguimiento del pie. |
| `Locomotion` | Se desactivan los pasos procedurales, por lo que los pies quedan donde los coloca la animación. |

## Entrada y salida [#enter-and-exit]

Al entrar en el estado o salir de él, las tareas se ejecutan en el orden de la lista y aplican el peso de inmediato. Al terminar el estado no se restablece ningún peso de forma automática, por lo que una parte desactivada sigue así hasta que otra tarea o un script la vuelve a activar. Cuando se retira el avatar local, por ejemplo al cambiar de avatar, el juego restablece todos los pesos a `1` para que el siguiente avatar no herede los valores anteriores.

Los scripts de Lua pueden escribir los mismos pesos con los métodos `SetBodyControl...Weight` de la [API de Player](/lua/api/player-api). Prevalece la última escritura.

## Reglas de sincronización [#sync-rules]

BodyControl solo actúa si su Animator está en la jerarquía del jugador local, es decir, en el avatar de ese jugador y en su propio cliente. Los clientes de otros jugadores realizan esa comprobación la primera vez que se ejecuta el comportamiento y lo omiten. Los demás jugadores sí ven el resultado porque el cambio afecta a la pose local que reciben por la red. El comportamiento es siempre local y carece de opción Local Only.

## Avatares, props y mundos [#avatars-props-and-worlds]

| Contenido | Compatibilidad |
| --- | --- |
| Avatares | Sí, para quien lleva el avatar, en el Animator principal o en cualquier otro Animator del avatar. |
| Props | No. El Animator de un prop no está en la jerarquía del jugador local. |
| Mundos | No. Para cambiar los pesos desde un mundo se usa la [API de Player](/lua/api/player-api) de Lua. |
