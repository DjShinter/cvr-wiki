---
title: "Eventos"
description: "Callbacks de Lua que reciben los eventos de MonoBehaviour de Unity y los eventos del juego de ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Para responder a un evento, se define una función global con su mismo nombre, de modo que el juego pueda invocarla cuando ocurra. Los eventos del juego abarcan los jugadores, los avatares, la conexión con la instancia, los props y los cambios de modo de VR. Los de Unity llegan al script a través del componente `CVRLuaClientBehaviour` y solo se disparan mientras el componente está activo y habilitado.

Las funciones de evento deben ser globales y quedan excluidas de las llamadas entre scripts mediante `CallGlobalFunction`.

## Eventos del juego [#game]

### Eventos de jugador [#player-events]

| Evento | Descripción |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumentos: [Player](player-api#player)) | Al entrar un jugador remoto en la instancia. |
| `OnPlayerLeft(remotePlayer)` <br>(Argumentos: [Player](player-api#player)) | Al salir un jugador remoto de la instancia. |

### Eventos de avatar [#avatar-events]

| Evento | Descripción |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al cargarse el avatar del jugador local. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al retirarse el avatar del jugador local. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al cargarse el avatar de un jugador remoto. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Al retirarse el avatar de un jugador remoto. |

:::note[Próximamente en public-nightly]
Desde la versión con ID de compilación 27128313 (2026-12-03), un avatar remoto permanece inactivo mientras el juego espera la primera pose de quien lo lleva y los ajustes del avatar. `OnRemotePlayerAvatarLoaded` solo se dispara cuando termina esa espera. Si durante la espera llega un conjunto completo de parámetros sincronizados, antes de disparar el evento el juego comprueba si el conjunto coincide con la distribución de los parámetros sincronizados del avatar y solo lo aplica si coincide. Por tanto, el evento por sí solo no confirma que los parámetros se hayan sincronizado.
:::

### Eventos de instancia [#instances-events]

| Evento | Descripción |
| --- | --- |
| `OnInstanceConnected()` | Al conectarse a una instancia en línea. |
| `OnInstanceDisconnected()` | Al desconectarse de una instancia en línea. |
| `OnInstanceConnectionLost()` | Al perderse la conexión con una instancia en línea. |
| `OnInstanceConnectionRecovered()` | Al restablecerse la conexión con la instancia. |

### Eventos de props [#spawnable-events]

| Evento | Descripción |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Al generarse un prop. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Al eliminarse un prop. |

### Eventos de cambio de modo de VR [#vr-mode-switch-events]

| Evento | Descripción |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | En el fotograma anterior a la inicialización de los cargadores de XR, cuando el cambio de modo aún puede fallar. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | En el fotograma posterior a la inicialización de los cargadores de XR, lo que confirma que el cambio de modo se ha completado correctamente. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | En el fotograma siguiente a un fallo en el cambio de modo. |

## Eventos de Unity [#unity]

El componente reenvía al script de Lua la mayoría de los eventos de MonoBehaviour de Unity. Para responder a ellos, se definen funciones con los nombres que figuran a continuación.

### Eventos generales [#general-events]

| Evento | Descripción |
| --- | --- |
| `Awake()` | Durante la carga de una instancia habilitada del script. |
| `Start()` | En el fotograma en que se habilita el script, antes de que se llame por primera vez a cualquier método `Update`. |
| `Update()` | En cada fotograma mientras el script siga habilitado. |
| `FixedUpdate()` | Durante los cálculos de física. |
| `LateUpdate()` | En cada fotograma mientras el script siga habilitado. |
| `OnEnable()` | Cuando el objeto pasa a estar activo y habilitado. |
| `OnDisable()` | Al deshabilitarse el script. |
| `OnDestroy()` | Al destruirse el script. |

:::note
ChilloutVR calcula `UnityEngine.Time.fixedDeltaTime` a partir de una frecuencia objetivo que limita al intervalo de 30 a 144 Hz. En OpenXR toma la frecuencia de actualización del visor y, en los demás casos, la frecuencia de fotogramas objetivo. Así, la frecuencia de la simulación física depende de la configuración del jugador.
:::

### Eventos con orden de ejecución especial [#special-execution-order-events]

| Evento | Descripción |
| --- | --- |
| `OnPostFixedUpdate()` | Equivale a `FixedUpdate()`, con la diferencia de que se ejecuta después de todos los demás eventos `FixedUpdate()` de Unity en el orden de ejecución. |
| `OnPostUpdate()` | Equivale a `Update()`, con la diferencia de que se ejecuta después de todos los demás eventos `Update()` de Unity en el orden de ejecución. |
| `OnPostLateUpdate()` | Equivale a `LateUpdate()`, con la diferencia de que se ejecuta después de todos los demás eventos `LateUpdate()` de Unity en el orden de ejecución. |

### Eventos de colisión [#collision-events]

| Evento | Descripción |
| --- | --- |
| `OnCollisionEnter(collision)` | Cuando este colisionador o cuerpo rígido entra en contacto con otro colisionador o cuerpo rígido. |
| `OnCollisionStay(collision)` | Una vez por fotograma por cada colisionador o cuerpo rígido que sigue en contacto con otro colisionador o cuerpo rígido. |
| `OnCollisionExit(collision)` | Cuando este colisionador o cuerpo rígido pierde el contacto con otro colisionador o cuerpo rígido. |
| `OnCollisionEnter2D(collision)` | Solo en física 2D, cuando otro colisionador entra en contacto con el de este objeto. |
| `OnCollisionStay2D(collision)` | Solo en física 2D, en cada fotograma en que el colisionador de otro objeto sigue en contacto con el de este objeto. |
| `OnCollisionExit2D(collision)` | Solo en física 2D, cuando el colisionador de otro objeto pierde el contacto con el de este objeto. |
| `OnControllerColliderHit(hit)` | Cuando un `CharacterController` de este objeto choca con un colisionador durante el movimiento. |

### Eventos de activación [#trigger-events]

| Evento | Descripción |
| --- | --- |
| `OnTriggerEnter(other)` | Cuando un GameObject colisiona con otro. |
| `OnTriggerStay(other)` | Una vez por actualización de física por cada colisionador que sigue en contacto con el activador. |
| `OnTriggerExit(other)` | Cuando el otro colisionador pierde el contacto con el activador. |
| `OnTriggerEnter2D(collision)` | Solo en física 2D, cuando otro objeto entra en el colisionador de activación de este objeto. |
| `OnTriggerStay2D(collision)` | Solo en física 2D, en cada fotograma en que otro objeto permanece dentro del colisionador de activación de este objeto. |
| `OnTriggerExit2D(collision)` | Solo en física 2D, cuando otro objeto sale del colisionador de activación de este objeto. |

### Eventos del mouse [#mouse-events]

| Evento | Descripción |
| --- | --- |
| `OnMouseDown()` | Al pulsar el botón del mouse con el puntero sobre el colisionador. |
| `OnMouseDrag()` | Mientras se mantiene pulsado el botón del mouse tras hacer clic sobre un colisionador. |
| `OnMouseEnter()` | Cuando el puntero del mouse entra en la zona del colisionador. |
| `OnMouseExit()` | Cuando el puntero del mouse deja de estar sobre el colisionador. |
| `OnMouseOver()` | En cada fotograma mientras el puntero del mouse está sobre el colisionador. |
| `OnMouseUp()` | Al soltar el botón del mouse. |
| `OnMouseUpAsButton()` | Al soltar el botón del mouse, si el puntero está sobre el mismo colisionador que en el momento de la pulsación. |

### Eventos de la aplicación [#application-events]

| Evento | Descripción |
| --- | --- |
| `OnApplicationQuit()` | Antes de que se cierre la aplicación. |
| `OnApplicationPause(pause)` | Cuando la aplicación se pone en pausa al perder el foco o se reanuda al recuperarlo. |
| `OnApplicationFocus(focus)` | Cuando el juego recibe o pierde el foco. |

### Eventos del Animator [#animator-events]

| Evento | Descripción |
| --- | --- |
| `OnAnimatorMove()` | Cuando se procesa el movimiento del `Animator`. |
| `OnAnimatorIK(layerIndex)` | Al configurar la cinemática inversa (IK) de la animación. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Al entrar en un estado del Animator que tiene un comportamiento `StateMachineCallbackSender` del CCK configurado para enviar el evento a este script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Al salir del estado descrito en la fila anterior. |

`StateMachineCallbackSender` usa una ruta relativa al Animator para localizar el script receptor. Si se trata de un avatar remoto o de un prop generado por otro jugador, el comportamiento solo reenvía el callback cuando la opción `localOnly` está desactivada.

### Eventos de partículas [#particle-events]

| Evento | Descripción |
| --- | --- |
| `OnParticleCollision(other)` | Cuando una partícula choca con un colisionador. |
| `OnParticleSystemStopped()` | Cuando han muerto todas las partículas del sistema y ya no se van a emitir más. |
| `OnParticleTrigger()` | Cuando alguna partícula de un componente Particle System cumple las condiciones del módulo Triggers. |
| `OnParticleUpdateJobScheduled()` | Cuando queda programada la tarea de actualización que incorpora el componente Particle System. |

### Eventos del Transform [#transform-events]

| Evento | Descripción |
| --- | --- |
| `OnTransformParentChanged()` | Cuando cambia el padre del Transform o cualquiera de sus antecesores indirectos. |
| `OnTransformChildrenChanged()` | Cuando cambia la lista de hijos del Transform. |
| `OnBeforeTransformParentChanged()` | Antes de que cambie el padre del Transform. |

### Eventos de renderizado [#rendering-events]

| Evento | Descripción |
| --- | --- |
| `OnBecameVisible()` | Cuando el renderizador pasa a ser visible para al menos una cámara. |
| `OnBecameInvisible()` | Cuando el renderizador deja de ser visible para todas las cámaras. |
| `OnWillRenderObject()` | Por cada cámara para la que el objeto es visible, siempre que el objeto no sea un elemento de la interfaz. |
| `OnRenderObject()` | Después de que la cámara renderice la escena. |
| `OnPreCull()` | Antes de que una cámara descarte los elementos de la escena que no necesita renderizar. |
| `OnPreRender()` | Antes de que una cámara renderice la escena. |
| `OnPostRender()` | Cuando una cámara ha terminado de renderizar la escena. |
| `OnRenderImage(source, destination)` | Cuando una cámara ha terminado de renderizar. Permite modificar la imagen final del componente Camera. |
| `OnDrawRuntimeGizmos()` | Cuando el juego dibuja los gizmos durante la ejecución. Los métodos de dibujo de [DebugAPI](./debug-api) solo se pueden usar dentro de este evento. |

### Eventos del Canvas [#canvas-events]

| Evento | Descripción |
| --- | --- |
| `OnCanvasGroupChanged()` | Cuando cambia el CanvasGroup. |
| `OnRectTransformRemoved()` | Al eliminarse el RectTransform. |
| `OnRectTransformDimensionsChange()` | Cuando cambian las dimensiones del RectTransform. |

### Eventos de articulaciones [#joint-events]

| Evento | Descripción |
| --- | --- |
| `OnJointBreak(breakForce)` | Cuando se rompe una articulación del mismo GameObject. |
| `OnJointBreak2D(joint)` | Cuando se rompe un `Joint2D` del mismo GameObject. |