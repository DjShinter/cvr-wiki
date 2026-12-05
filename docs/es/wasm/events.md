---
title: Eventos
description: Qué eventos de Unity, de física, de renderizado y del juego puede manejar un WasmBehaviour, cuáles nunca se disparan y cómo funciona el orden de ejecución.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Un WasmBehaviour recibe un evento si tiene un método de instancia con el nombre de un valor de la enumeración `UnityEvents` o `GameEvents`. Durante la compilación, el CCK detecta esos métodos por reflexión y el script recibe solo los eventos que define. Seis eventos de Unity tienen una implementación vacía y nunca se disparan. CVR añade eventos de fin de fase (`PostUpdate`, `PostLateUpdate` y `PostFixedUpdate`) que se ejecutan cuando todos los scripts de Unity y CVR han terminado la fase correspondiente.

## Cómo se detectan los eventos

Al compilar, el CCK recorre las enumeraciones `UnityEvents` y `GameEvents` con `WasmBuildProcessor.ScanForUnityEvents` y `ScanForGameEvents`, y busca un método con el nombre de cada evento.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

El código anterior viene de `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). La búsqueda solo compara los nombres, una limitación que el código fuente marca como tarea pendiente. Detecta tanto métodos públicos como privados. Como no comprueba los tipos de los parámetros, un método con el nombre correcto y parámetros distintos puede recibir argumentos incompatibles durante la ejecución. Usa exactamente las firmas que aparecen abajo.

La máscara de bits de los eventos detectados se guarda en `WasmBehaviourInfo.definedEvents` de cada comportamiento. Los `definedGameEvents` de todos los comportamientos de la raíz de contenido se combinan en `WasmVMAnchor.definedGameEvents`. Al iniciar la VM, `WasmVM.InitializeEvents` se suscribe solo a los delegados de `WasmGameEvents` incluidos en ese conjunto. `WasmRuntimeBehaviour` agrega componentes `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, etc.) solo para los eventos de Unity que implementa cada comportamiento. Los eventos que no usas no consumen recursos durante la ejecución.

## Eventos del ciclo de vida de Unity

| Evento | Firma | Notas |
| --- | --- | --- |
| `Awake` | `void Awake()` | Antes de `Start`. |
| `Start` | `void Start()` | Después de restaurar el estado serializado. |
| `Update` | `void Update()` | En cada fotograma. |
| `LateUpdate` | `void LateUpdate()` | Después de las animaciones. |
| `FixedUpdate` | `void FixedUpdate()` | En cada paso de física. En CVR, `Time.fixedDeltaTime` se ajusta a la frecuencia de actualización de la pantalla (de 30 a 144 Hz), así que la frecuencia puede variar y el intervalo entre pasos se mantiene constante para cada frecuencia. |
| `OnEnable` | `void OnEnable()` | Al habilitar el comportamiento. |
| `OnDisable` | `void OnDisable()` | Al deshabilitar el comportamiento. |
| `OnDestroy` | `void OnDestroy()` | Antes de destruir el comportamiento. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Antes de guardar una copia del estado. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Después de restaurar el estado. |

### Eventos de fin de fase

| Evento | Firma | Descripción |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Se ejecuta cuando terminan todas las llamadas a `Update` de Unity y de la escena. |
| `PostLateUpdate` | `void PostLateUpdate()` | Se ejecuta cuando terminan todas las llamadas a `LateUpdate`, incluidas las de Avatar IK local y Network IK. Es el mejor momento para leer la pose final de un jugador. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Se ejecuta cuando terminan todas las llamadas a `FixedUpdate`. |

CVR añade estos eventos para que un script de WASM pueda actuar al final de cada fase. La carga aditiva de escenas afecta a cuándo se disparan. Consulta [Orden de ejecución](#execution-order).

## Eventos de física

| Evento | Firma | Notas |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Activador 3D. `other` es el colisionador que entra. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | En cada fotograma mientras el colisionador sigue dentro. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Variante 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Contacto entre colisionadores sólidos en 3D. |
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

## Eventos de renderizado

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

## Eventos del mouse

| Evento | Firma |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

El CCK reconoce estos nombres, pero la versión actual del juego nunca envía esos eventos, sea cual sea el tipo de contenido, tanto en escritorio como en VR. Unity solo entrega los mensajes `OnMouse*` a componentes que los implementan. El componente `WasmScripting.WasmRuntimeBehaviour` del juego, en `Assembly-CSharp.dll`, carece tanto de esos métodos como de componentes que reenvíen esos eventos. Para detectar clics, lee `CVRInput.InteractRight` y `CVRInput.GripRight` y lanza un rayo desde el punto de vista, como se explica en la [Guía de scripts para objetos generables](prop-scripting.md#raycasting-from-a-prop). También puedes usar un `CVRInteractable` o un `Button` de la interfaz para llamar a un método marcado con `[ExternallyVisible]`. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md).

## Eventos de animación, audio y transformación

| Evento | Firma |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Eventos de jugadores

Estos eventos se disparan cuando cualquier jugador atraviesa un activador o choca con un objeto dentro de la raíz de contenido del script. Reciben un solo argumento, así que el evento no identifica el activador o colisionador implicado. Si necesitas identificarlo, usa `OnTriggerEnter(Collider)` de Unity en el GameObject del activador que te interesa y filtra allí los colisionadores para quedarte con los de los jugadores.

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

## Eventos de objetos generables

Los eventos de objetos generables pasan tanto la referencia `Prop` como el `Collider` o la `Collision` de Unity. Así puedes distinguir por cuál de los activadores de tu contenido pasó el objeto.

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

## Eventos de portales

| Evento | Firma |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Eventos de red

| Evento | Firma | Notas |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Se dispara cuando una actualización de información del servidor del juego notifica un cambio de propietario (`GSInfoHandler.OnGSInfoUpdate`). Se despacha mediante `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Solo se dispara cuando cambia el propietario. En la versión actual del juego, `Networking.GetInstanceOwner()` no devuelve un jugador real, así que el script solo puede saber quién es el propietario a partir del primer cambio. Para elegir o transferir la autoridad, usa el patrón del ID de red más bajo que se describe en [Red](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Se dispara en cada fotograma de entrada. Se despacha mediante `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Antes de despacharlo, el anfitrión copia el valor actual de `CVRInputStruct` a la memoria del módulo. El juego solo aplica los cambios hechos con `CVRInput.Set*` dentro del evento si proceden de la VM del mundo. Consulta [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Solo se dispara en las VM de mundos (`gameObject.scene.buildIndex == -1`). Se despacha mediante `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, con un solo argumento en lugar de la lista de comportamientos que usan los otros eventos. El despachador del módulo lo envía a cada comportamiento que define el método. |

Para recibir `OnReceiveMessage`, suscríbete al evento de forma explícita. El CCK no lo detecta por el nombre.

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

El anfitrión pasa los datos de cada mensaje entrante a la función que exporta el módulo `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`) y el adaptador convierte esa llamada en una llamada al delegado del ejemplo. Consulta [Red](networking.md) para más detalles.

## Eventos deshabilitados explícitamente

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` y `OnApplicationPause(bool)` tienen implementaciones vacías en `WasmScripting.WasmBehaviour`, dentro de `#if !CVR_SCRIPTING_ENVIRONMENT`. Se compilan en Unity, pero se omiten durante la ejecución. Definirlos no tiene efecto. Usa `OnEnable`, `OnDisable` y `OnDestroy` para responder a los cambios del ciclo de vida.

## Orden de ejecución

### `[DefaultExecutionOrder]`

El atributo no cambia cuándo se ejecutan tus scripts con respecto a Unity ni a otros sistemas de CVR. El anfitrión envía cada fase de actualización y cada evento del juego que afecta a toda la VM en una sola llamada, con las referencias de todos los comportamientos activos. Como las referencias salen de un conjunto sin ordenar, el orden dentro de la VM depende del entorno de ejecución del módulo, cuyo código no está disponible en las fuentes de referencia. Si necesitas que un comportamiento se ejecute antes que otro, haz que el primero llame al segundo.

### Eventos de fin de fase y escenas aditivas

Unity aplica el orden de ejecución por escena. Cuando las escenas se cargan de forma aditiva, cada una ejecuta la fase completa antes de que empiece la siguiente.

| Orden | Escena | Qué se ejecuta |
| --- | --- | --- |
| 1 | Escena del mundo (activa) | `FixedUpdate`, luego `Update` y después `LateUpdate` |
| 2 | Escena de avatares remotos, objetos generables y portales (aditiva) | `FixedUpdate`, luego `Update` y después `LateUpdate` |
| 3 | Avatar local y `CVRFrameDriver` | `FixedUpdate` dispara `PostFixedUpdate` para cada suscriptor (en orden de suscripción), `Update` dispara `PostUpdate` y `LateUpdate` dispara `PostLateUpdate` |

Si necesitas leer la pose final de un jugador, usa `PostLateUpdate`. Es el único evento en el que ya se han aplicado tanto Avatar IK local como Network IK. Los eventos de fin de fase también sirven para actualizar un estado compartido que otra escena leerá en el fotograma siguiente.

La mayoría de los scripts pueden prescindir de este orden. Si el tuyo depende de él, consulta también la [documentación de Unity sobre el orden de ejecución](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Eventos de script que puedes conectar a un UnityEvent de la interfaz

Una llamada persistente de un `UnityEvent`, como `Button.onClick` o `Slider.onValueChanged`, puede apuntar a cualquier método público de un `WasmBehaviour`. Al compilar, el CCK reescribe la llamada persistente para que pase por `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, que invoca una función exportada `scripting_call_trigger_script_event*`. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md) para ver cómo funciona. La tabla muestra los tipos de argumentos admitidos.

| Tipo | Método de escritura | Método que dispara el evento |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Una llamada persistente sin argumentos se convierte en `TriggerScriptEvent("Method")`.

## Código fuente

| Fuente | Contenido |
| --- | --- |
| `UnityEvents` | Enumeración de tipo long con `[Flags]` y 47 indicadores, un bit por evento de Unity. |
| `GameEvents` | Enumeración de tipo long con `[Flags]` y 22 indicadores, un bit por evento del juego de CVR. |
| `ScriptEvent` | Enumeración de tipo `int` sin indicadores. Sus valores se pasan a `scripting_call_event`. Los eventos de Unity ocupan los ID del 0 al 49 y los del juego, del 200 al 221. |
| `WasmRuntimeBehaviour` | Funciones de devolución de llamada de `MonoBehaviour` de Unity que reenvían los eventos a la VM. |
| `WasmVM` | `InitializeEvents`, métodos `Call*` de cada evento, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` y `CallOnWorldPermissionsChanged`. |

Las clases `*Forwarder` de `WasmScripting.Proxies` reenvían desde el motor los nueve eventos de Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`) para los que `WasmRuntimeBehaviour` agrega componentes según haga falta.

## Temas relacionados

[Ciclo de vida durante la ejecución](runtime-lifecycle.md) muestra dónde busca la VM la función exportada de cada evento. [Permisos](permissions.md) explica por qué una llamada a un enlace de la API dentro de un evento puede lanzar `WasmAccessDeniedException`. Para conectar controles de la interfaz a métodos del script, consulta [Reconexión de eventos de Unity](unity-events-rewiring.md). En [Rendimiento](performance.md) se explica el costo de las llamadas dentro de los eventos.
