---
title: Reconexión de eventos de Unity
description: Reconexión de las escuchas persistentes de Unity durante la compilación con el CCK para que los botones, interruptores y deslizadores puedan invocar métodos de los comportamientos de WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Al vincular un botón a un script en el Inspector, Unity registra la conexión como una llamada persistente en el `UnityEvent`, el mecanismo que usan `Button.onClick`, `Slider.onValueChanged` y los activadores del CCK, entre otros. Los datos serializados de la llamada indican el `Object` de destino y el nombre del método. Como el CCK sustituye cada `WasmBehaviour` durante la compilación, también reescribe todas las llamadas persistentes que apuntaban a ese comportamiento. El nuevo `WasmRuntimeBehaviour` pasa a ser el destino, y una de las funciones puente predefinidas sustituye al método original para invocarlo por su nombre en el módulo WASM.

## Tabla de reconexión [#the-rewrite-map]

La tabla `WasmBuildProcessor.RewireMap` indica al procesador de compilación qué métodos usar al reconectar cada llamada.

| Tipo del argumento original (`m_Mode`) | Método de escritura | Método de activación | Campo que guarda el argumento serializado |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Unity toma los valores de `m_Mode` de la enumeración `PersistentListenerMode`.

| Valor | Nombre | Acción |
| --- | --- | --- |
| 0 | EventDefined | El tipo genérico del argumento del evento determina qué par de métodos de escritura y activación sustituye a la llamada. Si el evento no recibe argumentos, solo se llama a `TriggerScriptEvent`. |
| 1 | Void | La llamada no lleva argumento del evento y se sustituye por una sola llamada a `TriggerScriptEvent("MethodName")`. |
| 2 | Object | `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Secuencia de dos llamadas [#the-two-call-pattern]

Si el modo admite un argumento del evento o un argumento fijo, el procesador de compilación desdobla la llamada serializada en dos llamadas consecutivas.

1. El método de escritura `set__InternalEventXxxArg(value)` guarda el valor en el comportamiento del entorno de ejecución, tanto si es fijo como si lo proporciona el evento.
2. El método de activación `TriggerScriptEventXxx("MethodName")` envía la llamada al módulo WASM, que recupera el argumento guardado e invoca con él el método del script.

La llamada al método de escritura usa el modo que corresponde al tipo del argumento original (del 2 al 6). La llamada al método de activación usa siempre el modo `5` (String), ya que recibe como argumento serializado el nombre del método en forma de cadena.

## Argumentos fijos y argumentos del evento [#hardcoded-vs-event-defined-arguments]

Cuando se introduce un valor fijo en el Inspector, como `42` para un evento que recibe un entero, el valor queda guardado en la llamada persistente serializada. En ese caso, `isHardcoded = true` y el método de escritura recibe el valor introducido.

Si el argumento procede del evento, el valor se obtiene al invocarlo durante la ejecución, como sucede con el valor actual del deslizador que pasa `Slider.onValueChanged(float)`. En ese caso, `isHardcoded = false`. El campo que contiene el argumento del método de escritura se inicializa a cero al compilar y recibe su valor al invocarse el evento.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

El campo recibe el valor `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` en todas las llamadas reconectadas. Este nombre completo del tipo que aloja el comportamiento permite a Unity resolver el método por reflexión durante la ejecución, aunque ya no exista el MonoScript original.

## Requisito del atributo `[ExternallyVisible]` [#externallyvisible-is-required]

Con el atributo `WasmScripting.ExternallyVisibleAttribute`, un método queda disponible para llamadas desde fuera del módulo WASM. Desde Preview.11-WASM, el anfitrión solo puede invocar por su nombre los métodos marcados con `WasmScripting.ExternallyVisibleAttribute` y lo hace mediante `TriggerScriptEvent(methodName)`.

Cualquier método asociado a una escucha persistente de UnityEvent debe ser `public` y llevar `[ExternallyVisible]`, ya se trate de Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, un evento de animación o una llamada de CVRInteractable, entre otros casos.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Métodos que requieren el atributo [#what-needs-the-attribute]

El atributo se requiere en todos los métodos que sean el destino de una escucha persistente de UnityEvent, incluso si la escucha no recibe argumentos (`UnityEngine.UI.Button.onClick`). También se requiere cuando el anfitrión invoca un método por su nombre, como ocurre con las llamadas de `CVRInteractable`, los eventos de `CVRPointer` que se canalizan mediante `TriggerScriptEvent` y los callbacks de los eventos de animación.

### Métodos que no requieren el atributo [#what-doesnt]

Los métodos del ciclo de vida de Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` y las familias `OnTrigger*` y `OnCollision*`) no necesitan el atributo, ya que `WasmBuildProcessor.ScanForUnityEvents` los localiza por los nombres de una enumeración. Con los eventos del juego (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`), `ScanForGameEvents` hace la misma búsqueda. Aunque `OnInstanceOwnerChange` se detecta igual que los demás, `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego, por lo que el propietario de la instancia no sirve para determinar quién tiene autoridad. El patrón que sí funciona figura en [Comunicación en red](networking.md#authority-patterns).

Las suscripciones mediante delegados, como `Networking.OnReceiveMessage += HandleMessage`, tampoco requieren el atributo, porque el anfitrión invoca el método a través del puntero del delegado sin buscarlo por nombre en el despachador. Lo mismo ocurre con las llamadas directas entre comportamientos de una misma VM (`other.RunMethod()`), que se resuelven en C# dentro del módulo, sin pasar por el anfitrión.

### ¿Por qué no se ejecuta el método asociado al evento? [#failure-mode]

Si al método de destino de un UnityEvent le falta el atributo, el editor no muestra ningún error y la compilación tampoco. El CCK sustituye la escucha por `TriggerScriptEvent("YourMethod")`, pero el despachador que generan sus herramientas de compilación en el módulo no contiene una entrada para ese nombre, de modo que la llamada no tiene efecto ni genera un error durante la ejecución. Así, el botón figura como conectado en el Inspector, aunque al pulsarlo nunca se ejecuta el código asociado.

## Firmas admitidas [#supported-signatures]

La reconexión admite métodos con un solo argumento o sin argumentos.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

El límite viene del sistema de llamadas persistentes de Unity, que no puede apuntar a métodos con más de un argumento. Para invocar uno de esos métodos, se usa un manejador que recibe todos los datos agrupados en un solo argumento.

## Integración en el proceso de compilación [#integration-in-the-build-flow]

La reconexión se realiza en el tercero y último paso de `WasmBuildProcessor.BuildScripts`.

1. El procesador sustituye `WasmBehaviour` por `WasmRuntimeBehaviour` y guarda la correspondencia entre los ID de instancia del comportamiento original y el nuevo.
2. `RemapWasmBehaviourReferences(...)` redirige al nuevo comportamiento del entorno de ejecución todas las referencias a objetos que se habían serializado con el comportamiento anterior como destino.
3. `RewireUnityEvents(...)` busca recursivamente en cada Component las entradas `SerializedProperty` de tipo `PersistentCall` y reescribe según la tabla anterior las llamadas que apuntan al ID de una instancia sustituida.

## Registro de depuración [#debug-logging]

Por cada reconexión, el procesador de compilación deja en el registro entradas como las del ejemplo.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Para saber si se reconectó una llamada persistente, se pueden buscar las entradas correspondientes en la ventana Console de Unity después de compilar con el CCK.

## Límites de la reconexión [#what-to-avoid]

Las escuchas dinámicas que se registran con `UnityEvent.AddListener(lambda)` solo existen en el entorno de ejecución de C#. Como no son llamadas persistentes y el comportamiento del entorno de ejecución de WASM no ofrece un mecanismo equivalente, se pueden configurar llamadas persistentes en el Inspector o implementar el despacho de eventos dentro del módulo. Tampoco es posible reconectar llamadas desde la interfaz a métodos con varios argumentos ni llamadas con un tipo de argumento no serializable, como una estructura definida por el usuario, porque la tabla cubre únicamente los cinco tipos primitivos que Unity puede serializar y el tipo `Object`.

## Código fuente [#source]

| Tipo | Función |
| --- | --- |
| `WasmBuildProcessor` | Implementa `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` y `RewireEventDefinedTarget`. El diccionario `RewireMap` asocia cada modo con el par correspondiente de métodos de escritura y activación. |
| `WasmRuntimeBehaviour` | Contiene los métodos de escritura `_InternalEventXxxArg` y las funciones puente `TriggerScriptEvent` y `TriggerScriptEvent{String,Int,Float,Bool,Object}` que reciben las llamadas reconectadas. |
| `WasmScripting.ExternallyVisibleAttribute` | Atributo que identifica los métodos que puede invocar el despachador del módulo. |

## Páginas relacionadas [#related]

La página de [Eventos](events.md) recoge los eventos de Unity y del juego que el procesador de compilación detecta por separado. Las exportaciones `scripting_call_trigger_script_event*` que reciben las llamadas reconectadas se describen en [Ciclo de vida del script](runtime-lifecycle.md), y las firmas de método recomendadas para un comportamiento, en [Creación de un script de WASM](authoring.md).
