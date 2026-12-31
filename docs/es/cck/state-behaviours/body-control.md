---
title: "BodyControl"
description: "Comportamiento de estado que activa o desactiva la IK de la cabeza, la pelvis, los brazos, las piernas y la locomoción del jugador local al entrar en un estado del Animator o salir de él."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

BodyControl permite que una animación del avatar asuma el control de una parte del cuerpo que normalmente responde al seguimiento. Al entrar en un estado o salir de él, establece el peso de IK de esa parte en el jugador local. De este modo, un emote puede mover los brazos, una pose sentada puede mantener las piernas fijas o un baile puede impedir que el sistema de locomoción desplace los pies al dar pasos. Para recuperar el seguimiento de esa parte del cuerpo, se restablece el peso en un estado posterior o mediante las tareas de salida.

## Campos [#fields]

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | vacío | Tareas que se ejecutan al entrar en el estado. |
| `ExitTasks` | `List<BodyControlTask>` | vacío | Tareas que se ejecutan al salir del estado. |

Cada parte del cuerpo puede aparecer como máximo una vez en cada lista. El editor solo ofrece las partes que aún no figuran en la lista y elimina las entradas duplicadas.

## Campos de las tareas [#task-fields]

Cada entrada de ambas listas contiene los siguientes campos.

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Parte del cuerpo, que puede ser `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` o `Locomotion`. |
| `targetWeight` | `float` (de 0 a 1) | `1` | Peso de IK que se establece. El Inspector muestra una lista desplegable en la que Enabled asigna `1` y Disabled asigna `0`. |
| `transitionDuration` | `float` | `0` | La versión actual del juego no utiliza este campo. |
| `isBlend` | `bool` | `false` | Reservado para un modo de mezcla que el editor mantiene oculto. En la versión actual del juego, una tarea con `isBlend` activado no tiene efecto. |

## Efectos por parte del cuerpo [#what-each-part-controls]

Los pesos se almacenan para el jugador local y el sistema de IK los consulta en cada fotograma. Una parte del cuerpo solo sigue a su rastreador si el seguimiento de esa parte está activo y el peso es mayor que cero. Con un peso de `0`, la animación controla esa parte.

| Destino | Efecto con peso `0` |
| --- | --- |
| `Head` | La cabeza deja de seguir al visor mediante IK. |
| `Pelvis` | La pelvis deja de seguir a su rastreador. |
| `LeftArm`, `RightArm` | El brazo deja de extenderse hacia el mando. |
| `LeftLeg`, `RightLeg` | La pierna deja de seguir al rastreador del pie. |
| `Locomotion` | Se desactivan los pasos procedurales, de modo que los pies permanecen donde los sitúa la animación. |

## Entrada y salida [#enter-and-exit]

Las tareas se ejecutan en el orden de la lista al entrar en el estado o al salir de él y aplican el peso de inmediato. Al finalizar el estado, los pesos no se restablecen por sí solos. Por tanto, una parte desactivada permanece así hasta que otra tarea o un script la vuelve a activar. Cuando el juego retira el avatar local, por ejemplo al cambiar de avatar, restablece todos los pesos a `1` para que ningún peso que haya quedado fijo se transfiera al siguiente avatar.

Los scripts de Lua pueden modificar esos mismos pesos mediante los métodos `SetBodyControl...Weight` de la [API de Player](/lua/api/player-api). Prevalece el último valor escrito.

## Reglas de sincronización [#sync-rules]

BodyControl solo actúa cuando su Animator es descendiente del jugador local en la jerarquía, es decir, en el avatar que lleva ese jugador en su propio cliente. En los demás clientes, el comportamiento realiza esta comprobación la primera vez que se ejecuta y a partir de entonces no hace nada. Los demás jugadores ven el resultado porque se modifica la pose del avatar en el cliente local y esa es la pose que reciben. El comportamiento carece de opción Local Only porque siempre es local.

## Avatares, props y mundos [#avatars-props-and-worlds]

| Contenido | Compatibilidad |
| --- | --- |
| Avatares | Sí, para quien lleva el avatar, tanto en el Animator principal como en cualquier otro Animator del avatar. |
| Props | No. El Animator de un prop no es descendiente del jugador local. |
| Mundos | No. Para modificar estos pesos desde un mundo se utiliza la [API de Player](/lua/api/player-api) de Lua. |
