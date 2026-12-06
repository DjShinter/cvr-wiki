---
title: Eventos
description: Eventos de Unity y del juego que puede recibir un WasmBehaviour, incluidos los de física y renderizado, eventos que nunca se emiten y orden de ejecución.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Un WasmBehaviour recibe un evento si declara un método de instancia cuyo nombre coincide con un valor de las enumeraciones `UnityEvents` o `GameEvents`. El procesador detecta esos métodos por reflexión al compilar, de modo que al script solo se le despachan los eventos que implementa. Seis eventos de Unity tienen una implementación vacía y nunca se emiten. CVR añade los eventos de fin de fase (`PostUpdate`, `PostLateUpdate` y `PostFixedUpdate`), que se ejecutan una vez que todos los scripts de Unity y CVR han completado la fase correspondiente.

## Detección de eventos [#how-detection-works]

Durante la compilación, el CCK recorre las enumeraciones `UnityEvents` y `GameEvents` mediante `WasmBuildProcessor.ScanForUnityEvents` y `ScanForGameEvents` para buscar un método por cada nombre de evento.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

El fragmento procede de `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). La detección se basa exclusivamente en el nombre, una limitación que el código fuente señala como tarea pendiente. El procesador encuentra tanto métodos públicos como privados, pero no comprueba los tipos de sus parámetros. Si el nombre coincide y la firma difiere, el método puede recibir argumentos incompatibles durante la ejecución. Por eso hay que respetar las firmas que se indican a continuación.

Para cada comportamiento, la máscara de bits de los eventos detectados queda guardada en `WasmBehaviourInfo.definedEvents`. Los `definedGameEvents` de todos los comportamientos de la raíz de contenido se reúnen en `WasmVMAnchor.definedGameEvents`. Al configurar la VM, `WasmVM.InitializeEvents` solo se suscribe a los delegados de `WasmGameEvents` de ese conjunto. Por su parte, `WasmRuntimeBehaviour` solo añade componentes `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, etc.) para reenviar los eventos de Unity que implementa el comportamiento. Así, los eventos que el script no usa no tienen costo durante la ejecución.

## Eventos del ciclo de vida en Unity [#unity-lifecycle-events]

| Evento | Firma | Notas |
| --- | --- | --- |
| `Awake` | `void Awake()` | Se ejecuta antes de `Start`. |
| `Start` | `void Start()` | Se ejecuta una vez restaurado el estado serializado. |
| `Update` | `void Update()` | Una vez por fotograma. |
| `LateUpdate` | `void LateUpdate()` | Una vez aplicadas las animaciones. |
| `FixedUpdate` | `void FixedUpdate()` | Se ejecuta en cada paso de la simulación física. En CVR, `Time.fixedDeltaTime` se ajusta a la frecuencia de actualización de la pantalla (de 30 a 144 Hz), por lo que la frecuencia de los pasos varía, pero su duración es constante para una misma frecuencia. |
| `OnEnable` | `void OnEnable()` | Cuando se habilita el comportamiento. |
| `OnDisable` | `void OnDisable()` | Cuando se deshabilita el comportamiento. |
| `OnDestroy` | `void OnDestroy()` | Antes de liberar los recursos. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Antes de guardar una instantánea del estado. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Una vez restaurado el estado. |

### Eventos de fin de fase [#post-phase-events]

| Evento | Firma | Descripción |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Se ejecuta después de todas las llamadas a `Update` de Unity y de la escena. |
| `PostLateUpdate` | `void PostLateUpdate()` | Se ejecuta después de todas las llamadas a `LateUpdate`, incluidas las de Avatar IK local y Network IK. Es el momento más adecuado para leer la pose final de un jugador. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Se ejecuta después de todas las llamadas a `FixedUpdate`. |

Estos eventos son propios de CVR y permiten que el script de WASM actúe después de que termine el resto del trabajo de la fase. La carga aditiva de escenas afecta al momento en que se emiten, como se explica en [Orden de ejecución](#execution-order).

## Eventos de física [#physics-events]

| Evento | Firma | Notas |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Entrada en un volumen de activación 3D. El argumento `other` identifica el colisionador que entra. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Una vez por fotograma mientras el colisionador permanece dentro. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Variante 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Inicio del contacto entre colisionadores sólidos en 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Variante 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Controlador del personaje. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Eventos de renderizado [#rendering-events]

| Evento | Firma |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Eventos del mouse [#mouse-events]

| Evento | Firma |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

El CCK reconoce estos nombres, pero la versión actual del juego no envía esos eventos para ningún tipo de contenido, ni en escritorio ni en VR. Unity solo entrega los mensajes `OnMouse*` a componentes que los implementan, y el componente `WasmScripting.WasmRuntimeBehaviour` del juego, en `Assembly-CSharp.dll`, no los implementa ni dispone de componentes que los reenvíen. Para detectar clics, se pueden leer `CVRInput.InteractRight` y `CVRInput.GripRight` y lanzar un rayo desde el punto de vista, como se muestra en la [Guía de scripts para props](prop-scripting.md#raycasting-from-a-prop). Otra opción es usar un `CVRInteractable` o un `Button` de la interfaz que invoque un método marcado con `[ExternallyVisible]`, según se describe en [Reconexión de eventos de Unity](unity-events-rewiring.md).

## Eventos de animación, audio y transformación [#animation-audio-and-transform-events]

| Evento | Firma |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Eventos de jugadores [#player-events]

Estos eventos se emiten para cualquier jugador que atraviese un volumen de activación o choque con un objeto dentro de la raíz de contenido del script. En los eventos de contacto, el único argumento identifica al jugador, por lo que no permite saber qué activador o colisionador intervino. Si hace falta distinguirlo, se puede usar `OnTriggerEnter(Collider)` de Unity en el GameObject del activador en cuestión y filtrar allí los colisionadores para conservar solo los de los jugadores.

| Evento | Firma |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Eventos de props [#prop-events]

Como un prop puede entrar en varios volúmenes de activación del mismo contenido, estos eventos pasan tanto la referencia `Prop` como el `Collider` o la `Collision` de Unity. Así se puede identificar el activador o el contacto concreto.

| Evento | Firma |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Eventos de portales [#portal-events]

| Evento | Firma |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Eventos de red [#networking-events]

| Evento | Firma | Notas |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Solo se emite cuando una actualización de la información del servidor del juego notifica un cambio de propietario (`GSInfoHandler.OnGSInfoUpdate`), y se despacha mediante `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Como en la versión actual del juego `Networking.GetInstanceOwner()` no devuelve un jugador real, el script no puede identificar al propietario antes del primer cambio. Para asignar o transferir la autoridad se usa el patrón del ID de red más bajo que se describe en [Red](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Se emite en cada fotograma de entrada y se despacha mediante `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Antes de despacharlo, el anfitrión copia el valor actual de `CVRInputStruct` en la memoria del módulo. Si el script sustituye las entradas con `CVRInput.Set*` dentro del evento, el juego solo aplica los nuevos valores si proceden de la VM del mundo. Véase [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Solo se emite en las VM de mundos (`gameObject.scene.buildIndex == -1`). Se despacha mediante `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, que recibe un único argumento en vez de la lista de comportamientos habitual. El despachador del módulo lo reenvía a todos los comportamientos que definen el método. |

Como `OnReceiveMessage` no se detecta por el nombre, el script debe suscribirse de forma explícita.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

El anfitrión entrega los datos de los mensajes entrantes a la función que exporta el módulo, `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). El adaptador convierte esa llamada en una invocación del delegado del ejemplo. Los demás detalles se recogen en [Red](networking.md).

## Eventos no permitidos [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` y `OnApplicationPause(bool)` tienen implementaciones vacías en `WasmScripting.WasmBehaviour`, dentro del bloque `#if !CVR_SCRIPTING_ENVIRONMENT`. Aunque se compilan en Unity, nunca se despachan durante la ejecución, por lo que definirlos no tiene efecto. Para responder a cambios del ciclo de vida se usan `OnEnable`, `OnDisable` y `OnDestroy`.

## Orden de ejecución [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

El atributo no modifica el orden en que se ejecutan los scripts con respecto a Unity u otros sistemas de CVR. Por cada fase de actualización y por cada evento del juego que afecta a toda la VM, el anfitrión hace una sola llamada con las referencias de todos los comportamientos activos. Como esas referencias proceden de un conjunto sin ordenar, el orden de los comportamientos dentro de la VM depende del entorno de ejecución del módulo, que no forma parte de las fuentes de referencia. Si una operación necesita que un comportamiento se ejecute antes que otro, el primero debe llamar al segundo en vez de depender del orden de ejecución.

### Eventos de fin de fase y escenas aditivas [#post-phase-events-and-additive-scenes]

Unity aplica el orden de ejecución a cada escena por separado. Si hay escenas cargadas de forma aditiva, cada escena completa la fase antes de que la siguiente empiece a procesarla.

| Orden | Escena | Secuencia de ejecución |
| --- | --- | --- |
| 1 | Escena activa del mundo | `FixedUpdate`, seguido de `Update` y `LateUpdate` |
| 2 | Escena aditiva de avatares remotos, props y portales | `FixedUpdate`, seguido de `Update` y `LateUpdate` |
| 3 | Avatar local y `CVRFrameDriver` | `FixedUpdate` emite `PostFixedUpdate` para cada suscriptor, por orden de suscripción. `Update` emite `PostUpdate` y `LateUpdate` emite `PostLateUpdate`. |

La pose final de un jugador se lee en `PostLateUpdate`, el único evento en el que ya se han aplicado Avatar IK local y Network IK. Los eventos de fin de fase también son el lugar adecuado para actualizar un estado compartido que otra escena leerá en el fotograma siguiente.

Para la mayoría de los scripts, este orden es irrelevante. Si un script depende de él, conviene cotejar esta sección con la [documentación de Unity sobre el orden de ejecución](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Eventos del script accesibles desde un UnityEvent de la interfaz [#script-defined-events-reachable-from-unityevent-ui-bindings]

Una llamada persistente de `UnityEvent`, como `Button.onClick` o `Slider.onValueChanged`, puede tener como destino cualquier método público de un `WasmBehaviour`. Al compilar, el CCK reescribe la llamada para que pase por `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, que invoca una función exportada `scripting_call_trigger_script_event*`. El mecanismo se explica en [Reconexión de eventos de Unity](unity-events-rewiring.md). La tabla indica los tipos de argumentos admitidos.

| Tipo | Método de escritura | Método de invocación |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Si la llamada persistente no lleva argumentos, el CCK la convierte en `TriggerScriptEvent("Method")`.

## Referencias de código [#source]

| Referencia | Contenido |
| --- | --- |
| `UnityEvents` | Enumeración de tipo long con `[Flags]`. Sus 47 indicadores corresponden a un bit por evento de Unity. |
| `GameEvents` | Enumeración de tipo long con `[Flags]`. Sus 22 indicadores corresponden a un bit por evento del juego de CVR. |
| `ScriptEvent` | Enumeración de tipo `int` sin indicadores, cuyos valores se pasan a `scripting_call_event`. Los ID del 0 al 49 se reservan para eventos de Unity y los del 200 al 221, para eventos del juego. |
| `WasmRuntimeBehaviour` | Callbacks de `MonoBehaviour` de Unity que reenvían eventos a la VM. |
| `WasmVM` | `InitializeEvents`, los métodos `Call*` específicos de cada evento, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` y `CallOnWorldPermissionsChanged`. |

Las clases `*Forwarder` de `WasmScripting.Proxies` reenvían desde el motor nueve eventos de Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay` y `OnWillRenderObject`). `WasmRuntimeBehaviour` añade los componentes correspondientes según los eventos que implementa el comportamiento.

## Páginas relacionadas [#related]

[Ciclo de vida durante la ejecución](runtime-lifecycle.md) indica dónde busca la VM la función exportada de cada evento, y [Permisos](permissions.md) explica por qué una llamada a un enlace de la API dentro de un evento puede lanzar `WasmAccessDeniedException`. La conexión de controles de la interfaz con métodos del script se describe en [Reconexión de eventos de Unity](unity-events-rewiring.md), y el costo de las llamadas dentro de los manejadores se explica en [Rendimiento](performance.md).
