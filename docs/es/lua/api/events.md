---
title: "Eventos"
description: "Funciones que el juego invoca en un script de Lua de ChilloutVR: eventos de Unity y del juego, cuándo se ejecutan, sus límites de tiempo y las consecuencias de un error."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Para responder a un evento, basta con definir una función global con su nombre. El juego la invoca cuando se produce el evento. Hay dos grupos: los eventos de Unity, como `Start`, `Update` y los callbacks de colisiones y activadores, que proceden del propio componente `CVR Lua ClientBehaviour`, y los eventos del juego relacionados con jugadores, avatares, props, la conexión con la instancia y los cambios de modo de VR.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Detección de las funciones de evento [#how-the-game-finds-your-functions]

El juego examina una sola vez las funciones globales del script, justo después de ejecutar el código de nivel superior. Solo invoca las funciones de evento que existen en ese momento, por lo que deben definirse en el nivel superior del archivo. Una función de evento que todavía no existe cuando termina ese código, por ejemplo, una que se define dentro de `Start`, nunca se invoca. Las funciones de evento deben ser globales. Una función declarada como `local function Update()` nunca recibe el evento.

La mayoría de los eventos solo se ejecutan mientras el componente está activo y habilitado. `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` y `OnApplicationQuit` siguen las reglas habituales de Unity. Si el GameObject que contiene el script está inicialmente inactivo, el script no ejecuta nada, ni siquiera el código de nivel superior, hasta que el objeto se activa por primera vez.

Muchos eventos de Unity reciben objetos de Unity, como el `Collider` de `OnTriggerEnter` o el `Collision` de `OnCollisionEnter`. Para que esos objetos lleguen a la función, es necesario cargar el módulo al que pertenecen sus tipos, habitualmente mediante `UnityEngine = require("UnityEngine")` al principio del script.

Los eventos del juego empiezan a llegar cuando se ejecuta el `Start` del componente. Los jugadores que ya están en la instancia en ese momento no generan un evento `OnPlayerJoined`. Para obtener la lista completa, se consulta `PlayerAPI.RemotePlayers` en `Start`.

Otro script no puede invocar las funciones de evento mediante `CallGlobalFunction`. El intento detiene el script receptor con un error, tal como se explica en [Comportamiento de Lua](./lua-behaviour#methods).

Un CVR Interactable de un mundo o prop también puede invocar funciones del script. Se añade una acción Lua Function Call, se arrastra el GameObject que contiene el `CVR Lua ClientBehaviour` al campo Lua Behaviour y se introduce el nombre de la función en Global Function Name. El juego invoca esa función global sin argumentos y con el mismo límite de 1 segundo que tienen los eventos. Si el nombre no corresponde a ninguna función definida en el script, no ocurre nada. Si corresponde a una función de evento definida, el script se detiene con el error `... is a Game Event function, and can't be manually called!`. En [CVR Interactable](/cck/components/cvr-interactable) se enumeran los activadores que pueden ejecutar la acción.

## Orden de inicio [#startup-order]

1. El código de nivel superior del script se ejecuta justo antes del primer evento que recibe (normalmente `Awake`, cuando se activa el objeto). En ese nivel se colocan las llamadas a `require`, las constantes y las definiciones de funciones.
2. Se ejecuta `Awake`, seguido de `OnEnable` y luego de `Start`.
3. `Update`, `LateUpdate` y `FixedUpdate` se ejecutan en cada fotograma o paso de física, según corresponda, mientras el componente está habilitado. Los demás eventos llegan a medida que ocurren.
4. `OnDisable` y `OnDestroy` se ejecutan cuando se deshabilita el objeto o se descarga el contenido.

## Límites de tiempo [#time-limits]

| Código | Límite |
| --- | --- |
| Código de nivel superior del script | 5 segundos |
| Cada llamada a una función de evento, por ejemplo, a `Update` | 1 segundo |
| Cada llamada a `CallGlobalFunction` | 1 segundo |

Si el código supera su límite, la ejecución se interrumpe con el error `Method <name> took too long to execute.` (`RunScript` en el caso del código de nivel superior) y se aplican las reglas del apartado siguiente. El límite deja margen suficiente para los scripts habituales. Solo se alcanza con un bucle infinito o una tarea de gran volumen en un solo fotograma. Conviene repartir las tareas de gran volumen entre varios fotogramas.

## Errores de ejecución [#when-something-goes-wrong]

Un error de Lua dentro de un evento detiene definitivamente el script. Esto incluye las llamadas denegadas, el intento de invocar un valor `nil`, `error(...)`, un `assert` fallido y los excesos del límite de tiempo. El juego registra `Script Runtime Exception (Deferred): ` seguido del mensaje y del número de línea, deshabilita el componente y deja de invocar funciones del script. Los scripts no pueden capturar errores porque `pcall` y `xpcall` no están disponibles. El script permanece detenido hasta la siguiente carga del contenido, ya sea al volver a generar el prop, recargar el avatar o regresar al mundo.

Un error en el código de nivel superior se registra como `Script Runtime Exception: ...`, o como `Syntax Error: ...` si el código no se puede interpretar por su sintaxis. Tras un error de sintaxis, no se ejecuta nada del script. Si se produce un error de ejecución, el código de nivel superior se detiene en esa línea. Las funciones definidas antes de ella siguen ejecutándose como eventos y las que aparecen después no llegan a existir.

Los jugadores no ven ningún mensaje cuando se detiene el script. El error aparece en una línea de `Player.log` que empieza por `[Lua]` y en la consola de Lua del menú principal del juego. Conviene consultar uno de estos dos sitios cuando un script parece no hacer nada.

## Eventos del juego [#game]

### Eventos de jugador [#player-events]

| Evento | Descripción |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argumentos: [Player](player-api#player)) | Al entrar un jugador remoto en la instancia. |
| `OnPlayerLeft(remotePlayer)` (argumentos: [Player](player-api#player)) | Al salir un jugador remoto de la instancia. |

### Eventos de avatar [#avatar-events]

| Evento | Descripción |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al cargarse el avatar del jugador local. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al retirarse el avatar del jugador local. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al cargarse el avatar de un jugador remoto. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al retirarse el avatar de un jugador remoto. |

Estos cuatro eventos se emiten exclusivamente para avatares reales. El [Lookalike](/avatars/lookalikes) o la figura de sustitución que representa a un jugador mientras se carga su avatar, cuando está bloqueado o cuando falla su carga en el cliente, nunca generan estos eventos. Por tanto, un avatar que nunca llega a cargarse en un cliente tampoco genera allí un evento de carga. Antes de la versión 2026.6.0, la figura de sustitución que se mostraba para un avatar bloqueado o cuya carga había fallado también generaba estos eventos. Un avatar remoto oculto por distancia o por el límite de avatares visibles se considera cargado hasta que lleva 60 segundos oculto (valor predeterminado). Entonces el juego lo descarga y se emite `OnRemotePlayerAvatarClear`. Cuando vuelve a mostrarse y termina de cargarse, se emite de nuevo `OnRemotePlayerAvatarLoaded`.

Si un avatar remoto está a la espera de la primera pose de quien lo lleva y de los ajustes del avatar, permanece inactivo hasta que el juego los recibe. `OnRemotePlayerAvatarLoaded` solo se emite al terminar esa espera. Si durante ese tiempo llega un conjunto completo de parámetros sincronizados, el juego comprueba que coincida con la distribución de los parámetros sincronizados del avatar antes de emitir el evento y solo lo aplica si hay coincidencia. Por tanto, el evento por sí solo no confirma que los parámetros se hayan sincronizado.

### Eventos de instancia [#instances-events]

| Evento | Descripción |
| --- | --- |
| `OnInstanceConnected()` | Cuando el cliente se conecta a una instancia en línea. |
| `OnInstanceDisconnected()` | Cuando el cliente se desconecta de una instancia en línea. |
| `OnInstanceConnectionLost()` | Cuando se pierde la conexión con una instancia en línea. |
| `OnInstanceConnectionRecovered()` | Cuando se restablece la conexión con la instancia. |

### Eventos de props [#spawnable-events]

| Evento | Descripción |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Al generarse un prop. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Al eliminarse un prop. |

### Eventos de cambio de modo de VR [#vr-mode-switch-events]

| Evento | Descripción |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | En el fotograma anterior al inicio del cambio entre el modo de escritorio y VR. El cambio todavía puede fallar. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | En el fotograma posterior a un cambio de modo completado correctamente. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | En el fotograma posterior a un cambio de modo fallido. |

## Eventos de Unity [#unity]

Los siguientes mensajes de `MonoBehaviour` de Unity se reenvían al script con sus nombres originales.

### Eventos generales [#general-events]

| Evento | Descripción |
| --- | --- |
| `Awake()` | Una vez, al cargarse la instancia del script. |
| `Start()` | Una vez, antes de la primera llamada a `Update`. |
| `Update()` | En cada fotograma. |
| `FixedUpdate()` | En cada paso de física. |
| `LateUpdate()` | En cada fotograma, después de todas las llamadas a `Update`. |
| `OnEnable()` | Cuando el componente pasa a estar habilitado y activo. |
| `OnDisable()` | Al deshabilitarse el componente. |
| `OnDestroy()` | Al destruirse el componente, por ejemplo, cuando se descarga el contenido. |

:::note
ChilloutVR establece la frecuencia de la simulación física entre 30 y 144 Hz a partir de la frecuencia de actualización del visor en VR o de la frecuencia de fotogramas objetivo en escritorio. La reduce cuando los fotogramas tardan más en generarse. Por tanto, `FixedUpdate` se ejecuta con frecuencias distintas según el jugador. Los cálculos deben multiplicarse por `UnityEngine.Time.fixedDeltaTime` en lugar de asumir un paso constante.
:::

### Eventos con orden de ejecución especial [#special-execution-order-events]

| Evento | Descripción |
| --- | --- |
| `OnPostFixedUpdate()` | Equivale a `FixedUpdate()`, pero se ejecuta después de todas las demás llamadas a `FixedUpdate()` del fotograma. |
| `OnPostUpdate()` | Equivale a `Update()`, pero se ejecuta después de todas las demás llamadas a `Update()` del fotograma. |
| `OnPostLateUpdate()` | Equivale a `LateUpdate()`, pero se ejecuta después de todas las demás llamadas a `LateUpdate()` del fotograma. |

### Eventos de colisión [#collision-events]

| Evento | Descripción |
| --- | --- |
| `OnCollisionEnter(collision)` | Cuando este colisionador o cuerpo rígido entra en contacto con otro. |
| `OnCollisionStay(collision)` | En cada paso de física mientras se mantiene el contacto. |
| `OnCollisionExit(collision)` | Cuando dejan de estar en contacto. |
| `OnCollisionEnter2D(collision)` | Equivalente de `OnCollisionEnter` para física 2D. |
| `OnCollisionStay2D(collision)` | Equivalente de `OnCollisionStay` para física 2D. |
| `OnCollisionExit2D(collision)` | Equivalente de `OnCollisionExit` para física 2D. |
| `OnControllerColliderHit(hit)` | No se puede usar desde Lua en la versión actual del juego. El juego no puede pasar a Lua los datos del impacto, por lo que definir esta función provoca que el script se detenga la primera vez que un `CharacterController` de este objeto choca con un colisionador. |

### Eventos de activación [#trigger-events]

| Evento | Descripción |
| --- | --- |
| `OnTriggerEnter(other)` | Cuando un colisionador entra en este activador. |
| `OnTriggerStay(other)` | En cada paso de física por cada colisionador que permanece dentro del activador. |
| `OnTriggerExit(other)` | Cuando un colisionador sale de este activador. |
| `OnTriggerEnter2D(collision)` | Equivalente de `OnTriggerEnter` para física 2D. |
| `OnTriggerStay2D(collision)` | Equivalente de `OnTriggerStay` para física 2D. |
| `OnTriggerExit2D(collision)` | Equivalente de `OnTriggerExit` para física 2D. |

### Eventos del mouse [#mouse-events]

| Evento | Descripción |
| --- | --- |
| `OnMouseDown()` | Al pulsar el botón del mouse con el puntero sobre el colisionador. |
| `OnMouseDrag()` | Mientras se mantiene pulsado el botón del mouse después de pulsarlo sobre el colisionador. |
| `OnMouseEnter()` | Cuando el puntero del mouse entra en la zona del colisionador. |
| `OnMouseExit()` | Cuando el puntero del mouse sale de la zona del colisionador. |
| `OnMouseOver()` | En cada fotograma mientras el puntero del mouse está sobre el colisionador. |
| `OnMouseUp()` | Al soltar el botón del mouse. |
| `OnMouseUpAsButton()` | Al soltar el botón del mouse sobre el mismo colisionador en el que se pulsó. |

### Eventos de la aplicación [#application-events]

| Evento | Descripción |
| --- | --- |
| `OnApplicationQuit()` | Antes de que se cierre el juego. |
| `OnApplicationPause(pause)` | Cuando el juego se pone en pausa o se reanuda. |
| `OnApplicationFocus(focus)` | Cuando la ventana del juego recibe o pierde el foco. |

### Eventos del Animator [#animator-events]

| Evento | Descripción |
| --- | --- |
| `OnAnimatorMove()` | Cuando se procesa el movimiento de un `Animator`. |
| `OnAnimatorIK(layerIndex)` | Cuando el `Animator` configura la cinemática inversa (IK). |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Al entrar en un estado del Animator con un comportamiento `StateMachineCallbackSender` del CCK que apunta a este script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Al salir de ese estado. |

`StateMachineCallbackSender` localiza el script receptor mediante una ruta relativa al Animator. En avatares remotos y en props que ha generado otro jugador, solo reenvía el callback si su opción `localOnly` está desactivada.

### Eventos de partículas [#particle-events]

| Evento | Descripción |
| --- | --- |
| `OnParticleCollision(other)` | Cuando una partícula choca con un colisionador. |
| `OnParticleSystemStopped()` | Cuando han muerto todas las partículas del sistema y ya no se emitirán más. |
| `OnParticleTrigger()` | Cuando las partículas cumplen las condiciones del módulo Triggers. |
| `OnParticleUpdateJobScheduled()` | Cuando se ha programado la tarea de actualización del sistema de partículas. |

### Eventos del Transform [#transform-events]

| Evento | Descripción |
| --- | --- |
| `OnTransformParentChanged()` | Cuando cambia el padre o un antecesor indirecto del Transform. |
| `OnTransformChildrenChanged()` | Cuando cambia la lista de hijos. |
| `OnBeforeTransformParentChanged()` | Antes de que cambie el padre. |

### Eventos de renderizado [#rendering-events]

| Evento | Descripción |
| --- | --- |
| `OnBecameVisible()` | Cuando el renderizador pasa a ser visible para alguna cámara. |
| `OnBecameInvisible()` | Cuando el renderizador deja de ser visible para todas las cámaras. |
| `OnWillRenderObject()` | Por cada cámara que renderiza el objeto. |
| `OnRenderObject()` | Después de que una cámara renderice la escena. |
| `OnPreCull()` | Antes de que una cámara descarte los elementos de la escena que no necesita renderizar. |
| `OnPreRender()` | Antes de que una cámara renderice la escena. |
| `OnPostRender()` | Después de que una cámara termine de renderizar. |
| `OnRenderImage(source, destination)` | Después de que una cámara termine de renderizar, con sus texturas de renderizado de origen y destino. |
| `OnDrawRuntimeGizmos()` | Cuando el juego dibuja los gizmos durante la ejecución. Las llamadas de dibujo de [DebugAPI](./debug-api) solo funcionan dentro de este evento. |

### Eventos del Canvas [#canvas-events]

| Evento | Descripción |
| --- | --- |
| `OnCanvasGroupChanged()` | Cuando cambia el `CanvasGroup`. |
| `OnRectTransformRemoved()` | Al eliminarse el `RectTransform`. |
| `OnRectTransformDimensionsChange()` | Cuando cambia el tamaño del `RectTransform`. |

### Eventos de articulaciones [#joint-events]

| Evento | Descripción |
| --- | --- |
| `OnJointBreak(breakForce)` | Cuando se rompe una articulación del mismo GameObject. |
| `OnJointBreak2D(joint)` | Cuando se rompe un `Joint2D` del mismo GameObject. |
