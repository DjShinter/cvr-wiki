---
title: "Creación de scripts con ayuda de IA"
description: "Reglas del entorno aislado, prompt de sistema listo para pegar y lista de comprobación para generar scripts de WASM de CVR que compilen y funcionen con Claude, Gemini, ChatGPT o un modelo local de Ollama."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Para que un asistente de IA pueda escribir scripts de WASM de CVR que funcionen, primero necesita saber qué permite el entorno aislado. Esta guía reúne el prompt de sistema y la referencia de la API específica de CVR que se le proporcionan al asistente, además de una lista para revisar el resultado. La mayoría de los fallos se deben a que falta `[ExternallyVisible]`, se aplican convenciones de VRChat o se usan llamadas exclusivas de los mundos en scripts de props o avatares.

NativeAOT genera a partir de los scripts de WASM de CVR, escritos en C#, un módulo `.wasm` que se ejecuta en [Wasmtime](https://wasmtime.dev) dentro del cliente de CVR. La API que expone el anfitrión es reducida y está bien delimitada, pero los asistentes de IA suelen dar por hecho que disponen de toda la biblioteca base de .NET. Así, pueden generar código que compila en un proyecto normal de C#, pero que el validador del CCK rechaza durante la compilación o que, al ejecutarse, no tiene efecto ni da error.

## Copias en Markdown para el asistente [#give-the-assistant-the-raw-pages]

Las herramientas de consulta web suelen resumir la página renderizada y omitir los bloques de código, por lo que conviene proporcionar al asistente las copias en Markdown. Se obtienen añadiendo `.md` a la dirección de cualquier página, como en https://cvr.wiki/wasm/api/cvr-input.md. Las secciones completas se pueden consultar en https://cvr.wiki/wasm/llms-full.txt y https://cvr.wiki/wasm/api/llms-full.txt, y el índice de páginas está en https://cvr.wiki/llms.txt. Para un script de prop, la [guía de scripts para props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) es la referencia más breve que reúne la información necesaria. Detalla qué miembros de Physics, Camera, Input y las API de CVR están disponibles e incluye un patrón funcional para lanzar rayos.

## Instrucciones de sistema para la IA [#what-the-ai-must-understand-before-it-writes-a-line]

El siguiente bloque se pega en el prompt de sistema, que corresponde a las instrucciones del proyecto en Claude, al contexto de un Gem en Gemini, a Custom Instructions en ChatGPT o a `SYSTEM` en un Modelfile de Ollama.

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable, animation events) MUST be public AND
   carry the [ExternallyVisible] attribute. Without it the call rewires
   to TriggerScriptEvent("X") at build time but the guest dispatcher has
   no entry for the name and the call silently no-ops.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are picked up by enum-name scan and do
   NOT need [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (Networking, FileStorage, WorldPermissions,
     BufferWriter, BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player, Avatar,
     Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   UnityEngine.Input works only in world scripts; prefer CVRInput.
7. State sync between clients is byte-oriented via Networking.SendMessage
   + Networking.OnReceiveMessage. Pack with BufferWriter, unpack with
   BufferReader, and dispatch by a leading byte tag. There is NO automatic
   field sync. A single message must stay under 8113 bytes.
   Networking.GetInstanceOwner() is a placeholder in the current game
   build and returns no real player, so never use it (or
   OnInstanceOwnerChange) to pick an authority. Every client picks the
   player with the lowest GetNetworkId() from Player.GetAllPlayers()
   instead; ids match on every client but the list order does not, so
   never assign roles by list position. In a prop the spawner
   (WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self) is the
   authority.
8. [WasmSerialized] persists private state across save/load — NOT runtime
   state between callbacks. Use plain fields for runtime state.
9. Worlds get the full API. Props and avatars link against a smaller
   surface: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object with handle 0); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. Each
   binding also checks owner and scope: you may only modify objects
   inside your own content root. Avatars: the current game build gives
   avatar scripts no owner context, so every member with an access check
   throws there, including transform.position, SetActive and
   GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
10. Authoritative documentation: https://cvr.wiki/wasm
    — fetch and read pages from there before answering API questions.
11. Most of the API is plain UnityEngine; defer to standard Unity
    documentation for those types (Camera, Mesh, NavMeshAgent, etc.).
    Only the CVR-specific surface listed in
    https://cvr.wiki/wasm/ai-assisted-authoring#cvr-specific-binding-surface-snapshot
    needs special treatment. Write the Unity 2022 member names the CCK
    module offers (Rigidbody.velocity, drag, angularDrag, PhysicMaterial,
    TMP_Text.enableWordWrapping); the game maps them to the Unity 6
    members. Unity 6 names such as linearVelocity, linearDamping or
    PhysicsMaterial do not compile.
12. Fetch pages as Markdown by adding .md to the address, for example
    https://cvr.wiki/wasm/prop-scripting.md. Rendered pages may come back
    summarized without code blocks.
13. Props: UnityEngine.Input is not bound (always 0/false) and OnMouse*
    events are never sent. Read clicks from CVRInput (InteractRight is the
    left mouse button or right trigger, GripRight the right mouse button or
    right grip). Aim with Camera.main, falling back to
    LocalPlayer.PlayerObject.GetViewPoint(). Gate input on
    WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK stub path that
backs every API call you produce.

If you can reach cvr.wiki (the validate_script tool on the MCP server at
https://cvr.wiki/api/mcp, or POST https://cvr.wiki/api/validate), check the
script with target set to world, prop or avatar, fix every error and check
again. If you cannot reach it (many AI sandboxes block outside sites), do
not keep retrying: give the user the script and ask them to paste it into
https://cvr.wiki/wasm/validator and send you any errors it shows. Tell the
user which content types the script is meant to work in. When the user says it compiles but does
not work in game, ask for Player.log (or Player-prev.log if they restarted)
and follow https://cvr.wiki/wasm/errors-and-debugging.md to read it.
```

## Enlaces de la API de CVR en esta versión [#cvr-specific-binding-surface-snapshot]

> Esta referencia corresponde al CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86), por lo que conviene volver a cotejarla con cada versión nueva del CCK. El catálogo de [enlaces de la API](/wasm/api/bindings-surface/) recoge los de Unity e identifica los tipos exclusivos de los mundos.

La mayor parte de la API procede de Unity, y tipos como Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material y Texture2D se comportan como indica su documentación, con la salvedad de que los miembros exclusivos de los mundos no tienen efecto en props ni en avatares. Las clases que se recogen a continuación son propias de CVR y, por tanto, quedan fuera de la documentación de Unity. Para el resto de la API, el asistente debe remitirse a la documentación de Unity.

Las tablas se limitan a enumerar los miembros y a indicar qué argumentos aceptan y qué valores devuelven. El funcionamiento se explica en la página de cada API, por lo que conviene incluir esas páginas en el contexto del asistente antes de solicitar un script complejo.

### Comportamiento base y servicios del entorno de ejecución en el espacio de nombres `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Los scripts heredan de la clase base `WasmBehaviour`.

| Miembro | Firma | Notas |
|---|---|---|
| `[ExternallyVisible]` (atributo de método) | ninguna | Un método público al que apunte un evento persistente de Unity o `TriggerScriptEvent` debe llevar el atributo para que la llamada tenga efecto. |
| `[WasmSerialized]` (atributo de campo) | ninguna | Conserva el valor del campo al guardar y cargar. El estado entre callbacks se mantiene en campos normales. |

`Networking` proporciona un bus de mensajes entre los clientes que ejecutan el mismo contenido. Está disponible en mundos, props y avatares, y todas sus llamadas funcionan también en scripts de avatar porque ninguna comprueba el acceso.

| Miembro | Firma |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (evento asignable) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (su implementación provisional no devuelve un jugador real en la versión actual del juego, por lo que se usa el [patrón del ID de red más bajo](/wasm/networking/#authority-patterns)) |
| `Ping` | propiedad `int` |
| `GetServerStartTime` | `() → long` (marca de tiempo Unix en ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enumeración con `Unreliable`, `UnreliableSequenced` y `Reliable` (los dos primeros modos envían los mensajes sin garantía de entrega) |

Para empaquetar los bytes de un mensaje se usa `BufferWriter` (una clase que implementa `IDisposable`) y, para desempaquetarlos, `BufferReader` (un `ref struct`). La página [BufferReader y BufferWriter](/wasm/api/buffer-reader-writer/) recoge la referencia completa.

| Miembro | Firma |
|---|---|
| Constructor de `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` con la restricción `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Constructor de `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` funciona de forma parecida a un almacén de pares clave-valor y solo está disponible en mundos con el permiso `WorldPermissions.FileStorageApiAllowed`. Los archivos se guardan en `ChilloutVR/WorldData/<worldId>/LocalStorage/`, dentro de la carpeta de datos locales de la aplicación. En la versión actual del juego también se requiere `FileStorageReadRawFiles` para crear un archivo. Si el nombre indicado no corresponde a un archivo existente, `ReadFile` lanza una excepción, y si se llama a `WriteFile` con un desplazamiento mayor que 0, los datos se añaden al final del archivo. La página de [almacenamiento de archivos](/wasm/file-storage/) describe estos casos en detalle.

| Miembro | Firma |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Durante la ejecución, el script puede solicitar permisos al usuario mediante `WorldPermissions`.

| Miembro | Firma |
|---|---|
| `CurrentPermissions` | `WorldPermissions` estático (permisos concedidos en ese momento) |
| `Request` | `static (WorldPermissions permissions) → void` (una vez por sesión) |
| Campos: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (valor predeterminado de 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Los scripts pueden consultar su contexto de ejecución mediante `WasmUtils`. El significado de cada contexto se explica en `/wasm/permissions/`.

| Miembro | Firma |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, determinado al compilar por el símbolo del preprocesador `CVR_SCRIPTING_CONTEXT_*`, sin llamar al anfitrión) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` en mundos, `Self` en la copia de quien generó el prop y `Other` en las demás copias, y `None` en avatares en la versión actual del juego) |

### API del juego en el espacio de nombres `CVR` [#cvr-namespace-game-side-surface]

`LocalPlayer` es una clase estática que representa al jugador que ejecuta el cliente y está disponible en mundos y props. En avatares solo funcionan `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` y los métodos de lectura de `CharacterController`, ya que son los únicos miembros que no comprueban el acceso.

| Miembro | Firma |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (la cámara debe pertenecer al mismo contenido que el script) |
| `Respawn` | `() → void` |

La clase estática `LocalPlayer.CharacterController` controla el movimiento y la física del jugador local. La referencia de [LocalPlayer.CharacterController](/wasm/api/character-controller/) enumera sus aproximadamente 140 miembros.

| Miembro | Firma |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` y una sobrecarga sin rotación |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | firmas en la página de referencia |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lectura y ajuste de parámetros de marcha, vuelo, natación, salto, gravedad y contacto con el suelo | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` permite referirse tanto al jugador local como a un jugador remoto.

| Miembro | Firma |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (requiere `AccessUserIdentity`) |
| `GetUsername` | `() → string` (no requiere permiso) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (ambos lanzan `NotImplementedException` en la versión actual del juego) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` y `Portal` permiten referirse al contenido de los usuarios, y los nombres de sus métodos de lectura siguen la convención `Get*()`.

| Miembro | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (estáticos) | `() → Avatar[]` | `() → Prop[]` | no aplica |
| `GetCurrentAvatar` / `GetCurrentProp` (estáticos) | `() → Avatar` | `() → Prop` | no aplica |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | propiedad `Spawner → Player` |
| `GetName` / `GetContentId` | ambos `() → string` | ambos `() → string` | no aplica |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | igual | propiedades `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | no aplica | no aplica | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | no aplica | no aplica | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | no aplica | no aplica | `() → bool` |
| `Destroy` | no aplica | `() → void` | no aplica |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | no aplica |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | ambos | ambos | no aplica |

`AvatarPoint` representa el punto de vista o el punto de voz de un jugador. Como el punto de vista es hijo del hueso de la cabeza del avatar, su eje delantero sigue la orientación del hueso y no coincide necesariamente con la de la cámara. Para apuntar con la mira se usa `Camera.main`. El comportamiento se detalla en la [sección AvatarPoint de Funciones del anfitrión de CVR](api/cvr-bindings.md#avatarpoint).

| Miembro | Firma |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` representa el mundo actual y solo está disponible en mundos. En la versión actual del juego, todos sus miembros lanzan `NotImplementedException`, por lo que hay que capturar la excepción si se llama a alguno de ellos o prescindir de esas llamadas.

| Miembro | Firma |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propiedad `string` |

`WorldSettings` es una clase estática que solo está disponible en mundos.

| Miembro | Firma |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

La clase estática `CVRInput` da acceso a las entradas del jugador desde cualquier tipo de contenido. El juego solo recibe los cambios de `Set*` cuando se aplican desde la máquina virtual del mundo, dentro de `OnInputReady`. La página de [CVRInput](/wasm/api/cvr-input/) describe su funcionamiento.

| Miembro | Firma |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (y sus variantes `Last*` y `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` cada uno |
| Enumeración `CVRButton` (indicadores, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` y `CVRPortableCamera` siguen en el CCK como implementaciones vacías. Como estas versiones del CCK y del juego carecen de enlaces para sus miembros, conviene prescindir de ellos. La página de [CVRCamera](/wasm/api/cvr-camera/) explica el alcance de esta limitación.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Miembro | Firma |
|---|---|
| `IsDestroyed` (método de extensión de `object`) | `() → bool` (devuelve true si el proxy de `UnityEngine.Object` apunta a un recurso destruido) |

Las tablas abarcan toda la API específica de CVR. Fuera de ese conjunto, cualquier llamada que proponga el asistente debe pertenecer a la API estándar de UnityEngine o de `WasmScripting` descrita antes. Si la llamada no existe en ninguna de ellas, el asistente debe descartarla.

## Páginas de referencia para el asistente [#urls-to-feed-the-ai-or-have-it-fetch]

Estas páginas son las que más conviene incluir en la ventana de contexto del asistente.

| Página | Contenido de la referencia |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Catálogo por categorías de todas las funciones del anfitrión del módulo de importación `CVR`. |
| `/wasm/api/unity-surface/` | Parte de la API de Unity que se expone a los scripts, con unos 280 enlaces. |
| `/wasm/api/not-exposed/` | Restricciones del entorno aislado. Consultarlas evita tener que explicar varias veces por qué no funciona una llamada como `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | Referencia de atributos como `[WasmSerialized]` y `[ExternallyVisible]`. |
| `/wasm/events/` | Nombres y firmas exactos de los eventos definidos en la enumeración `ScriptEvent`. |
| `/wasm/permissions/` | Distribución de la API entre los enlazadores y reglas de las comprobaciones de propietario y alcance. |
| `/wasm/world-permissions/` | Referencia de permisos como `FileStorageApiAllowed` y `AccessUserIdentity`. |
| `/wasm/unity-events-rewiring/` | Funcionamiento de `[ExternallyVisible]` de principio a fin, incluido el efecto de omitir el atributo. |
| `/wasm/serialization/` | Funcionamiento de `[WasmSerialized]` y distinción entre el estado que solo se mantiene durante la ejecución y el que se conserva al guardar y cargar. |
| `/wasm/networking/` | Sobrecargas de `Networking.SendMessage`, patrones de uso de `BufferWriter` y `BufferReader`, y tipos de envío. |
| `/wasm/api/buffer-reader-writer/` | Sintaxis exacta para empaquetar y desempaquetar mensajes, útil porque los asistentes de IA tienden a inventar sobrecargas. |
| `/wasm/errors-and-debugging/` | Solución para cada identificador del validador e indicaciones para leer el registro del juego cuando un script compila pero falla. |
| `/wasm/examples/` y `/wasm/examples/ports/` | Ejemplos de patrones en uso, incluidas adaptaciones de UdonSharp a WASM. |

Si el asistente puede consultar la web (Claude con WebFetch, Gemini con consulta de fuentes o ChatGPT con navegación), se le indica que abra estas páginas y base la respuesta en ellas en lugar de recurrir a sus datos de entrenamiento.

## Configuración por herramienta [#tool-specific-notes]

### Claude [#claude]

Las instrucciones del proyecto son un buen lugar para el bloque de restricciones, con las URL en una sección «Referencias» del mismo bloque. Con WebFetch activado, se puede indicar a Claude que lea la página de enlaces de la API antes de responder preguntas sobre ella.

Como Claude tiende a generar comentarios de documentación XML de varios párrafos, conviene pedirle comentarios de una sola línea, sin cadenas de documentación ni bloques `<summary>`. Suele bastar con un ejemplo de `BufferWriter` y `BufferReader` para que aplique bien ese patrón.

### Gemini [#gemini]

El bloque de restricciones funciona en un Gem, aunque Gemini vuelve a proponer `System.Net.Http` antes que Claude. Por eso conviene indicarle que vuelva a consultar las fuentes cada pocos turnos. La URL pública de la documentación suele funcionar bien como fuente.

Conviene comprobar pronto las llamadas relacionadas con jugadores, porque Gemini a veces confunde la clase `Player` de CVR con `VRCPlayerApi` de VRChat y acaba mezclando sus métodos.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

El bloque de restricciones va en Custom Instructions o en un proyecto. Los modelos de razonamiento (o1, o3) suelen resolver bien la planificación de la tabla de etiquetas de mensajes, por lo que conviene pedirles que detallen el formato de transmisión antes de escribir el código. 4o funciona bien con scripts de un solo archivo, aunque los diseños largos con varios comportamientos se benefician de una fase previa de planificación.

### Ollama y otros modelos locales [#ollama--local-models]

El bloque de restricciones va en `SYSTEM` dentro del Modelfile y conviene que sea breve, porque los modelos locales pierden el contexto antes. Para scripts que superen lo básico, se desaconsejan los modelos de menos de unos 8000 millones de parámetros.

En trabajos más amplios conviene delimitar primero la API que se va a usar, escribir después el código y revisarlo en una tercera fase. Cada fase requiere una ventana de contexto menor que la que necesitan las tres juntas.

## Plantilla para el mensaje del usuario [#a-user-message-prompt-template]

```text
Goal: <one sentence>

Required behaviour:
- <bullet>

Constraints:
- WasmBehaviour, partial class.
- Methods called from UI buttons must carry [ExternallyVisible].
- All cross-client state via Networking.SendMessage with byte-tag protocol;
  validate sender on receive.
- No reflection, no IO, no Threading.

Output:
- The .cs file(s) ready to drop into Assets/.
- A short table of the message tags this script defines.

Before writing, list the bindings (which APIs from /wasm/api/*) and events
(from /wasm/events/) you'll use, and ask me to confirm.
```

Pedir al modelo que enumere los enlaces de la API y espere una confirmación antes de escribir permite detectar la mayoría de las llamadas inventadas.

## Errores habituales de los asistentes de IA [#common-pitfalls-ai-assistants-fall-into]

El fallo silencioso más frecuente se produce cuando un método llamado por un componente Button carece de `[ExternallyVisible]`. El código parece correcto y el script compila y se puede subir, pero el botón no responde al pulsarlo. Para detectar el problema, se localizan en el código generado todos los métodos asociados a `Button.onClick` y se comprueba que lleven el atributo.

`UnityEngine.Input.GetKey(...)` solo está enlazado para scripts de mundo. En props y avatares se usa `CVR.CVRInput.GetButtonDown(CVRButton.X)` o se leen los ejes `CVRInput.Movement` y `Look`.

Como `System.IO.File`, `StreamReader` y `Path.Combine` no están disponibles, los datos persistentes se guardan mediante `WasmScripting.FileStorage`. Algunos asistentes inventan una función auxiliar llamada `FileStorage.WriteAllText`, aunque para escribir archivos solo existe `WriteFile(name, Span<byte>)`, con una sobrecarga que admite un `offset`. El enlazador tampoco expone `HttpClient` ni `UnityWebRequest`. En CVR, el acceso a HTTP depende de un permiso del mundo descrito en `/wasm/world-permissions/`.

El uso generalizado de `async Task` no aporta ventajas porque el módulo se ejecuta en un solo hilo. Aunque `async/await` funciona, no proporciona paralelismo y los hilos de trabajo no están disponibles. `UnityEngine.Object.Find` y `GameObject.Find` están enlazados y se pueden llamar durante la ejecución, pero son lentos y se desaconseja su uso. Las referencias asignadas en el Inspector funcionan mejor.

Las herramientas de IA entrenadas con UdonSharp de VRChat suelen generar llamadas y atributos como `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` y `SendCustomNetworkEvent`, ninguno de los cuales se puede usar aquí. La referencia para adaptar ese código es [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/). Lo mismo ocurre con `override void Interact()`, el evento de interacción de VRChat, que no existe en WASM. En CVR se conecta un `CVRInteractable` al método mediante un UnityEvent y se marca el método con `[ExternallyVisible]`.

Los asistentes también suelen dar por hecho que `[WasmSerialized]` mantiene el estado entre llamadas a métodos. El atributo solo interviene al guardar y cargar, mientras que el estado durante la ejecución se mantiene en campos normales.

## Lista de comprobación antes de publicar [#verification-checklist-before-you-ship]

1. La clase se declara como `public partial` y hereda de `WasmScripting.WasmBehaviour`.
2. Cada método asociado a una escucha persistente de UnityEvent es `public` y lleva `[ExternallyVisible]`. Los nombres configurados en el Inspector coinciden exactamente con los del script.
3. El script no importa `System.IO`, `System.Net` ni `System.Reflection.Emit`, ni recurre de forma intensiva a `System.Threading.Tasks`.
4. Cada llamada a una API de Unity o CVR tiene su entrada en `/wasm/api/cvr-bindings/` o `/wasm/api/unity-surface/`. Para una revisión rápida, se puede dar a la IA el script junto con esas páginas y pedirle que señale las llamadas que no pueda verificar.
5. El código de red usa `BufferWriter` y `BufferReader` y, al recibir un mensaje, comprueba que `sender` coincida con el origen esperado, como el jugador con autoridad por tener el ID de red más bajo, quien generó el prop o un ID de destino.
6. `[WasmSerialized]` se reserva para los campos cuyo valor debe conservarse al guardar y cargar, por lo que se excluyen los contadores y los arreglos selected[].
7. El script no contiene secretos incrustados en el código. El modelo de amenazas es el mismo que en Lua, puesto que todos los clientes reciben cada byte del script.

## ¿Qué hacer si el asistente de IA no logra resolver el problema? [#what-to-do-when-the-ai-is-stuck]

Las implementaciones vacías del CCK que cita cada página de enlaces de la API (por ejemplo, `CVR.Player`) contienen las firmas reales de los métodos, por lo que conviene facilitárselas al asistente. Si eso no basta, se le puede pedir un script de prueba que use solo los dos o tres enlaces dudosos y subirlo al juego. Cuanto más pequeño sea el script, antes se podrá aislar el problema.

Si falla el despacho de eventos, se pueden pegar en la conversación con el asistente las líneas de `[RewireUnityEvents]` del registro de compilación para que las revise. Ese registro suele revelar el problema cuando un botón se resalta al pasar el puntero por encima pero nunca activa la llamada.

Si el script compila pero no se comporta como se espera en el juego, conviene proporcionar al asistente el archivo `Player.log`. La [sección para asistentes de IA de Errores de compilación y depuración](/wasm/errors-and-debugging/#for-ai-assistants) describe el procedimiento e indica dónde encontrar el registro y qué líneas buscar.

Si una herramienta sigue sin resolver el problema, conviene probar otra. Claude, Gemini y ChatGPT tienen limitaciones distintas, por lo que una segunda revisión puede detectar lo que la primera pasó por alto.

## Páginas relacionadas [#see-also]

[Inicio rápido](/wasm/quickstart/) explica cómo escribir un script a mano, y [Creación de scripts](/wasm/authoring/) abarca su ciclo de vida completo. [Reconexión de eventos de Unity](/wasm/unity-events-rewiring/) detalla el funcionamiento de `[ExternallyVisible]`, mientras que [Permisos](/wasm/permissions/) describe cómo se reparte la API entre los enlazadores y cómo se comprueban el propietario y el alcance. [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/) sirve de referencia tanto al asistente como a quienes vienen de VRChat, y [Ejemplos](/wasm/examples/) reúne patrones que el asistente puede aprender.
