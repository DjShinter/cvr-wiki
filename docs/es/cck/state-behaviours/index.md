---
title: "Comportamientos de estado"
description: "Comportamientos de máquina de estados que incluye el CCK para los estados del Animator: Animator Driver, BodyControl y StateMachineCallbackSender, y sus reglas comunes."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Los comportamientos de estado son scripts que se asocian a un estado o a una máquina de subestados de un Animator Controller, en lugar de añadirse a un GameObject. Se ejecutan cuando el Animator entra en ese estado o sale de él y permiten establecer lógica que debe ejecutarse una vez por transición, en vez de en cada fotograma.

Para añadir uno, se abre el controlador en la ventana Animator de Unity, se selecciona un estado y se pulsa Add Behaviour en el Inspector. Los comportamientos de una máquina de subestados se aplican a todos los estados que contiene.

## Comportamientos del CCK [#behaviours-in-the-cck]

El CCK incluye tres comportamientos de estado.

| Comportamiento | Función | Avatares | Props | Mundos |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Asigna, copia, genera al azar o calcula valores de los parámetros del Animator al entrar en el estado y al salir de él. | Sí | Sí | Sí |
| [BodyControl](/cck/state-behaviours/body-control) | Activa o desactiva la cinemática inversa (IK) de la cabeza, la pelvis, los brazos, las piernas y la locomoción del jugador local. | Solo para quien lleva el avatar | No | No |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Reenvía la entrada y la salida a un CVR Interactable o a un script de Lua. | Receptores de Lua | Sí | Sí |

El comportamiento de estado Animator Driver y el componente [CVR Animator Driver](/cck/components/cvr-animator-driver) cumplen funciones diferentes. El componente se añade a un GameObject y copia los valores de 16 ranuras animadas de coma flotante a otros componentes Animator en cada fotograma. El comportamiento se añade a un estado del Animator y ejecuta una lista de tareas de parámetros una vez al entrar y otra al salir.

## Entrada y salida [#enter-and-exit]

Los comportamientos se ejecutan cuando Unity entra en el estado o sale de él. La entrada se ejecuta al comenzar la transición hacia el estado y la salida cuando termina la transición desde ese estado. Durante la transición ya se ha ejecutado la entrada del nuevo estado y aún está pendiente la salida del anterior. El orden es importante cuando dos estados modifican el mismo parámetro.

## Identificación del Animator [#which-animator-is-running]

Animator Driver y StateMachineCallbackSender determinan el tipo de Animator al que pertenecen la primera vez que se ejecutan, en el siguiente orden.

| Tipo | Componentes Animator |
| --- | --- |
| Avatar local | Animator principal del avatar del jugador local. |
| Avatar remoto | Animator principal del avatar de otro jugador en el cliente local. |
| Prop | Animator situado en cualquier nivel de la jerarquía bajo un `CVRSpawnable`. |
| Otro | Todos los demás, incluidos los componentes Animator de mundos y los secundarios de cualquier avatar. |

La opción Local Only solo tiene efecto en los tipos de avatar remoto y prop. En un avatar remoto, el comportamiento se omite en todos los clientes excepto el de quien lleva el avatar. En un prop, se omite en todos excepto el del jugador que lo generó. Para cualquier otro Animator, incluidos los de mundos y los secundarios de avatares, se ignora Local Only y el comportamiento se ejecuta en todos los clientes que disponen de ese Animator.

BodyControl aplica una comprobación más sencilla. Solo actúa cuando su Animator es descendiente del jugador local.

## Documentación relacionada [#related]

En [Escritura de parámetros](/avatars/parameter-setters) se describen las demás formas de modificar los parámetros del avatar. [Parámetros del Animator](/avatars/animator-parameters) recoge los parámetros básicos que el juego mantiene como parámetros de solo lectura.
