---
title: API no expuesta
description: A qué API no puede acceder un script de WASM de CVR en CCK 4.0.3-Preview.2-WASM, qué ocurre si las llamas y qué puedes usar en su lugar.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Desde un script de WASM solo puedes acceder a los tipos de Unity con una clase de enlace, a las funciones del anfitrión de `CVR` y a unas pocas implementaciones vacías de WASI. Las llamadas que quedan fuera de este conjunto fallan al compilar con el entorno de ejecución del módulo o se enlazan con una implementación vacía que devuelve valores a cero. Aquí puedes consultar las limitaciones más habituales y qué usar en cada caso.

## Qué pasa cuando falta una API

La API disponible funciona como una lista de elementos permitidos. Una llamada funciona solo si su importación está definida en el enlazador que usa tu contenido. Las definiciones proceden de las clases de enlace generadas para Unity en `WasmScripting.Bindings.*` (consulta [Enlaces de la API](bindings-surface.mdx)), de las funciones del anfitrión de `CVR` (consulta [Funciones del anfitrión de CVR](cvr-bindings.md)) y de las implementaciones vacías de WASI y del entorno de ejecución en `WasmStubs`.

Antes de instanciar el módulo, `WasmVM.FillNonLinkedWithEmptyStubs` asigna una implementación vacía a cada importación que el módulo necesita y el enlazador no define. La llamada termina sin lanzar una excepción y devuelve `0`, `false`, una estructura con sus campos a cero o una cadena vacía. Si esperas un objeto, recibes el identificador `0`. El módulo lo empaqueta como un objeto no nulo porque solo `-1` representa una referencia nula. Una comprobación de nulidad deja pasar ese resultado. Lo mismo ocurre si un script de avatar u objeto generable llama a una función exclusiva de mundos, porque el enlazador de objetos generables carece de esa definición. Consulta [Los dos enlazadores en la página API de UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Sin enlaces.

| Miembro | Qué puedes usar |
| --- | --- |
| `Application.platform`, `version`, `productName` | No están disponibles. Usa las directivas de compilación condicional con los símbolos `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` y `_WORLD`. |
| `Application.Quit`, `OpenURL` | No están disponibles. CVR controla el proceso. |
| `Application.persistentDataPath`, `streamingAssetsPath` | No están disponibles. Usa el [almacenamiento de archivos](../file-storage.md). |

## UnityEngine.Input (avatares y objetos generables)

`Input` solo está enlazado para mundos. Los scripts de mundo pueden llamar a `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` y los miembros relacionados. Cuando CVR bloquea las entradas, por ejemplo, mientras un menú tiene el foco, todos esos miembros devuelven `0`, `false` o una cadena vacía.

Los scripts de avatar y de objetos generables carecen de enlaces para `Input`. Usa la API de entrada de CVR (consulta [Entrada de CVR](cvr-input.md)) o componentes de interacción con UnityEvents persistentes (consulta [Reconexión de eventos de Unity](../unity-events-rewiring.md)). La API de CVR también es preferible en mundos, ya que `Input` no permite leer de forma fiable los botones de los mandos de VR.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Ninguno de estos tipos está enlazado.

| Tipo | Notas |
| --- | --- |
| `Screen` | La ventana pertenece a CVR. |
| `PlayerPrefs` | Usa el [almacenamiento de archivos](../file-storage.md) en mundos. Los avatares y los objetos generables carecen de almacenamiento persistente. |
| `Resources.Load`, `AssetBundle` | Tu contenido solo puede cargar los recursos que incluiste al subirlo. Haz referencia a ellos mediante campos serializados. |

## UnityEngine.SceneManagement

Carece de enlaces, incluida la estructura `Scene` que exponían versiones anteriores. El propio CVR carga las escenas de los mundos.

## Mezcladores de audio y AudioListener

`AudioMixer`, `AudioMixerSnapshot` y `AudioListener` ya no están enlazados. `AudioMixerGroup` solo aparece como valor de `AudioSource.outputAudioMixerGroup`. Para asignarlo, tanto la fuente como el grupo deben estar en tu contenido. Si añades un `AudioSource` durante la ejecución o reproduces sonido con `AudioSource.PlayClipAtPoint`, el audio se envía automáticamente al grupo del mezclador del mundo.

## Corrutinas e instrucciones yield

`Coroutine`, `MonoBehaviour.StartCoroutine` y los tipos `WaitFor*` carecen de clases de enlace. Para controlar cuándo se ejecuta una tarea, usa tus propios temporizadores en `Update` o una máquina de estados sencilla que actualices desde tu script.

## La mayor parte de UnityEngine.Rendering

Solo hay 9 tipos de Rendering enlazados. Son `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` y `SphericalHarmonicsL2`. Han desaparecido los enlaces de versiones anteriores para `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, los tipos de trazado de rayos de `UnityEngine.Experimental.Rendering` y otros. Solo puedes adjuntar un búfer de comandos a una cámara desde un script de mundo.

## API exclusivas de mundos

Estas API solo están definidas en el enlazador de mundos. Cuando las llamas desde un avatar o un objeto generable, se resuelven con implementaciones vacías.

| Grupo | API |
| --- | --- |
| Creación de objetos | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, constructores de texturas y texturas de renderizado, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Escritura del estado global | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, ajustes de sombras de `QualitySettings`, datos y enlaces de NavMesh |
| GPU y renderizado directo | `Graphics.Blit` y todas las sobrecargas de `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, los constructores de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Entradas y avatares | `Input`, `AvatarBuilder` |
| API de mundo de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Consulta la lista completa en [Miembros exclusivos de mundos](unity-surface.md#world-only-members), en la página API de UnityEngine.

## API del módulo que no puedes llamar

El módulo WASM del CCK y esta versión del juego difieren en algunas API. Por eso hay llamadas que compilan y, en todos los tipos de contenido, carecen de efecto o lanzan una excepción.

| API | Qué ocurre en la versión actual del juego |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` y los demás miembros) | El módulo lo declara, pero ningún enlazador define importaciones `CVRClone_*`. Todas las llamadas usan implementaciones vacías en mundos, objetos generables y avatares. `Create` devuelve un clon con el identificador `0` sin clonar nada. |
| `UnityEngine.PhysicsMaterial` y `PhysicMaterial` | El juego enlaza `PhysicsMaterial`, pero el módulo solo reconoce `PhysicMaterial`, el nombre de Unity 2022. El código que usa `PhysicsMaterial` no compila. Como el juego ya no enlaza `PhysicMaterial`, cada llamada a `PhysicMaterial` usa una implementación vacía. Para asignar un material de física, configúralo en el collider en el editor. Los scripts carecen de acceso para crear o modificar estos materiales. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Están enlazados y siempre lanzan `NotImplementedException`. Usa `LocalPlayer.CharacterController.SetPosition` y `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Están enlazados para mundos y siempre lanzan `NotImplementedException`. En objetos generables y avatares usan implementaciones vacías. |

## Nombres de Unity 2022 que el juego ya no enlaza

El módulo WASM del CCK se generó a partir de los enlaces que usaba el juego con Unity 2022 y todavía ofrece esos nombres. La versión actual del juego retiró ese conjunto de enlaces, por lo que 125 de esas funciones del anfitrión han desaparecido de ambos enlazadores. Si usas alguna, el script compila y se carga. En mundos, objetos generables y avatares, la llamada usa una implementación vacía y devuelve `0`, `false`, un vector con todos sus componentes a cero o un objeto con el identificador `0`, sin dar error. Tampoco están enlazados los nombres que introdujo Unity 6 para sustituir a varios de ellos (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`). La página de cada miembro en la [Referencia de tipos](/wasm/api/types/) indica que la llamada no hace nada. El [validador](../validator.mdx) también la señala.

| Miembro eliminado | Qué puedes usar |
| --- | --- |
| `Rigidbody.velocity` | Lee la velocidad con `rb.GetPointVelocity(rb.worldCenterOfMass)`. Cámbiala con `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` sigue funcionando. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Configura la amortiguación y la masa en el inspector, o usa `mass`, que sigue enlazado. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Usa `AddForce` y `bodyType`. Configura la amortiguación en el inspector. |
| `ArticulationBody.velocity` | Sin sustituto enlazado. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Compara los objetos directamente, usa `GetHashCode()` o lee `RaycastHit.collider`. |
| `PhysicMaterial` (todos sus miembros) | Asigna el material en el collider en el editor. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Sin sustituto enlazado. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` y algunas sobrecargas de `RaycastNonAlloc` y `GetRayIntersectionNonAlloc` | Usa las variantes que asignan memoria, como `Physics2D.Raycast` y `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` y `PointEffector2D` (sus miembros `drag` y `angularDrag`) | Sin sustituto enlazado. |
| `Light.shape`, `Light.cookieSize` | Configúralos en el inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Sin sustituto enlazado. |
| `OffMeshLink` (todos sus miembros), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Usa `NavMeshLink` de `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Configura el ajuste de línea y el espaciado entre pares de caracteres en el inspector. `SetText(string)` y `text` siguen funcionando. |
| `TMP_Asset` (`hashCode`, `instanceID`, `materialHashCode`), `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` (`spriteAsset` y `spriteIndex`), `TMP_TextInfo.Clear`, `ClearLineInfo` | Sin sustituto enlazado. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` con un `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Usa las demás sobrecargas del mismo miembro. |

## API con restricciones de acceso

Estas API están enlazadas, pero la comprobación del alcance limita las operaciones que puedes hacer con ellas.

`GameObject.Find` está enlazado para todos los tipos de contenido y puede devolver objetos de otro contenido. Esos objetos tienen el alcance `ExternalContent`, que permite leer sus datos. Para usar `Object.Destroy` o `DestroyImmediate`, el destino debe formar parte de tu contenido.

Los recursos de tipo prefab tienen el alcance `None`. Se deniegan todas las llamadas sobre una referencia a uno de esos recursos, incluidas las lecturas. La única forma de usar el recurso es mediante `Instantiate`, disponible solo para mundos.

## ScriptableObject

No es compatible. `ScriptableObject` solo aparece como tipo base referenciado y carece de una clase de enlace. El módulo no recibe los campos que contienen un `ScriptableObject`. Guarda los datos compartidos en clases con `[WasmSerialized]` en un `WasmBehaviour` o en campos normales de un comportamiento de configuración. Consulta [Serialización](../serialization.md).

## System.IO

El módulo carece de un sistema de archivos. Las importaciones de WASI tienen implementaciones vacías en `WasmStubs` que se comportan como indica la tabla.

| Importación | Comportamiento |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Devuelven `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Devuelven `0` sin producir datos |
| `environ_get`, `environ_sizes_get` | Devuelven `0` con una salida vacía |
| `clock_time_get` | Usa los relojes reales |
| `random_get`, `mono_wasm_browser_entropy` | Llenan el búfer con valores de `System.Random` |
| `sched_yield`, `poll_oneoff` | Devuelven `0` |

Para conservar datos en mundos, usa el [almacenamiento de archivos](../file-storage.md). Como `random_get` usa `System.Random`, sus valores aleatorios carecen de seguridad criptográfica.

## System.Net y sockets

No hay acceso directo a TCP, UDP ni HTTP. Para comunicarte con otros jugadores de la instancia, usa la API de [red](../networking.md). Los permisos de mundo `HttpApiAllowed` y `HttpAllowedDomains` existen, pero esta versión carece de una función del anfitrión para HTTP. Consulta [Permisos del mundo](../world-permissions.md).

## Procesos, P/Invoke y Reflection.Emit

| API | Estado |
| --- | --- |
| `System.Diagnostics.Process` | No puedes iniciar subprocesos. |
| `[DllImport]` | El módulo solo puede importar las funciones que define el enlazador de CVR. Las demás se resuelven con implementaciones vacías. |
| `System.Reflection.Emit` | Incompatible con las herramientas de compilación de NativeAOT. El proyecto generado también activa `IlcDisableReflection` salvo que habilites la reflexión en `CCKWasmProjectDescriptor`. Habilitarla aumenta considerablemente el tamaño del módulo. |

## Hilos y ejecución asíncrona

La configuración de Wasmtime tiene deshabilitados los hilos de WASM, por lo que `System.Threading.Thread` no puede iniciar un hilo real. El código con `Task` y `async` compila. Todo se ejecuta en el único hilo de la VM durante la llamada al evento que inició la tarea. Además, todos los enlaces de Unity y CVR lanzan `InvalidOperationException` si los llamas fuera del hilo principal.

## Eventos no permitidos

El anfitrión nunca despacha `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ni `OnConnectedToServer`. Consulta [Eventos](../events.md).

## Resumen

| Si quieres | Qué puedes usar |
| --- | --- |
| Leer o escribir un archivo | [Almacenamiento de archivos](../file-storage.md) (en mundos, requiere permiso) |
| Enviar datos a otros jugadores | [Red](../networking.md) |
| Leer las entradas del teclado o del mouse | `Input` en mundos o [Entrada de CVR](cvr-input.md) en cualquier tipo de contenido |
| Generar objetos durante la ejecución | `Instantiate`, solo en mundos |
| Consultar la identidad del usuario | `Player.GetUserId()` con el permiso de mundo `AccessUserIdentity` |
| Cargar un recurso durante la ejecución | Haz referencia al recurso al compilar |
| Ejecutar una tarea en otro hilo | No es posible |

## Véase también

[Enlaces de la API](bindings-surface.mdx) enumera todos los tipos y miembros enlazados. [API de UnityEngine](unity-surface.md) explica qué miembros están reservados a mundos y qué comprobaciones se aplican. [Permisos](../permissions.md) explica por qué una llamada puede lanzar una excepción aunque esté enlazada.
