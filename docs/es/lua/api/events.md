---
title: "Eventos"
description: "Funciones de devolución de llamada de Lua para los eventos de MonoBehaviour de Unity y los eventos del juego de CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Para responder a un evento, define una función global con el nombre del evento y el juego la llamará cuando corresponda. Hay dos grupos. Los eventos del juego abarcan los jugadores, los avatares, la conexión a la instancia, los objetos generables y los cambios de modo de VR. El componente `CVRLuaClientBehaviour` reenvía los eventos de Unity solo mientras está activo y habilitado.

Las funciones de eventos deben ser globales. Otros scripts no pueden llamarlas mediante `CallGlobalFunction`.

## Juego

### Eventos de jugador

| Evento | Descripción |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumentos: [Player](player-api#player)) | Se llama cuando un jugador remoto entra en la instancia. |
| `OnPlayerLeft(remotePlayer)` <br>(Argumentos: [Player](player-api#player)) | Se llama cuando un jugador remoto sale de la instancia. |

### Eventos de avatar

| Evento | Descripción |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Se llama cuando se carga el avatar del jugador local. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Se llama cuando se quita el avatar del jugador local. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Se llama cuando se carga el avatar de un jugador remoto. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumentos: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Se llama cuando se quita el avatar de un jugador remoto. |

:::note[Coming in public-nightly]
Desde la versión con ID de compilación 27128313 (2026-12-03), si el juego espera a recibir la primera pose de quien lleva un avatar remoto y los ajustes de ese avatar, el avatar permanece inactivo y `OnRemotePlayerAvatarLoaded` solo se dispara cuando termina la espera. Si durante la espera llega un conjunto completo de parámetros sincronizados, el juego comprueba que coincida con la distribución de sincronización del avatar antes de ejecutar el evento y solo lo aplica si coincide. El evento por sí solo no confirma que los parámetros se hayan sincronizado.
:::

### Eventos de instancia

| Evento | Descripción |
| --- | --- |
| `OnInstanceConnected()` | Se llama cuando te conectas a una instancia en línea. |
| `OnInstanceDisconnected()` | Se llama cuando te desconectas de una instancia en línea. |
| `OnInstanceConnectionLost()` | Se llama cuando pierdes la conexión con una instancia en línea. |
| `OnInstanceConnectionRecovered()` | Se llama cuando se restablece la conexión con la instancia. |

### Eventos de objetos generables

| Evento | Descripción |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Se llama cuando aparece un objeto generable. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumentos: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Se llama cuando se elimina un objeto generable. |

### Eventos de cambio de modo de VR

| Evento | Descripción |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Se llama en el fotograma anterior a la inicialización de los cargadores de XR. El cambio todavía puede fallar. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Se llama en el fotograma posterior a la inicialización de los cargadores de XR e indica que el cambio se completó. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Se llama en el fotograma siguiente a un cambio fallido. |

## Unity

La mayoría de los eventos de MonoBehaviour de Unity se reenvían a tu script de Lua. Para responder a ellos, define funciones con estos nombres.

### Eventos generales

| Evento | Descripción |
| --- | --- |
| `Awake()` | Se llama cuando se carga una instancia habilitada del script. |
| `Start()` | Se llama en el fotograma en que se habilita el script, antes de la primera llamada a cualquier método `Update`. |
| `Update()` | Se llama en cada fotograma mientras el script esté habilitado. |
| `FixedUpdate()` | Se llama para los cálculos de física. |
| `LateUpdate()` | Se llama en cada fotograma mientras el script esté habilitado. |
| `OnEnable()` | Se llama cuando el objeto pasa a estar habilitado y activo. |
| `OnDisable()` | Se llama cuando el script se deshabilita. |
| `OnDestroy()` | Se llama cuando se destruye el script. |

:::note
ChilloutVR ajusta `UnityEngine.Time.fixedDeltaTime` según la frecuencia de actualización objetivo (la frecuencia del visor en OpenXR o, en los demás casos, la tasa de fotogramas objetivo). Limita la frecuencia a un intervalo de 30 Hz a 144 Hz, por lo que la frecuencia de la física depende de la configuración del jugador.
:::

### Eventos con un orden de ejecución especial

| Evento | Descripción |
| --- | --- |
| `OnPostFixedUpdate()` | Funciona como `FixedUpdate()` y se ejecuta después de todos los demás eventos `FixedUpdate()` de Unity. |
| `OnPostUpdate()` | Funciona como `Update()` y se ejecuta después de todos los demás eventos `Update()` de Unity. |
| `OnPostLateUpdate()` | Funciona como `LateUpdate()` y se ejecuta después de todos los demás eventos `LateUpdate()` de Unity. |

### Eventos de colisión

| Evento | Descripción |
| --- | --- |
| `OnCollisionEnter(collision)` | Se llama cuando este colisionador o cuerpo rígido entra en contacto con otro colisionador o cuerpo rígido. |
| `OnCollisionStay(collision)` | Se llama una vez por fotograma por cada colisionador o cuerpo rígido que sigue en contacto con otro colisionador o cuerpo rígido. |
| `OnCollisionExit(collision)` | Se llama cuando este colisionador o cuerpo rígido deja de tocar otro colisionador o cuerpo rígido. |
| `OnCollisionEnter2D(collision)` | Se llama cuando otro colisionador entra en contacto con el de este objeto (solo en física 2D). |
| `OnCollisionStay2D(collision)` | Se llama en cada fotograma en que el colisionador de otro objeto sigue en contacto con el de este objeto (solo en física 2D). |
| `OnCollisionExit2D(collision)` | Se llama cuando el colisionador de otro objeto deja de tocar el de este objeto (solo en física 2D). |
| `OnControllerColliderHit(hit)` | Se llama cuando un `CharacterController` de este objeto choca con un colisionador al moverse. |

### Eventos de activación

| Evento | Descripción |
| --- | --- |
| `OnTriggerEnter(other)` | Se llama cuando un GameObject colisiona con otro GameObject. |
| `OnTriggerStay(other)` | Se llama una vez por paso de física por cada colisionador que sigue en contacto con el activador. |
| `OnTriggerExit(other)` | Se llama cuando el otro colisionador deja de tocar el activador. |
| `OnTriggerEnter2D(collision)` | Se llama cuando otro objeto entra en un colisionador configurado como activador en este objeto (solo en física 2D). |
| `OnTriggerStay2D(collision)` | Se llama en cada fotograma en que otro objeto sigue dentro de un colisionador configurado como activador en este objeto (solo en física 2D). |
| `OnTriggerExit2D(collision)` | Se llama cuando otro objeto sale de un colisionador configurado como activador en este objeto (solo en física 2D). |

### Eventos del mouse

| Evento | Descripción |
| --- | --- |
| `OnMouseDown()` | Se llama cuando el usuario pulsa el botón del mouse con el puntero sobre el Collider. |
| `OnMouseDrag()` | Se llama mientras el usuario mantiene pulsado el botón del mouse tras hacer clic en un Collider. |
| `OnMouseEnter()` | Se llama cuando el puntero del mouse entra en el Collider. |
| `OnMouseExit()` | Se llama cuando el puntero del mouse sale del Collider. |
| `OnMouseOver()` | Se llama en cada fotograma mientras el puntero del mouse está sobre el Collider. |
| `OnMouseUp()` | Se llama cuando el usuario suelta el botón del mouse. |
| `OnMouseUpAsButton()` | Se llama cuando el usuario suelta el botón del mouse sobre el mismo Collider en el que lo pulsó. |

### Eventos de la aplicación

| Evento | Descripción |
| --- | --- |
| `OnApplicationQuit()` | Se llama antes de que se cierre la aplicación. |
| `OnApplicationPause(pause)` | Se llama cuando la aplicación se pausa al perder el foco o se reanuda al recuperarlo. |
| `OnApplicationFocus(focus)` | Se llama cuando la ventana del juego gana o pierde el foco. |

### Eventos del Animator

| Evento | Descripción |
| --- | --- |
| `OnAnimatorMove()` | Se llama cuando se procesa el movimiento del `Animator`. |
| `OnAnimatorIK(layerIndex)` | Se llama al configurar la cinemática inversa (IK) de la animación. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Se llama al entrar en un estado del Animator que tiene un comportamiento `StateMachineCallbackSender` del CCK y cuyo emisor apunta a este script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Se llama al salir de ese estado. |

`StateMachineCallbackSender` localiza el script receptor mediante una ruta relativa al Animator. En avatares remotos y objetos que generó otra persona, solo reenvía la llamada si la opción `localOnly` está desactivada.

### Eventos de partículas

| Evento | Descripción |
| --- | --- |
| `OnParticleCollision(other)` | Se llama cuando una partícula choca con un Collider. |
| `OnParticleSystemStopped()` | Se llama cuando todas las partículas del sistema han desaparecido y ya no se van a emitir más. |
| `OnParticleTrigger()` | Se llama cuando alguna partícula de un Particle System cumple las condiciones del módulo Triggers. |
| `OnParticleUpdateJobScheduled()` | Se llama cuando se programa la tarea de actualización integrada de un Particle System. |

### Eventos de Transform

| Evento | Descripción |
| --- | --- |
| `OnTransformParentChanged()` | Se llama cuando cambia un objeto antecesor directo o indirecto del Transform. |
| `OnTransformChildrenChanged()` | Se llama cuando cambia la lista de elementos hijos del Transform. |
| `OnBeforeTransformParentChanged()` | Se llama antes de que cambie el elemento padre del Transform. |

### Eventos de renderizado

| Evento | Descripción |
| --- | --- |
| `OnBecameVisible()` | Se llama cuando el renderizador pasa a ser visible para alguna cámara. |
| `OnBecameInvisible()` | Se llama cuando el renderizador deja de ser visible para todas las cámaras. |
| `OnWillRenderObject()` | Se llama para cada cámara si el objeto es visible y no es un elemento de la interfaz. |
| `OnRenderObject()` | Se llama después de que la cámara renderiza la escena. |
| `OnPreCull()` | Se llama antes de que una cámara descarte los elementos de la escena que no necesita renderizar. |
| `OnPreRender()` | Se llama antes de que una cámara renderice la escena. |
| `OnPostRender()` | Se llama después de que una cámara termina de renderizar la escena. |
| `OnRenderImage(source, destination)` | Se llama después de que una cámara termina de renderizar y permite modificar la imagen final del componente Camera. |
| `OnDrawRuntimeGizmos()` | Se llama cuando el juego dibuja los gizmos durante la ejecución. Las llamadas de dibujo de [DebugAPI](./debug-api) solo funcionan dentro de este evento. |

### Eventos de Canvas

| Evento | Descripción |
| --- | --- |
| `OnCanvasGroupChanged()` | Se llama cuando cambia el CanvasGroup. |
| `OnRectTransformRemoved()` | Se llama cuando se elimina el RectTransform. |
| `OnRectTransformDimensionsChange()` | Se llama cuando cambian las dimensiones del RectTransform. |

### Eventos de articulaciones

| Evento | Descripción |
| --- | --- |
| `OnJointBreak(breakForce)` | Se llama cuando se rompe un Joint acoplado al mismo GameObject. |
| `OnJointBreak2D(joint)` | Se llama cuando se rompe un `Joint2D` acoplado al mismo GameObject. |