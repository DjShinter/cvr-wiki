---
title: Arquitectura
description: Cómo integra CVR Wasmtime, cómo reparte los enlaces del anfitrión entre el enlazador de mundos y el de objetos generables, y cómo usa un Store por raíz de contenido.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

En cada sesión, CVR crea un `Engine` de Wasmtime compartido y dos instancias de `Linker`. Al instanciar sus módulos, los mundos usan el enlazador de mundos. Los objetos generables y los avatares usan el enlazador de objetos generables, que comparte los mismos enlaces salvo las importaciones exclusivas de mundos. Cada raíz de contenido con un módulo compilado recibe su propio `Store` y su propia `Instance`. Las épocas de Wasmtime permiten interrumpir una llamada cuando agota su presupuesto de cómputo en milisegundos. Consulta esta página si quieres saber por qué una llamada se comporta de forma distinta en un objeto generable y en un mundo, o cómo funcionan las referencias a objetos.

## Capas

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Capa | Contenido |
| --- | --- |
| Tu módulo de WASM (invitado) | Importa funciones de `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` y `wasi_snapshot_preview1`. Exporta `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` y los puntos de entrada `scripting_call_*`. |
| ABI de Wasmtime | Los valores `i32`, `i64`, `f32` y `f64`, además de la memoria lineal del módulo. |
| `WasmVM` (anfitrión, una por raíz de contenido) | El `Store`, el `Module`, la `Instance` y el `VMData` de un mundo, objeto generable o avatar. |
| Enlazadores de mundos y objetos generables | Se rellenan con `BindingManager.BindWorld` y `BindingManager.BindProp`. Los mundos se enlazan con el primero y los objetos generables y avatares, con el segundo. |
| `WasmManager` | La `Config` y el `Engine` compartidos, mediante el envoltorio `CVR.Wasmtime`. |

## Objetos compartidos de WasmManager

`WasmManager` administra los objetos de Wasmtime que comparte todo el proceso.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` crea la `Config` con la interrupción por épocas, los tipos de referencia, los valores de retorno múltiples, las operaciones en bloque sobre memoria, la información de depuración, SIMD y las excepciones de WASM habilitados. La compatibilidad con hilos queda desactivada. Después crea el `Engine` y los dos enlazadores, registra la tabla de excepciones (`BindingManager.Initialize`), configura los enlaces de cada enlazador e inicia un hilo de fondo para `WasmEpochTimer`. En Windows también ajusta la resolución del temporizador del sistema a 1 ms para medir el presupuesto con precisión.

El envoltorio de Wasmtime es el ensamblado `CVR.Wasmtime` de CVR (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Incluye entornos de ejecución nativos para `win-x64` y `android-aarch64` en `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Las versiones anteriores del CCK incluían el paquete `Wasmtime.Dotnet` 34.0.2.

## Enlazadores de mundos y objetos generables

`WasmScripting.BindingManager` rellena los enlazadores. El CCK incluye la misma clase.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` solo registra las mismas implementaciones vacías y llama a `RegisterBindings.RegisterProp` y `BindManualShared`. `BindManualShared` registra `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` y las API de CVR que comparten los dos enlazadores. Esas API son Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop y las funciones auxiliares de WasmUtils.

`WasmScriptingBridge` decide qué enlazador usa la máquina virtual.

| Contenido | Qué lo carga | Enlazador |
| --- | --- | --- |
| Mundo | `SetupWasmInScene` después de que se cargue la escena del mundo | `WasmManager.WorldLinker` |
| Objeto generable | `SetupWasmOnGameObject` (tarea de carga de contenido) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (tarea de carga de contenido) | `WasmManager.PropLinker` |

El modo de prueba del editor del CCK toma la misma decisión a partir de `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Enlaces exclusivos del enlazador de mundos

| Grupo | Miembros |
| --- | --- |
| Clases de enlace completas | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Creación de objetos | `Object.Instantiate*`, `GameObject.AddComponent` y constructores como `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` y `new RenderTexture`, además de `RenderTexture.GetTemporary`, `Sprite.Create` y `AudioClip.Create`. |
| Escritura del estado global | Métodos de escritura de `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, ajustes de sombras de `QualitySettings`, `Random.InitState`, registro de datos y enlaces de `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Renderizado directo | `Camera.Render*`, búferes de comandos de cámara, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` y `GetData`. |
| API de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Consulta las listas por tipo en [Enlaces de la API](api/bindings-surface.mdx) y [API de UnityEngine](api/unity-surface.md).

Un módulo de objeto generable o avatar puede enlazarse aunque importe una función exclusiva de mundos. `WasmVM.FillNonLinkedWithEmptyStubs` asigna a cada importación de función sin resolver una implementación vacía que devuelve valores a cero. La llamada no hace nada y devuelve `0`, `false` o `default`. Si se espera un objeto, se obtiene el identificador `0`. Como solo `-1` representa una referencia nula, el módulo lo convierte en una referencia no nula. Por eso, una llamada exclusiva de mundos puede devolverle a un objeto generable una referencia que falle más adelante al usarla.

## Enlaces generados y escritos a mano

Los enlaces generados de Unity tienen una clase por tipo en `WasmScripting.Bindings.<Namespace>`, dentro de `Assembly-CSharp.dll` tanto en el juego como en el CCK. Algunos ejemplos son `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` y `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Cada clase tiene un método `BindWorld` y otro `BindProp`. `WasmScripting.Bindings.RegisterBindings` llama al que corresponda para cada tipo.

Las llamadas que requieren una conversión de datos especial o restricciones adicionales tienen enlaces escritos a mano en las clases de `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Todos los enlaces de CVR están escritos a mano (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` y otros), con copias equivalentes en el CCK.

Las llamadas a Unity de mayor riesgo pasan por protecciones (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) que ajustan y validan sus argumentos. Puedes verlas en la [sección de protecciones de Límites](limits.md#guards).

Las versiones anteriores también registraban una clase de enlace de compatibilidad con Unity 2022, `Legacy2022Links`, en ambos enlazadores. La versión actual del juego omite ese registro, así que esos nombres de importación antiguos se resuelven con implementaciones vacías. Consulta la lista en [API no expuesta](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Los nombres de importación siguen el patrón `<Type>_<kind>_<Member>_<overload>`, como en `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` y `GameObject_ctor_2`. Las API de CVR usan el módulo de importación `CVR` (`Player_fn_GetUserId_1`). Las de Unity usan un módulo con el nombre de su espacio de nombres (`UnityEngine`, `TMPro`, ...).

## WasmVM como entorno de ejecución por raíz

Cada raíz que lleva un `WasmVMAnchor` recibe un componente `WasmVM` (`WasmVM`). La máquina virtual administra un `Module`, que carga desde la caché en disco si coincide el hash de los bytes del módulo, y un `Store` creado en el `Engine` compartido. También administra la `Instance` que devuelve `linker.Instantiate(store, module)` y un `VMData` que contiene el `WasmAccessManager`, la memoria `memory` del módulo, sus exportaciones `scripting_alloc` y `scripting_raise_exception`, y una referencia a la máquina virtual.

`VMData.Current` es un campo estático local al hilo que leen todos los enlaces. La máquina virtual lo establece antes de cada llamada al módulo. Si un enlace se ejecuta fuera del hilo principal, lanza `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Interrupción de llamadas

`WasmVM.StartEpochTimer` calcula el presupuesto en milisegundos a partir de la reserva de tiempo de cómputo de la máquina virtual y llama a `WasmManager.StartEpochTimer(store, budgetMs)`. Este método fija en 1 el límite de época del almacén y activa el hilo del temporizador. Si la llamada al módulo sigue en curso cuando se agota el presupuesto, el hilo llama a `Engine.IncrementEpoch()` y se interrumpe la ejecución del módulo. Los mundos tienen una reserva mayor que los objetos generables y los avatares. Consulta las cifras en la [sección de presupuesto de cómputo de Límites](limits.md#compute-budget).

## Referencias a objetos

Los objetos del anfitrión cruzan la ABI como referencias de 64 bits que crea `WasmAccessManager`. Los 32 bits inferiores contienen el índice de la ranura, los 32 superiores contienen una versión y `-1` representa la referencia nula. Cada ranura también registra el alcance del objeto (`Self`, `ExternalContent`, ...) en el momento en que se creó la referencia. Usar una referencia a un objeto destruido o reemplazado lanza `WasmInvalidHandleException` ("Handle ... is stale").

## Qué ocurre al compilar

Cuando compilas con el CCK, `WasmBuildProcessor` reúne todos los `WasmBehaviour` y los scripts indicados en `CCKWasmProjectDescriptor`, genera `WasmModule.csproj`, ejecuta `dotnet publish` y guarda `Assets/WasmModule.wasm` en el `WasmVMAnchor` de la raíz. El [Proceso de compilación](build-pipeline.md) describe cada paso.

## Fuente

| Tipo | Qué abarca |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, los dos enlazadores y el hilo del temporizador de épocas. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registro de `BindWorld` y `BindProp` por tipo. |
| `WasmVM` | Store, caché de módulos, reserva de tiempo de cómputo y asignación de implementaciones vacías. |
| `WasmAccessManager` | Tabla de referencias y resolución del alcance. |
| `WasmScriptingBridge` | Elección del enlazador según el tipo de contenido. |

## Temas relacionados

[Ciclo de vida durante la ejecución](runtime-lifecycle.md) sigue un módulo desde su carga hasta su eliminación. [Permisos](permissions.md) explica las comprobaciones de propietario y alcance de cada enlace. [Límites](limits.md) detalla el presupuesto de cómputo, las protecciones y las cuotas.
