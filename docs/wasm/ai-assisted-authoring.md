---
title: "AI-assisted Authoring"
description: "Getting Claude, Gemini, ChatGPT or a local Ollama model to write CVR WASM scripts that compile and run: the sandbox rules, a system prompt to paste, and a checklist for the result."
tags: [wasm, ai, authoring]
---

AI assistants can write CVR WASM scripts, but only if you tell them what the sandbox allows before they start. Give the assistant the system prompt below and the snapshot of the CVR-specific API, then check what it writes against the checklist near the end. Most broken AI scripts fail on the same few things: a missing `[ExternallyVisible]`, VRChat habits, and world-only calls in prop or avatar scripts.

CVR WASM scripts are C# compiled ahead of time into a WebAssembly module, which the game runs in a sandbox. The API a script can call is small and clearly defined. AI assistants assume the whole .NET library and all of Unity are there, and they will write code that compiles in a normal C# project but fails the CCK build or quietly does nothing at runtime.

## Give the assistant the raw pages

Web fetch tools often return a summary of the rendered page and drop its code blocks, so point the assistant at the Markdown copies instead. Add `.md` to any page address (for example https://cvr.wiki/wasm/api/cvr-input.md), or give it https://cvr.wiki/wasm/llms-full.txt and https://cvr.wiki/wasm/api/llms-full.txt for whole sections and https://cvr.wiki/llms.txt for the page index. For a prop script, the [Prop Scripting Guide](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) is the shortest correct briefing, with member-level availability for Physics, Camera, Input and the CVR APIs and a raycast pattern that works.

## What the AI must understand before it writes a line

Paste this into the system prompt: the project instructions in Claude, the Gem context in Gemini, custom instructions in ChatGPT, or `SYSTEM` in an Ollama Modelfile.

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

## CVR-specific binding surface (snapshot)

> This snapshot is for CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86), so check it again after each new CCK. The Unity side is listed on [Bindings Surface](/wasm/api/bindings-surface/), with world-only types marked.

Most of the API is Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D and the rest behave as the Unity docs describe, except that world-only members do nothing in props and avatars. The classes below are the ones CVR added, which is why they are not in the Unity docs; for everything else an AI tool should go by the Unity docs. Each table shows just enough to know that a member exists, what it takes and what it returns. The per-API pages explain them properly, so link the AI to those before it writes anything complicated.

### `WasmScripting` namespace: base behaviour and runtime services

`WasmBehaviour` is the base class your scripts extend.

| Member | Signature | Notes |
|---|---|---|
| `[ExternallyVisible]` (attribute on methods) | none | Required on any public method that Unity persistent events or `TriggerScriptEvent` target. Without it the call does nothing. |
| `[WasmSerialized]` (attribute on fields) | none | Carries the editor value of a private field into the build without showing the field in the inspector. Use `[SerializeField]` for fields you set there. Not a save system and not for runtime state. |

`BufferWriter` (a class, `IDisposable`) and `BufferReader` (a `ref struct`) pack and unpack message bytes. The full reference is [BufferReader and BufferWriter](/wasm/api/buffer-reader-writer/).

| Member | Signature |
|---|---|
| `BufferWriter` ctor | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` where `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` ctor | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` is a world-only API that works much like a key-value store, gated by `WorldPermissions.FileStorageApiAllowed`. Files live in `ChilloutVR/WorldData/<worldId>/LocalStorage/` under the local application data folder. In the current game build, creating a file also needs `FileStorageReadRawFiles`, `ReadFile` on a missing name throws, and `WriteFile` with an offset above 0 appends to the whole file; [File Storage](/wasm/file-storage/) has the details.

| Member | Signature |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

`WorldPermissions` asks the user for capabilities at runtime.

| Member | Signature |
|---|---|
| `CurrentPermissions` | static `WorldPermissions` (current granted state) |
| `Request` | `static (WorldPermissions permissions) → void` (at most one prompt per world load; see [World Permissions](/wasm/world-permissions/)) |
| Fields: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (default 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` tells the script which context it runs in. `/wasm/permissions/` explains what each context means. Exceptions the game raises reach a Release build as `WasmRemoteException` and a Debug build wrapped, so catch `Exception` and read `GetBaseException()` ([Exceptions in your script](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Member | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fixed at build time by the `CVR_SCRIPTING_CONTEXT_*` define; no call into the game) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (worlds `Any`; props `Self` on the spawner, `Other` elsewhere; avatars `None` in the current game build) |

### `CVR` namespace: game-side surface

`Networking` is the message bus between clients running the same content. In the game it and `SendType` are in the `CVR` namespace, but the CCK copy Unity compiles against keeps them in `WasmScripting`, so use both `using` lines. It works in worlds, props and avatars, avatar scripts included, though the wearer's copy of an avatar cannot reach the other copies ([Networking](/wasm/networking/#avatar-scripts)).

| Member | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (assignable event) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (placeholder in the current game build: returns no real player, so use the [lowest network id pattern](/wasm/networking/#authority-patterns) instead) |
| `Ping` | property `int` |
| `GetServerStartTime` | `() → long` (returns 0 in the current game build) |
| `GetServerUptime` | `() → long` (the current Unix time in ms from the player's own clock in the current game build) |
| `SendType` | enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (the first two both go unreliable) |

`LocalPlayer` (static) is the person running this client. It is available in worlds and props. In avatars only these members work: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` and the `CharacterController` getters.

| Member | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (camera must be inside your content) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (static) handles movement and physics of the local player. It has about 140 members, all listed on [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Member | Signature |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` and an overload without rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | see the page |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Get/Set walk, fly, swim, jump, gravity and ground settings | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` is a handle to a remote or the local player.

| Member | Signature |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (gated by `AccessUserIdentity`) |
| `GetUsername` | `() → string` (not gated) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (throw in this build; catch `Exception`, not `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` and `Portal` are handles to user content, and their names follow the `Get*()` convention.

| Member | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (static) | `() → Avatar[]` | `() → Prop[]` | n/a |
| `GetCurrentAvatar` / `GetCurrentProp` (static) | `() → Avatar` | `() → Prop` | n/a |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | property `Spawner → Player` |
| `GetName` / `GetContentId` | both `() → string` | both `() → string` | n/a |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | same | properties `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | n/a | n/a | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | n/a | n/a | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | n/a | n/a | `() → bool` |
| `Destroy` | n/a | `() → void` | n/a |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | n/a |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | both | both | n/a |

`AvatarPoint` is the view or voice position on a player. The view point is parented to the avatar's head bone, so its forward direction follows the head bone rather than exactly following the camera; for crosshair aim use `Camera.main`. The [AvatarPoint section of the CVR API page](api/cvr-bindings.md#avatarpoint) has the details.

| Member | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` is the handle to the current world and is world-only. In the current game build every member throws in world scripts (the log names `NotImplementedException`, but the script receives a `WasmRemoteException`, wrapped in a Debug build), so catch `Exception` or leave it alone.

| Member | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | property `string` |

`WorldSettings` is static and world-only.

| Member | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (static) is player input for every content type. `Set*` overrides only reach the game from a world script, inside `OnInputReady`. See [CVRInput](/wasm/api/cvr-input/).

| Member | Signature |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (and `Last*` / `*Delta` variants) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` each |
| `CVRButton` enum (flags, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` and `CVRPortableCamera` exist only in the CCK copy that Unity compiles against. The API your script is built against has none of them, so a script that names them compiles in Unity and then fails the CCK build (`CS0246` or `CS0103`, or `CS0234` when written as `CVR.CVRCamera`). Use `Camera.main` and your own cameras instead ([CVR Cameras](/wasm/api/cvr-camera/) has more). `CVRUtils.CrashVM()` stops the content's scripts on purpose; it exists only in the WASM build, so keep it inside `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions`

| Member | Signature |
|---|---|
| `IsDestroyed` (extension on `object`) | `() → bool` (true when the object a reference points at has been destroyed; `obj == null` does the same check) |

That is the whole CVR-specific surface. Anything else the AI tries to call is either standard UnityEngine, standard `WasmScripting` (above) or made up, and it should refuse to write the made-up kind.

## URLs to feed the AI (or have it fetch)

These pages are worth the context they take up.

| Page | What it gives the AI |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Every CVR API member, organized by category. |
| `/wasm/api/unity-surface/` | How the Unity API behaves in scripts: whose objects a script may change, world-only types and members, the safety limits and the Unity 2022 names to write. |
| `/wasm/api/types/` | One page per type with every bound member and where it works, for example `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | What the sandbox denies. Saves a lot of "why doesn't `File.WriteAllText` work" back and forth. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]`, etc. |
| `/wasm/events/` | Exact event names and signatures. |
| `/wasm/permissions/` | What worlds, props and avatars may call and touch. |
| `/wasm/world-permissions/` | Asking the player for `AccessUserIdentity`, `FileStorageApiAllowed` and the storage quota, and handling partial answers. |
| `/wasm/unity-events-rewiring/` | Explains `[ExternallyVisible]` end to end and shows what happens without it. |
| `/wasm/serialization/` | How `[WasmSerialized]` works and which inspector values reach the script. |
| `/wasm/networking/` | `Networking.SendMessage` overloads, `BufferWriter` and `BufferReader` patterns, send types. |
| `/wasm/api/buffer-reader-writer/` | Exact pack and unpack syntax (AI tools like to invent overloads). |
| `/wasm/errors-and-debugging/` | Every validator id with its fix, and how to read the game log when a script compiles but fails. |
| `/wasm/examples/` and `/wasm/examples/ports/` | Worked patterns, including UdonSharp to WASM conversions. |

If your tool can browse (Claude with WebFetch, Gemini with grounding, ChatGPT with browsing), tell it to fetch these URLs instead of relying on its training data.

## Tool-specific notes

| Tool | Where the constraint block goes | What to watch for |
| --- | --- | --- |
| Claude | Project instructions, with the URLs as a "References" section in the same block. Turn on WebFetch and have it read the bindings page before it answers API questions. | It writes long XML doc comments, so ask for one-line comments with no `<summary>` blocks. After one `BufferWriter` and `BufferReader` example it handles those patterns well. |
| Gemini | A Gem. Grounding from the public docs URL is reliable. | It drifts back to "I'll just use `System.Net.Http`" sooner, so ground it again every few turns, and it mixes up CVR's `Player` with VRChat's `VRCPlayerApi`. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions or a Project. | The reasoning models plan a message tag table well, so ask for the wire format before the code. 4o is fine for single-file scripts; larger designs go better with a planning pass first. |
| Ollama and local models | The Modelfile `SYSTEM`, kept short, because local models lose context sooner. | Avoid models below about 8B parameters for anything beyond a trivial script, and split larger jobs into passes (plan the API surface, write, review) that each fit a smaller context. |

## A user-message prompt template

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

Asking the model to list the bindings and wait for your confirmation before it writes catches most invented APIs.

## Common pitfalls AI assistants fall into

The most common silent failure is a missing `[ExternallyVisible]` on a Button target. The code looks right, compiles and uploads, and then the clicks do nothing. Search the AI's output for every `Button.onClick` target and confirm the attribute is on it.

`UnityEngine.Input.GetKey(...)` is bound only for world scripts. In props and avatars use `CVR.CVRInput.GetButtonDown(CVRButton.X)` or read the `CVRInput.Movement` and `Look` axes.

`System.IO.File`, `StreamReader` and `Path.Combine` are not available, and persistence goes through `WasmScripting.FileStorage` instead, in world scripts only. Some AIs invent a `FileStorage.WriteAllText` helper, but only `WriteFile(name, Span<byte>)` (plus an overload with an `offset`) exists. `HttpClient` and `UnityWebRequest` are not available either, and there is no HTTP API for scripts in the current game build; the HTTP world permission is only saved.

Putting `async Task` everywhere doesn't help, because scripts are single-threaded. `async/await` works but gives you no parallelism, and worker threads are out. `GameObject.Find` and `Transform.Find` are bound (the `FindObjectOfType` family is not), but searching is slow, and references wired in the inspector work better.

AI tools trained on VRChat's UdonSharp produce things like `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` and `SendCustomNetworkEvent`, none of which apply here. [UdonSharp Mapping](/wasm/udonsharp-mapping/) is the conversion reference. The same goes for `override void Interact()`, VRChat's interaction event, which doesn't exist in WASM; wire a `CVRInteractable` to the method through a UnityEvent and `[ExternallyVisible]` instead.

Assistants also assume `[WasmSerialized]` keeps runtime state between method calls or saves it between visits. It only carries a private field's editor value into the build; runtime state belongs in plain fields, and data that must survive a visit goes through `FileStorage`.

## Verification checklist before you ship

1. The class is `public partial` and extends `WasmScripting.WasmBehaviour`.
2. Every method that a UnityEvent persistent listener targets is `public` and has `[ExternallyVisible]`, and the inspector wiring matches the names in the script exactly.
3. There are no imports of `System.IO`, `System.Net` or `System.Reflection.Emit`, and no heavy `System.Threading.Tasks` patterns.
4. Every Unity and CVR API call has a matching member on its page under `/wasm/api/types/` or on `/wasm/api/cvr-bindings/`. A quick way to spot-check is to give the AI the script with those pages in context and ask it to flag any call it can't trace.
5. Networked code uses `BufferWriter` and `BufferReader` and, on receive, checks `sender` against the expected source (the lowest network id authority, the prop spawner, a target id and so on) and the message length before reading.
6. Private fields the user sets in the inspector have `[SerializeField]`, and `[WasmSerialized]` is not on counters or selected[] arrays.
7. There are no hardcoded secrets. The threat model is the same as Lua: every byte of your script ships to every client.
8. No script adds one of your own `WasmBehaviour` classes with `AddComponent<T>()`, which throws in the current game build. The script sits on its object in Unity, unticked if it should start off, and code switches it on with `enabled = true`.
9. You tested in the game, not only in Unity's Play Mode: a world with Build & Test, a prop uploaded and spawned (Build & Test does not spawn props in the current game build), and anything networked or owner-only with the uploaded content and a second client.

## What to do when the AI is stuck

Show it the CVR API page for the CVR types (`CVR.Player`, for example), which has the exact signatures, and the type's page for a Unity member, which says whether it is bound and links to Unity's documentation. If that is not enough, ask it for a tiny test program that uses only the two or three bindings you're unsure about and upload that; the smaller the script, the faster you find the problem.

For dispatch problems, paste the build's `[RewireUnityEvents]` log lines and let the AI read them. A button that highlights on hover but never fires usually shows up there.

When a script compiles but misbehaves in game, give the AI the game's `Player.log`. The [AI assistants section of Compiler Errors and Debugging](/wasm/errors-and-debugging/#for-ai-assistants) has the workflow, how to find the log and which lines to search for.

If one tool stays stuck, try another. Claude, Gemini and ChatGPT have different blind spots, and a fresh second opinion often gets things moving.

## See also

[Quickstart](/wasm/quickstart/) covers writing a script by hand and [Authoring](/wasm/authoring/) the full lifecycle. [Unity Events Rewiring](/wasm/unity-events-rewiring/) explains `[ExternallyVisible]` end to end, and [Permissions](/wasm/permissions/) covers what each content type may call and touch. [UdonSharp Mapping](/wasm/udonsharp-mapping/) helps AIs (and people) coming from VRChat, and [Examples](/wasm/examples/) has patterns the AI can learn from.
