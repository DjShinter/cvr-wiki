---
title: "Escritura de parámetros"
description: "Todas las formas de modificar los parámetros del Animator de un avatar durante la ejecución (el menú Advanced Settings, los perfiles, OSC, los activadores, los flujos de parámetros, los controladores de parámetros, Lua y WASM), cuáles se reflejan en los demás clientes y qué reglas comparten."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

Los parámetros del Animator de un avatar pueden cambiar desde el menú Advanced Settings, las aplicaciones de OSC, los componentes del CCK instalados en el avatar y los scripts. Que los demás jugadores vean un cambio depende del mecanismo de escritura y del propio parámetro. Esta página sirve para diagnosticar los cambios que solo se ven en el cliente local y las escrituras que parecen no tener efecto.

## Mecanismos de escritura de parámetros [#who-can-change-a-parameter]

| Mecanismo | Configuración necesaria | Los demás jugadores ven el cambio |
| --- | --- | --- |
| Menú Advanced Settings, en Quick Menu o Main Menu | Una entrada en la lista Advanced Settings de [CVR Avatar](/cck/components/cvr-avatar) | Sí |
| Perfiles y valores predeterminados del menú | Ninguna configuración adicional. El jugador guarda los perfiles y los valores predeterminados proceden de las entradas del menú | Sí |
| OSC `/avatar/parameters/<name>` | Una aplicación de OSC en la computadora de quien lleva el avatar, véase [OSC](/avatars/osc/) | Sí |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Una zona de activación del avatar en la que entran los punteros | Sí |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), con Output en Avatar Animator | Una entrada del flujo en el avatar, véase [Flujos de parámetros](/avatars/parameter-streams/) | Sí |
| CVR Parameter Stream, con Output en Sub Animator | Una entrada del flujo dirigida a otro `Animator` dentro del avatar | No |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) dirigido al propio `Animator` del avatar | Un controlador con ranuras cuyos valores se animan | Sí |
| Comportamiento de estado [Animator Driver](/cck/state-behaviours/animator-driver) en el controlador del avatar | Tareas de entrada y salida de un estado | Sí, cuando se ejecuta en el cliente local |
| Lua `SetParameter` | Un script de Lua, véase [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Sí en el avatar del jugador local y no en el de cualquier otro jugador |
| WASM | No se puede en la versión actual con scripts, véase [Scripts de WASM](#wasm-scripts) | |

«Sí» significa que el valor se escribe en el cliente de quien lleva el avatar y llega a los demás mediante la sincronización de Advanced Avatar Settings. Esto solo ocurre si el parámetro tiene una ranura de sincronización asignada. La casilla Advanced Settings de CVR Avatar debe estar marcada, el nombre no debe empezar por `#`, el parámetro no puede ser de tipo Trigger y debe caber en el presupuesto de 3200 bits ([Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/)). Si no tiene una ranura asignada, el cambio solo se ve en la pantalla de quien lleva el avatar, independientemente del mecanismo de escritura.

Parameter Stream y Advanced Avatar Settings Trigger solo se ejecutan en la copia local del avatar. El juego elimina ambos componentes al cargar las copias de los demás jugadores, por lo que una entrada del flujo con destino Sub Animator modifica ese `Animator` únicamente en el cliente de quien lleva el avatar.

El comportamiento de estado Animator Driver también se ejecuta en las copias de los demás jugadores, donde solo modifica la copia de cada cliente, salvo que se marque Local Only. Su tabla de [reglas de sincronización](/cck/state-behaviours/animator-driver#sync-rules) cubre todos los tipos de Animator. Del mismo modo, un CVR Animator Driver dirigido al propio `Animator` del avatar escribe el parámetro en la copia de cada cliente cuando la animación modifica el valor de la ranura en esa copia.

## Reglas comunes de escritura [#rules-every-path-shares]

El menú, los perfiles, OSC, el activador, la salida Avatar Animator del flujo, el comportamiento de estado Animator Driver y Lua usan el mismo mecanismo de escritura de parámetros del juego. También lo usa un CVR Animator Driver dirigido al propio `Animator` del avatar, aunque solo en el cliente de quien lleva el avatar. Este mecanismo aplica las siguientes reglas.

1. El nombre debe coincidir exactamente con el de un parámetro del `Animator` del avatar, incluidas las mayúsculas y minúsculas. Si el parámetro no está declarado en el controlador, se descarta la escritura sin mostrar ningún mensaje.
2. Los 25 [parámetros básicos](/avatars/animator-parameters/), como `GestureLeft` o `Grounded`, y cualquier parámetro controlado por una curva de animación son de solo lectura. Se ignoran las escrituras en estos parámetros.
3. El valor se convierte al tipo declarado del parámetro. Un Float conserva el valor, un Int lo redondea al entero más próximo, un Bool pasa a `true` a partir de `0.5` y un Trigger se activa a partir de `0.5` y se restablece por debajo de ese valor.
4. Se omite la escritura de un valor de coma flotante, entero o booleano que coincida con el último valor escrito por el juego, véase [Omisión de valores repetidos](#repeated-values-are-skipped).
5. Solo las escrituras en el cliente de quien lleva el avatar pueden llegar a los demás jugadores y únicamente si el parámetro tiene una ranura de sincronización asignada. Los parámetros de tipo Trigger nunca se sincronizan.

Dos componentes prescinden de algunas de estas comprobaciones. Un CVR Animator Driver solo pone una ranura Bool en `true` si el valor supera `0.5`. Una ranura Trigger se activa directamente en el `Animator` cada vez que su valor cambia a uno superior a `0.5`, sin las comprobaciones anteriores. La salida Sub Animator de un Parameter Stream escribe directamente en su `Animator`. Los valores Int se truncan en lugar de redondearse, los Bool son `true` a partir de `0.5`, nunca se escribe en parámetros Trigger y se omiten los parámetros controlados por curvas de animación. En las copias de los demás jugadores, CVR Animator Driver modifica directamente el `Animator`. Las ranuras Float e Int solo omiten los parámetros controlados por curvas de animación, mientras que las ranuras Bool y Trigger no omiten ninguno. Así, en esas copias una ranura del controlador también puede modificar un parámetro básico como `Grounded` o un booleano controlado por una curva de animación.

## Omisión de valores repetidos [#repeated-values-are-skipped]

El juego recuerda el último valor de coma flotante, entero o booleano que escribió en cada parámetro y omite las escrituras que repiten ese valor sin consultar el que contiene en ese momento el `Animator`. Una escritura omitida tampoco se envía a los demás jugadores ni se comunica por OSC. Los parámetros de tipo Trigger están exentos de esta regla y se activan con cada escritura.

Esto solo causa problemas cuando se modifica el `Animator` sin pasar por el mecanismo de escritura del juego, por ejemplo, si un script de Lua llama directamente a los métodos de escritura del `Animator` de Unity. Después, volver a escribir el valor anterior mediante cualquiera de los mecanismos descritos en esta página no tiene efecto hasta que se escribe un valor distinto. Conviene evitar combinar los dos tipos de escritura en un mismo parámetro. El juego borra los valores que recuerda cada vez que vuelve a preparar el controlador, al sustituir una animación de asiento o de muerte en una [ranura de sustitución](/avatars/override-slots-and-layers/), al volver a mostrar un avatar remoto oculto y cuando el cliente de otro jugador quita o vuelve a colocar el rig humanoide de un avatar remoto (Dehumanize Remote Avatars). Antes de 2026.4.0, todas las escrituras llegaban al `Animator`.

## Actualización de los menús [#what-the-menus-show]

Los controles de Advanced Settings en Quick Menu y Main Menu reflejan los cambios de los propios menús, OSC, el activador, la salida Avatar Animator del flujo, el comportamiento de estado Animator Driver y Lua. CVR Animator Driver modifica el parámetro sin notificar el cambio a los menús, por lo que una entrada del menú que también modifica este componente puede mostrar un valor desactualizado.

La página de ajustes del avatar en Main Menu tiene una casilla Auto Apply Changes junto al botón Apply Changes (ajuste `AvatarSettingsAutoApply`, activado de forma predeterminada). Si está desmarcada, los cambios que se realizan en esa página solo se reflejan en el avatar de la vista previa hasta que el jugador pulsa Apply Changes. Solo entonces llegan al avatar real y a los demás jugadores.

## Scripts de WASM [#wasm-scripts]

En la versión actual con scripts (public-scripting, ID de compilación 27800895), un script de WASM no puede escribir en los parámetros de un avatar. En un script de avatar, todos los métodos de escritura de `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) lanzan una excepción, porque el juego no asigna a estos scripts un contexto de propietario ni contenido propio. El registro del juego identifica el error como `WasmAccessDeniedException`, pero el script recibe una `WasmScripting.WasmRemoteException` con el mensaje del juego, por ejemplo, `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`, por lo que se debe capturar como `Exception` (véase [Excepciones en un script](/wasm/errors-and-debugging#exceptions-in-your-script)). Un script de mundo o de prop solo puede llamar a estos métodos en los componentes Animator de su propio mundo o prop, así que tampoco puede acceder a los avatares de los jugadores. Se puede recurrir a una entrada de Advanced Settings o a Lua, que también está disponible únicamente en la versión con scripts. Los scripts de mundo y de prop sí pueden leer los parámetros, véase [Parámetros del Animator](/avatars/animator-parameters/#scripting-view).

## Pruebas [#testing]

Para comprobar qué escrituras llegan, se activa Settings > Implementation > OSC > Enable Verbose Logging. El juego registra entonces cada parámetro de avatar que envía por OSC y solo lo envía después de una escritura que haya cambiado su valor, por lo que las escrituras omitidas o ignoradas no dejan ninguna línea en el registro (véase [OSC](/avatars/osc/)). Para comprobar qué ven los demás jugadores, se entra en la misma instancia desde un segundo cliente o se pide ayuda a otro jugador. Para la prueba, el avatar que se lleva debe estar subido, ya que uno de Build & Test no envía valores de parámetros y aparece como Incompatible para los demás. La otra copia del avatar refleja exactamente los valores sincronizados, sin los cambios que se hayan quedado en el cliente local.
