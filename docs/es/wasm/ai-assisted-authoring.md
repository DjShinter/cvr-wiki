---
title: "Creación de scripts con ayuda de IA"
description: "Cómo usar Claude, Gemini, ChatGPT o un modelo local de Ollama para escribir scripts de WASM de CVR que compilen y funcionen, con las reglas del entorno aislado, un prompt de sistema y una lista de comprobación."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

Para que un asistente de IA escriba scripts de WASM de CVR que funcionen, explícale primero qué permite el entorno aislado. Dale el prompt de sistema y la lista de enlaces de la API de CVR que se incluyen abajo. Después, revisa el script con la lista de comprobación del final. Es habitual que falte `[ExternallyVisible]`, que el asistente aplique convenciones de VRChat o que use llamadas exclusivas de los mundos en scripts de objetos generables o avatares.

Los scripts de WASM de CVR se escriben en C#. NativeAOT los compila en un módulo `.wasm` que se ejecuta en [Wasmtime](https://wasmtime.dev) dentro del cliente de CVR. El anfitrión expone un conjunto reducido y bien definido de funciones. Los asistentes de IA suelen dar por hecho que toda la biblioteca base de .NET está disponible. Pueden escribir código que compila en un proyecto normal de C#, pero que el validador rechaza al compilar con el CCK o que no hace nada durante la ejecución.

## Dale al asistente las páginas en Markdown

Las herramientas de consulta web suelen devolver un resumen de la página renderizada y omitir los bloques de código. Pásale al asistente las copias en Markdown. Añade `.md` a la dirección de cualquier página (por ejemplo, https://cvr.wiki/wasm/api/cvr-input.md). Para consultar secciones completas, dale https://cvr.wiki/wasm/llms-full.txt y https://cvr.wiki/wasm/api/llms-full.txt. El índice de páginas está en https://cvr.wiki/llms.txt. Si vas a escribir un script para un objeto generable, la [Guía de scripts para objetos generables](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) es la referencia más breve. Indica qué miembros de Physics, Camera, Input y las API de CVR están disponibles e incluye un ejemplo funcional para lanzar un rayo.

## Qué debe saber la IA antes de escribir código

Pega el bloque en el prompt de sistema de tu herramienta. Usa las instrucciones del proyecto en Claude, el contexto de un Gem en Gemini, Custom Instructions en ChatGPT o `SYSTEM` en un Modelfile de Ollama.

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
    needs special treatment.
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

## Enlaces de la API de CVR en esta versión

> Esta referencia corresponde a CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Revísala cada vez que salga una versión nueva del CCK. En [Enlaces de la API](/wasm/api/bindings-surface/) encontrarás los de Unity, con los tipos exclusivos de los mundos señalados.

La mayor parte de la API es de Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D y los demás tipos se comportan como indica la documentación de Unity, salvo que los miembros exclusivos de los mundos no hacen nada en objetos generables ni en avatares. Las clases de abajo son las que añade CVR y por eso no aparecen en la documentación de Unity. Para el resto, indica al asistente que consulte la documentación de Unity.

Cada tabla muestra qué miembros existen, qué reciben y qué devuelven. Las páginas de cada API explican su funcionamiento en detalle. Dáselas al asistente antes de pedirle un script complejo.

### Comportamiento base y servicios del entorno de ejecución en el espacio de nombres `WasmScripting`

`WasmBehaviour` es la clase base de la que heredan tus scripts.

| Miembro | Firma | Notas |
|---|---|---|
| `[ExternallyVisible]` (atributo de método) | ninguna | Obligatorio en cualquier método público al que apunten eventos persistentes de Unity o `TriggerScriptEvent`. Si falta, la llamada no hace nada. |
| `[WasmSerialized]` (atributo de campo) | ninguna | Conserva el campo al guardar y cargar. Usa campos normales para el estado entre funciones de devolución de llamada. |

`Networking` es el bus de mensajes entre clientes que ejecutan el mismo contenido. Está disponible en mundos, objetos generables y avatares. Ninguna de sus llamadas comprueba el acceso, así que también funcionan en scripts de avatar.

| Miembro | Firma |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (evento asignable) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (reservado en la versión actual del juego, no devuelve ningún jugador real. Usa el [patrón del ID de red más bajo](/wasm/networking/#authority-patterns)) |
| `Ping` | propiedad `int` |
| `GetServerStartTime` | `() → long` (marca de tiempo Unix en ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enumeración con `Unreliable`, `UnreliableSequenced` y `Reliable` (los dos primeros se envían sin garantía de entrega) |

`BufferWriter` (una clase que implementa `IDisposable`) y `BufferReader` (un `ref struct`) empaquetan y desempaquetan los bytes de los mensajes. Consulta la referencia completa en [BufferReader y BufferWriter](/wasm/api/buffer-reader-writer/).

| Miembro | Firma |
|---|---|
| Constructor de `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` donde `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Constructor de `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` es una API exclusiva de los mundos que funciona de forma parecida a un almacén de pares clave-valor y requiere `WorldPermissions.FileStorageApiAllowed`. Los archivos se guardan en `ChilloutVR/WorldData/<worldId>/LocalStorage/` dentro de la carpeta de datos locales de la aplicación. En la versión actual del juego, crear un archivo también requiere `FileStorageReadRawFiles`. `ReadFile` lanza una excepción si no existe un archivo con ese nombre y `WriteFile` con un desplazamiento mayor que 0 añade los datos al final del archivo. Consulta [Almacenamiento de archivos](/wasm/file-storage/) para ver los detalles.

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

`WorldPermissions` solicita permisos al usuario durante la ejecución.

| Miembro | Firma |
|---|---|
| `CurrentPermissions` | estático, `WorldPermissions` (permisos concedidos en ese momento) |
| `Request` | `static (WorldPermissions permissions) → void` (una vez por sesión) |
| Campos: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB de forma predeterminada) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` indica al script en qué contexto se ejecuta. En `/wasm/permissions/` se explica qué significa cada contexto.

| Miembro | Firma |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, lo fija la directiva `CVR_SCRIPTING_CONTEXT_*` durante la compilación y no requiere una llamada al anfitrión) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (`Any` en mundos, `Self` en la copia de quien generó el objeto y `Other` en las demás copias, `None` en avatares en la versión actual del juego) |

### API del juego en el espacio de nombres `CVR`

`LocalPlayer` es una clase estática que representa a la persona que usa este cliente. Está disponible en mundos y objetos generables. En avatares funcionan `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` y los métodos de lectura de `CharacterController` porque no comprueban el acceso.

| Miembro | Firma |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (la cámara debe estar dentro de tu contenido) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` es una clase estática que controla el movimiento y la física del jugador local. Tiene unos 140 miembros. Puedes consultarlos todos en [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Miembro | Firma |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` y una sobrecarga sin rotación |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | consulta la página |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lectura y escritura de ajustes de marcha, vuelo, natación, salto, gravedad y contacto con el suelo | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` es una referencia a un jugador remoto o al jugador local.

| Miembro | Firma |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (requiere `AccessUserIdentity`) |
| `GetUsername` | `() → string` (sin requisito de permiso) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lanzan `NotImplementedException` en esta versión) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` y `Portal` son referencias a contenido de los usuarios. Los nombres de sus métodos de lectura siguen la convención `Get*()`.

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

`AvatarPoint` representa el punto de vista o de voz de un jugador. El punto de vista es hijo del hueso de la cabeza del avatar, así que su dirección hacia delante sigue la orientación del hueso y puede diferir de la cámara. Para apuntar con la mira, usa `Camera.main`. Consulta [la sección sobre AvatarPoint de Funciones del anfitrión de CVR](api/cvr-bindings.md#avatarpoint) para ver los detalles.

| Miembro | Firma |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` es la referencia al mundo actual y solo está disponible en mundos. En la versión actual del juego, todos sus miembros lanzan `NotImplementedException`. Captura la excepción si haces la llamada, o evita usar estos miembros.

| Miembro | Firma |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propiedad `string` |

`WorldSettings` es una clase estática exclusiva de los mundos.

| Miembro | Firma |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` es una clase estática que da acceso a la entrada del jugador en cualquier tipo de contenido. Los cambios hechos con `Set*` solo llegan al juego si se hacen desde la máquina virtual del mundo, dentro de `OnInputReady`. Consulta [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` y `CVRPortableCamera` siguen presentes en el CCK como implementaciones vacías. Estas versiones del CCK y del juego no exponen ninguno de sus miembros, así que evita usarlos. Consulta [CVRCamera](/wasm/api/cvr-camera/) para ver los detalles.

### `WasmScripting.ProxyExtensions`

| Miembro | Firma |
|---|---|
| `IsDestroyed` (extensión de `object`) | `() → bool` (devuelve true cuando un proxy de `UnityEngine.Object` apunta a un recurso destruido) |

Ahí están todos los enlaces específicos de CVR. Si la IA quiere usar una llamada que no aparece aquí, debe comprobar que pertenezca a la API estándar de UnityEngine o de `WasmScripting` (descrita arriba). Si la llamada es inventada, debe descartarla.

## Páginas que puedes darle a la IA

Estas son las referencias que conviene incluir en el contexto del asistente.

| Página | Qué puede consultar la IA |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Todas las funciones del anfitrión del módulo de importación `CVR`, organizadas por categoría. |
| `/wasm/api/unity-surface/` | Los cerca de 280 enlaces de la API de Unity que están disponibles. |
| `/wasm/api/not-exposed/` | Qué impide el entorno aislado. Sirve para evitar preguntas recurrentes, como por qué no funciona `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` y otros atributos. |
| `/wasm/events/` | Nombres y firmas exactos de los eventos de la enumeración `ScriptEvent`. |
| `/wasm/permissions/` | Qué API ofrece cada enlazador y cómo funcionan las comprobaciones de propietario y alcance. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` y otros permisos. |
| `/wasm/unity-events-rewiring/` | Cómo funciona `[ExternallyVisible]` y qué pasa cuando falta. |
| `/wasm/serialization/` | Cómo funciona `[WasmSerialized]` y qué estado se conserva solo durante la ejecución o también al guardar y cargar. |
| `/wasm/networking/` | Sobrecargas de `Networking.SendMessage`, ejemplos con `BufferWriter` y `BufferReader`, y tipos de envío. |
| `/wasm/api/buffer-reader-writer/` | Sintaxis exacta para empaquetar y desempaquetar mensajes. Las herramientas de IA tienden a inventar sobrecargas. |
| `/wasm/errors-and-debugging/` | Cada identificador del validador con su solución y cómo leer el registro del juego cuando un script compila pero falla. |
| `/wasm/examples/` y `/wasm/examples/ports/` | Ejemplos completos, incluidas conversiones de UdonSharp a WASM. |

Si tu herramienta puede consultar la web (Claude con WebFetch, Gemini con conexión a fuentes o ChatGPT con navegación), pídele que abra esas páginas para verificar lo que aprendió durante el entrenamiento.

## Ajustes para cada herramienta

### Claude

Las instrucciones a nivel de proyecto admiten bien el bloque de restricciones. Añade las URL en una sección «Referencias» dentro del mismo bloque. Activa WebFetch y dile a Claude que lea la página de enlaces de la API antes de responder preguntas sobre ella.

Claude tiende a añadir comentarios de documentación XML de varios párrafos. Pídele comentarios de una sola línea, sin cadenas de documentación ni bloques `<summary>`. Suele bastarle un ejemplo con `BufferWriter` y `BufferReader` para aplicar ese patrón.

### Gemini

Puedes usar un Gem con el bloque de restricciones. Gemini tiende a volver a proponer `System.Net.Http` antes que Claude, así que pídele que vuelva a consultar las fuentes cada pocos turnos. Consultar la URL pública de la documentación suele funcionar bien.

Gemini a veces confunde la clase `Player` de CVR con `VRCPlayerApi` de VRChat y mezcla sus métodos. Revisa esas llamadas desde el principio.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Pon el bloque de restricciones en Custom Instructions o en un proyecto. Los modelos de razonamiento (o1, o3) suelen planificar bien la tabla de etiquetas de mensajes. Pídeles que detallen el formato de los mensajes en la red antes de escribir el código. 4o funciona bien con scripts de un solo archivo. Si el diseño tiene varios comportamientos, dedica primero una ronda a planificarlo.

### Ollama y otros modelos locales

Pon el bloque de restricciones en `SYSTEM` en el Modelfile. Procura que sea breve, porque los modelos locales pierden el contexto antes. Para cualquier script que supere lo básico, evita los modelos de menos de unos 8.000 millones de parámetros.

En trabajos más grandes, divide la tarea en etapas. Primero delimita la API que vas a usar, luego escribe el código y al final revísalo. Cada etapa cabe en una ventana de contexto más pequeña que si pides las tres a la vez.

## Plantilla para el mensaje del usuario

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

Si le pides al modelo que enumere los enlaces de la API y espere tu confirmación antes de escribir, puedes detectar la mayoría de las API inventadas.

## Errores habituales de los asistentes de IA

El fallo silencioso más habitual es que falte `[ExternallyVisible]` en un método al que llama un Button. El código parece correcto, compila y se puede subir, pero los clics no hacen nada. Busca en el código que produjo la IA todos los destinos de `Button.onClick` y comprueba que tengan el atributo.

`UnityEngine.Input.GetKey(...)` solo está disponible en scripts de mundo. En objetos generables y avatares, usa `CVR.CVRInput.GetButtonDown(CVRButton.X)` o lee los ejes `CVRInput.Movement` y `Look`.

`System.IO.File`, `StreamReader` y `Path.Combine` no están disponibles. Para guardar datos, usa `WasmScripting.FileStorage`. Algunos asistentes inventan una función auxiliar `FileStorage.WriteAllText`. La API ofrece `WriteFile(name, Span<byte>)` y una sobrecarga con un `offset`. El enlazador tampoco expone `HttpClient` ni `UnityWebRequest`. En CVR, HTTP requiere un permiso de mundo que se describe en `/wasm/world-permissions/`.

Llenar el código de `async Task` no ayuda porque el módulo se ejecuta en un solo hilo. `async/await` funciona sin paralelismo y no puedes usar hilos de trabajo. `UnityEngine.Object.Find` y `GameObject.Find` están disponibles durante la ejecución, pero son lentos. Es preferible asignar las referencias en el inspector.

Las herramientas de IA entrenadas con UdonSharp de VRChat suelen generar llamadas y atributos como `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` y `SendCustomNetworkEvent`. Ninguno se aplica aquí. Consulta [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/) para convertirlos. Lo mismo ocurre con `override void Interact()`, el evento de interacción de VRChat, que no existe en WASM. Conecta un `CVRInteractable` al método mediante un UnityEvent y `[ExternallyVisible]`.

Los asistentes también suelen asumir que `[WasmSerialized]` conserva el estado durante la ejecución entre llamadas a métodos. El atributo solo interviene al guardar y cargar. Usa campos normales para el estado durante la ejecución.

## Qué comprobar antes de publicar

1. La clase es `public partial` y hereda de `WasmScripting.WasmBehaviour`.
2. Cada método al que apunta una escucha persistente de UnityEvent es `public`, tiene `[ExternallyVisible]` y su nombre coincide exactamente con el que figura en la conexión del inspector.
3. No hay importaciones de `System.IO`, `System.Net` ni `System.Reflection.Emit`, ni un uso intensivo de `System.Threading.Tasks`.
4. Cada llamada a una API de Unity o CVR tiene una entrada en `/wasm/api/cvr-bindings/` o `/wasm/api/unity-surface/`. Para hacer una revisión rápida, dale a la IA el script junto con las páginas de enlaces de la API y pídele que señale las llamadas que no pueda verificar.
5. El código de red usa `BufferWriter` y `BufferReader`. Al recibir un mensaje, comprueba que `sender` coincida con el origen esperado, como el jugador con autoridad por tener el ID de red más bajo, quien generó el objeto o un ID de destino.
6. `[WasmSerialized]` solo se aplica a los campos que necesitan conservarse al guardar y cargar. Los contadores y los arreglos selected[] quedan fuera.
7. No hay secretos escritos directamente en el código. El modelo de amenazas es el mismo que en Lua, ya que cada byte del script se envía a todos los clientes.

## Qué hacer si la IA se atasca

Muéstrale las implementaciones vacías del CCK que cita cada página de enlaces de la API (por ejemplo, `CVR.Player`). Ahí están las firmas reales de los métodos. Si hace falta, pídele un programa de prueba que solo use los dos o tres enlaces que te generan dudas y súbelo. Cuanto más pequeño sea el script, antes podrás aislar el problema.

Si falla el despacho de eventos, pega las líneas de `[RewireUnityEvents]` del registro de compilación para que la IA las revise. Si un botón se resalta al señalarlo pero nunca activa la llamada, el problema suele aparecer ahí.

Cuando un script compila pero falla en el juego, dale a la IA el archivo `Player.log`. La [sección para asistentes de IA de Errores de compilación y depuración](/wasm/errors-and-debugging/#for-ai-assistants) explica qué pasos seguir, dónde está el registro y qué líneas buscar.

Si una herramienta sigue atascada, prueba otra. Claude, Gemini y ChatGPT se atascan en problemas distintos. Otra herramienta puede detectar lo que la primera pasó por alto.

## Consulta también

[Inicio rápido](/wasm/quickstart/) explica cómo escribir un script a mano y [Creación de scripts](/wasm/authoring/) cubre todo el ciclo de vida. [Reconexión de eventos de Unity](/wasm/unity-events-rewiring/) explica cómo funciona `[ExternallyVisible]`, y [Permisos](/wasm/permissions/) describe qué API ofrece cada enlazador y cómo se comprueban el propietario y el alcance. [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/) orienta a los asistentes y a quienes vienen de VRChat. En [Ejemplos](/wasm/examples/) tienes patrones que puedes enseñar a la IA.
