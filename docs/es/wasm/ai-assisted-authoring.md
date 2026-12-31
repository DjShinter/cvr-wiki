---
title: "Creación de scripts con ayuda de IA"
description: "Entorno aislado, prompt de sistema y lista de comprobación para que Claude, Gemini, ChatGPT o modelos locales escriban WASM de CVR que compile y funcione."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

Los asistentes de IA pueden escribir scripts de WASM para CVR si desde el principio conocen los límites del entorno aislado. Para ello, se les proporciona el prompt de sistema y la referencia de la API específica de CVR que aparecen a continuación. Después se revisa el resultado con la lista de comprobación del final de la página. La mayoría de los fallos se deben a unos pocos problemas recurrentes, como la ausencia de `[ExternallyVisible]`, el uso de patrones propios de VRChat y las llamadas exclusivas de los mundos en scripts de props o avatares.

Los scripts de WASM de CVR se escriben en C# y se compilan de antemano en un módulo WebAssembly que el juego ejecuta en un entorno aislado. La API disponible para el script es reducida y está bien definida. Los asistentes de IA suelen dar por hecho que tienen acceso a toda la biblioteca de .NET y a toda la API de Unity. Por eso generan código que compila en un proyecto normal de C#, pero falla al compilar con el CCK o no tiene ningún efecto durante la ejecución.

## Páginas en formato Markdown para el asistente [#give-the-assistant-the-raw-pages]

Las herramientas de consulta web suelen devolver un resumen de la página renderizada y omitir los bloques de código. Conviene proporcionar al asistente las copias en Markdown. Basta con agregar `.md` a la dirección de la página (por ejemplo, https://cvr.wiki/wasm/api/cvr-input.md). Para consultar secciones completas están https://cvr.wiki/wasm/llms-full.txt y https://cvr.wiki/wasm/api/llms-full.txt, y el índice de páginas (https://cvr.wiki/llms.txt) permite localizar el resto. Para un script de prop, la [Guía de scripts de props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) es la referencia concisa que reúne la información necesaria sobre la disponibilidad de cada miembro de Physics, Camera, Input y las API de CVR, además de un patrón funcional de lanzamiento de rayos.

## Requisitos que debe conocer la IA antes de escribir código [#what-the-ai-must-understand-before-it-writes-a-line]

El siguiente bloque se incorpora al prompt de sistema, ya sea en las instrucciones del proyecto de Claude, en el contexto de un Gem de Gemini, en Custom Instructions de ChatGPT o en `SYSTEM` de un Modelfile de Ollama.

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable Method Call actions) MUST be public,
   take no argument or one int/float/string/bool/Object, AND carry the
   [ExternallyVisible] attribute. Without it the call rewires to
   TriggerScriptEvent("X") at build time, but the script has no entry
   for the name and the call silently does nothing. Animation events
   cannot call a script: the game strips all but a few built-in ones.
   Name the event CustomTrigger and put a CVRInteractable on the
   Animator's object with an On Custom Trigger action doing a Method
   Call instead.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are found by their names and do NOT need
   [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (FileStorage, WorldPermissions, BufferWriter,
     BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player,
     Avatar, Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - Networking and SendType are in CVR in the game but in WasmScripting
     in the CCK copy Unity compiles against: always add both
     `using CVR;` and `using WasmScripting;` and never write either
     namespace out.
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   StartCoroutine, Invoke, InvokeRepeating and the WaitFor* types are
   not in the build either; run timers from Update.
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
8. Private fields set in the inspector need [SerializeField], as in
   Unity. [WasmSerialized] on a private field is not shown in the
   inspector; it only carries the value the field holds in the editor
   at build time. Neither attribute is a save system, and neither is
   needed for runtime state between callbacks; use plain fields for
   that, and FileStorage (worlds only) to keep data between visits.
9. Worlds get the full API. Props and avatars get a smaller set of
   calls: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object that is not real); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. AddComponent<T>() with one of your
   own WasmBehaviour classes throws in every content type in the current
   game build (it only works in the CCK's test mode in Unity), so put
   that script on its object in Unity, unticked, and set enabled = true
   instead. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. The game
   also checks what each call may touch: you may only modify objects
   inside your own world, prop or avatar. Avatars: the current game build
   gives avatar scripts no owner, so almost every Unity call throws
   there, including transform.position, SetActive and GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
   Catch Exception and read e.GetBaseException().Message. Never catch a
   specific type: Release builds turn every game error into
   WasmRemoteException, Debug builds wrap every exception,
   WasmRemoteException is missing from the CCK copy Unity compiles
   against, and catch (WasmAccessDeniedException) does not compile in
   the WASM build.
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
14. Unity compiles every script too, against the CCK's own copy of the
    API and without the WASM build's implicit usings, so write out
    `using System;`, `using System.Linq;` and the rest. CVR.CVRUtils
    (CrashVM) exists only in the WASM build; keep it inside
    #if CVR_SCRIPTING_ENVIRONMENT.
15. Testing: Unity's Play Mode treats every object as the script's own
    and every script as the owner, so access errors, avatar throws and
    the AddComponent failure never show there; test in the game. In the
    current game build Build & Test does not spawn props (the HUD shows
    "Loading local test prop" and nothing appears), so a prop must be
    uploaded and spawned. Build & Test content exists only on the user's
    own client and a test world runs offline, so networking and
    owner-only code need uploaded content and a second client.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK type that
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

## API específica de CVR (referencia de la versión actual) [#cvr-specific-binding-surface-snapshot]

> Esta referencia corresponde a CCK 4.0.3-Preview.2-WASM (módulo de WASM 0.0.86), por lo que conviene volver a comprobarla con cada versión nueva del CCK. La parte de Unity figura en [Enlaces de la API](/wasm/api/bindings-surface/), donde se indican los tipos exclusivos de los mundos.

La mayor parte de la API procede de Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D y los demás tipos se comportan como describe la documentación de Unity, salvo que los miembros exclusivos de los mundos no tienen efecto en props ni en avatares. Las clases que se presentan a continuación son las que añade CVR y, por tanto, no aparecen en la documentación de Unity. Para el resto, los asistentes de IA pueden consultar la documentación de Unity. Las tablas permiten comprobar la existencia de cada miembro, los argumentos que recibe y el valor que devuelve. Las páginas de cada API explican su uso en detalle y conviene facilitárselas al asistente antes de que escriba código complejo.

### Espacio de nombres `WasmScripting`: comportamiento base y servicios del entorno de ejecución [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` es la clase base de la que heredan los scripts.

| Miembro | Firma | Notas |
|---|---|---|
| `[ExternallyVisible]` (atributo de método) | Ninguna | Obligatorio en los métodos públicos a los que apuntan los eventos persistentes de Unity o `TriggerScriptEvent`. Sin él, la llamada no tiene efecto. |
| `[WasmSerialized]` (atributo de campo) | Ninguna | Transfiere a la build el valor de un campo privado en el editor sin mostrarlo en el Inspector. Para los campos que se configuran allí se usa `[SerializeField]`. No sirve como sistema de guardado ni para mantener el estado durante la ejecución. |

`BufferWriter` (una clase, `IDisposable`) y `BufferReader` (una estructura `ref struct`) empaquetan y desempaquetan los bytes de los mensajes. La referencia completa está en [BufferReader y BufferWriter](/wasm/api/buffer-reader-writer/).

| Miembro | Firma |
|---|---|
| `BufferWriter` constructor | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` con `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` constructor | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` es una API exclusiva de los mundos que funciona de forma similar a un almacén de pares clave-valor y requiere `WorldPermissions.FileStorageApiAllowed`. Los archivos se encuentran en `ChilloutVR/WorldData/<worldId>/LocalStorage/`, dentro de la carpeta local de datos de aplicaciones. En la versión actual del juego, la creación de un archivo requiere también `FileStorageReadRawFiles`. Si el archivo no existe, `ReadFile` lanza una excepción, y `WriteFile` con un desplazamiento mayor que 0 agrega los datos al final del archivo completo. Los detalles están en [Almacenamiento de archivos](/wasm/file-storage/).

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
| `CurrentPermissions` | static `WorldPermissions` (permisos concedidos en ese momento) |
| `Request` | `static (WorldPermissions permissions) → void` (como máximo una solicitud por cada carga del mundo, véase [Permisos del mundo](/wasm/world-permissions/)) |
| Campos: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB de forma predeterminada) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` indica al script el contexto en el que se ejecuta. En `/wasm/permissions/` se explica el significado de cada contexto. Las excepciones que lanza el juego llegan como `WasmRemoteException` a una build Release y encapsuladas en otra excepción a una build Debug. Por ello se captura `Exception` y se consulta `GetBaseException()` ([Excepciones en el script](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Miembro | Firma |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, determinado al compilar por la directiva `CVR_SCRIPTING_CONTEXT_*`, sin llamadas al juego) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (mundos: `Any`, props: `Self` para quien generó el prop y `Other` para los demás, avatares: `None` en la versión actual del juego) |

### Espacio de nombres `CVR`: API del juego [#cvr-namespace-game-side-surface]

`Networking` permite intercambiar mensajes entre los clientes que ejecutan el mismo contenido. En el juego, tanto esta clase como `SendType` pertenecen al espacio de nombres `CVR`, pero la versión del CCK con la que compila Unity los mantiene en `WasmScripting`, de modo que hacen falta las dos directivas `using`. Funciona en mundos, props y avatares, incluidos los scripts de avatar, aunque la copia del avatar de quien lo lleva no puede enviar mensajes a las demás copias ([Red](/wasm/networking/#avatar-scripts)).

| Miembro | Firma |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (evento al que se puede asignar un manejador) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (implementación vacía en la versión actual del juego: no devuelve un jugador real, por lo que se usa el [patrón del ID de red más bajo](/wasm/networking/#authority-patterns)) |
| `Ping` | propiedad `int` |
| `GetServerStartTime` | `() → long` (devuelve 0 en la versión actual del juego) |
| `GetServerUptime` | `() → long` (en la versión actual del juego, la hora Unix actual en ms según el reloj del propio jugador) |
| `SendType` | enumeración: `Unreliable`, `UnreliableSequenced`, `Reliable` (los dos primeros usan envío sin garantía de entrega) |

`LocalPlayer` (estática) representa al jugador que ejecuta este cliente. Está disponible en mundos y props. En avatares solo funcionan los miembros `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` y los métodos de lectura de `CharacterController`.

| Miembro | Firma |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (la cámara debe estar dentro del contenido al que pertenece el script) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (estática) controla el movimiento y la física del jugador local. Tiene unos 140 miembros, todos enumerados en [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Miembro | Firma |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` y una sobrecarga sin rotación |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | Véase la página |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lectura y escritura de los ajustes de desplazamiento a pie, vuelo, natación, salto, gravedad y suelo | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` es una referencia a un jugador remoto o al jugador local.

| Miembro | Firma |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (requiere `AccessUserIdentity`) |
| `GetUsername` | `() → string` (sin restricciones de permiso) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lanzan una excepción en esta versión. Se captura `Exception`, no `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` y `Portal` son referencias a contenido de los usuarios y los nombres de sus miembros siguen la convención `Get*()`.

| Miembro | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (estático) | `() → Avatar[]` | `() → Prop[]` | No se aplica |
| `GetCurrentAvatar` / `GetCurrentProp` (estático) | `() → Avatar` | `() → Prop` | No se aplica |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | propiedad `Spawner → Player` |
| `GetName` / `GetContentId` | ambos `() → string` | ambos `() → string` | n/a |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | igual | propiedades `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | No se aplica | No se aplica | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | No se aplica | No se aplica | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | No se aplica | No se aplica | `() → bool` |
| `Destroy` | No se aplica | `() → void` | No se aplica |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | No se aplica |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | ambos | ambos | n/a |

`AvatarPoint` representa el punto de vista o de voz de un jugador. El punto de vista es hijo del hueso de la cabeza del avatar, de modo que su dirección frontal sigue la del hueso y no coincide necesariamente con la de la cámara. Para apuntar con la mira se usa `Camera.main`. En el [apartado AvatarPoint de la API de CVR](api/cvr-bindings.md#avatarpoint) se explican los detalles.

| Miembro | Firma |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` es la referencia al mundo actual y solo está disponible en mundos. En la versión actual del juego, todos sus miembros lanzan excepciones en los scripts de mundo (en el registro aparece `NotImplementedException`, pero el script recibe una `WasmRemoteException`, encapsulada en el caso de una build Debug). Conviene capturar `Exception` o evitar llamar a esos miembros.

| Miembro | Firma |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propiedad `string` |

`WorldSettings` es una clase estática y exclusiva de los mundos.

| Miembro | Firma |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (estática) permite leer las entradas del jugador en cualquier tipo de contenido. Las sustituciones de entradas mediante `Set*` solo llegan al juego desde un script de mundo, dentro de `OnInputReady`. Véase [CVRInput](/wasm/api/cvr-input/).

| Miembro | Firma |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (y las variantes `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` cada uno |
| Enumeración `CVRButton` (indicadores, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` y `CVRPortableCamera` solo existen en la versión del CCK con la que compila Unity. Ninguna de ellas está en la API con la que se compila el script, por lo que un script que las mencione compila en Unity pero falla al compilar con el CCK (`CS0246` o `CS0103`, o `CS0234` si se escribe `CVR.CVRCamera`). Se puede recurrir a `Camera.main` y a las cámaras del propio contenido (véase [Cámaras de CVR](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` detiene intencionalmente los scripts del contenido. Solo existe en la build de WASM, por lo que debe quedar dentro de `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Miembro | Firma |
|---|---|
| `IsDestroyed` (método de extensión de `object`) | `() → bool` (devuelve true cuando se ha destruido el objeto al que apunta una referencia. Con `obj == null` se realiza la misma comprobación) |

Estas son todas las API específicas de CVR. Cualquier otra llamada que proponga el asistente tiene que pertenecer a la API estándar de UnityEngine o de `WasmScripting` descrita antes. Si la llamada es inventada, debe descartar su uso.

## Direcciones de consulta para la IA [#urls-to-feed-the-ai-or-have-it-fetch]

Las siguientes páginas contienen referencias que merece la pena incluir en la ventana de contexto del asistente.

| Página | Contenido de la referencia para la IA |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Todos los miembros de la API de CVR, organizados por categorías. |
| `/wasm/api/unity-surface/` | Funcionamiento de la API de Unity en los scripts: qué objetos puede modificar un script según a quién pertenezcan, qué tipos y miembros son exclusivos de los mundos, qué límites de seguridad se aplican y qué nombres de Unity 2022 se deben usar. |
| `/wasm/api/types/` | Una página por tipo con todos los miembros enlazados y los tipos de contenido en que funcionan, por ejemplo `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Restricciones del entorno aislado. Evita tener que explicar repetidamente por qué no funciona `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]`, etc. |
| `/wasm/events/` | Nombres y firmas exactos de los eventos. |
| `/wasm/permissions/` | Qué llamadas pueden realizar los mundos, props y avatares y a qué objetos pueden acceder. |
| `/wasm/world-permissions/` | Cómo solicitar al jugador `AccessUserIdentity`, `FileStorageApiAllowed` y la cuota de almacenamiento, y cómo actuar si concede solo parte de lo solicitado. |
| `/wasm/unity-events-rewiring/` | Funcionamiento completo de `[ExternallyVisible]` y efecto de omitir el atributo. |
| `/wasm/serialization/` | Funcionamiento de `[WasmSerialized]` y valores del Inspector que llegan al script. |
| `/wasm/networking/` | Sobrecargas de `Networking.SendMessage`, patrones de uso de `BufferWriter` y `BufferReader` y tipos de envío. |
| `/wasm/api/buffer-reader-writer/` | Sintaxis exacta para empaquetar y desempaquetar mensajes (los asistentes de IA tienden a inventar sobrecargas). |
| `/wasm/errors-and-debugging/` | Soluciones para cada identificador del validador y cómo consultar el registro del juego cuando un script compila pero falla. |
| `/wasm/examples/` y `/wasm/examples/ports/` | Ejemplos de patrones en uso, incluidas conversiones de UdonSharp a WASM. |

Si la herramienta puede consultar la web (Claude con WebFetch, Gemini con consulta de fuentes o ChatGPT con navegación), conviene pedirle que abra estas páginas en lugar de recurrir a sus datos de entrenamiento.

## Configuración por herramienta [#tool-specific-notes]

| Herramienta | Ubicación del bloque de restricciones | Aspectos que conviene vigilar |
| --- | --- | --- |
| Claude | Instrucciones del proyecto, con las URL en una sección «Referencias» del mismo bloque. Conviene activar WebFetch y pedirle que consulte la página de enlaces de la API antes de responder preguntas sobre ella. | Suele escribir comentarios de documentación XML extensos. Es preferible pedirle comentarios de una sola línea, sin bloques `<summary>`. Con un ejemplo de `BufferWriter` y `BufferReader` suele aplicar bien esos patrones. |
| Gemini | Un Gem. La consulta de fuentes a partir de la URL pública de la documentación suele ser fiable. | Vuelve a recurrir a `System.Net.Http` con mayor rapidez, de modo que conviene hacer que consulte las fuentes cada pocos turnos. También confunde la clase `Player` de CVR con `VRCPlayerApi` de VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions o un proyecto. | Los modelos de razonamiento suelen planificar bien las tablas de etiquetas de mensajes, por lo que conviene pedir el formato de transmisión antes de que escriban código. 4o funciona bien con scripts de un solo archivo. Los diseños más complejos se benefician de una fase previa de planificación. |
| Ollama y otros modelos locales | `SYSTEM` del Modelfile. El bloque debe ser breve, porque los modelos locales pierden el contexto antes. | Para scripts que vayan más allá de lo básico se desaconsejan los modelos de menos de unos 8 000 millones de parámetros. Conviene dividir las tareas grandes en fases (planificación de la API disponible, escritura y revisión) que quepan en ventanas de contexto más pequeñas. |

## Plantilla de prompt para el mensaje del usuario [#a-user-message-prompt-template]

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

Si se pide al modelo que enumere los enlaces de la API y espere una confirmación antes de escribir, es posible detectar la mayoría de las API que inventa.

## Errores habituales de los asistentes de IA [#common-pitfalls-ai-assistants-fall-into]

El fallo silencioso más habitual es la ausencia de `[ExternallyVisible]` en un método asociado a un componente Button. El código parece correcto, compila y se puede subir, pero al pulsar el botón no ocurre nada. Conviene localizar en el código generado todos los métodos a los que apunta `Button.onClick` y comprobar que llevan el atributo.

`UnityEngine.Input.GetKey(...)` solo está enlazado para scripts de mundo. En props y avatares se utiliza `CVR.CVRInput.GetButtonDown(CVRButton.X)` o se leen los ejes `CVRInput.Movement` y `Look`.

`System.IO.File`, `StreamReader` y `Path.Combine` no están disponibles. Para conservar datos se recurre a `WasmScripting.FileStorage`, que solo funciona en scripts de mundo. Algunos asistentes inventan una función auxiliar llamada `FileStorage.WriteAllText`, aunque solo existe `WriteFile(name, Span<byte>)` (además de una sobrecarga con un `offset`). Tampoco están disponibles `HttpClient` ni `UnityWebRequest`. En la versión actual del juego no hay una API de HTTP para scripts y el permiso de HTTP del mundo simplemente se guarda.

El uso generalizado de `async Task` no supone ninguna ventaja, porque los scripts se ejecutan en un solo hilo. `async/await` funciona, pero no proporciona paralelismo y no se dispone de hilos de trabajo. `GameObject.Find` y `Transform.Find` están enlazados (la familia de métodos `FindObjectOfType` no lo está), pero las búsquedas son lentas. Las referencias asignadas en el Inspector funcionan mejor.

Las herramientas de IA entrenadas con UdonSharp de VRChat generan construcciones como `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` y `SendCustomNetworkEvent`, que no se pueden utilizar aquí. La referencia para convertir ese código es [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/). Lo mismo ocurre con `override void Interact()`, el evento de interacción de VRChat, que no existe en WASM. En su lugar, se conecta un `CVRInteractable` al método mediante un UnityEvent y se marca el método con `[ExternallyVisible]`.

Otro error frecuente de los asistentes es suponer que `[WasmSerialized]` conserva el estado durante la ejecución entre llamadas a métodos o que lo guarda entre visitas. Solo transfiere a la build el valor de un campo privado en el editor. El estado durante la ejecución se mantiene en campos normales y los datos que deben conservarse entre visitas se guardan mediante `FileStorage`.

## Lista de comprobación antes de publicar [#verification-checklist-before-you-ship]

1. La clase se declara como `public partial` y hereda de `WasmScripting.WasmBehaviour`.
2. Todos los métodos a los que apuntan las escuchas persistentes de UnityEvent son `public` y llevan `[ExternallyVisible]`. Las conexiones del Inspector coinciden exactamente con los nombres del script.
3. No hay importaciones de `System.IO`, `System.Net` ni `System.Reflection.Emit`, ni un uso intensivo de `System.Threading.Tasks`.
4. Cada llamada a una API de Unity o CVR tiene su miembro correspondiente en la página del tipo dentro de `/wasm/api/types/` o en `/wasm/api/cvr-bindings/`. Para una revisión rápida, se puede proporcionar a la IA el script con esas páginas en el contexto y pedirle que señale las llamadas que no pueda verificar.
5. El código de red utiliza `BufferWriter` y `BufferReader` y, al recibir un mensaje, comprueba que `sender` sea el origen esperado (el jugador con autoridad por tener el ID de red más bajo, quien generó el prop, un ID de destino, etc.) y verifica la longitud del mensaje antes de leerlo.
6. Los campos privados que se configuran en el Inspector llevan `[SerializeField]` y ni los contadores ni los arreglos selected[] llevan `[WasmSerialized]`.
7. No hay secretos incrustados en el código. El modelo de amenazas es el mismo que en Lua, ya que todos los clientes reciben cada byte del script.
8. Ningún script agrega una clase propia de tipo `WasmBehaviour` mediante `AddComponent<T>()`, que lanza una excepción en la versión actual del juego. El script está en su objeto en Unity, con la casilla desmarcada si debe comenzar desactivado, y se activa por código con `enabled = true`.
9. Las pruebas se han realizado en el juego además de en Play Mode de Unity. Un mundo se prueba con Build & Test, un prop se sube y se genera (Build & Test no genera props en la versión actual del juego), y las funciones de red o exclusivas del propietario se prueban con el contenido subido y un segundo cliente.

## ¿Qué hacer si la IA no logra resolver el problema? [#what-to-do-when-the-ai-is-stuck]

Para los tipos de CVR (por ejemplo, `CVR.Player`), conviene proporcionar al asistente la página de la API de CVR, que contiene las firmas exactas. Para los miembros de Unity se proporciona la página del tipo correspondiente, que indica si el miembro está enlazado y contiene enlaces a la documentación de Unity. Si eso no basta, se puede pedir un pequeño programa de prueba que solo utilice los dos o tres enlaces de la API que generan dudas y subirlo al juego. Cuanto más pequeño sea el script, más rápido se podrá localizar el problema.

Si falla el despacho de eventos, se pueden proporcionar a la IA las líneas de `[RewireUnityEvents]` del registro de compilación para que las analice. Si un botón se resalta al pasar el puntero por encima pero nunca activa la llamada, el problema suele quedar reflejado en ese registro.

Cuando un script compila pero no se comporta como se espera en el juego, conviene facilitar a la IA el archivo `Player.log` del juego. El [apartado para asistentes de IA de Errores de compilación y depuración](/wasm/errors-and-debugging/#for-ai-assistants) explica el procedimiento, cómo localizar el registro y qué líneas buscar.

Si una herramienta sigue sin resolver el problema, se puede probar otra. Claude, Gemini y ChatGPT tienen limitaciones distintas y una segunda revisión suele permitir avanzar.

## Páginas relacionadas [#see-also]

[Inicio rápido](/wasm/quickstart/) explica cómo escribir un script a mano y [Creación de scripts](/wasm/authoring/) abarca todo su ciclo de vida. [Reconexión de eventos de Unity](/wasm/unity-events-rewiring/) detalla el funcionamiento de `[ExternallyVisible]` y [Permisos](/wasm/permissions/) explica qué llamadas puede realizar cada tipo de contenido y a qué objetos puede acceder. [Equivalencias de UdonSharp](/wasm/udonsharp-mapping/) sirve de referencia tanto a los asistentes como a las personas que vienen de VRChat, y [Ejemplos](/wasm/examples/) reúne patrones que puede aprender la IA.
