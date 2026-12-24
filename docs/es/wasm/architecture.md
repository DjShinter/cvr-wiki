---
title: Arquitectura
description: Integración de Wasmtime en CVR, distribución de los enlaces del anfitrión entre los enlazadores de mundos y de props y uso de un almacén de Wasmtime por raíz de contenido.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

En cada sesión, CVR crea un `Engine` de Wasmtime compartido y dos instancias de `Linker`. El enlazador de mundos se usa para instanciar los módulos de mundo, mientras que el de props se usa para los de props y avatares y ofrece los mismos enlaces salvo las importaciones exclusivas de mundos. Cada raíz de contenido con un módulo compilado tiene su propio `Store` y su propia `Instance`. Si una llamada rebasa el presupuesto de cómputo, medido en milisegundos, Wasmtime la interrumpe mediante su mecanismo de épocas. Esta arquitectura explica por qué una misma llamada puede comportarse de forma distinta en un prop y en un mundo, y cómo se representan las referencias a objetos.

## Capas [#layers]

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
| Módulo WASM | Importa funciones de `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` y `wasi_snapshot_preview1` y exporta `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` y los puntos de entrada `scripting_call_*`. |
| ABI de Wasmtime | Valores `i32`, `i64`, `f32` y `f64`, junto con la memoria lineal del módulo. |
| `WasmVM` (en el anfitrión, una por raíz de contenido) | El `Store`, el `Module`, la `Instance` y el `VMData` de un mundo, un prop o un avatar. |
| Enlazadores de mundos y de props | `BindingManager.BindWorld` configura el enlazador de mundos y `BindingManager.BindProp`, el de props. Los mundos se enlazan con el primero y los props y avatares, con el segundo. |
| `WasmManager` | La `Config` y el `Engine` compartidos, a los que se accede mediante el ensamblado `CVR.Wasmtime`. |

## Objetos compartidos de WasmManager [#shared-objects-wasmmanager]

`WasmManager` administra los objetos de Wasmtime que utiliza todo el proceso.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` crea la `Config` y habilita la interrupción por épocas, los tipos de referencia, los valores de retorno múltiples, las operaciones en bloque sobre memoria, la información de depuración, SIMD y las excepciones de WASM. La compatibilidad con hilos nunca se habilita. Luego crea el `Engine` y los dos enlazadores, registra la tabla de excepciones mediante `BindingManager.Initialize`, registra las funciones en cada enlazador e inicia el temporizador `WasmEpochTimer` en un hilo en segundo plano. En Windows también ajusta la resolución del temporizador del sistema a 1 ms para medir con precisión el tiempo de cómputo.

CVR proporciona su propia capa de acceso a Wasmtime en el ensamblado `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), con entornos de ejecución nativos para `win-x64` y `android-aarch64` en `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Las versiones anteriores del CCK incluían el paquete `Wasmtime.Dotnet` 34.0.2.

## Enlazadores de mundos y de props [#two-linkers-world-and-prop]

`WasmScripting.BindingManager` registra los enlaces en ambos enlazadores, y el CCK incluye esa misma clase.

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

`BindProp` se limita a registrar las mismas implementaciones vacías y a llamar a `RegisterBindings.RegisterProp` y `BindManualShared`. En `BindManualShared` se registran `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` y las API de CVR comunes a ambos enlazadores. Entre ellas están Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop y las funciones auxiliares de WasmUtils.

`WasmScriptingBridge` selecciona el enlazador de cada máquina virtual.

| Contenido | Rutina de carga | Enlazador |
| --- | --- | --- |
| Mundo | `SetupWasmInScene`, una vez cargada la escena del mundo | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (tarea de carga de contenido) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (tarea de carga de contenido) | `WasmManager.PropLinker` |

El puente pasa el enlazador seleccionado a `WasmVM.Setup`. En el modo de prueba del editor del CCK, la selección sigue el mismo criterio y se basa en `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Enlaces exclusivos del enlazador de mundos [#what-only-the-world-linker-has]

| Grupo | Miembros |
| --- | --- |
| Clases de enlace completas | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Las importaciones de compatibilidad incorporan al enlazador de props una sobrecarga de `Graphics.DrawMeshInstanced` y `RenderParams.lightProbeProxyVolume`. |
| Creación de objetos | `Object.Instantiate*`, `GameObject.AddComponent` y constructores como `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (todas las sobrecargas salvo una) y `new RenderTexture`, además de `RenderTexture.GetTemporary`, `Sprite.Create` y `AudioClip.Create`. |
| Modificación del estado global | Métodos de escritura de `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, ajustes de sombras de `QualitySettings`, `Random.InitState`, registro de datos y enlaces de `NavMesh`, y `NavMeshSurface.BuildNavMesh`. |
| Renderizado directo | `Camera.Render*`, búferes de comandos de la cámara, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` y `GetData`. |
| API de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Las páginas de [enlaces de la API](api/bindings-surface.mdx) y [API de UnityEngine](api/unity-surface.md) detallan los miembros de cada tipo.

Los módulos de props y avatares se enlazan incluso cuando importan funciones exclusivas de mundos, porque `WasmVM.FillNonLinkedWithEmptyStubs` resuelve cada importación pendiente con una implementación vacía que pone a cero los resultados. La llamada no tiene efecto y devuelve `0`, `false` o `default`. Si el resultado es un objeto, la llamada devuelve el identificador `0`. Como solo `-1` representa una referencia nula, el módulo lo trata como una referencia no nula. Por eso, una llamada exclusiva de mundos puede devolver a un script de prop una referencia que solo da error cuando se usa más adelante.

## Enlaces generados y manuales [#generated-and-hand-written-bindings]

Tanto en el juego como en el CCK, los enlaces generados de Unity tienen una clase por tipo en `WasmScripting.Bindings.<Namespace>`, dentro de `Assembly-CSharp.dll`. Entre ellas figuran `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` y `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Cada clase ofrece un método `BindWorld` y otro `BindProp`, y `WasmScripting.Bindings.RegisterBindings` invoca el que corresponda para cada tipo.

Las llamadas que requieren un tratamiento especial al convertir y transferir datos, o que necesitan comprobaciones de acceso específicas, tienen enlaces manuales en las clases de `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Todos los enlaces de CVR se escriben a mano (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` y otros) y tienen su equivalente en el CCK.

Las llamadas a Unity que entrañan riesgos pasan por clases de protección (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) que acotan y validan sus argumentos. La [sección de protecciones de Límites](limits.md#guards) recoge la lista completa.

El juego también cuenta con la clase de enlace de compatibilidad con Unity 2022 `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Tanto `RegisterWorld` como `RegisterProp` la llaman al final y permiten redefinir enlaces existentes. La clase funciona igual en ambos enlazadores y resuelve los nombres de importación antiguos que sigue usando el módulo del CCK (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` y unos 130 más) mediante llamadas a los miembros de Unity 6. La sección [Importaciones de compatibilidad](api/unity-surface.md#compatibility-imports) recoge la lista.

Los nombres de las importaciones siguen el patrón `<Type>_<kind>_<Member>_<overload>`, como en `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` y `GameObject_ctor_2`. Las importaciones de las API de CVR se agrupan en el módulo `CVR` (`Player_fn_GetUserId_1`), y las de Unity, en el módulo que lleva el nombre de su espacio de nombres (`UnityEngine`, `TMPro`, ...).

## Entorno de ejecución por raíz de contenido [#per-root-runtime-wasmvm]

Cada raíz de contenido con un `WasmVMAnchor` recibe un componente `WasmVM`. Cada `WasmVM` administra un `Module`, que carga desde la caché en disco si coincide el hash de los bytes del módulo, y un `Store` creado en el `Engine` compartido. También administra la `Instance` que devuelve `linker.Instantiate(store, module)` y un `VMData` que reúne el `WasmAccessManager`, la memoria `memory` del módulo y las funciones que este exporta, `scripting_alloc` y `scripting_raise_exception`, además de una referencia a la propia máquina virtual.

Todos los enlaces leen `VMData.Current`, un campo estático con un valor por hilo que la máquina virtual establece antes de cada llamada al módulo. Si un enlace se ejecuta fuera del hilo principal, lanza `InvalidOperationException` mediante `WasmBindingUtils.ThrowIfNotMainThread`.

## Interrupción de llamadas [#preemption]

`WasmVM.StartEpochTimer` calcula el presupuesto en milisegundos a partir de la reserva de tiempo de cómputo de la máquina virtual y llama a `WasmManager.StartEpochTimer(store, budgetMs)`, que fija en 1 el límite de época del almacén y activa el hilo del temporizador. Si la llamada al módulo sigue en curso al agotarse el presupuesto, el hilo llama a `Engine.IncrementEpoch()` y la ejecución se interrumpe con un fallo de WASM. Los mundos disponen de una reserva mayor que los props y los avatares, como muestran las cifras de la [sección de presupuesto de cómputo de Límites](limits.md#compute-budget).

## Referencias a objetos [#object-handles]

Los objetos del anfitrión se representan al cruzar la ABI mediante referencias de 64 bits que genera `WasmAccessManager`. Los 32 bits menos significativos contienen el índice de la ranura, los 32 más significativos contienen la versión y `-1` representa la referencia nula. Cada ranura también registra el alcance que tenía el objeto (`Self`, `ExternalContent`, ...) cuando quedó asociado a su clase envolvente. Si se usa una referencia a un objeto destruido o sustituido, se lanza `WasmInvalidHandleException` («Handle ... is stale»).

## Resumen de la compilación [#build-time-summary]

Al compilar con el CCK, `WasmBuildProcessor` reúne todos los `WasmBehaviour` y los scripts indicados en `CCKWasmProjectDescriptor`, genera `WasmModule.csproj`, ejecuta `dotnet publish` y guarda `Assets/WasmModule.wasm` en el `WasmVMAnchor` de la raíz. La página [Proceso de compilación](build-pipeline.md) detalla cada paso.

## Código fuente [#source]

| Tipo | Responsabilidad |
| --- | --- |
| `WasmManager` | Gestión de la `Config`, el `Engine`, ambos enlazadores y el hilo del temporizador de épocas. |
| `BindingManager` | Configuración de los enlaces con `BindWorld`, `BindProp` y `BindManualShared`. |
| `RegisterBindings` | Registro de los enlaces de cada tipo mediante `BindWorld` o `BindProp`. |
| `WasmVM` | Almacén de Wasmtime, caché de módulos, reserva de tiempo de cómputo y asignación de implementaciones vacías. |
| `WasmAccessManager` | Tabla de referencias y resolución del alcance. |
| `WasmScriptingBridge` | Selección del enlazador según el tipo de contenido. |

## Temas relacionados [#related]

La página [Ciclo de vida del módulo](runtime-lifecycle.md) describe el recorrido del módulo desde la carga hasta la liberación de recursos. La página de [permisos](permissions.md) explica las comprobaciones de propietario y alcance de cada enlace, y [Límites](limits.md) detalla el presupuesto de cómputo, las protecciones y las cuotas.
