---
title: "Ranuras de sustitución y capas"
description: "Clips sustituidos en ChilloutVR: emotes, estados, asientos y muertes en combate (Emote1 a Emote8, ToggleDefault, LocSitting), y capas del Animator."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Los emotes, los ocho estados seleccionables, las animaciones de asiento y la animación de muerte en combate funcionan mediante la sustitución de clips en el controlador del campo Animation Overrides del componente [CVR Avatar](/cck/components/cvr-avatar). El juego identifica cada ranura por el nombre de un clip del controlador en el que se basa el controlador de sustitución. Por tanto, para que funcione una ranura, el controlador base debe contener un clip con ese nombre exacto. El controlador predeterminado del CCK, `AvatarAnimator`, los incluye todos.

## Configuración del controlador por el juego [#how-the-game-sets-up-your-controller]

Al cargar el avatar, el juego asigna el controlador de Animation Overrides del CVR Avatar al `Animator` de la raíz del avatar. Las ranuras que quedan vacías reciben el clip del juego con el mismo nombre, si existe. Si el avatar carece de controlador de sustitución y su `Animator` contiene un Animator Controller normal, el juego lo reemplaza por su controlador de avatar predeterminado y se pierden las capas personalizadas.

El juego también establece varias opciones del `Animator` de la raíz con independencia de los valores guardados.

| Opción | Valor |
|--------|-------|
| Apply Root Motion | Desactivada, para que el movimiento de raíz de los clips nunca desplace al jugador |
| Update Mode | Normal (el CCK impide compilar con cualquier otro modo) |
| Keep Animator State On Disable | Activada, para conservar los estados y parámetros cuando se oculta el avatar |
| Culling Mode | Always Animate, tanto en el avatar local como en las copias de los demás jugadores |

Las animaciones no pueden desplazar ni girar el objeto raíz (el GameObject que contiene CVR Avatar y el `Animator`). En el cliente local, el juego guarda la posición y rotación locales de la raíz antes de que se ejecute el `Animator` y las restablece justo después, también cuando el propio juego fuerza una actualización del `Animator`. En los clientes de otros jugadores se restablecen la posición y la rotación de la raíz del avatar a las del jugador en cada fotograma. Por tanto, un clip que anime la posición o rotación de la raíz no tiene ningún efecto visible. En su lugar se puede animar un objeto hijo, como el esqueleto. La escala de la raíz no se restablece, por lo que siguen detectándose las animaciones de escalado clásicas (véase [Escalado y ocultación](/avatars/scaling-and-culling#legacy-scaling-animations)). Antes de 2026.6.0, el juego no restablecía la raíz.

## Ranuras de emotes [#emote-slots]

| Ranura | Clip predeterminado |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, cuya ranura se utiliza también para la animación de muerte en combate (se describe más adelante) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

La página de acciones del avatar del Quick Menu incluye la categoría Emotes, con ocho botones. Cada botón muestra el nombre del clip asignado a la ranura o, si está vacía, el nombre predeterminado de la tabla. Así, los jugadores ven directamente el nombre del clip. Si el nombre coincide con uno de los predeterminados, el botón conserva el icono de ese emote. Los demás nombres reciben el icono de emote personalizado. Al pulsar un botón, el parámetro básico `Emote` toma el número de la ranura durante 0,1 s. El controlador debe realizar una transición en función de ese valor (véase [Parámetros del Animator](/avatars/animator-parameters/)). Si el jugador se mueve durante un emote, se activa `CancelEmote`, que permite al controlador predeterminado salir del estado del emote. En modo Desktop, las teclas numéricas del 1 al 8 reproducen los mismos ocho emotes.

## Ranuras de estados seleccionables [#toggle-slots]

| Ranura | Nombre predeterminado del botón | Valor de `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

La misma página del Quick Menu incluye la categoría Toggles, con ocho botones que muestran los nombres de los clips asignados a las ranuras de sustitución y los nombres predeterminados para las restantes. Al pulsar un botón se asigna al parámetro básico `Toggle` su valor correspondiente, que llega a los demás jugadores en los datos de movimiento del avatar. Los estados seleccionables son independientes de Advanced Avatar Settings y no consumen su presupuesto de sincronización. En modo Desktop, Ctrl junto con una tecla numérica del 1 al 8 selecciona los estados del `0` al `7`.

## Animaciones de asiento: `LocSitting` [#seat-animations-locsitting]

Cuando se especifica una Overwrite Sit Animation en la acción Sit At Position de un [CVR Interactable](/cck/components/cvr-interactable) de un mundo o prop, el juego sustituye el clip de la ranura `LocSitting` del avatar por esa animación mientras el jugador permanece sentado y restaura el clip original de `LocSitting` cuando se levanta. El cambio se aplica a todas las copias del avatar, incluida la local. Los demás clientes identifican el asiento a partir del estado del jugador sentado y del asiento al que está acoplado. El juego también vuelve a aplicar el clip del asiento si se carga o cambia el avatar mientras el jugador sigue sentado. Antes de 2026.4.0, solo la copia local recibía la animación del asiento.

## Animación de muerte en combate: `Emote3` [#combat-death-animation-emote3]

En un mundo con [Combat System](/cck/components/combat-system), los demás jugadores ven una animación de muerte en el avatar cuando quien lo lleva cae en combate. Sus clientes sustituyen el clip de la ranura `Emote3` por el clip de muerte del juego, reproducen la ranura 3 y, tras el tiempo indicado en Respawn Time del Combat System, restauran el clip original de `Emote3`. El mundo y el avatar no pueden elegir ese clip, y la copia local del avatar no lo reproduce. Durante la animación, las copias remotas ignoran los valores de `Grounded` y `Emote` de los datos de movimiento del jugador.

## Capas que usa el juego [#layers-the-game-uses]

| Nombre de la capa | Función en el juego |
|------------|----------------------------|
| `Locomotion/Emotes` | Lee el clip que se reproduce en la capa para determinar si hay un emote en reproducción |
| `LeftHand` | Establece el peso en `0` durante un emote y en `1` cuando termina |
| `RightHand` | Igual que `LeftHand` |
| `Toggles` | El nombre solo forma parte del controlador predeterminado y el juego no realiza ninguna acción sobre la capa |

Un clip de `Locomotion/Emotes` se considera un emote cuando su nombre contiene `Emote` o coincide con uno de los ocho nombres de emotes, es decir, los nombres de los clips de sustitución y los nombres predeterminados (`Wave`, `Bow`, etc.) de las ranuras que quedaron vacías. Durante la reproducción de cualquiera de esos clips, incluidos los personalizados, se desactivan las dos capas de las manos para evitar que sus gestos interfieran con el emote. Después del primer emote, el juego deja ambas capas con peso `1`, aunque el controlador las haya inicializado con otro peso.

Las copias remotas del avatar no consultan el clip. El cliente local indica en los datos de movimiento que se está reproduciendo un emote. Las copias remotas modifican entonces el peso de las capas de las manos de la misma manera, dejan de seguir la postura captada por el seguimiento y reproducen el emote desde su propio `Animator` hasta que termina.

Para reproducir un clip en `Locomotion/Emotes` sin desactivar las capas de las manos, su nombre no debe contener `Emote` ni coincidir con el de un emote. Es fácil dejar de cumplir esa condición al renombrar un clip, por lo que resulta más seguro asignarle una capa propia.
