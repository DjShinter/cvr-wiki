---
title: API no expuesta
description: API fuera del alcance de los scripts WASM de CVR en el CCK 4.0.3-Preview.2-WASM, efectos de las llamadas y alternativas disponibles.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

Un script de WASM solo puede acceder a los tipos de Unity que tienen una clase de enlace, a las funciones del anfitrión de `CVR` y a unas pocas implementaciones vacías de WASI. Las demás llamadas impiden compilar el script para el entorno de ejecución del módulo o se resuelven con una implementación vacía que pone a cero el resultado. A continuación se recogen las limitaciones más habituales y las alternativas disponibles en cada caso.

## Comportamiento de las llamadas a API no disponibles [#how-a-missing-api-behaves]

El acceso a la API se rige por una lista de elementos permitidos, de modo que una llamada solo funciona si el enlazador que corresponde al contenido define la importación. Esas definiciones proceden de las clases de enlace que se generan para Unity en `WasmScripting.Bindings.*` (véase [Enlaces de la API](bindings-surface.mdx)), de las funciones del anfitrión de `CVR` (véase [Funciones del anfitrión de CVR](cvr-bindings.md)) y de las implementaciones vacías de WASI y del entorno de ejecución en `WasmStubs`.

Antes de instanciar el módulo, `WasmVM.FillNonLinkedWithEmptyStubs` asigna una implementación vacía a cada importación que necesita el módulo y que el enlazador no define. La implementación pone a cero el resultado, por lo que la llamada devuelve `0`, `false`, una estructura con todos sus campos a cero o una cadena vacía, sin lanzar nunca una excepción. Si el resultado esperado es un objeto, la llamada devuelve el identificador `0`, que el módulo convierte en una referencia no nula porque solo `-1` representa una referencia nula. Por eso, una comprobación de nulidad no detecta que falta el objeto. Esto también ocurre cuando un script de avatar o de prop llama a una función exclusiva de mundos, que el enlazador de props no define. La página de la API de UnityEngine describe [los dos enlazadores](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

Este tipo carece de enlaces.

| Miembro | Disponibilidad y alternativas |
| --- | --- |
| `Application.platform`, `version`, `productName` | Estos miembros no están disponibles. Los símbolos `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` y `_WORLD` permiten distinguir el contexto al compilar mediante directivas de compilación condicional. |
| `Application.Quit`, `OpenURL` | Estos miembros no están disponibles porque el proceso está bajo el control de CVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Estos miembros no están disponibles. La alternativa es el [almacenamiento de archivos](../file-storage.md). |

## UnityEngine.Input (avatares y props) [#unityengineinput-avatars-and-props]

`Input` solo está enlazado para mundos, cuyos scripts pueden acceder a `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` y otros miembros relacionados. Mientras CVR bloquea las entradas, por ejemplo, cuando un menú tiene el foco, todos estos miembros devuelven `0`, `false` o una cadena vacía, según corresponda.

Como los scripts de avatar y de prop carecen de enlaces para `Input`, disponen de la API de [entrada de CVR](cvr-input.md) o de los componentes de interacción con UnityEvents persistentes (véase [Reconexión de eventos de Unity](../unity-events-rewiring.md)). La API de entrada de CVR también es la opción preferible en mundos, ya que `Input` no refleja de forma útil el estado de los botones de los mandos de VR.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Estos tipos carecen de enlaces.

| Tipo | Notas |
| --- | --- |
| `Screen` | CVR controla la ventana. |
| `PlayerPrefs` | En los mundos se dispone de [almacenamiento de archivos](../file-storage.md), mientras que los avatares y los props carecen de almacenamiento persistente. |
| `Resources.Load`, `AssetBundle` | Cada contenido solo puede cargar los recursos incluidos al subirlo. Las referencias a esos recursos se guardan en campos serializados. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

Esta API carece de enlaces, incluso para la estructura `Scene`, que sí se exponía en versiones anteriores. CVR se encarga de cargar las escenas de los mundos.

## Mezcladores de audio y AudioListener [#audio-mixers-and-audiolistener]

El juego ya no enlaza `AudioMixer`, `AudioMixerSnapshot` ni `AudioListener`. `AudioMixerGroup` solo aparece como valor de `AudioSource.outputAudioMixerGroup`, y solo se puede asignar si tanto la fuente de audio como el grupo pertenecen al contenido del script. Cuando se añade un `AudioSource` durante la ejecución o se reproduce un sonido con `AudioSource.PlayClipAtPoint`, el audio se dirige automáticamente al grupo del mezclador del mundo.

## Corrutinas e instrucciones yield [#coroutines-and-yield-instructions]

Como `Coroutine`, `MonoBehaviour.StartCoroutine` y los tipos `WaitFor*` carecen de clases de enlace, para controlar cuándo se ejecuta una tarea el script necesita gestionar sus propios temporizadores en `Update` o actualizar una máquina de estados sencilla.

## Disponibilidad limitada de UnityEngine.Rendering [#most-of-unityenginerendering]

Los únicos nueve tipos enlazados de UnityEngine.Rendering son `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` y `SphericalHarmonicsL2`. Con respecto a las versiones anteriores, se han retirado los enlaces de `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList` y `ScriptableCullingParameters`, así como los de los tipos de trazado de rayos de `UnityEngine.Experimental.Rendering`, entre otros. Solo los scripts de mundo pueden adjuntar un búfer de comandos a una cámara.

## API exclusivas de mundos [#world-only-apis]

El enlazador de mundos es el único que define estas API, por lo que las llamadas desde un script de avatar o de prop se resuelven con implementaciones vacías.

| Grupo | API |
| --- | --- |
| Creación de objetos | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, constructores de texturas de renderizado y todos los constructores de texturas salvo el de ocho argumentos de `Texture2D`, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Modificación del estado global | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, ajustes de sombras de `QualitySettings`, datos y enlaces de NavMesh |
| GPU y renderizado directo | `Graphics.Blit` y todas las sobrecargas de `Graphics.DrawMeshInstanced` salvo la de doce argumentos, cuyo último parámetro es `LightProbeProxyVolume`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, constructores de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Entradas y avatares | `Input`, `AvatarBuilder` |
| API de mundo de CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

La lista completa figura en el apartado [Miembros exclusivos de mundos](unity-surface.md#world-only-members) de la página de la API de UnityEngine.

## API del módulo no operativas [#in-the-module-but-not-callable]

Algunos miembros de la API no funcionan en ningún tipo de contenido debido a diferencias entre el módulo WASM del CCK y la compilación del juego.

| API | Comportamiento en la versión actual del juego |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` y los demás miembros) | Aunque el módulo declara el tipo, ninguno de los enlazadores define las importaciones `CVRClone_*`, así que tanto en mundos como en props y avatares todas las llamadas se resuelven con implementaciones vacías. `Create` devuelve un clon con el identificador `0` sin crear ningún clon. |
| `UnityEngine.PhysicsMaterial` | El juego enlaza `PhysicsMaterial`, el nombre de Unity 6, pero el módulo solo reconoce `PhysicMaterial`, el nombre de Unity 2022. Por eso, las referencias a `PhysicsMaterial` impiden compilar el script. La alternativa es `PhysicMaterial`: las importaciones de compatibilidad del juego redirigen esas llamadas a `PhysicsMaterial`. En mundos y props se puede usar `new PhysicMaterial()`, acceder a las propiedades de fricción y rebote y asignar el material a un colisionador del contenido al que pertenece el script. Véase [Nombres de Unity 2022](#unity-2022-names). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Aunque están enlazados, siempre lanzan `NotImplementedException`. Las alternativas son `LocalPlayer.CharacterController.SetPosition` y `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | En mundos, los miembros están enlazados, pero siempre lanzan `NotImplementedException`. En props y avatares, las llamadas se resuelven con implementaciones vacías. |

## Nombres de Unity 2022 [#unity-2022-names]

El módulo WASM del CCK se generó para Unity 2022 y por eso conserva nombres como `Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` y `OffMeshLink`, aunque el juego se ejecuta con Unity 6. Para mantener la compatibilidad, el juego registra en los enlazadores de mundos y de props las importaciones de `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, en `Assembly-CSharp.dll`. Estos nombres funcionan en mundos y props con las comprobaciones de acceso habituales. Los miembros `velocity`, `drag` y `angularDrag` corresponden a `linearVelocity`, `linearDamping` y `angularDamping` de Unity 6. La sección [Importaciones de compatibilidad](unity-surface.md#compatibility-imports) de la página de la API de UnityEngine recoge la lista completa y las equivalencias.

Algunas llamadas siguen sujetas a estas limitaciones.

| Situación | Comportamiento |
| --- | --- |
| El script usa un nombre de Unity 6, como `Rigidbody.linearVelocity`, `Rigidbody.linearDamping`, `Rigidbody.angularDamping`, `TMP_Text.textWrappingMode` o `PhysicsMaterial`. | Como el módulo no incluye ese miembro, el script no compila. El código debe usar el nombre de Unity 2022. |
| `TMP_TextInfo.Clear` o `ClearLineInfo` | Aunque ambos están enlazados, el juego solo comprueba el acceso y no borra ningún dato. |
| `Object.GetInstanceID` aplicado a un objeto de otro contenido | La llamada lanza `WasmAccessDeniedException` porque requiere el alcance `Self`. Con objetos de otro contenido se pueden comparar las referencias directamente o usar `GetHashCode()`. |
| Cualquiera de estos nombres en un script de avatar | La llamada lanza una excepción, como ocurre con todos los miembros sujetos a una comprobación de acceso. Véase [Permisos](../permissions.md). |
| Miembros de `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` o `PointEffector2D` en un prop | Las llamadas están enlazadas, pero el juego solo conserva estos componentes en mundos, por lo que los props no tienen instancias en las que realizar las llamadas. |

## API con restricciones de acceso [#things-that-exist-but-are-restricted]

La comprobación de alcance limita las operaciones que los scripts pueden realizar con estas API, aunque estén enlazadas.

`GameObject.Find` está enlazado para todos los tipos de contenido y puede devolver objetos ajenos al contenido del script. Esos objetos tienen el alcance `ExternalContent`, que permite leer sus datos, pero impide modificarlos. Para llamar a `Object.Destroy` o `DestroyImmediate`, el objeto de destino tiene que pertenecer al contenido del script.

Como los recursos de tipo prefab tienen el alcance `None`, se deniega cualquier llamada que utilice una referencia a ellos, incluso para leerlos. Solo se pueden usar mediante `Instantiate`, que está disponible exclusivamente en mundos.

## ScriptableObject [#scriptableobject]

Este tipo queda fuera de la API disponible. `ScriptableObject` solo aparece como tipo base al que se hace referencia y carece de clase de enlace, así que el módulo no recibe los campos que contienen un `ScriptableObject`. Los datos compartidos se pueden guardar en clases con `[WasmSerialized]` dentro de un `WasmBehaviour` o en campos normales de un comportamiento de configuración. La página de [serialización](../serialization.md) describe ambas opciones.

## System.IO [#systemio]

El módulo carece de sistema de archivos y resuelve las importaciones de WASI con las implementaciones vacías de `WasmStubs`, cuyo comportamiento se detalla en la tabla.

| Importación | Comportamiento |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Devuelven `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Devuelven `0` y no generan datos |
| `environ_get`, `environ_sizes_get` | Devuelven `0` y dejan vacía la salida |
| `clock_time_get` | Consulta los relojes reales |
| `random_get`, `mono_wasm_browser_entropy` | Llenan el búfer con valores generados por `System.Random` |
| `sched_yield`, `poll_oneoff` | Devuelven `0` |

Para conservar datos en mundos se dispone de [almacenamiento de archivos](../file-storage.md). Como `random_get` obtiene sus valores de `System.Random`, la entropía que proporciona no es apta para usos criptográficos.

## System.Net y sockets [#systemnet-and-sockets]

Como el módulo carece de acceso directo a TCP, UDP y HTTP, la comunicación con otros jugadores de la instancia se realiza mediante la API de [red](../networking.md). Aunque existen los permisos del mundo `HttpApiAllowed` y `HttpAllowedDomains`, esta versión carece de una función del anfitrión para HTTP. Ambos figuran en la página [Permisos del mundo](../world-permissions.md).

## Procesos, P/Invoke y Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Estado |
| --- | --- |
| `System.Diagnostics.Process` | El módulo no puede iniciar subprocesos. |
| `[DllImport]` | El módulo solo puede importar las funciones que define el enlazador de CVR, ya que las demás importaciones se resuelven con implementaciones vacías. |
| `System.Reflection.Emit` | Es incompatible con las herramientas de compilación de NativeAOT. Además, el proyecto generado activa `IlcDisableReflection` salvo que se habilite la reflexión en `CCKWasmProjectDescriptor`, lo que aumenta considerablemente el tamaño del módulo. |

## Hilos y ejecución asíncrona [#threads-and-async]

Como los hilos de WASM están deshabilitados en la configuración de Wasmtime, `System.Threading.Thread` no puede iniciar un hilo real. El código que utiliza `Task` y `async` compila, pero toda la ejecución tiene lugar en el único hilo de la VM mientras dura la llamada al evento que la inició. Además, una llamada a cualquier enlace de Unity o de CVR desde fuera del hilo principal provoca una excepción `InvalidOperationException`.

## Eventos no permitidos [#disallowed-events]

El anfitrión nunca despacha `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ni `OnConnectedToServer`. La página [Eventos](../events.md) describe el despacho de eventos.

## Resumen [#summary]

| Operación | API o alternativa |
| --- | --- |
| Leer o escribir un archivo | [Almacenamiento de archivos](../file-storage.md) (en mundos, requiere permiso) |
| Enviar datos a otros jugadores | [Red](../networking.md) |
| Leer las entradas del teclado o del mouse | `Input` en mundos y [Entrada de CVR](cvr-input.md) en cualquier tipo de contenido |
| Crear objetos durante la ejecución | `Instantiate` en mundos. Los avatares y los props carecen de esta opción |
| Consultar la identidad del usuario | `Player.GetUserId()` con el permiso del mundo `AccessUserIdentity` |
| Cargar un recurso durante la ejecución | Referencia al recurso en el momento de la compilación |
| Ejecutar una tarea en otro hilo | Operación no disponible |

## Documentación relacionada [#related]

El catálogo de [enlaces de la API](bindings-surface.mdx) enumera todos los tipos y miembros enlazados. La página [API de UnityEngine](unity-surface.md) describe los miembros exclusivos de mundos y sus protecciones, y la de [permisos](../permissions.md) explica por qué una llamada puede lanzar una excepción aunque esté enlazada.
