---
title: Ciclo de vida durante la ejecución
description: Cómo se carga un script de WASM para CVR desde el módulo de su WasmVMAnchor, cómo le envía eventos el anfitrión y cómo se liberan sus recursos.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

El ciclo de vida de un script empieza en el `WasmVMAnchor` de la raíz de contenido, que contiene el `WasmModuleAsset` compilado. Al cargar el contenido, CVR añade un `WasmVM`, carga o compila el módulo, crea una instancia con el enlazador de mundos o el de objetos generables y llama a `scripting_create_instance` y `scripting_deserialize_instance` para cada comportamiento. A partir de ahí, el anfitrión dirige la ejecución del script llamando a las funciones exportadas `scripting_call_*` para despachar eventos de Unity, de física y del juego.

## Etapas

1. Al compilar, el [proceso de compilación](build-pipeline.md) convierte tu código C# en `Assets/WasmModule.wasm`, reemplaza cada `WasmBehaviour` por un `WasmRuntimeBehaviour` y rellena el `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Al cargar el contenido, `WasmScriptingBridge` interviene en dos puntos. Los objetos generables y los avatares pasan por una tarea del cargador de contenido (`SetupWasmOnGameObject`), que ejecuta `WasmVM.Setup` con `WasmManager.PropLinker`. Tras el evento de carga de la escena del mundo se ejecuta `SetupWasmInScene` con `WasmManager.WorldLinker` para todos los componentes `WasmRuntimeBehaviour` que se encontraron al filtrar el mundo.
3. Al configurar la VM, se carga el módulo, se crea el Store y se instancia el módulo. Luego se invocan las funciones de inicialización exportadas y se crea y deserializa cada comportamiento.
4. Al despachar eventos, las funciones de devolución de llamada de Unity en `WasmVM` y `WasmRuntimeBehaviour`, así como los eventos del juego de CVR, invocan al módulo.
5. Al liberar los recursos, `WasmVM.OnDestroy` libera el Store y el Module. Al salir del juego, `WasmManager.OnDestroy` libera los enlazadores, el Engine y el Config.

Si un mundo se procesa tarde (`FilteredInCVRWorldAwake` es falso), el puente registra "World processing was done late, WASM will not be available for this world." y omite por completo la configuración.

## Configuración de cada VM

Esta es una versión abreviada de `WasmVM.Setup` en `WasmVM`.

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

Para objetos generables y avatares, una tarea del cargador de contenido carga el módulo y añade las implementaciones vacías en un hilo de trabajo. La instanciación y todas las llamadas al módulo se ejecutan en el hilo principal. Si se lanza una excepción durante la configuración, se registra el error y se marca la VM con `IsCrashed`.

### Caché de módulos

`LoadCachedWasmModule` calcula el hash FNV-1a de los bytes del módulo y busca un módulo serializado en la ruta de caché del contenido. Si lo encuentra, lo carga con `Module.DeserializeFile`. Si el cliente se ejecuta con Wine o Proton, lo carga desde un arreglo de bytes con `Module.Deserialize`. Si el módulo no está en caché, lo compila con `Module.FromBytes` y guarda el resultado de `module.Serialize()` en la caché. Si falla la lectura de la caché, vuelve a compilarlo.

### Implementaciones vacías

`FillNonLinkedWithEmptyStubs` recorre las importaciones de funciones del módulo. Para cada importación que el enlazador deja sin definir, añade una implementación vacía que pone a cero las ranuras de resultados. Así, un módulo de un objeto generable puede cargarse aunque importe una función exclusiva de mundos, y un módulo compilado con un CCK más reciente puede ejecutarse en un cliente anterior.

## Instanciación de cada comportamiento

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` es el índice de la clase del comportamiento en la compilación. `WasmBuildProcessor` ordena las clases por el hash FNV-1a de su nombre y las numera desde 0. El módulo usa ese ID para crear la subclase correspondiente. Si se produce un fallo de WASM en cualquiera de las dos llamadas, se registra "WasmVM threw a trap exception", se activa `IsCrashed` y se desactiva el componente `WasmVM`.

Los comportamientos que añades durante la ejecución con `WasmUtils.AddWasmBehaviour` se inicializan mediante `WasmRuntimeBehaviour.LateInitialize`.

## Tabla de funciones exportadas para eventos

`WasmVM.InitializeEvents` busca una sola vez las siguientes funciones exportadas por el módulo y guarda las referencias para reutilizarlas.

### Ciclo de vida en Unity

Los eventos de cada comportamiento (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, eventos de renderizado y del ratón, etc.) pasan por una única función exportada, `scripting_call_event(handle, scriptEventId)`. El valor de `scriptEventId` procede de `WasmScripting.Enums.ScriptEvent`.

Para los eventos de actualización, una sola llamada llega a todos los comportamientos activos.

| Función exportada por el módulo | Quién la llama |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` apunta a un arreglo `long[count]` de referencias a los comportamientos. El anfitrión reserva ese arreglo en la memoria del módulo para cada llamada.

### Física

| Función exportada por el módulo | Evento |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` procede de `TypeMap` y permite al módulo crear una envoltura del tipo concreto de colisionador.

### Eventos de script

Los UnityEvents reconectados y `TriggerScriptEvent` usan estas funciones.

| Función exportada por el módulo | Argumento |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Sin argumento |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Cadena |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool como i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objeto encapsulado |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Suscripciones a eventos del anfitrión |

### Eventos del juego

| Función exportada por el módulo | Qué recibe |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` y eventos de activación y colisión de jugadores |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Eventos de activación de objetos generables |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Eventos de colisión de objetos generables |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, solo cuando cambia el propietario de la instancia. La versión actual del juego no devuelve ningún jugador real al llamar a `Networking.GetInstanceOwner()`. Evita usar esa llamada para asignar autoridad (consulta [Red](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Mensaje de red entrante |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Solo para las VM de mundos |
| `CVR_Input_GetInputPointer() -> i32` | Dirección donde el anfitrión escribe `CVRInputStruct`. Se lee una sola vez al inicializar. |

La VM solo se suscribe a un evento del juego si algún comportamiento del módulo lo define (`WasmVMAnchor.definedGameEvents`). Consulta [Eventos](events.md) para ver la lista completa de eventos que puedes usar en tus scripts.

## Secuencia de cada llamada

El despacho de cada evento sigue estos cuatro pasos.

1. Salir antes de hacer la llamada si `IsCrashed` está activo. Para los eventos de actualización y del juego, salir también si no hay comportamientos activos.
2. Llamar a `StartEpochTimer()`, que asigna `VMData.Current`, repone la reserva de tiempo de cómputo y activa el límite (consulta [Límites](limits.md#compute-budget)).
3. Convertir y transferir los argumentos a la memoria del módulo e invocar la función exportada.
4. Llamar a `StopEpochTimer()`, que resta de la reserva el tiempo consumido y deja el hilo del temporizador en espera.

En esta versión del juego, solo la configuración, la creación y la deserialización capturan `TrapException`. Si se produce un fallo de WASM durante un evento normal, el error aparece en el registro de Unity y la VM sigue sin marcarse como fallida.

## Gestión de excepciones

Cada enlace de la API ejecuta su código dentro de `try`/`catch` y pasa las excepciones a `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` registra la excepción como error, busca el ID numérico del tipo de excepción recorriendo sus tipos base, escribe el mensaje en UTF-8 en la memoria del módulo mediante `scripting_alloc` y llama a `scripting_raise_exception(id, msgPtr, msgLen)`. En esta versión, `BindingManager.Initialize` solo registra `System.Exception`, con ID 1. Por eso tu script siempre recibe una excepción genérica con el mensaje del anfitrión. Si la capturas, usa el mensaje para distinguir la causa.

## Liberación de recursos

`WasmRuntimeBehaviour` reenvía `OnDestroy` al módulo si el comportamiento lo define. Luego `WasmVM.OnDestroy` activa `Disposed`, cancela las suscripciones al controlador de fotogramas, a eventos del juego, a entradas y a permisos del mundo, desconecta los manejadores de eventos del anfitrión, limpia `VMData.Current`, libera el Store y el Module y llama a `WasmNetworkManager.UnregisterVM`. Al salir del juego, `WasmManager.OnDestroy` libera los dos enlazadores, el Engine y el Config, y detiene el hilo del temporizador.

Al descargar un mundo, `WasmGlobalStateGuards.RestoreAll()` también restaura el estado global que modificaron sus scripts (consulta [Límites](limits.md#guards)).

## Código de referencia

| Tipo | Qué contiene |
| --- | --- |
| `WasmVM` | Configuración, caché de módulos, eventos, reserva de tiempo de cómputo y liberación de recursos |
| `WasmRuntimeBehaviour` | Funciones de devolución de llamada de Unity para cada comportamiento |
| `VMData` | Datos de cada VM que leen los enlaces de la API |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Conexión con la carga de contenido y elección del enlazador |

## Temas relacionados

[Eventos](events.md) enumera los eventos que puedes usar, [Arquitectura](architecture.md) explica cómo se conectan las partes del sistema y [Permisos](permissions.md) describe qué excepciones puede lanzar un enlace de la API.
