---
title: Reconexión de eventos de Unity
description: Cómo el CCK reconecta las escuchas persistentes de Unity al compilar para que los botones, interruptores y deslizadores de la interfaz puedan llamar a métodos de comportamientos de WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Cuando conectas un botón a un script en el Inspector, el `UnityEvent` de Unity que usan `Button.onClick`, `Slider.onValueChanged`, los activadores del CCK y otros eventos guarda la conexión como una llamada persistente. Los datos serializados de esa llamada indican a qué `Object` y a qué método se dirige. Como el CCK sustituye cada `WasmBehaviour` al compilar, también reescribe todas las llamadas persistentes que apuntan a él. El destino pasa a ser el nuevo `WasmRuntimeBehaviour` y el método se sustituye por una de varias funciones puente fijas que despachan la llamada al módulo WASM por nombre.

## Tabla de reconexión

El procesador usa `WasmBuildProcessor.RewireMap` para reconectar las llamadas.

| Tipo del argumento original (`m_Mode`) | Método de escritura | Método de activación | Campo del argumento serializado |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Los valores de `m_Mode` corresponden a `PersistentListenerMode` de Unity.

| Valor | Nombre | Acción |
| --- | --- | --- |
| 0 | EventDefined | Usa el tipo de argumento genérico del evento. La llamada se sustituye por el par de métodos de escritura y activación que corresponde a ese tipo. Si no hay argumento, solo se llama a `TriggerScriptEvent`. |
| 1 | Void | Sin argumento. Se sustituye por una sola llamada a `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Se sustituye por `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Patrón de dos llamadas

En los modos que llevan un argumento, el procesador de compilación sustituye la llamada serializada por dos llamadas consecutivas.

1. El método de escritura, `set__InternalEventXxxArg(value)`, guarda el argumento fijo o el que proporciona el evento en el comportamiento del entorno de ejecución.
2. El método de activación, `TriggerScriptEventXxx("MethodName")`, despacha la llamada al módulo, que recupera el argumento guardado e invoca el método del script.

El modo de la llamada de escritura indica el tipo del argumento original (del 2 al 6). La llamada de activación siempre usa el modo `5` (String), porque su argumento serializado es la cadena con el nombre del método.

## Argumentos fijos y argumentos del evento

Un argumento fijo queda guardado en la llamada persistente serializada. Por ejemplo, puedes escribir `42` en el Inspector para un evento que recibe un int. En ese caso, `isHardcoded = true` y el método de escritura recibe el valor guardado.

Un argumento del evento se obtiene al invocarlo durante la ejecución. Por ejemplo, `Slider.onValueChanged(float)` pasa el valor actual del deslizador. Aquí `isHardcoded = false`, el campo del argumento del método de escritura se pone a cero durante la compilación y el entorno de ejecución lo rellena cuando ocurre el evento.

## `m_TargetAssemblyTypeName`

En cada llamada reconectada, este campo se establece en `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, el nombre completo del tipo que aloja el comportamiento durante la ejecución. Unity lo usa para resolver el método por reflexión durante la ejecución, aunque el MonoScript original ya no exista.

## El atributo `[ExternallyVisible]` es obligatorio

El atributo `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) marca un método para que se pueda invocar desde fuera del módulo WASM. El anfitrión lo llama a través de `TriggerScriptEvent(methodName)`. Desde Preview.11-WASM, esta es la única forma en que el anfitrión puede llamar a un método por su nombre.

Todo método que conectes a una escucha persistente de UnityEvent debe ser `public` y llevar `[ExternallyVisible]`. Esto incluye Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, los eventos de animación y CVRInteractable, entre otros.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Métodos que requieren el atributo

Pon el atributo en cualquier método al que apunte una escucha persistente de UnityEvent, incluso si la escucha no recibe argumentos (`UnityEngine.UI.Button.onClick`). También lo necesita cualquier método que el anfitrión invoque por nombre, como las llamadas a métodos de `CVRInteractable`, los eventos de `CVRPointer` que pasan por `TriggerScriptEvent` y las devoluciones de llamada de los eventos de animación.

### Métodos que pueden prescindir del atributo

Los métodos del ciclo de vida de Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` y las familias `OnTrigger*` y `OnCollision*`) prescinden del atributo porque `WasmBuildProcessor.ScanForUnityEvents` los detecta a partir de los nombres de una enumeración. Los eventos del juego (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) se detectan del mismo modo con `ScanForGameEvents`. `OnInstanceOwnerChange` se detecta como los demás, pero `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego. Si necesitas decidir qué jugador tiene autoridad, sigue el patrón de [Red](networking.md#authority-patterns).

Las suscripciones con delegados, por ejemplo `Networking.OnReceiveMessage += HandleMessage`, pueden prescindir del atributo. El anfitrión realiza la llamada a través del puntero del delegado y así evita la búsqueda por nombre en el despachador. Las llamadas directas entre comportamientos de la misma VM (`other.RunMethod()`) son llamadas de C# que se quedan dentro del módulo y tampoco necesitan el atributo.

### Qué ocurre si falta el atributo

Si omites el atributo en un método al que apunta un UnityEvent, el editor y la compilación siguen sin mostrar errores. La reconexión sustituye la escucha por `TriggerScriptEvent("YourMethod")`, pero el despachador que generan las herramientas de compilación del CCK en el módulo no tiene una entrada para ese nombre. Durante la ejecución, la llamada no hace nada y no se registra ningún error. El botón parece conectado en el Inspector, pero nunca ejecuta tu código.

## Firmas admitidas

Puedes reconectar métodos que tengan como máximo un argumento.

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

El sistema de llamadas persistentes de Unity solo admite métodos con un argumento como máximo. Si necesitas llamar a un método con varios argumentos, hazlo desde un manejador que reciba los datos agrupados en un solo argumento.

## Integración en el proceso de compilación

En `WasmBuildProcessor.BuildScripts`, la reconexión es el último de tres pasos.

1. Sustituye `WasmBehaviour` por `WasmRuntimeBehaviour` y guarda la correspondencia entre los ID de instancia.
2. `RemapWasmBehaviourReferences(...)` reasigna al nuevo comportamiento del entorno de ejecución las referencias serializadas a objetos que apuntaban al anterior.
3. `RewireUnityEvents(...)` recorre de forma recursiva cada Component en busca de entradas `SerializedProperty` de tipo `PersistentCall`. Si una llamada apunta a un ID de instancia sustituido, la reescribe según la tabla anterior.

## Registro de depuración

El procesador de compilación registra cada llamada reconectada con líneas como estas.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Si sospechas que una llamada persistente quedó sin reconectar, busca sus líneas en la consola de Unity después de compilar con el CCK.

## Qué debes evitar

Las escuchas dinámicas de `UnityEvent.AddListener(lambda)` solo existen en el entorno de ejecución de C# y el comportamiento de WASM carece de un equivalente. Configura llamadas persistentes en el Inspector o implementa el despacho de eventos dentro del módulo. La reconexión no admite métodos de la interfaz con varios argumentos ni tipos de argumento que no se puedan serializar, como una estructura que hayas definido. La tabla solo cubre los cinco tipos primitivos que Unity puede serializar para estas llamadas, además de `Object`.

## Código fuente

| Tipo | Función |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` y el diccionario `RewireMap`, que asigna a cada modo su par de métodos de escritura y activación. |
| `WasmRuntimeBehaviour` | Los métodos de escritura `_InternalEventXxxArg` y las funciones puente `TriggerScriptEvent` y `TriggerScriptEvent{String,Int,Float,Bool,Object}` a los que apuntan las llamadas reconectadas. |
| `WasmScripting.ExternallyVisibleAttribute` | El atributo que busca el despachador del módulo. |

## Páginas relacionadas

[Eventos](events.md) enumera los eventos de Unity y del juego que el procesador de compilación detecta mediante un mecanismo aparte. [Ciclo de vida durante la ejecución](runtime-lifecycle.md) describe las exportaciones `scripting_call_trigger_script_event*` que reciben estas llamadas. [Creación de un script de WASM](authoring.md) incluye las firmas de métodos recomendadas para tu comportamiento.
