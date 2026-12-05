---
title: API de UnityEngine
description: Cómo genera y nombra el juego los enlaces de Unity y TMPro, cuáles son exclusivos de los mundos y qué límites aplican las comprobaciones de acceso y las protecciones.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Cuando tu script accede a un tipo de Unity, la llamada pasa por una clase de enlace generada. Cada tipo enlazado tiene una clase `<Type>Links` con los métodos `BindWorld` y `BindProp`, que se registran en dos enlazadores distintos. Los scripts de mundo tienen acceso a unas 6 970 funciones de Unity. Los de avatar y objeto generable tienen acceso a unas 6 640. La diferencia está en la creación de objetos, el estado global, el cómputo en la GPU y el renderizado directo, que son exclusivos de los mundos. Todas las llamadas pasan por una comprobación de alcance y las de mayor riesgo también pasan por clases de protección que ajustan o rechazan los valores.

[Enlaces de la API](bindings-surface.mdx) contiene la lista completa de tipos enlazados. Aquí puedes consultar cómo funcionan esos enlaces.

## Dónde están las clases de enlace

| Dónde | Espacio de nombres (todos en `Assembly-CSharp.dll`) | Contenido |
| --- | --- | --- |
| CCK y juego | `WasmScripting.Bindings.<Namespace>` (por ejemplo, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Una clase de enlace generada por tipo |
| CCK y juego | `WasmScripting.Bindings.Manual` | `DebugLinks`, `ObjectLinks`, `GameObjectLinks` y `GraphicsBufferLinks`, escritos a mano |
| CCK y juego | `WasmScripting` | Clases de protección |
| Solo en el juego, en public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importaciones de compatibilidad con Unity 2022, que la versión public-scripting no registra |

`WasmScripting.Bindings.RegisterBindings` llama a todas las clases de enlace. Su encabezado indica que se genera automáticamente. El CCK tiene su propia copia para ejecutar scripts en el modo de prueba del editor. El cliente usa la copia del juego.

## Módulos y nombres de importación

Los enlaces de Unity se definen en módulos de importación de WASM que llevan el nombre del espacio de nombres de .NET correspondiente.

| Módulo de importación | Funciones (enlazador de mundos) |
| --- | --- |
| `UnityEngine` | Unas 5 110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Estas cifras corresponden a las funciones generadas en la versión del juego. Las clases de enlace escritas a mano añaden algunas más (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Los nombres de las funciones siguen el patrón `<Type>_<kind>_<Member>_<overload>`.

| Clase | Ejemplo | Significado |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Método de lectura de una propiedad |
| `set` | `Transform_set_position_1` | Método de escritura de una propiedad |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Método. El sufijo numera las sobrecargas. |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructor |

Los tipos anidados llevan un guion bajo en la parte del nombre que corresponde al tipo (`ParticleSystem_MainModule_get_duration_1`). En tu script usas la API habitual de Unity. El entorno de ejecución que descarga el CCK (módulo 0.0.86) se encarga de llamar a las importaciones por esos nombres.

## Los dos enlazadores

`BindingManager` crea los enlazadores una vez por sesión.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` solo llama a `RegisterBindings.RegisterProp` y a las clases de enlace manuales compartidas. El contenido de mundo se enlaza con `WasmManager.WorldLinker`. Los avatares y los objetos generables se enlazan con `WasmManager.PropLinker` (`WasmScriptingBridge`), así que ambos tienen acceso a la misma API.

Aunque falte una función en el enlazador, el módulo se carga. Antes de instanciarlo, `WasmVM` asigna a cada importación sin resolver una implementación vacía que devuelve valores a cero. Si un script de objeto generable llama a una función exclusiva de mundos, recibe `0`, `false`, una estructura con sus campos a cero o una cadena vacía, sin que se lance una excepción. Si espera un objeto, recibe el identificador `0`. El módulo lo convierte en una referencia no nula que no corresponde al objeto solicitado, porque solo `-1` representa una referencia nula. Si tu código compartido puede ejecutarse en un objeto generable, comprueba el tipo de contenido antes de depender de una llamada exclusiva de mundos.

## Tipos exclusivos de los mundos

Siete clases de enlace tienen un método `BindProp` vacío. Son `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` y `AvatarBuilder`. Los métodos escritos a mano `GraphicsBuffer.SetData` y `GetData` también son exclusivos de los mundos. En versiones anteriores, la clase de enlace de compatibilidad con Unity 2022 permitía usar dos de estos miembros en objetos generables. Eran la sobrecarga de doce argumentos de `Graphics.DrawMeshInstanced` (la que termina en `Camera`, `LightProbeUsage` y `LightProbeProxyVolume`) y `RenderParams.lightProbeProxyVolume`. La versión actual del juego ya no registra esa clase. Ambos miembros carecen de enlace y, en los objetos generables, todas las llamadas a `Graphics` se resuelven con implementaciones vacías.

## Miembros exclusivos de los mundos

El enlazador de objetos generables omite algunos miembros incluso en las clases de enlace compartidas. Son operaciones de creación de objetos, estado global y renderizado directo.

| Grupo | Miembros |
| --- | --- |
| Creación de objetos | `Object.Instantiate` (las cuatro sobrecargas) y `GameObject.AddComponent` (escrito a mano, `BindWorldOnly`) |
| Creación de objetos | Constructores de `GameObject`, `Material`, `Mesh`, `Texture2D` (todas las sobrecargas), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` y `RenderParams`. Antes, `new PhysicMaterial(...)` tenía un enlace para objetos generables en la clase de compatibilidad. La versión actual del juego ya no lo enlaza en ningún contexto. |
| Creación de objetos | Métodos de creación como `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` y `ReleaseTemporary`, `Texture2D.PackTextures` y `Collider2D.CreateMesh` |
| Estado global | Todos los métodos de escritura de `RenderSettings` (niebla, iluminación ambiental, skybox, sol y reflejos) |
| Estado global | `Shader.SetGlobal*` |
| Estado global | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Estado global | `Time.timeScale`, `Random.InitState` |
| Estado global | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Estado global | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Estado global | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Estado global | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Renderizado directo | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` y la familia de métodos `AddCommandBuffer` y `RemoveCommandBuffer` |
| Renderizado directo | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Renderizado directo | `Texture2D.ReadPixels` |

Puedes leer estas propiedades desde cualquier tipo de contenido (por ejemplo, `RenderSettings.fogColor` o `Time.timeScale`). Solo la escritura está reservada a los mundos.

## Comprobaciones de acceso

Cada función generada resuelve sus referencias y llama a `CheckAccess` antes de acceder a Unity.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

El enlazador ya determina qué puede llamar el script, por lo que la comprobación ya no recibe el tipo de contenido como argumento. Comprueba estos dos valores.

| Comprobación | Valores |
| --- | --- |
| Alcance de cada referencia que usa la llamada | `Self` (dentro de tu propio contenido), `ExternalContent` (todo lo demás en la escena, incluidos los objetos de CVR) o `None` (recursos de prefab, siempre inaccesibles) |
| Propietario del script en ejecución | `Self` u `Other` para objetos generables, `Any` para mundos |

Las clases de enlace generadas usan estas máscaras.

| Tipo de miembro | Máscara de alcance | Efecto |
| --- | --- | --- |
| Métodos de lectura de propiedades y otros métodos de solo lectura | `Self` o `ExternalContent` | Puedes leer cualquier elemento de la escena salvo los recursos de prefab. Esto incluye a los jugadores y los objetos del propio juego. |
| Métodos de escritura de propiedades y otros métodos de modificación | `Self` | Solo puedes cambiar objetos de tu propio contenido. También se comprueban los objetos que pasas como argumentos. |
| Miembros estáticos | `Self` o `Self` / `ExternalContent` | El alcance del destino se pasa como `Any`, así que la comprobación de alcance siempre pasa y solo se comprueba el propietario. |

Todas las clases de enlace generadas pasan `Any` como propietario. En esta versión del juego, `CVRScriptContext` solo reconoce `CVRSpawnable` (objeto generable) y `CVRWorld` (mundo). La raíz de un avatar recibe el propietario `None`, que no supera la comprobación ni siquiera con la máscara de propietario `Any`. Por eso los scripts de avatar no pueden hacer ninguna llamada a Unity que ejecute `CheckAccess`. Consulta [Permisos](../permissions.md).

Si falla una comprobación, se lanza `WasmAccessDeniedException` dentro del módulo con un mensaje como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Todos los enlaces también lanzan `InvalidOperationException` si los llamas fuera del hilo principal.

### Objetos devueltos por lanzamientos de rayos y consultas de solapamiento

`Physics.Raycast`, `OverlapSphere` y las demás consultas pueden devolver colisionadores de jugadores, avatares, otros objetos generables y el propio juego. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` asigna a cada objeto de la escena que sigue existiendo el alcance `Self` (dentro de tu contenido) o `ExternalContent` (todo lo demás, incluidos los objetos con la etiqueta `ABI_INTERNAL_OBJECT`). Por eso, en la versión actual del juego, leer `transform`, `gameObject`, `parent` o `position` de uno de esos colisionadores supera la comprobación. La enumeración del juego también declara `GameInternal`, aunque ese valor nunca se asigna.

La llamada sí lanza una excepción en tres casos. Ocurre si la referencia tiene alcance `None` (un recurso de prefab), si el objeto se ha destruido desde que obtuviste la referencia (`WasmInvalidHandleException`, referencia obsoleta) o si llamas a un método de escritura sobre el objeto (requiere el alcance `Self`). Comprobar `WasmUtils.GetScopeContext(obj)` antes de recorrer la jerarquía del objeto alcanzado tiene un costo bajo y ayuda a evitar esos tres casos. Consulta la [Guía de scripts para objetos generables](../prop-scripting.md#raycasting-from-a-prop).

## Protecciones

Algunos enlaces pasan por clases de protección antes de acceder a Unity. Son `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` y `WasmScripting.WasmInputGate`. El CCK tiene sus propias copias en el espacio de nombres `WasmScripting` (Assembly-CSharp.dll).

| Protección | Qué comprueba |
| --- | --- |
| `WasmTextureGuards` | Los constructores de texturas y `RenderTexture.GetTemporary` rechazan cualquier dimensión superior a 16384 y cualquier textura de más de 1 GiB. Crear una textura sin inicializar (`createUninitialized: true`) lanza una excepción. Las texturas temporales que el script deje sin liberar se liberan al descargar el mundo. |
| `WasmShaderGuards` | `Shader.SetGlobal*` solo acepta un ID de `Shader.PropertyToID` para un nombre que empiece por `_CCK`, `_AudioTexture` o `_Udon`. Las propiedades globales que se hayan escrito se restablecen al descargar el mundo. |
| `WasmGlobalStateGuards` | La magnitud de la gravedad debe ser finita y no puede superar 1000. La distancia de las sombras se ajusta al intervalo de 0 a 10000 y las divisiones de las cascadas, al de 0 a 1. Los índices de capas y áreas deben estar entre 0 y 31. Se registran los datos y enlaces de la malla de navegación y los ajustes de agentes que añadan los scripts. `RemoveSettings` solo elimina ajustes creados por el mundo actual. |
| `WasmEngineGuards` | Al escribir en `Light.cullingMask`, se quitan las capas 13 a 15 (máscara `57344`). `AudioClip.Create` requiere de 1 a 8 canales, una frecuencia de 1000 a 192000 Hz y un máximo de 48 000 000 de muestras en total. `AudioSource.PlayClipAtPoint` y `GameObject.AddComponent<AudioSource>` envían la salida al grupo del mezclador de audio del mundo. `Destroy` también retira el objeto de la lista de limpieza del contenido. |
| `WasmInputGate` | Las lecturas de `Input` devuelven `0`, `false` o una cadena vacía cuando CVR bloquea las entradas, por ejemplo, mientras un menú tiene el foco. |

Al descargar el mundo, `WasmGlobalStateGuards.RestoreAll` restablece el estado global. Aplica `Time.timeScale = 1`, devuelve la gravedad a `(0, -9.81, 0)`, restablece todas las máscaras de colisión entre capas 2D, la distancia de las sombras y las cascadas, y realiza la limpieza de shaders, texturas y datos de navegación descrita arriba.

## Importaciones de compatibilidad

Versiones anteriores del juego llamaban a `Legacy2022Links.Register` al final de `RegisterWorld` y `RegisterProp`, con la redefinición de nombres habilitada en el enlazador. La clase definía unos 130 nombres de importación de los enlaces de Unity 2022 para que los módulos compilados con la API anterior siguieran enlazándose. Incluía los nombres `PhysicMaterial_*` (en Unity 6 el tipo se llama `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, miembros antiguos de `Physics2D` y `Rigidbody2D`, y varios miembros de `TMP_Text`. Esa clase de enlace solo existía en el juego.

La versión public-scripting que cubre esta guía ya no la registra (public-nightly todavía lo hace). El módulo WASM del CCK sigue importando esos nombres, así que el juego los resuelve con implementaciones vacías. Un script que use uno de esos nombres compila y se carga, pero la llamada no hace nada y devuelve un valor predeterminado. Consulta [API no expuesta](not-exposed.md#unity-2022-names-the-game-no-longer-binds) para ver la lista y los reemplazos.

## Temas relacionados

[Enlaces de la API](bindings-surface.mdx) enumera todos los tipos enlazados e indica cuáles son exclusivos de los mundos. [API no expuesta](not-exposed.md) cubre lo que carece de enlace. [Permisos](../permissions.md) detalla las reglas de alcance y propietario, y [Funciones del anfitrión de CVR](cvr-bindings.md) documenta el módulo de importación `CVR`.
