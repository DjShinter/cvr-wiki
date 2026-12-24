---
title: "Comportamientos de estado"
description: "Comportamientos de máquina de estados del CCK para el Animator: Animator Driver, BodyControl y StateMachineCallbackSender, y las reglas que comparten."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Los comportamientos de estado son scripts que se añaden a un estado o a una máquina de subestados de un Animator Controller, en lugar de añadirse a un GameObject. Se ejecutan al entrar en el estado o al salir de él y sirven para acciones que deben ocurrir una vez por transición.

Para añadir un comportamiento, se abre el controlador en la ventana Animator de Unity, se selecciona un estado y se pulsa Add Behaviour en el Inspector. Si se añade a una máquina de subestados, se aplica a todos los estados que contiene.

## Comportamientos del CCK [#behaviours-in-the-cck]

El CCK incluye tres comportamientos, todos en el espacio de nombres `ABI.CCK.Components`. Se compilan en `Assembly-CSharp.dll`.

| Comportamiento | Función | Avatares | Props | Mundos |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Asigna, copia, genera al azar o calcula valores de parámetros del Animator al entrar o salir. | Sí | Sí | Sí |
| [BodyControl](/cck/state-behaviours/body-control) | Activa o desactiva la cinemática inversa (IK) de la cabeza, la pelvis, los brazos, las piernas y la locomoción del jugador local. | Solo para quien lleva el avatar | No | No |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Notifica la entrada y la salida a un CVR Interactable o a un script de Lua. | Receptores Lua | Sí | Sí |

El componente [CVR Animator Driver](/cck/components/cvr-animator-driver) se añade a un GameObject y copia 16 ranuras animables de coma flotante a otros animators en cada fotograma. El comportamiento de estado Animator Driver se añade a un estado del Animator y ejecuta una lista de tareas de parámetros al entrar y otra al salir.

## Entrada y salida [#enter-and-exit]

El juego usa los callbacks habituales de Unity, `OnStateEnter` y `OnStateExit`. Unity notifica la entrada cuando empieza la transición al estado y la salida cuando termina la transición desde él. Durante la transición, el estado nuevo ya ha notificado la entrada y el anterior aún no ha notificado la salida, un detalle que afecta a los estados que escriben en un mismo parámetro.

## Identificación del Animator [#which-animator-is-running]

Animator Driver y StateMachineCallbackSender identifican el tipo de Animator la primera vez que se ejecutan. Ambos realizan las comprobaciones en el mismo orden.

| Tipo | Criterio del juego |
| --- | --- |
| Avatar local | Es el Animator principal del avatar del jugador local. |
| Avatar remoto | Es el Animator principal del avatar de otro jugador en el cliente local. |
| Prop | El Animator está bajo un `CVRSpawnable`. |
| Otro | Incluye todos los demás animators, como los de mundos y los secundarios de cualquier avatar. |

La opción Local Only solo afecta a los avatares remotos y a los props. En un avatar remoto, el comportamiento solo se ejecuta para quien lo lleva. En un prop, solo se ejecuta para el jugador que lo generó. En los demás animators, incluidos los de mundos y los secundarios de avatares, Local Only se ignora y el comportamiento se ejecuta en todos los clientes que tienen el Animator.

BodyControl solo actúa si su Animator está en la jerarquía del jugador local.

## Documentación relacionada [#related]

[Escritura de parámetros](/avatars/parameter-setters) describe los demás mecanismos de escritura en parámetros del avatar. [Parámetros del Animator](/avatars/animator-parameters) recoge los parámetros básicos que el juego mantiene como parámetros de solo lectura.
