---
title: API de UnityEngine
description: Generación y nombres de los enlaces de Unity y TMPro, enlaces exclusivos de los mundos y límites que imponen las comprobaciones de acceso y las protecciones.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Cuando un script accede a un tipo de Unity, la llamada pasa por la clase de enlace que se genera para ese tipo. Cada clase `<Type>Links` cuenta con los métodos `BindWorld` y `BindProp`, que registran los enlaces en dos enlazadores distintos. Los scripts de mundo disponen de unas 6 970 funciones de Unity, frente a unas 6 640 en los scripts de avatar y de prop, porque la creación de objetos, las operaciones sobre el estado global, el cómputo en la GPU y el renderizado directo se reservan a los mundos. En cada llamada se comprueba el alcance y, en las de mayor riesgo, también intervienen clases de protección que ajustan o rechazan los valores.

Esta página describe el funcionamiento de los enlaces. El catálogo de [enlaces de la API](bindings-surface.mdx) recoge todos los tipos enlazados.

## Ubicación de las clases de enlace [#where-the-binders-live]

| Ubicación | Espacio de nombres (todos en `Assembly-CSharp.dll`) | Contenido |
| --- | --- | --- |
| CCK y juego | `WasmScripting.Bindings.<Namespace>` (por ejemplo, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Una clase de enlace generada por tipo |
| CCK y juego | `WasmScripting.Bindings.Manual` | Clases `DebugLinks`, `ObjectLinks`, `GameObjectLinks` y `GraphicsBufferLinks`, escritas a mano |
| CCK y juego | `WasmScripting` | Clases de protección |
| Juego, solo en public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importaciones de compatibilidad con Unity 2022 que la versión de public-scripting no registra |

El encabezado de `WasmScripting.Bindings.RegisterBindings` indica que su código se genera automáticamente. Esta clase llama a todas las clases de enlace y el CCK incluye una copia para poder ejecutar scripts en el modo de prueba del editor, mientras que el cliente utiliza la copia del juego.

## Módulos y nombres de importación [#import-modules-and-names]

Cada módulo de importación de WASM que define enlaces de Unity toma su nombre del espacio de nombres de .NET correspondiente.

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

La tabla solo cuenta las funciones que se generan para esa versión del juego. Las clases de enlace escritas a mano añaden otras, entre ellas `Debug_fn_Log_1` y `Object_fn_Instantiate_1`.

El nombre de cada función se ajusta al patrón `<Type>_<kind>_<Member>_<overload>`.

| Tipo de miembro | Ejemplo | Significado |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Método de lectura de una propiedad |
| `set` | `Transform_set_position_1` | Método de escritura de una propiedad |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Método con un sufijo que indica el número de la sobrecarga. |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructor |

En el caso de los tipos anidados, el segmento del tipo lleva un guion bajo entre el nombre del tipo contenedor y el del tipo anidado (`ParticleSystem_MainModule_get_duration_1`). En el script basta con usar la API habitual de Unity, ya que el entorno de ejecución del módulo que descarga el CCK (versión 0.0.86) se encarga de invocar las funciones importadas con esos nombres.

## Enlazadores de mundos y props [#two-linkers]

`BindingManager` crea los dos enlazadores una sola vez por sesión.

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

En el caso de `BindProp`, solo se llama a `RegisterBindings.RegisterProp` y a las clases de enlace compartidas que se escribieron a mano. Los mundos se enlazan con `WasmManager.WorldLinker`, mientras que avatares y props comparten `WasmManager.PropLinker` (`WasmScriptingBridge`). Por eso, la API disponible para un script de avatar es la misma que para uno de prop.

La ausencia de una función en el enlazador no impide que se cargue el módulo. Antes de instanciarlo, `WasmVM` asigna a cada importación sin resolver una implementación vacía que devuelve ceros. Si un script de prop invoca una función exclusiva de mundos, la llamada devuelve `0`, `false`, una estructura con todos sus campos a cero o una cadena vacía, sin lanzar ninguna excepción. Cuando se espera un objeto, la llamada devuelve el identificador `0` y el módulo lo convierte en una referencia no nula que no corresponde al objeto solicitado, ya que solo `-1` representa una referencia nula. Si el código compartido puede ejecutarse en un prop, debe comprobar el tipo de contenido antes de depender de una llamada exclusiva de mundos.

## Tipos exclusivos de los mundos [#world-only-types]

El método `BindProp` está vacío en las clases de enlace de los siete tipos `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` y `AvatarBuilder`. Los enlaces de `GraphicsBuffer.SetData` y `GetData`, escritos a mano, también se reservan a los mundos. En versiones anteriores, la clase de enlace de compatibilidad con Unity 2022 permitía usar en props la sobrecarga de doce argumentos de `Graphics.DrawMeshInstanced` (cuyos últimos parámetros son `Camera`, `LightProbeUsage` y `LightProbeProxyVolume`) y `RenderParams.lightProbeProxyVolume`. Como la versión actual del juego ya no registra esa clase, ambos miembros carecen de enlace y todas las llamadas a `Graphics` desde un prop se resuelven con implementaciones vacías.

## Miembros exclusivos de los mundos [#world-only-members]

Incluso en las clases de enlace compartidas, el enlazador de props omite algunos miembros asociados a la creación de objetos, el estado global y el renderizado directo.

| Grupo | Miembros |
| --- | --- |
| Creación de objetos | `Object.Instantiate` (las cuatro sobrecargas) y `GameObject.AddComponent` (escrito a mano, `BindWorldOnly`) |
| Creación de objetos | Constructores de `GameObject`, `Material`, `Mesh`, `Texture2D` (todas las sobrecargas), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` y `RenderParams`. La clase de compatibilidad incluía un enlace de `new PhysicMaterial(...)` para props, pero la versión actual del juego ya no lo enlaza en ningún contexto. |
| Creación de objetos | Métodos de fábrica (`Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` y `ReleaseTemporary`, `Texture2D.PackTextures` y `Collider2D.CreateMesh`) |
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

Cualquier tipo de contenido puede leer estas propiedades (por ejemplo, `RenderSettings.fogColor` o `Time.timeScale`), ya que la restricción a los mundos solo se aplica a la escritura.

## Comprobaciones de acceso [#access-checks]

Antes de acceder a Unity, cada función generada resuelve las referencias que utiliza y llama a `CheckAccess`, como en el siguiente fragmento.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Como el enlazador ya determina qué funciones puede invocar el script, la comprobación ya no recibe el tipo de contenido como argumento y solo tiene en cuenta estos dos aspectos.

| Comprobación | Valores |
| --- | --- |
| Alcance de cada referencia utilizada en la llamada | `Self` (dentro del contenido al que pertenece el script), `ExternalContent` (el resto de la escena, incluidos los objetos de CVR) o `None` (recursos de prefab, siempre inaccesibles) |
| Propietario del script en ejecución | `Self` u `Other` para props y `Any` para mundos |

La máscara de alcance que aplican las clases de enlace generadas depende del tipo de miembro.

| Tipo de miembro | Máscara de alcance | Efecto |
| --- | --- | --- |
| Métodos de lectura de propiedades y otros métodos de solo lectura | `Self` o `ExternalContent` | El script puede leer cualquier elemento de la escena, incluidos los jugadores y los objetos del propio juego, salvo los recursos de prefab. |
| Métodos de escritura de propiedades y otros métodos de modificación | `Self` | El script solo puede modificar objetos del contenido al que pertenece. La comprobación se aplica también a los objetos que se pasan como argumentos. |
| Miembros estáticos | `Self` o `Self` / `ExternalContent` | El destino se pasa con alcance `Any`, por lo que siempre supera esa comprobación y solo queda por comprobar el propietario. |

Todas las clases de enlace generadas pasan `Any` como propietario, pero en esta versión del juego `CVRScriptContext` solo reconoce `CVRSpawnable` en los props y `CVRWorld` en los mundos. Por eso la raíz de un avatar recibe el contexto de propietario `None`, que no supera la comprobación ni siquiera con la máscara de propietario `Any`. En consecuencia, se deniega cualquier llamada a Unity que ejecute `CheckAccess` desde un script de avatar. La página de [permisos](../permissions.md) detalla esta comprobación.

Cuando falla la comprobación, el módulo recibe una excepción `WasmAccessDeniedException` con un mensaje como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Si se invoca un enlace fuera del hilo principal, el enlace lanza `InvalidOperationException`.

### Objetos devueltos por lanzamientos de rayos y consultas de solapamiento [#objects-returned-by-raycasts-and-overlaps]

Los colisionadores que devuelven `Physics.Raycast`, `OverlapSphere` y las demás consultas pueden pertenecer a jugadores, avatares, otros props o al propio juego. Para cada objeto que aún existe en la escena, `WasmScripting.WasmAccessManager.GetWrappedObjectScope` asigna el alcance `Self` si el objeto forma parte del contenido del script, o `ExternalContent` si es externo, incluidos los objetos con la etiqueta `ABI_INTERNAL_OBJECT`. Así, en la versión actual del juego, la lectura de `transform`, `gameObject`, `parent` o `position` de esos colisionadores supera la comprobación. Aunque la enumeración del juego también declara `GameInternal`, ese alcance nunca se asigna.

La llamada lanza una excepción si la referencia tiene alcance `None` (un recurso de prefab), si el objeto se destruyó después de obtener la referencia y esta quedó obsoleta (`WasmInvalidHandleException`), o si se invoca un método de escritura sobre el objeto (lo que requiere el alcance `Self`). Consultar `WasmUtils.GetScopeContext(obj)` antes de recorrer la jerarquía del objeto detectado es una comprobación de bajo costo que ayuda a evitar los tres fallos, como muestra la [guía de scripts para props](../prop-scripting.md#raycasting-from-a-prop).

## Protecciones [#guards]

Algunos enlaces acceden a Unity a través de las clases de protección `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` y `WasmScripting.WasmInputGate`. El CCK incluye copias equivalentes en su propio espacio de nombres `WasmScripting` (Assembly-CSharp.dll).

| Protección | Restricciones y efectos |
| --- | --- |
| `WasmTextureGuards` | Los constructores de texturas y `RenderTexture.GetTemporary` rechazan las texturas que superan 16384 en cualquiera de sus dimensiones o que ocupan más de 1 GiB. Si se intenta crear una textura sin inicializar (`createUninitialized: true`), se lanza una excepción. Al descargar el mundo, se liberan las texturas temporales que el script haya dejado pendientes. |
| `WasmShaderGuards` | `Shader.SetGlobal*` solo acepta identificadores obtenidos con `Shader.PropertyToID` para nombres que empiezan por `_CCK`, `_AudioTexture` o `_Udon`. Al descargar el mundo, se restablecen las propiedades globales modificadas. |
| `WasmGlobalStateGuards` | La magnitud de la gravedad debe ser finita y se limita a 1000. La distancia de las sombras se ajusta al intervalo de 0 a 10000 y los puntos de división de las cascadas, al de 0 a 1. Los índices de capa y de área deben estar entre 0 y 31. La protección registra los datos y enlaces de la malla de navegación y los ajustes de agentes que añaden los scripts, de modo que `RemoveSettings` solo puede eliminar ajustes creados por el mundo actual. |
| `WasmEngineGuards` | Al escribir en `Light.cullingMask`, se excluyen las capas 13 a 15 (máscara `57344`). `AudioClip.Create` admite de 1 a 8 canales, frecuencias de 1000 a 192000 Hz y hasta 48 000 000 de muestras en total. `AudioSource.PlayClipAtPoint` y `GameObject.AddComponent<AudioSource>` dirigen la salida al grupo del mezclador de audio del mundo. `Destroy` también quita el objeto de la lista de limpieza del contenido. |
| `WasmInputGate` | Si CVR bloquea la entrada, por ejemplo mientras un menú tiene el foco, las lecturas de `Input` devuelven `0`, `false` o una cadena vacía. |

Al descargar el mundo, `WasmGlobalStateGuards.RestoreAll` restablece el estado global. Aplica `Time.timeScale = 1`, devuelve la gravedad a `(0, -9.81, 0)` y restablece todas las máscaras de colisión entre capas 2D, la distancia de las sombras y las cascadas. También realiza la limpieza de shaders, texturas y datos de navegación descrita en la tabla.

## Importaciones de compatibilidad [#compatibility-imports]

Las versiones anteriores del juego invocaban `Legacy2022Links.Register` al final de `RegisterWorld` y `RegisterProp`, y permitían redefinir nombres en el enlazador. Esta clase, que solo existía en el juego, definía unos 130 nombres de importación procedentes de los enlaces de Unity 2022 para que los módulos compilados con la API anterior pudieran seguir enlazándose. Entre ellos figuraban `PhysicMaterial_*` (en Unity 6, el tipo se llama `PhysicsMaterial`), `OffMeshLink_*` y `NavMeshLinkInstance_*`, además de miembros antiguos de `Physics2D` y `Rigidbody2D` y varios miembros de `TMP_Text`. Esa clase de enlace solo existía en el juego.

La versión public-scripting que documenta esta wiki ya no registra la clase, aunque public-nightly sí lo hace. Puesto que el módulo WASM del CCK sigue importando esos nombres, el juego los resuelve con implementaciones vacías. Así, un script que use cualquiera de esos nombres puede compilar y cargarse, pero la llamada no tiene efecto y devuelve un valor predeterminado. La referencia de [API no expuesta](not-exposed.md#unity-2022-names-the-game-no-longer-binds) enumera esos nombres y sus sustitutos.

## Temas relacionados [#related]

El catálogo de [enlaces de la API](bindings-surface.mdx) enumera los tipos enlazados y señala cuáles se reservan a los mundos. La referencia de [API no expuesta](not-exposed.md) recoge lo que carece de enlace. La página de [permisos](../permissions.md) detalla las reglas de alcance y propietario, y la de [funciones del anfitrión de CVR](cvr-bindings.md) describe el módulo de importación `CVR`.
