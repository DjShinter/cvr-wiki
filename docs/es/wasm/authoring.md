---
title: Creación de scripts de WASM
description: "Creación de un script de WASM para CVR desde cero, con los pasos para crear el archivo C#, heredar de WasmBehaviour, conectar los eventos y registrar el script en el descriptor del proyecto."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Un script de WASM es una clase de C# que hereda de `WasmBehaviour` y se crea en un proyecto de Unity con el paquete CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`). Una vez añadido el `CCKWasmProjectDescriptor` a la raíz del avatar, del prop o del mundo, basta con colocar el componente en cualquiera de sus objetos hijos o incluir el script en la lista `includedScripts` del descriptor. Si el nombre de un método coincide con un valor de las enumeraciones `UnityEvents` o `GameEvents`, el sistema lo detecta y lo invoca automáticamente durante la ejecución.

## Requisitos [#prerequisites]

El proyecto debe usar la versión de Unity compatible con el CCK de CVR y tener importado el paquete `CVR.CCK.Wasm`. La primera compilación también requiere conexión a Internet, ya que el proceso descarga la versión preliminar del SDK de .NET 10, el SDK de WASI 25 y el módulo WASM 0.0.86 del CCK en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones (`%LOCALAPPDATA%` en Windows).

## Creación del comportamiento [#create-a-behaviour]

En Unity, la opción Assets > Create > CVR Wasm Behavior (C#) genera un archivo a partir de esta plantilla.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

La clase debe heredar de `WasmBehaviour`, directamente o a través de otra clase. Para crear instancias en un GameObject, la clase tiene que ser concreta, ya que `WasmBuildProcessor` omite los tipos abstractos de la lista del descriptor.

La palabra clave `partial` es obligatoria tanto en la subclase de `WasmBehaviour` como en cualquier clase personalizada marcada con `[WasmSerialized]`, porque durante la compilación se genera el resto de la clase para integrarla con el serializador. Aunque una clase `WasmBehaviour` sin `partial` se compila, no se serializa correctamente, por lo que el error puede pasar inadvertido.

Se admite tanto un espacio de nombres con ámbito de archivo como un único tipo de nivel superior por archivo. El CCK solo compila los archivos cuyas rutas ha recopilado, aunque el `asmdef` de Unity incluya más archivos.

## Conexión de eventos [#hook-events]

El procesador de compilación identifica los manejadores de eventos por el nombre del método. Si un método público o privado lleva el nombre de un valor de cualquiera de las dos enumeraciones, se invoca automáticamente cuando corresponde.

### Eventos habituales de Unity [#unity-events-subset]

La selección recoge los eventos de uso más frecuente. El catálogo completo está en [Eventos](./events.md).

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

### Eventos del juego [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Como `OnInstanceOwnerChange` solo se emite cuando cambia el propietario y `Networking.GetInstanceOwner()` no devuelve ningún jugador real en la versión actual del juego, el script no puede usar ninguno de los dos para identificar al propietario. Para asignar a un jugador la autoridad sobre el estado compartido, se puede aplicar el patrón del ID de red más bajo que se describe en [Red](networking.md#authority-patterns).

### Eventos de Unity no permitidos [#disallowed-unity-events]

`WasmBehaviour` proporciona implementaciones vacías para `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` y `OnApplicationPause(bool)`, de modo que estos eventos no se ejecutan aunque estén definidos en el script. Las implementaciones vacías están en el bloque `#if !CVR_SCRIPTING_ENVIRONMENT` de `WasmScripting.WasmBehaviour`.

## Serialización del estado [#serialize-state]

Los campos públicos se serializan de forma predeterminada, aunque los atributos de `WasmScripting` permiten modificar ese comportamiento campo por campo.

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

Si el campo no lleva ningún atributo, se serializan de forma predeterminada los tipos primitivos de C# (`int`, `bool`, `string`, `float`, ...), las referencias a `UnityEngine.Object`, los arreglos, `IList<T>` e `IDictionary<K,V>`, según lo que establece `WasmScripting.allow`. Las reglas completas se detallan en [Serialización](serialization.md).

## Vinculación del script a la raíz de contenido [#attach-to-a-content-root]

El GameObject raíz del avatar, del prop o del mundo debe llevar un `CCKWasmProjectDescriptor`, que se añade desde el Inspector con `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. La tabla describe los campos de `WasmScripting.CCKWasmProjectDescriptor`.

| Campo | Finalidad |
| --- | --- |
| `enableDebugging` | Selecciona la configuración `Debug`, más lenta y con símbolos. El ajuste también cambia automáticamente en Play Mode. |
| `enableReflection` | Al omitir `<IlcDisableReflection>true</IlcDisableReflection>` del csproj generado, habilita la reflexión durante la ejecución y aumenta considerablemente el tamaño del `.wasm`. |
| `includedScripts[]` | Scripts de C# que se incorporan al módulo aunque no estén asociados a ningún componente de la jerarquía. Cada entrada contiene `isActive` y una referencia a `MonoScript`. |
| `projectDefines[]` | Símbolos personalizados del preprocesador (`isActive` y `define`). El procesador normaliza los nombres automáticamente para que sean identificadores válidos. |
| `externalProjectPath` | Ruta al archivo `.csproj` externo. Si se indica, el procesador ejecuta `dotnet publish` directamente sobre ese proyecto, prescinde de la generación del csproj e incorpora el resultado como módulo. |

El procesador de compilación recorre la jerarquía, por lo que normalmente basta con añadir la subclase de `WasmBehaviour` como componente a cualquier GameObject bajo la raíz. La otra opción es incluir el `MonoScript` en `includedScripts`, por ejemplo, si se trata de un tipo auxiliar o de un callback que se invoca dinámicamente sin añadirlo como componente.

## Símbolos del preprocesador [#compile-defines]

Según el tipo de contenido que se compile, el csproj generado siempre define uno solo de los símbolos `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` o `CVR_SCRIPTING_CONTEXT_WORLD`, además de los símbolos personalizados de `projectDefines`.

El símbolo de contexto cobra especial importancia a partir de CCK 4.0.2 Preview.3. Los módulos de mundo usan el enlazador de mundos y los de props y avatares usan el enlazador de props, que no ofrece acceso a la creación de objetos, los ajustes globales de renderizado y física, `Input`, las operaciones de cómputo, `World`, `WorldSettings`, `WorldPermissions` ni `FileStorage`. Como las llamadas a esas API se compilan en props y avatares, pero no tienen efecto durante la ejecución, el código exclusivo de mundos se debe delimitar con `#if CVR_SCRIPTING_CONTEXT_WORLD`. La [sección sobre los enlazadores de WASM en Permisos](permissions.md#layer-1-the-linker) detalla la diferencia.

El entorno de scripts también define `CVR_SCRIPTING_ENVIRONMENT`, que `WasmScripting.WasmBehaviour` usa al principio del archivo. Este símbolo permite separar las herramientas que se ejecutan en el editor de Unity del código que se compila para WASM. Por ejemplo, los tipos exclusivos del editor se pueden delimitar con `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Llamadas a métodos [#invoke-and-call]

Dentro del script se usan las llamadas a métodos habituales de C#. Cuando la llamada al comportamiento procede del sistema `UnityEvent` de Unity, como en el caso de `Button.onClick`, el procesador de compilación reescribe las llamadas persistentes para que pasen por `TriggerScriptEvent(...)`. El mecanismo se explica en [Reconexión de eventos de Unity](unity-events-rewiring.md).

## Limitaciones actuales [#current-limitations]

Como el generador de serialización necesita completar la definición de cada clase, tanto las subclases de `WasmBehaviour` como las clases personalizadas marcadas con `[WasmSerialized]` deben declararse `partial`.

Por una limitación del CCK, los scripts de los prefabs que estén fuera de la escena principal quedan fuera del módulo WASM. Los objetos que se necesiten se colocan en la escena principal, donde se dejan inactivos hasta que se instancien desde allí. Recorrer un prefab situado fuera de una escena también provoca errores de permisos, ya que el sistema asigna el alcance `CVRScriptScopeContext.None` a su contenido y todas las comprobaciones de acceso lo rechazan.

En el cliente actual, los scripts de avatar fallan en todas las comprobaciones de acceso. Como la raíz del avatar tiene el contexto de propietario `None`, cualquier enlace de la API que invoque `CheckAccess` lanza una excepción. La [sección sobre el contexto del script en Permisos](permissions.md#layer-2-the-script-context) explica cómo se determina ese contexto.

Los campos de tipo `ScriptableObject` no son compatibles, por lo que los datos compartidos se deben guardar en campos serializados de un componente `WasmBehaviour`.

`[DefaultExecutionOrder]` no modifica el orden en que se ejecutan los scripts con respecto a los sistemas integrados de Unity o CVR. Tampoco conviene depender del orden entre comportamientos de una misma VM. Para ejecutar algo después de todo lo demás, se puede usar `PostUpdate`, `PostLateUpdate` o `PostFixedUpdate`, según se describe en [Orden de ejecución de los eventos](events.md#execution-order).

Como un `Animator` no puede animar los campos de un `WasmBehaviour`, ese estado se controla mediante llamadas a métodos desde el script.

Tanto `StartCoroutine` como los patrones asíncronos se ejecutan en el único hilo de WASM y no devuelven el control a Unity entre esperas. Para las tareas periódicas se usa `Update` o `FixedUpdate`.

## Comprobaciones previas a la compilación [#before-you-build]

La raíz debe tener un `CCKWasmProjectDescriptor` y cada tipo referenciado mediante un `MonoScript` debe heredar de `WasmBehaviour` y declararse `partial`. El script debe prescindir de las API que no están disponibles, como `Application`, `System.IO` y `System.Net`, y, si se ejecuta en un prop o un avatar, también de las API exclusivas de mundos (véase [API no expuesta](api/not-exposed.md)). Tampoco debe depender de los eventos de Unity no permitidos que se indican en esta página.

Para que el estado se conserve al iniciar la ejecución, debe quedar en campos que se serialicen de forma predeterminada o que lleven `[WasmSerialized]`. Los GameObject que se vayan a instanciar durante la ejecución deben estar ya en la escena principal, aunque pueden estar desactivados. Además, el `WasmBehaviour` no puede tener campos de tipo `ScriptableObject`.

## Referencias de código [#source]

| Referencia | Contenido |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Clase base de los scripts de WASM, derivada de `MonoBehaviour`. Contiene las implementaciones vacías de `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` y `OnConnectedToServer`. |
| Espacio de nombres `WasmScripting` en Assembly-CSharp.dll | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`) y `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Definición de los campos del descriptor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Plantilla con la que `Assets > Create > CVR Wasm Behavior (C#)` crea el archivo. |

## Temas relacionados [#related]

[Eventos](events.md) reúne el catálogo de eventos con sus firmas. [Permisos](permissions.md) explica por qué una llamada puede lanzar `WasmAccessDeniedException`, y [Proceso de compilación](build-pipeline.md) describe qué sucede al pulsar el botón de compilación del CCK.
