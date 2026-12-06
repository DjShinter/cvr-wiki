---
title: Ciclo de vida del script
description: Carga del módulo asociado al WasmVMAnchor, despacho de eventos desde el anfitrión y liberación de recursos de un script de WASM para CVR.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

El punto de partida del script es el `WasmVMAnchor` de la raíz de contenido, donde se guarda el `WasmModuleAsset` compilado. Cuando se carga el contenido, CVR añade un `WasmVM` y, tras cargar o compilar el módulo, crea una instancia con el enlazador de mundos o el de props e invoca `scripting_create_instance` y `scripting_deserialize_instance` para cada comportamiento. A partir de ese momento, el anfitrión dirige la ejecución del script mediante las funciones exportadas `scripting_call_*`, con las que despacha los eventos de Unity, de física y del juego.

## Etapas del ciclo de vida [#stages]

1. El [proceso de compilación](build-pipeline.md) genera `Assets/WasmModule.wasm` a partir del código C#, sustituye cada `WasmBehaviour` por un `WasmRuntimeBehaviour` y asigna al `WasmVMAnchor` los datos de la build (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Durante la carga del contenido, `WasmScriptingBridge` sigue dos vías según el tipo de contenido. Para los props y avatares, una tarea del cargador de contenido (`SetupWasmOnGameObject`) ejecuta `WasmVM.Setup` con `WasmManager.PropLinker`. En los mundos, el evento de carga de la escena da paso a `SetupWasmInScene`, que usa `WasmManager.WorldLinker` para configurar todos los componentes `WasmRuntimeBehaviour` recopilados durante el filtrado del mundo.
3. Para configurar la VM, se carga el módulo, se crea el almacén de Wasmtime y se instancia el módulo. A continuación, se ejecutan las funciones de inicialización exportadas y se crea y deserializa cada comportamiento.
4. Los callbacks de Unity en `WasmVM` y `WasmRuntimeBehaviour`, junto con los eventos del juego, dan lugar a llamadas al módulo.
5. `WasmVM.OnDestroy` libera el almacén de Wasmtime y el módulo. Al salir del juego, `WasmManager.OnDestroy` libera los enlazadores, el motor y la configuración.

Cuando un mundo se procesa tarde (`FilteredInCVRWorldAwake` es falso), el puente escribe «World processing was done late, WASM will not be available for this world.» en el registro y omite toda la configuración de WASM.

## Configuración de cada VM [#setup-per-vm]

El siguiente fragmento de `WasmVM.Setup` resume cómo `WasmVM` prepara el módulo para ejecutarlo.

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

En el caso de los props y avatares, una tarea del cargador de contenido se encarga de cargar el módulo y añadir las implementaciones vacías en un hilo de trabajo. Tanto la creación de la instancia como todas las llamadas al módulo tienen lugar en el hilo principal. Cualquier excepción durante la configuración se registra y hace que la VM quede marcada con `IsCrashed`.

### Caché de módulos [#module-cache]

`LoadCachedWasmModule` calcula el hash FNV-1a de los bytes del módulo y busca la versión serializada en la ruta de caché del contenido. Si la encuentra, la carga con `Module.DeserializeFile` o, en clientes que se ejecutan con Wine o Proton, desde un arreglo de bytes mediante `Module.Deserialize`. Si no hay una copia en caché, compila el módulo con `Module.FromBytes` y guarda en la caché el resultado de `module.Serialize()`. También recurre a la compilación si falla la lectura de la caché.

### Implementaciones vacías [#stub-filling]

`FillNonLinkedWithEmptyStubs` recorre las funciones que importa el módulo y asigna a cada una que el enlazador deja sin definir una implementación vacía que pone a cero los valores de retorno. Así se pueden cargar módulos de props que importan funciones exclusivas de mundos y ejecutar en un cliente anterior módulos compilados con un CCK más reciente.

## Creación de instancias de comportamiento [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` indica la posición que ocupa la clase del comportamiento en la build. `WasmBuildProcessor` ordena las clases según el hash FNV-1a de sus nombres y las numera a partir de 0, de modo que el módulo pueda crear la subclase que corresponde a cada ID. Si cualquiera de las dos llamadas provoca un fallo de WASM, se registra «WasmVM threw a trap exception», se activa `IsCrashed` y se desactiva el componente `WasmVM`.

Cuando se añade un comportamiento durante la ejecución con `WasmUtils.AddWasmBehaviour`, la inicialización sigue otra vía, a través de `WasmRuntimeBehaviour.LateInitialize`.

## Funciones exportadas para el despacho de eventos [#event-export-table]

`WasmVM.InitializeEvents` localiza las siguientes funciones exportadas por el módulo y guarda las referencias en caché para resolverlas una sola vez.

### Ciclo de vida en Unity [#unity-lifecycle]

Los eventos de cada comportamiento (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, eventos de renderizado y del mouse, entre otros) pasan por la misma función exportada, `scripting_call_event(handle, scriptEventId)`, cuyo parámetro `scriptEventId` toma un valor de `WasmScripting.Enums.ScriptEvent`.

Los eventos de actualización se despachan con una sola llamada para todos los comportamientos activos.

| Función exportada por el módulo | Origen de la llamada |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` apunta a un arreglo `long[count]` con las referencias a los comportamientos, que el anfitrión reserva en la memoria del módulo para cada llamada.

### Física [#physics]

| Función exportada por el módulo | Evento |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

El valor de `colliderTypeId` procede de `TypeMap` y permite al módulo crear una instancia de la clase envolvente correspondiente al tipo concreto de colisionador.

### Eventos de script [#script-events]

Estas funciones intervienen en los UnityEvent reconectados y en las llamadas a `TriggerScriptEvent`.

| Función exportada por el módulo | Argumento |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Sin argumento |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Cadena |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool como i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objeto de una clase envolvente |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Suscripciones a eventos del anfitrión |

### Eventos del juego [#game-events]

| Función exportada por el módulo | Evento o función |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` y eventos de activación y colisión de jugadores |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Eventos de activación de props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Eventos de colisión de props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, solo cuando cambia el propietario de la instancia. En la versión actual del juego, `Networking.GetInstanceOwner()` no devuelve ningún jugador real, por lo que no se debe usar esa llamada para determinar quién tiene autoridad ([Red](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Mensaje de red entrante |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Exclusivo de las VM de mundos |
| `CVR_Input_GetInputPointer() -> i32` | Durante la inicialización se consulta una sola vez la dirección donde el anfitrión escribe `CVRInputStruct`. |

Para que la VM se suscriba a un evento del juego, al menos un comportamiento del módulo debe definirlo (`WasmVMAnchor.definedGameEvents`). La lista completa de eventos disponibles en los scripts figura en [Eventos](events.md).

## Secuencia de cada llamada [#per-call-sequence]

La VM sigue la misma secuencia de cuatro pasos cada vez que despacha un evento.

1. La VM termina la operación antes de invocar el módulo si `IsCrashed` está activo o si se trata de un evento de actualización o del juego y no hay comportamientos activos.
2. Llama a `StartEpochTimer()`, que asigna `VMData.Current`, repone la reserva de tiempo de cómputo y activa el límite de la llamada ([Límites](limits.md#compute-budget)).
3. Convierte los argumentos, los transfiere a la memoria del módulo e invoca la función exportada.
4. Llama a `StopEpochTimer()`, que descuenta de la reserva el tiempo consumido y deja en espera el hilo del temporizador.

En esta versión del juego, `TrapException` solo se captura al configurar la VM o al crear o deserializar un comportamiento. Si se produce un fallo de WASM durante un evento normal, el error llega al registro de Unity sin que la VM quede marcada como fallida.

## Gestión de excepciones [#exception-flow]

El código de cada enlace de la API se ejecuta dentro de un bloque `try`/`catch` que pasa las excepciones a `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` registra la excepción como error y recorre la jerarquía de tipos base en busca de un ID numérico para el tipo de excepción. Después escribe el mensaje en UTF-8 en la memoria del módulo mediante `scripting_alloc` y llama a `scripting_raise_exception(id, msgPtr, msgLen)`. Como en esta versión `BindingManager.Initialize` solo registra `System.Exception` con el ID 1, el script siempre recibe una excepción genérica con el mensaje del anfitrión. Si el script la captura, la causa se distingue por el mensaje, ya que el tipo es siempre el mismo.

## Liberación de recursos [#teardown]

`WasmRuntimeBehaviour` reenvía `OnDestroy` al módulo si el comportamiento lo define. Después, `WasmVM.OnDestroy` activa `Disposed`, cancela las suscripciones al controlador de fotogramas, a los eventos del juego, a las entradas y a los permisos del mundo, y desconecta los manejadores de eventos del anfitrión. También limpia `VMData.Current`, libera el almacén de Wasmtime y el módulo y llama a `WasmNetworkManager.UnregisterVM`. Al salir del juego, `WasmManager.OnDestroy` libera ambos enlazadores, el motor y la configuración, y detiene el hilo del temporizador.

Cuando el mundo se descarga, `WasmGlobalStateGuards.RestoreAll()` restaura además el estado global que habían modificado sus scripts ([Límites](limits.md#guards)).

## Código de referencia [#source]

| Tipo | Responsabilidad |
| --- | --- |
| `WasmVM` | Configuración, caché de módulos, eventos, reserva de tiempo de cómputo y liberación de recursos |
| `WasmRuntimeBehaviour` | Callbacks de Unity para cada comportamiento |
| `VMData` | Datos de cada VM a los que acceden los enlaces de la API |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Integración con la carga de contenido y selección del enlazador |

## Temas relacionados [#related]

[Eventos](events.md) enumera los eventos disponibles en los scripts. [Arquitectura](architecture.md) describe cómo se conectan las partes del sistema y [Permisos](permissions.md) explica qué excepciones pueden lanzar los enlaces de la API.
