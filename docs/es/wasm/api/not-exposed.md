---
title: API no expuesta
description: "Funciones no disponibles en WASM de ChilloutVR, efectos al usarlas (error de compilación, llamada sin efecto o excepción) y alternativas."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

Los scripts de WASM solo tienen acceso a los tipos enlazados de Unity, la API de ChilloutVR y C# puro. Esta página recoge las limitaciones más habituales, lo que ocurre al intentar usar las API afectadas y las alternativas disponibles.

## Comportamiento de las llamadas a API no disponibles [#how-a-missing-api-behaves]

Unity compila el script con la API completa de Unity, por lo que el editor acepta funciones que el juego no ofrece. El resultado depende del tipo de limitación.

| Limitación | Resultado |
| --- | --- |
| El tipo o miembro no existe en la API de la build (`Application`, `StartCoroutine`, `FindObjectOfType` y los demás que figuran en esta página) | La compilación falla con CS0103, CS0117, CS0246 o CS1061, aunque Unity haya compilado el script |
| El miembro existe, pero es exclusivo de mundos y el script pertenece a un prop o avatar | Compila, pero no hace nada. Devuelve 0, `false`, una estructura con todos sus campos a cero, `null` (también para cadenas y arreglos devueltos por miembros de Unity) o una referencia que no corresponde a un objeto real |
| El miembro existe, pero el juego no lo admite | Lanza una excepción o no hace nada en ningún tipo de contenido (véase [API del módulo no operativas](#in-the-module-but-not-callable)) |

La [Referencia de la API](index.md#when-a-call-does-not-work-where-you-are) explica cada resultado y los mensajes de error.

## Application, Screen, PlayerPrefs y carga de recursos [#application-screen-playerprefs-and-loading]

Ninguna de estas API está enlazada y el código que las utiliza impide generar la build.

| API | Alternativa |
| --- | --- |
| `Application.platform`, `version`, `productName` | Usar compilación condicional con `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` o `_AVATAR`, o llamar a `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Operaciones no disponibles. El juego controla el proceso |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Almacenamiento de archivos](../file-storage.md) en mundos. Los props y avatares carecen de almacenamiento |
| `Screen`, `Cursor` | No están disponibles. El juego controla la ventana |
| `Resources.Load`, `AssetBundle` | Guardar referencias a los recursos en los campos del script. El contenido solo puede cargar recursos que se incluyeron al subirlo |
| `SceneManager`, `Scene` | No están disponibles. El propio juego carga las escenas de los mundos |

## Búsqueda de objetos [#finding-objects]

`GameObject.Find(string)` funciona en mundos y props y busca entre los objetos activos de todas las escenas cargadas. Por tanto, puede devolver objetos de contenido ajeno, cuyos datos se pueden leer, pero no modificar. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` y `DontDestroyOnLoad` no existen en la build. Se pueden guardar referencias a los objetos necesarios en campos o buscar entre los descendientes de la raíz del contenido propio mediante `Transform.Find` y `GetComponentsInChildren<T>()`.

## Entradas en props y avatares [#input-in-props-and-avatars]

`UnityEngine.Input` es exclusivo de mundos. En props y avatares, todas las lecturas compilan y devuelven `0`, `false` o `null` en el caso de `Input.inputString`. Para leer los controles del jugador se dispone de la API de [entrada de CVR](cvr-input.md), que funciona en todos los tipos de contenido, o de componentes de interacción con UnityEvents (véase [Reconexión de eventos de Unity](../unity-events-rewiring.md)).

## Mezcladores de audio y AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` y `AudioListener` carecen de enlaces. `AudioMixerGroup` solo aparece como valor de `AudioSource.outputAudioMixerGroup` y para asignarlo es necesario que tanto la fuente de audio como el grupo pertenezcan al contenido propio. Los componentes `AudioSource` que añade un script de mundo durante la ejecución y el que utiliza `AudioSource.PlayClipAtPoint` dirigen el audio a la salida de efectos de sonido del mundo.

## Corrutinas e Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` y los tipos `WaitFor*` no existen en la build. Para ejecutar tareas a intervalos determinados, se puede gestionar un temporizador en `Update` o actualizar allí una pequeña máquina de estados.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Disponibilidad limitada de UnityEngine.Rendering [#most-of-unityenginerendering]

Hay nueve tipos enlazados de `UnityEngine.Rendering`: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` y `SphericalHarmonicsL2`. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` y los tipos de trazado de rayos no están enlazados. Solo los scripts de mundo pueden adjuntar un búfer de comandos a una cámara.

## API exclusivas de mundos [#world-only-apis]

Estas API existen, pero solo están disponibles para scripts de mundo. En avatares y props las llamadas compilan y no hacen nada.

| Grupo | API |
| --- | --- |
| Creación de objetos | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, constructores de texturas de renderizado, todos los constructores de texturas salvo el de ocho argumentos de `Texture2D`, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Estado compartido | Métodos de escritura de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, métodos de escritura de los ajustes de sombras de `QualitySettings`, datos y enlaces de NavMesh |
| GPU y renderizado directo | `Graphics` (salvo una sobrecarga de `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, los constructores de `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Ajustes de fuentes de audio | Métodos de escritura de `AudioSource.priority` y `AudioSource.spatialize` (la lectura funciona en props) |
| Entradas y avatares | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

La lista completa figura en [Miembros exclusivos de mundos](unity-surface.md#world-only-members).

## API del módulo no operativas [#in-the-module-but-not-callable]

Estos nombres solo existen en uno de los dos entornos donde se compila el script o existen en ambos, pero no funcionan en el juego.

| API | Comportamiento en la versión actual del juego |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` y los demás miembros) | Existe en la build, pero no en Unity, por lo que un script que lo utiliza no compila en Unity. Tampoco tiene implementación en el juego, así que todas las llamadas carecen de efecto y `Create` devuelve una referencia que no corresponde a un clon real |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Existen en Unity, pero no en la build, por lo que falla la compilación de la build. Véase [Cámaras de CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` y los demás miembros) | Existe en la build, pero no en Unity. Ningún miembro tiene implementación y todos devuelven `null` o `0` sin hacer nada |
| `CVR.CVRUtils.CrashVM()` | Existe en la build, pero no en Unity, por lo que la llamada debe quedar dentro de `#if CVR_SCRIPTING_ENVIRONMENT`. En el juego sí funciona e interrumpe todos los scripts del mundo del que forma parte o de esa copia del prop o avatar en el cliente local hasta que se vuelve a cargar el contenido (véase [Límites](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | La clase existe en Unity, pero no con ese nombre en la build, por lo que la compilación de la build falla. Se debe capturar `Exception` |
| `UnityEngine.PhysicsMaterial` | La compilación de la build falla. Se debe usar el nombre de Unity 2022, `PhysicMaterial`, que funciona en mundos y props (véase [Nombres de Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Siempre lanzan una excepción. El juego registra `NotImplementedException`, pero el script recibe una excepción con el mensaje `The method or operation is not implemented.` (un error de acceso en avatares), por lo que se debe capturar `Exception`. Las alternativas son `LocalPlayer.CharacterController.SetPosition` y `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Son exclusivos de scripts de mundo, donde siempre lanzan la misma excepción por falta de implementación, por lo que se debe capturar `Exception`. En props y avatares, `GetCurrentWorld` devuelve una referencia que no corresponde a un objeto real, y `Name` y `ContentId` lanzan `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Devuelve un objeto de jugador que no corresponde a un jugador real (véase [Red](../networking.md)) |
| `AudioSource.SetSpatializerFloat` | No hace nada en ningún tipo de contenido y devuelve `false`. La lectura con `GetSpatializerFloat` sigue funcionando. Para ajustar el sonido 3D se dispone de `spatialBlend`, `spread`, `minDistance` y `maxDistance` |
| `GameObject.AddComponent<T>()` con una clase propia derivada de `WasmBehaviour` | Lanza una excepción en mundos y props. Funciona en el modo Play Mode de Unity, por lo que el fallo solo se detecta al probarlo en el juego. El comportamiento se puede añadir al objeto en Unity y activar cuando haga falta con `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Véase [Atributos disponibles](available-attributes.md) |

## Nombres de Unity 2022 [#unity-2022-names]

El módulo WASM del CCK se generó a partir de Unity 2022, por lo que ofrece los nombres antiguos (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` y otros), aunque el juego se ejecuta con Unity 6. El juego dirige las llamadas a los miembros correspondientes de Unity 6, de modo que `velocity`, `drag` y `angularDrag` controlan `linearVelocity`, `linearDamping` y `angularDamping`. Funcionan en mundos y props con las restricciones habituales de acceso al contenido propio. La sección [Nombres de Unity 2022](unity-surface.md#unity-2022-names) de la página de la API de UnityEngine recoge la lista completa.

| Situación | Resultado |
| --- | --- |
| El script utiliza un nombre de Unity 6, como `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` o `PhysicsMaterial` | La compilación de la build falla. Se debe usar el nombre de Unity 2022 |
| `TMP_TextInfo.Clear` o `ClearLineInfo` | La llamada se ejecuta sin borrar ningún dato |
| `Object.GetInstanceID` aplicado a un objeto de contenido ajeno | Lanza una excepción, porque requiere contenido propio. Los objetos se pueden comparar con `==` o se puede usar `GetHashCode()` |
| Cualquiera de estos nombres en un script de avatar | Lanza una excepción, como ocurre con todos los miembros sujetos a una comprobación de acceso |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` o `PointEffector2D` en un prop | Los miembros existen, pero el juego solo conserva estos componentes en mundos, de modo que no hay instancias en los props sobre las que realizar las llamadas |

## API enlazadas con restricciones [#bound-but-restricted]

Estas API funcionan dentro de ciertos límites. `Object.Destroy` y `DestroyImmediate` requieren que el objeto sea contenido propio. Las llamadas sobre objetos de contenido ajeno permiten leer sus datos, pero no modificarlos. Las llamadas que usan un recurso de tipo prefab que no está en una escena se rechazan, incluso si solo leen datos o utilizan `Instantiate`. Para generar copias en un mundo, se puede mantener un objeto de plantilla desactivado en la escena del mundo e instanciarlo.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject y Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` compila, pero no tiene miembros enlazados, por lo que un script no puede leer los datos de un recurso de tipo ScriptableObject. Los ajustes compartidos se pueden guardar en clases `[Serializable]` `partial` o en un comportamiento de configuración (véase [Serialización](../serialization.md#your-own-classes-and-structs)). `Gizmos` existe para que el código de `OnDrawGizmos` compile, pero ninguna llamada a `Gizmos` hace nada en el juego.

## Acceso a archivos, red y sistema [#files-network-and-system-access]

El script no tiene acceso al sistema de archivos. `System.IO` compila, pero ninguna operación llega al disco. Para guardar datos en mundos se dispone de la API de [almacenamiento de archivos](../file-storage.md). Tampoco hay acceso a la red, excepto mediante la API de [red](../networking.md) entre copias del script. No se pueden usar sockets ni HTTP. Existen los permisos del mundo `HttpApiAllowed` y `HttpAllowedDomains`, pero la versión actual del juego carece de una API HTTP que permita utilizarlos.

`DateTime.UtcNow` y `Stopwatch` consultan relojes reales. Los valores aleatorios que el entorno de ejecución solicita al sistema, como los de `Guid.NewGuid()`, `RandomNumberGenerator` y las semillas predeterminadas, proceden de un generador que no es criptográficamente seguro, por lo que no se deben usar para datos secretos. Para escribir mensajes en el registro del juego se utiliza `Debug.Log`.

| API | Estado |
| --- | --- |
| `System.Diagnostics.Process` | No hay acceso a procesos |
| `[DllImport]` | Compila, pero al llamar al método se lanza `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). No hay código nativo al que llamar |
| `System.Reflection.Emit` | El compilador que utiliza el CCK no lo admite. La reflexión normal está desactivada salvo que se habilite en `CCKWasmProjectDescriptor`, lo que aumenta considerablemente el tamaño del módulo |
| `System.Threading.Thread`, `Task`, `async` | Compilan, pero el script solo dispone de un hilo, por lo que nada se ejecuta en paralelo. Todas las llamadas a Unity y CVR deben hacerse desde el hilo principal |

## Eventos que nunca se ejecutan [#events-that-never-run]

El juego nunca llama a `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ni `OnConnectedToServer` en un `WasmBehaviour`. La página [Eventos](../events.md) recoge los que sí se ejecutan.

## Resumen [#summary]

| Operación | API o alternativa |
| --- | --- |
| Leer o escribir un archivo | [Almacenamiento de archivos](../file-storage.md) (en mundos, requiere permiso del jugador) |
| Enviar datos a otros jugadores | [Red](../networking.md) |
| Leer entradas del teclado, mouse o mandos | [Entrada de CVR](cvr-input.md) en todos los tipos de contenido, `Input` en mundos |
| Generar objetos durante la ejecución | `Instantiate` con un objeto de plantilla de la escena en mundos. Los props y avatares carecen de esta opción |
| Esperar antes de realizar una acción | Un temporizador en `Update` |
| Consultar la identidad del jugador | `Player.GetUserId()` con el permiso del mundo `AccessUserIdentity` |
| Cargar un recurso durante la ejecución | Guardar una referencia al recurso en un campo antes de compilar la build |
| Ejecutar tareas en otro hilo | Operación no disponible |

## Documentación relacionada [#related]

El catálogo de [enlaces de la API](bindings-surface.mdx) enumera todos los tipos y miembros enlazados. La página [API de UnityEngine](unity-surface.md) describe los miembros exclusivos de mundos y sus límites, y la de [permisos](../permissions.md) explica por qué una llamada enlazada puede lanzar una excepción.
