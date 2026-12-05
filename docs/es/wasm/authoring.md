---
title: Creación de un script de WASM
description: "Cómo escribir un script de WASM para CVR desde cero: crea el archivo C#, hereda de WasmBehaviour, conecta los eventos y registra el script en el descriptor del proyecto."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Un script de WASM es una clase de C# que hereda de `WasmBehaviour`. Créala en un proyecto de Unity que tenga el paquete CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`), pon un `CCKWasmProjectDescriptor` en la raíz del avatar, objeto generable o mundo, y añade el componente a cualquier objeto hijo o agrega el script a la lista `includedScripts` del descriptor. Si el nombre de un método coincide con un valor de las enumeraciones `UnityEvents` o `GameEvents`, el sistema lo detecta automáticamente y lo llama durante la ejecución.

## Requisitos

Necesitas la versión de Unity que corresponda al CCK de CVR y el paquete `CVR.CCK.Wasm` importado en el proyecto. Para la primera compilación también necesitas conexión a Internet. El proceso descarga la versión preliminar del SDK de .NET 10, el SDK de WASI 25 y el módulo WASM 0.0.86 del CCK en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta de datos locales de la aplicación (`%LOCALAPPDATA%` en Windows).

## Crea un comportamiento

En Unity, usa Assets > Create > CVR Wasm Behavior (C#). El archivo nuevo parte de esta plantilla.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

La clase debe heredar de `WasmBehaviour`, ya sea directamente o a través de otra clase. Si quieres crear instancias en GameObjects, usa una clase concreta. `WasmBuildProcessor` omite los tipos abstractos de la lista del descriptor.

Conserva la palabra clave `partial`. Tanto la subclase de `WasmBehaviour` como cualquier clase personalizada que marques con `[WasmSerialized]` deben ser parciales. El proceso de compilación genera la otra parte de la clase para conectarla con el serializador. Una clase `WasmBehaviour` sin `partial` se compila igual, pero el estado no se serializa correctamente y el error puede pasar desapercibido.

Puedes declarar un espacio de nombres con alcance de archivo y tener un solo tipo de nivel superior por archivo. El proceso de compilación del CCK compila solo los archivos cuyas rutas ha recopilado, aunque formen parte de un `asmdef` de Unity con otros archivos.

## Conecta los eventos

El procesador de compilación reconoce los eventos por el nombre del método. Usa el nombre de un valor de cualquiera de las dos enumeraciones para un método público o privado. El sistema llamará al método automáticamente.

### Eventos de Unity (selección)

Estos son los más habituales. Consulta la lista completa en [Eventos](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Eventos del juego

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` solo se dispara cuando cambia el propietario y `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego. Ninguno de los dos le permite al script saber quién es el propietario. Para darle a un jugador autoridad sobre el estado compartido, usa el patrón del ID de red más bajo descrito en [Red](networking.md#authority-patterns).

### Eventos de Unity no permitidos

`WasmBehaviour` tiene implementaciones vacías para `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` y `OnApplicationPause(bool)`. Estos eventos nunca se ejecutan, aunque los definas. Las implementaciones vacías están en el bloque `#if !CVR_SCRIPTING_ENVIRONMENT` de `WasmScripting.WasmBehaviour`.

## Serializa el estado

Los campos públicos se serializan de forma predeterminada. Usa los atributos de `WasmScripting` para cambiar ese comportamiento en cada campo.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Si no indicas un atributo, se serializan de forma predeterminada los tipos primitivos de C# (`int`, `bool`, `string`, `float`, ...), las referencias a `UnityEngine.Object`, los arreglos, `IList<T>` e `IDictionary<K,V>` (según `WasmScripting.allow`). Consulta todas las reglas en [Serialización](serialization.md).

## Vincula el script a la raíz del contenido

El GameObject raíz del avatar, objeto generable o mundo debe tener un `CCKWasmProjectDescriptor`. Añádelo desde el Inspector con `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Estos son los campos de `WasmScripting.CCKWasmProjectDescriptor`.

| Campo | Función |
| --- | --- |
| `enableDebugging` | Compila con la configuración `Debug` (más lenta y con símbolos). También se ajusta automáticamente en Play Mode. |
| `enableReflection` | Omite `<IlcDisableReflection>true</IlcDisableReflection>` del csproj generado. Habilita la reflexión durante la ejecución a costa de un `.wasm` mucho más grande. |
| `includedScripts[]` | Scripts de C# que se compilan en el módulo aunque ningún componente de la jerarquía los use. Cada entrada tiene `isActive` y una referencia a `MonoScript`. |
| `projectDefines[]` | Símbolos personalizados del preprocesador (`isActive` y `define`). Los nombres se ajustan automáticamente para que sean identificadores válidos. |
| `externalProjectPath` | Ruta a tu propio `.csproj`. Si la indicas, el proceso ejecuta `dotnet publish` directamente sobre ese proyecto, omite la generación del csproj e incluye su resultado como módulo. |

El proceso puede incorporar un script de dos formas. Lo habitual es añadir tu subclase de `WasmBehaviour` a cualquier GameObject dentro de la raíz, ya que el procesador recorre la jerarquía. También puedes añadir el `MonoScript` a `includedScripts`. Usa esa opción para los tipos auxiliares o las funciones de devolución de llamada que invocas dinámicamente y nunca añades como componentes.

## Símbolos de compilación

Según el tipo de contenido que compiles, el csproj generado define exactamente uno entre `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` y `CVR_SCRIPTING_CONTEXT_WORLD`. También incluye los símbolos personalizados de `projectDefines`.

El símbolo de contexto tiene más importancia desde CCK 4.0.2 Preview.3. Un módulo de mundo se enlaza con el enlazador de mundos, mientras que los módulos de objetos generables y avatares usan el enlazador de objetos generables. Este último carece de enlaces para la creación de objetos, los ajustes globales de renderizado y física, `Input`, las operaciones de cómputo, `World`, `WorldSettings`, `WorldPermissions` y `FileStorage`. Las llamadas a esas API desde un objeto generable o avatar compilan, pero no hacen nada durante la ejecución. Protege el código exclusivo de mundos con `#if CVR_SCRIPTING_CONTEXT_WORLD`. La [sección sobre enlazadores de Permisos](permissions.md#layer-1-the-linker) explica la diferencia.

En el entorno del script también se define `CVR_SCRIPTING_ENVIRONMENT` (`WasmScripting.WasmBehaviour` lo usa al principio del archivo). Con este símbolo puedes separar las herramientas del editor de Unity del código compilado para WASM. Por ejemplo, usa `#if !CVR_SCRIPTING_ENVIRONMENT` para excluir los tipos que solo están disponibles en el editor.

## Llama a los métodos

Dentro del script puedes usar las llamadas a métodos habituales de C#. El procesador de compilación se encarga de las llamadas a tu comportamiento que llegan del sistema `UnityEvent` de Unity (por ejemplo, `Button.onClick`). Reescribe las llamadas persistentes para que pasen por `TriggerScriptEvent(...)`. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md) para ver cómo lo hace.

## Limitaciones actuales

Todas las subclases de `WasmBehaviour` y todas las clases personalizadas marcadas con `[WasmSerialized]` deben ser `partial`. El generador de serialización lo requiere.

El CCK no incluye en el módulo WASM los scripts de prefabs que estén fuera de la escena principal. Coloca en esa escena los objetos que necesites, déjalos inactivos hasta que los necesites e instáncialos desde allí. Al recorrer prefabs fuera de una escena también se producen errores de permisos, porque el sistema que determina el alcance asigna `CVRScriptScopeContext.None` a su contenido y todas las comprobaciones de acceso lo rechazan.

En el cliente actual, los scripts de avatar no superan las comprobaciones de acceso. La raíz de un avatar recibe el contexto de propietario `None`, por lo que cualquier enlace que llame a `CheckAccess` lanza una excepción para los avatares. Consulta la [sección sobre el contexto del script en Permisos](permissions.md#layer-2-the-script-context).

Los campos de tipo `ScriptableObject` no son compatibles. Guarda los datos compartidos en campos serializados de un componente `WasmBehaviour`.

`[DefaultExecutionOrder]` no cambia cuándo se ejecutan tus scripts respecto a los sistemas integrados de Unity o CVR. Evita depender también del orden de ejecución de los comportamientos dentro de una misma máquina virtual. Si necesitas ejecutar algo después de todo lo demás, usa `PostUpdate`, `PostLateUpdate` o `PostFixedUpdate` (consulta [Orden de ejecución en Eventos](events.md#execution-order)).

Un `Animator` no puede animar campos de un `WasmBehaviour`. Para controlar ese estado, llama a métodos desde el script.

`StartCoroutine` y los patrones asíncronos se ejecutan en el único hilo de WASM y no devuelven el control a Unity entre operaciones de espera. Haz el trabajo periódico en `Update` o `FixedUpdate`.

## Antes de compilar

Comprueba que la raíz tenga un `CCKWasmProjectDescriptor` y que cada tipo referenciado mediante un `MonoScript` herede de `WasmBehaviour` y sea `partial`. Evita las API que no están disponibles, como `Application`, `System.IO` y `System.Net`, y las API exclusivas de mundos si el script es para un objeto generable o un avatar (consulta la lista en [API no expuesta](api/not-exposed.md)). Evita también depender de los eventos de Unity no permitidos que se indicaron arriba.

Guarda el estado que deba conservarse al iniciar la ejecución en campos que sigan las reglas de serialización predeterminadas o tengan `[WasmSerialized]`. Todo GameObject que instancies durante la ejecución debe estar ya en la escena principal. Puede estar desactivado. El `WasmBehaviour` debe carecer de campos de tipo `ScriptableObject`.

## Fuente

| Fuente | Contenido |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Clase base `MonoBehaviour` de la que heredan los scripts de WASM. También contiene las implementaciones vacías de `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` y `OnConnectedToServer`. |
| Espacio de nombres `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Campos del descriptor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Plantilla que usa `Assets > Create > CVR Wasm Behavior (C#)`. |

## Temas relacionados

[Eventos](events.md) contiene el catálogo completo de eventos con sus firmas. [Permisos](permissions.md) explica por qué una llamada puede lanzar `WasmAccessDeniedException` y [Proceso de compilación](build-pipeline.md) describe qué pasa cuando pulsas el botón de compilación del CCK.
