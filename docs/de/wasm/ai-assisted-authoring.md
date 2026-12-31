---
title: "KI-gestützte Skripterstellung"
description: "Mit Claude, Gemini, ChatGPT oder lokalen Modellen lauffähige und kompilierbare ChilloutVR-WASM-Skripte erstellen: Sandbox-Regeln, Systemprompt, Checkliste."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

KI-Assistenten können CVR-WASM-Skripte erstellen, wenn ihnen vorab die Grenzen der Sandbox bekannt sind. Als Grundlage dienen der folgende Systemprompt und die Übersicht der CVR-spezifischen API. Das Ergebnis lässt sich anhand der Checkliste am Ende prüfen. Die meisten Fehler in KI-generierten Skripten haben wenige typische Ursachen: ein fehlendes `[ExternallyVisible]`, aus VRChat übernommene Muster und Aufrufe in Prop- oder Avatar-Skripten, die nur in Welten funktionieren.

CVR-WASM-Skripte werden vor der Ausführung aus C# in ein WebAssembly-Modul kompiliert, das im Spiel innerhalb einer Sandbox läuft. Der API-Umfang ist begrenzt und genau definiert. KI-Assistenten setzen häufig die vollständige .NET-Bibliothek und sämtliche Unity-APIs voraus. Dadurch entsteht Code, der sich in einem gewöhnlichen C#-Projekt kompilieren lässt, beim CCK-Build jedoch Fehler verursacht oder zur Laufzeit ohne Wirkung bleibt.

## Markdown-Seiten als Grundlage für den KI-Assistenten [#give-the-assistant-the-raw-pages]

Werkzeuge zum Abruf von Webseiten liefern häufig eine Zusammenfassung der gerenderten Seite, in der die Codeblöcke fehlen. Daher sollten die Markdown-Fassungen verwendet werden. Dazu wird `.md` an die jeweilige Seitenadresse angehängt (zum Beispiel https://cvr.wiki/wasm/api/cvr-input.md). Ganze Abschnitte sind unter https://cvr.wiki/wasm/llms-full.txt und https://cvr.wiki/wasm/api/llms-full.txt abrufbar, das Seitenverzeichnis ist unter https://cvr.wiki/llms.txt abrufbar. Für Prop-Skripte bietet der [Leitfaden für WASM-Skripte für Props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) die kürzeste verlässliche Einführung. Er führt für Physics, Camera, Input und die CVR-APIs die verfügbaren API-Elemente auf und enthält ein funktionierendes Raycast-Muster.

## Vorgaben für die KI vor der Skripterstellung [#what-the-ai-must-understand-before-it-writes-a-line]

Der folgende Text wird als Systemprompt hinterlegt, etwa in den Projektanweisungen von Claude, im Kontext eines Gems in Gemini, in den benutzerdefinierten Anweisungen von ChatGPT oder unter `SYSTEM` im Modelfile von Ollama.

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

## Übersicht der CVR-spezifischen API-Bindungen (Versionsstand) [#cvr-specific-binding-surface-snapshot]

> Diese Übersicht bezieht sich auf CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) und sollte nach jeder neuen CCK-Version erneut abgeglichen werden. Die Unity-API ist unter [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) aufgeführt. Typen, die nur in Welten verfügbar sind, sind dort gekennzeichnet.

Der größte Teil der API stammt aus Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D und die übrigen Typen verhalten sich wie in der Unity-Dokumentation beschrieben, mit der Einschränkung, dass ausschließlich für Welten verfügbare API-Elemente in Props und Avataren wirkungslos bleiben. Die folgenden Klassen wurden von CVR ergänzt und sind daher in der Unity-Dokumentation nicht zu finden. Für alle anderen Typen sollte ein KI-Assistent die Unity-Dokumentation heranziehen. Die Tabellen geben einen Überblick über die vorhandenen API-Elemente, ihre Argumente und Rückgabewerte. Vor der Erstellung komplexerer Skripte sollten dem Assistenten die jeweiligen API-Referenzseiten mit den ausführlichen Beschreibungen vorliegen.

### Namensraum `WasmScripting`: Basisklasse und Laufzeitdienste [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` ist die Basisklasse, von der die Skripte erben.

| API-Element | Signatur | Hinweise |
|---|---|---|
| `[ExternallyVisible]` (Attribut an Methoden) | Keine | Erforderlich für jede öffentliche Zielmethode persistenter Unity-Ereignisse oder von `TriggerScriptEvent`. Ohne das Attribut bleibt der Aufruf wirkungslos. |
| `[WasmSerialized]` (Attribut an Feldern) | Keine | Übernimmt den Editorwert eines privaten Felds in den Build, ohne das Feld im Inspector anzuzeigen. Für Felder, deren Werte dort eingestellt werden, ist `[SerializeField]` vorgesehen. Das Attribut dient weder der dauerhaften Speicherung noch dem Laufzeitzustand. |

`BufferWriter` (eine Klasse, `IDisposable`) und `BufferReader` (ein `ref struct`) dienen zum Packen und Entpacken der Nachrichtendaten. Die vollständige Referenz steht unter [BufferReader und BufferWriter](/wasm/api/buffer-reader-writer/).

| API-Element | Signatur |
|---|---|
| `BufferWriter` (Konstruktor) | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` mit `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` (Konstruktor) | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` ist eine nur in Welten verfügbare API, die ähnlich wie ein Schlüssel-Wert-Speicher funktioniert und `WorldPermissions.FileStorageApiAllowed` voraussetzt. Die Dateien liegen im Verzeichnis `ChilloutVR/WorldData/<worldId>/LocalStorage/` innerhalb des lokalen Anwendungsdatenordners. Im aktuellen Spiel-Build ist zum Anlegen einer Datei zusätzlich `FileStorageReadRawFiles` erforderlich. `ReadFile` löst bei einem nicht vorhandenen Dateinamen eine Ausnahme aus, und `WriteFile` mit einem Offset größer als 0 hängt die Daten ans Dateiende an. Einzelheiten stehen unter [Dateispeicher](/wasm/file-storage/).

| API-Element | Signatur |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Mit `WorldPermissions` lassen sich zur Laufzeit Berechtigungen beim Spieler anfragen.

| API-Element | Signatur |
|---|---|
| `CurrentPermissions` | statisch `WorldPermissions` (aktuell erteilte Berechtigungen) |
| `Request` | `static (WorldPermissions permissions) → void` (höchstens eine Abfrage pro Ladevorgang der Welt, siehe [Weltberechtigungen](/wasm/world-permissions/)) |
| Felder: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (Standardwert 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Über `WasmUtils` erfährt das Skript, in welchem Kontext es ausgeführt wird. Die Bedeutung der einzelnen Kontexte ist unter `/wasm/permissions/` beschrieben. Vom Spiel ausgelöste Ausnahmen erreichen einen Release-Build als `WasmRemoteException` und einen Debug-Build verschachtelt in einer weiteren Ausnahme. Daher sollte `Exception` abgefangen und `GetBaseException()` ausgewertet werden ([Ausnahmen im Skript](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| API-Element | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, beim Build durch das Präprozessorsymbol `CVR_SCRIPTING_CONTEXT_*` festgelegt, ohne Aufruf im Spiel) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (Welten `Any`, Props `Self` beim Spieler, der das Prop gespawnt hat, sonst `Other`, Avatare im aktuellen Spiel-Build `None`) |

### Namensraum `CVR`: API für den Zugriff auf das Spiel [#cvr-namespace-game-side-surface]

`Networking` dient zum Nachrichtenaustausch zwischen Clients, die denselben Inhalt ausführen. Im Spiel liegen diese Klasse und `SendType` im Namensraum `CVR`, in der CCK-Fassung der API, gegen die Unity kompiliert, jedoch in `WasmScripting`. Daher sind beide `using`-Anweisungen erforderlich. Der Nachrichtenaustausch funktioniert in Welten, Props und Avataren, einschließlich Avatar-Skripten. Die Kopie des Avatars beim Avatarträger kann jedoch die anderen Kopien nicht erreichen ([Netzwerk](/wasm/networking/#avatar-scripts)).

| API-Element | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (Ereignis, dem sich ein Ereignishandler zuweisen lässt) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (Platzhalter im aktuellen Spiel-Build ohne tatsächlichen Spieler als Rückgabewert, daher gilt die [Zuständigkeit per niedrigster Netzwerk-ID](/wasm/networking/#authority-patterns)) |
| `Ping` | Eigenschaft `int` |
| `GetServerStartTime` | `() → long` (gibt im aktuellen Spiel-Build 0 zurück) |
| `GetServerUptime` | `() → long` (im aktuellen Spiel-Build die Unix-Zeit in ms laut der Uhr des Spielers) |
| `SendType` | Enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (bei den ersten beiden erfolgt die Übertragung unzuverlässig) |

`LocalPlayer` (statisch) bezeichnet den Spieler am eigenen Client und ist in Welten und Props verfügbar. In Avataren funktionieren nur folgende API-Elemente: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` und die Getter von `CharacterController`.

| API-Element | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (die Kamera muss zum eigenen Inhalt gehören) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statisch) steuert Bewegung und Physik des lokalen Spielers. Die rund 140 API-Elemente sind vollständig unter [LocalPlayer.CharacterController](/wasm/api/character-controller/) aufgeführt.

| API-Element | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` und eine Überladung ohne Rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | siehe verlinkte Seite |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lesen und Setzen der Einstellungen für Gehen, Fliegen, Schwimmen, Springen, Schwerkraft und Bodenkontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` ist ein Handle für den lokalen Spieler oder einen anderen Spieler.

| API-Element | Signatur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (setzt `AccessUserIdentity` voraus) |
| `GetUsername` | `() → string` (ohne Berechtigungsabfrage) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lösen in diesem Build eine Ausnahme aus, die mit `Exception` statt mit `NotImplementedException` abgefangen werden muss) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` und `Portal` sind Handles für Benutzerinhalte. Die Methoden folgen der Namenskonvention `Get*()`.

| API-Element | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statisch) | `() → Avatar[]` | `() → Prop[]` | entfällt |
| `GetCurrentAvatar` / `GetCurrentProp` (statisch) | `() → Avatar` | `() → Prop` | entfällt |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | Eigenschaft `Spawner → Player` |
| `GetName` / `GetContentId` | beide `() → string` | beide `() → string` | entfällt |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | ebenso | Eigenschaften `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | entfällt | entfällt | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | entfällt | entfällt | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | entfällt | entfällt | `() → bool` |
| `Destroy` | entfällt | `() → void` | entfällt |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | entfällt |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | beide | beide | entfällt |

`AvatarPoint` bezeichnet die Blick- oder Sprachposition eines Spielers. Die Blickposition ist dem Kopfknochen des Avatars untergeordnet, sodass ihre Vorwärtsrichtung der Ausrichtung des Kopfknochens folgt und von der tatsächlichen Kamerarichtung abweichen kann. Zum Zielen über das Fadenkreuz dient `Camera.main`. Einzelheiten stehen im [Abschnitt AvatarPoint der CVR-API-Referenz](api/cvr-bindings.md#avatarpoint).

| API-Element | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` ist das Handle für die aktuelle Welt und nur in Welten verfügbar. Im aktuellen Spiel-Build lösen alle API-Elemente in Weltskripten eine Ausnahme aus (im Log steht `NotImplementedException`, das Skript erhält aber eine `WasmRemoteException`, in einem Debug-Build verschachtelt in einer weiteren Ausnahme). Es empfiehlt sich daher, `Exception` abzufangen oder auf diese Aufrufe zu verzichten.

| API-Element | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | Eigenschaft `string` |

`WorldSettings` ist statisch und nur in Welten verfügbar.

| API-Element | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statisch) ermöglicht die Abfrage von Spielereingaben in allen Inhaltstypen. Änderungen mit `Set*` erreichen das Spiel ausschließlich aus Weltskripten innerhalb von `OnInputReady`. Siehe [CVRInput](/wasm/api/cvr-input/).

| API-Element | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (sowie Varianten `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | jeweils `(float) → void` |
| `CVRButton` Enum (Flags, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` und `CVRPortableCamera` existieren nur in der CCK-Fassung der API, gegen die Unity kompiliert. Da diese Typen in der API für den WASM-Build fehlen, lässt sich ein Skript mit diesen Typen zwar in Unity kompilieren, der anschließende CCK-Build scheitert jedoch (`CS0246` oder `CS0103`, beziehungsweise `CS0234` bei der Schreibweise `CVR.CVRCamera`). Für den Kamerazugriff sind `Camera.main` und eigene Kameras vorgesehen (Einzelheiten unter [CVR-Kameras](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` beendet gezielt die Skripte des Inhalts und steht nur im WASM-Build zur Verfügung. Der Aufruf muss daher innerhalb von `#if CVR_SCRIPTING_ENVIRONMENT` stehen.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| API-Element | Signatur |
|---|---|
| `IsDestroyed` (Erweiterungsmethode für `object`) | `() → bool` (wahr, wenn das referenzierte Objekt zerstört wurde. `obj == null` führt dieselbe Prüfung aus) |

Diese Übersicht umfasst die gesamte CVR-spezifische API. Weitere vom Assistenten vorgeschlagene Aufrufe müssen durch die reguläre UnityEngine-API oder die oben aufgeführte API von `WasmScripting` gedeckt sein. Erfundenen Code darf der Assistent nicht erzeugen.

## Dokumentationslinks für den KI-Assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Die folgenden Seiten liefern genügend fachlichen Kontext für die Skripterstellung.

| Seite | Inhalt |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Sämtliche API-Elemente von CVR, nach Kategorien gegliedert. |
| `/wasm/api/unity-surface/` | Verhalten der Unity-API in Skripten: zulässige Änderungen an Objekten, ausschließlich in Welten verfügbare Typen und API-Elemente, Sicherheitsgrenzen und die zu verwendenden Bezeichner aus Unity 2022. |
| `/wasm/api/types/` | Eine Seite pro Typ mit allen gebundenen API-Elementen und den unterstützten Inhaltstypen, zum Beispiel `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Von der Sandbox gesperrte APIs. Dadurch lassen sich wiederholte Rückfragen etwa zu einem nicht funktionierenden Aufruf von `File.WriteAllText` vermeiden. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` und weitere Attribute. |
| `/wasm/events/` | Genaue Namen und Signaturen der Ereignisse. |
| `/wasm/permissions/` | Zulässige Aufrufe und Objektzugriffe in Welten, Props und Avataren. |
| `/wasm/world-permissions/` | Abfrage von `AccessUserIdentity`, `FileStorageApiAllowed` und Speicherkontingent beim Spieler sowie der Umgang mit teilweise erteilten Berechtigungen. |
| `/wasm/unity-events-rewiring/` | Funktionsweise von `[ExternallyVisible]` über den gesamten Aufruf hinweg und Verhalten bei fehlendem Attribut. |
| `/wasm/serialization/` | Funktionsweise von `[WasmSerialized]` und Übernahme der Inspectorwerte ins Skript. |
| `/wasm/networking/` | Überladungen von `Networking.SendMessage`, Muster für `BufferWriter` und `BufferReader` sowie Sendetypen. |
| `/wasm/api/buffer-reader-writer/` | Genaue Syntax zum Packen und Entpacken von Nachrichten, für die KI-Assistenten häufig nicht vorhandene Überladungen vorschlagen. |
| `/wasm/errors-and-debugging/` | Alle Validator-IDs mit den zugehörigen Lösungen und Hinweise zur Auswertung des Spiellogs, wenn ein Skript trotz erfolgreicher Kompilierung fehlschlägt. |
| `/wasm/examples/` und `/wasm/examples/ports/` | Ausgearbeitete Muster, darunter Portierungen von UdonSharp nach WASM. |

Unterstützt der KI-Assistent den Abruf von Webseiten (Claude mit WebFetch, Gemini mit Grounding, ChatGPT mit Websuche), sollte er diese URLs abrufen und seine Antworten auf die Dokumentation stützen, ohne auf seine Trainingsdaten angewiesen zu sein.

## Einrichtung nach KI-Assistent [#tool-specific-notes]

| Assistent | Ablageort der Vorgaben | Besonderheiten |
| --- | --- | --- |
| Claude | Projektanweisungen mit den URLs in einem Abschnitt „Referenzen“ im selben Block. WebFetch sollte aktiviert sein. Vor der Beantwortung von API-Fragen sollte Claude die Bindungsübersicht lesen. | Claude erzeugt lange XML-Dokumentationskommentare. Deshalb sollten die Vorgaben Kommentare auf eine Zeile begrenzen und `<summary>`-Blöcke ausschließen. Ein Beispiel mit `BufferWriter` und `BufferReader` genügt in der Regel, damit Claude diese Muster korrekt anwendet. |
| Gemini | Ein Gem. Das Grounding über die öffentliche URL der Dokumentation funktioniert zuverlässig. | Gemini greift früher wieder auf vermeintlich verfügbare APIs wie `System.Net.Http` zurück. Die Dokumentation sollte deshalb nach jeweils einigen Nachrichten erneut als Grundlage herangezogen werden. Außerdem verwechselt Gemini die CVR-Klasse `Player` mit `VRCPlayerApi` aus VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Benutzerdefinierte Anweisungen oder ein Projekt. | Die Reasoning-Modelle eignen sich für den Entwurf einer Tabelle der Nachrichtentags. Das Übertragungsformat sollte deshalb vor der Codeerstellung angefordert werden. Für Skripte in einer einzelnen Datei genügt 4o, bei größeren Entwürfen empfiehlt sich eine vorherige Planungsphase. |
| Ollama und lokale Modelle | `SYSTEM` im Modelfile. Die Vorgaben sollten kurz sein, da lokale Modelle den Zusammenhang bei längerem Kontext schneller verlieren. | Für Aufgaben, die über ein sehr einfaches Skript hinausgehen, sollten Modelle mit weniger als etwa acht Milliarden Parametern vermieden werden. Größere Aufgaben lassen sich in Durchgänge mit kleinerem Kontext aufteilen (API-Umfang planen, Code erstellen, Ergebnis prüfen). |

## Prompt-Vorlage für eine Skriptanfrage [#a-user-message-prompt-template]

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

Wenn das Modell zunächst die vorgesehenen Bindungen auflistet und eine Bestätigung abwartet, lassen sich die meisten erfundenen API-Aufrufe bereits vor der Codeerstellung erkennen.

## Typische Fehler in KI-generierten Skripten [#common-pitfalls-ai-assistants-fall-into]

Die häufigste Fehlerursache für wirkungslose Aufrufe ohne Fehlermeldung ist ein fehlendes `[ExternallyVisible]` an der Zielmethode einer Button-Komponente. Der Code sieht korrekt aus, lässt sich kompilieren und hochladen. Beim Betätigen der Schaltfläche bleibt der Aufruf jedoch aus. Deshalb sollten im KI-generierten Code alle Zielmethoden von `Button.onClick` auf das Attribut geprüft werden.

`UnityEngine.Input.GetKey(...)` ist nur für Weltskripte gebunden. In Props und Avataren lassen sich Eingaben über `CVR.CVRInput.GetButtonDown(CVRButton.X)` oder die Achsen `CVRInput.Movement` und `Look` abfragen.

`System.IO.File`, `StreamReader` und `Path.Combine` sind nicht verfügbar. Die dauerhafte Speicherung erfolgt über `WasmScripting.FileStorage` und ist nur in Weltskripten möglich. Einige KI-Assistenten erfinden eine Hilfsmethode `FileStorage.WriteAllText`, obwohl nur `WriteFile(name, Span<byte>)` und eine Überladung mit `offset` existieren. Auch `HttpClient` und `UnityWebRequest` sind nicht verfügbar. Im aktuellen Spiel-Build existiert keine HTTP-API für Skripte. Die entsprechende Weltberechtigung wird lediglich gespeichert.

Ein durchgängiger Einsatz von `async Task` bringt keinen Vorteil, weil Skripte in einem einzigen Thread ausgeführt werden. `async/await` funktioniert, ermöglicht jedoch keine parallele Ausführung, und Worker-Threads sind nicht verfügbar. `GameObject.Find` und `Transform.Find` sind gebunden (die Methodenfamilie `FindObjectOfType` fehlt). Die Suche ist jedoch langsam, weshalb sich Referenzen besser im Inspector zuweisen lassen.

Mit UdonSharp-Code aus VRChat trainierte KI-Assistenten erzeugen Aufrufe und Attribute wie `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` und `SendCustomNetworkEvent`, die hier nicht funktionieren. Entsprechungen für die Portierung sind in der [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) dokumentiert. Auch das VRChat-Interaktionsereignis `override void Interact()` existiert in WASM nicht. Für solche Interaktionen wird ein `CVRInteractable` über ein UnityEvent mit einer Methode verknüpft, die `[ExternallyVisible]` trägt.

KI-Assistenten gehen außerdem häufig davon aus, dass `[WasmSerialized]` den Laufzeitzustand zwischen Methodenaufrufen oder zwischen Weltbesuchen erhält. Das Attribut übernimmt lediglich den Editorwert eines privaten Felds in den Build. Für den Laufzeitzustand genügen gewöhnliche Felder. Daten, die über einen Weltbesuch hinaus erhalten bleiben sollen, werden über `FileStorage` gespeichert.

## Checkliste vor der Veröffentlichung [#verification-checklist-before-you-ship]

1. Prüfen, ob die Klasse als `public partial` deklariert ist und von `WasmScripting.WasmBehaviour` erbt.
2. Prüfen, ob jede Zielmethode eines persistenten UnityEvent-Listeners als `public` deklariert ist und `[ExternallyVisible]` trägt. Die Verknüpfungen im Inspector mit den genauen Methodennamen im Skript abgleichen.
3. Sicherstellen, dass das Skript weder `System.IO`, `System.Net` noch `System.Reflection.Emit` importiert und keine aufwendigen Konstruktionen mit `System.Threading.Tasks` verwendet.
4. Jeden Unity- und CVR-API-Aufruf mit dem entsprechenden API-Element auf der Typseite unter `/wasm/api/types/` oder unter `/wasm/api/cvr-bindings/` abgleichen. Für eine schnelle Stichprobe das Skript zusammen mit diesen Seiten an den KI-Assistenten übergeben und alle Aufrufe ohne belegte Bindung markieren lassen.
5. Im Netzwerkcode `BufferWriter` und `BufferReader` verwenden. Beim Empfang `sender` mit der erwarteten Quelle abgleichen (zuständiger Spieler mit der niedrigsten Netzwerk-ID, Spieler, der das Prop gespawnt hat, Ziel-ID usw.) und vor dem Lesen die Nachrichtenlänge prüfen.
6. Sicherstellen, dass private, im Inspector einstellbare Felder `[SerializeField]` tragen und `[WasmSerialized]` weder an Zählern noch an selected[]-Arrays verwendet wird.
7. Sicherstellen, dass keine Geheimnisse fest im Code hinterlegt sind. Es gilt dasselbe Bedrohungsmodell wie bei Lua, denn jedes Byte des Skripts wird an jeden Client übermittelt.
8. Sicherstellen, dass kein Skript eine eigene `WasmBehaviour`-Klasse mit `AddComponent<T>()` hinzufügt, da dieser Aufruf im aktuellen Spiel-Build eine Ausnahme auslöst. Das Skript in Unity am vorgesehenen Objekt hinzufügen, das Kontrollkästchen bei Bedarf deaktivieren und das Skript dann im Code mit `enabled = true` einschalten.
9. Zusätzlich zum Play Mode von Unity im Spiel testen. Eine Welt mit Build & Test testen, ein Prop hochladen und spawnen (Build & Test spawnt im aktuellen Spiel-Build keine Props) und sämtliche Netzwerkfunktionen sowie auf den Besitzer beschränkte Abläufe mit hochgeladenem Inhalt und einem zweiten Client prüfen.

## Fehlerbehebung mit KI-Assistenten [#what-to-do-when-the-ai-is-stuck]

Für CVR-Typen (zum Beispiel `CVR.Player`) kann dem Assistenten die CVR-API-Referenz mit den genauen Signaturen vorgelegt werden. Bei API-Elementen aus Unity gibt die jeweilige Typseite Auskunft über die vorhandenen Bindungen und verweist auf die Unity-Dokumentation. Reichen diese Angaben nicht aus, kann der Assistent ein kleines Testprogramm erstellen, das nur die zwei oder drei fraglichen Bindungen verwendet. Dieses Programm wird hochgeladen. Je kleiner das Skript ist, desto schneller lässt sich die Ursache eingrenzen.

Bei Problemen mit der Ereigniszustellung lassen sich die `[RewireUnityEvents]`-Zeilen aus dem Build-Log vom Assistenten auswerten. Wenn eine Schaltfläche beim Zeigen hervorgehoben wird, beim Betätigen jedoch keinen Aufruf auslöst, findet sich hier meist ein Hinweis auf die Ursache.

Lässt sich ein Skript kompilieren, verhält es sich im Spiel aber fehlerhaft, kann dem KI-Assistenten die Datei `Player.log` des Spiels zur Auswertung übergeben werden. Der [Abschnitt für KI-Assistenten zu Compilerfehlern und Debugging](/wasm/errors-and-debugging/#for-ai-assistants) beschreibt den Ablauf, den Speicherort des Logs und die relevanten Zeilen.

Kann ein KI-Assistent ein Problem nicht lösen, lohnt sich der Versuch mit einem anderen Modell. Claude, Gemini und ChatGPT übersehen unterschiedliche Fehler, sodass eine unabhängige zweite Einschätzung bei der Lösung helfen kann.

## Verwandte Themen [#see-also]

Der [Schnellstart](/wasm/quickstart/) führt durch das manuelle Schreiben eines Skripts, während der Leitfaden zur [Skripterstellung](/wasm/authoring/) den gesamten Lebenszyklus behandelt. Die [Umleitung von Unity-Ereignissen](/wasm/unity-events-rewiring/) erklärt die Funktion von `[ExternallyVisible]` über den gesamten Aufruf hinweg. Die Seite zu [Berechtigungen](/wasm/permissions/) beschreibt, welche Aufrufe und Objektzugriffe für die jeweiligen Inhaltstypen zulässig sind. Die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) unterstützt KI-Assistenten und Skriptersteller beim Umstieg von VRChat. Die [Beispiele](/wasm/examples/) enthalten Muster, an denen sich der Assistent orientieren kann.
