---
title: "AI-assisted Authoring"
description: "Getting Claude, Gemini, ChatGPT or a local Ollama model to write CVR WASM scripts that compile and run: the sandbox rules, a system prompt to paste, and a checklist for the result."
tags: [wasm, ai, authoring]
---

AI assistants can write CVR WASM scripts, but only if you tell them what the sandbox allows before they start. Give the assistant the system prompt below and the snapshot of the CVR-specific API, then check what it writes against the checklist near the end. Most broken AI scripts fail on the same few things: a missing `[ExternallyVisible]`, VRChat habits, and world-only calls in prop or avatar scripts.

CVR WASM scripts are C# compiled by NativeAOT into a `.wasm` module, which runs inside [Wasmtime](https://wasmtime.dev) in the CVR client. The host surface is small and clearly defined. AI assistants assume the whole .NET BCL is there, and they will write code that compiles in a normal C# project but fails the CCK build's validator or quietly does nothing at runtime.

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

## CVR-specific binding surface (snapshot)

> This snapshot is for CCK 4.0.3-Preview.2-WASM (WASM module 0.0.86), so check it again after each new CCK. The Unity side is listed on [Bindings Surface](/wasm/api/bindings-surface/), with world-only types marked.

Most of the API is Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D and the rest behave as the Unity docs describe, except that world-only members do nothing in props and avatars. The classes below are the ones CVR added, which is why they are not in the Unity docs; for everything else an AI tool should go by the Unity docs.

Each table shows just enough to know that a member exists, what it takes and what it returns. The per-API pages explain them properly, so link the AI to those before it writes anything complicated.

### `WasmScripting` namespace: base behaviour and runtime services

`WasmBehaviour` is the base class your scripts extend.

| Member | Signature | Notes |
|---|---|---|
| `[ExternallyVisible]` (attribute on methods) | none | Required on any public method that Unity persistent events or `TriggerScriptEvent` target. Without it the call does nothing. |
| `[WasmSerialized]` (attribute on fields) | none | Keeps the field across save and load. It is not for runtime state between callbacks. |

`Networking` is the message bus between clients running the same content. It is available in worlds, props and avatars, and since none of its calls run an access check they work in avatar scripts too.

| Member | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (assignable event) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (placeholder in the current game build: returns no real player, so use the [lowest network id pattern](/wasm/networking/#authority-patterns) instead) |
| `Ping` | property `int` |
| `GetServerStartTime` | `() → long` (unix ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (the first two both go unreliable) |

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
| `Request` | `static (WorldPermissions permissions) → void` (once per session) |
| Fields: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (default 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` tells the script which context it runs in. `/wasm/permissions/` explains what each context means.

| Member | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fixed at build time by the `CVR_SCRIPTING_CONTEXT_*` define; no host call) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (worlds `Any`; props `Self` on the spawner, `Other` elsewhere; avatars `None` in the current game build) |

### `CVR` namespace: game-side surface

`LocalPlayer` (static) is the person running this client. It is available in worlds and props. In avatars only the members without an access check run: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` and the `CharacterController` getters.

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
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (throw `NotImplementedException` in this build) |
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

`AvatarPoint` is the view or voice position on a player. The view point is parented to the avatar's head bone, so its forward direction follows the head bone rather than exactly following the camera; for crosshair aim use `Camera.main`. The [AvatarPoint section of CVR Host Functions](api/cvr-bindings.md#avatarpoint) has the details.

| Member | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` is the handle to the current world and is world-only. Every member throws `NotImplementedException` in the current game build, so catch it or leave it alone.

| Member | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | property `string` |

`WorldSettings` is static and world-only.

| Member | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (static) is player input for every content type. `Set*` overrides only reach the game from the world VM, inside `OnInputReady`. See [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` and `CVRPortableCamera` still exist as CCK stubs, but this CCK and game build bind none of their members, so don't use them ([CVRCamera](/wasm/api/cvr-camera/) has more).

### `WasmScripting.ProxyExtensions`

| Member | Signature |
|---|---|
| `IsDestroyed` (extension on `object`) | `() → bool` (returns true when a `UnityEngine.Object` proxy points at a destroyed asset) |

That is the whole CVR-specific surface. Anything else the AI tries to call is either standard UnityEngine, standard `WasmScripting` (above) or made up, and it should refuse to write the made-up kind.

## URLs to feed the AI (or have it fetch)

These pages are worth the context they take up.

| Page | What it gives the AI |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Every host function in the `CVR` import module, organized by category. |
| `/wasm/api/unity-surface/` | The ~280-binding subset of the Unity API that is actually exposed. |
| `/wasm/api/not-exposed/` | What the sandbox denies. Saves a lot of "why doesn't `File.WriteAllText` work" back and forth. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]`, etc. |
| `/wasm/events/` | Exact event names and signatures from the `ScriptEvent` enum. |
| `/wasm/permissions/` | Linker split plus owner and scope checks. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity`, etc. |
| `/wasm/unity-events-rewiring/` | Explains `[ExternallyVisible]` end to end and shows what happens without it. |
| `/wasm/serialization/` | How `[WasmSerialized]` works and what counts as runtime state versus persisted state. |
| `/wasm/networking/` | `Networking.SendMessage` overloads, `BufferWriter` and `BufferReader` patterns, send types. |
| `/wasm/api/buffer-reader-writer/` | Exact pack and unpack syntax (AI tools like to invent overloads). |
| `/wasm/errors-and-debugging/` | Every validator id with its fix, and how to read the game log when a script compiles but fails. |
| `/wasm/examples/` and `/wasm/examples/ports/` | Worked patterns, including UdonSharp to WASM conversions. |

If your tool can browse (Claude with WebFetch, Gemini with grounding, ChatGPT with browsing), tell it to fetch these URLs instead of relying on its training data.

## Tool-specific notes

### Claude

Project-level instructions hold the constraint block well; add the URLs as a "References" section in the same block. Turn on WebFetch and tell Claude to read the bindings page before it answers API questions.

Claude tends to add XML doc comments several paragraphs long, so tell it "one-line comments only, no docstrings, no `<summary>` blocks." Once it has seen one `BufferWriter` and `BufferReader` example it handles those patterns well.

### Gemini

A Gem with the constraint block works, but Gemini drifts back to "I'll just use `System.Net.Http`" sooner than Claude does, so ground it again every few turns. Grounding from the public docs URL is reliable.

Gemini sometimes confuses CVR's `Player` class with VRChat's `VRCPlayerApi` and mixes up their methods, which is worth catching early.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Put the constraint block in Custom Instructions or a Project. The reasoning models (o1, o3) are good at planning the message tag table, so ask them to spell out the wire format before they write code. 4o is fine for single-file scripts, but longer designs with several behaviours go better with a planning pass first.

### Ollama / local models

Put the constraint block in the Modelfile `SYSTEM` and keep it short, because local models lose context sooner. For anything beyond a trivial script, avoid models below about 8B parameters.

For larger work, split the job into separate passes: plan the API surface, write, then review. Each pass fits in a smaller context window than asking the model to do all three at once.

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

`System.IO.File`, `StreamReader` and `Path.Combine` are not available, and persistence goes through `WasmScripting.FileStorage` instead. Some AIs invent a `FileStorage.WriteAllText` helper, but only `WriteFile(name, Span<byte>)` (plus an overload with an `offset`) exists. `HttpClient` and `UnityWebRequest` are not in the binder either; CVR has HTTP gated by a world permission, described on `/wasm/world-permissions/`.

Putting `async Task` everywhere doesn't help, because the guest is single-threaded. `async/await` works but gives you no parallelism, and worker threads are out. `UnityEngine.Object.Find` and `GameObject.Find` at runtime are bound, but they are slow and discouraged, and references wired in the inspector work better.

AI tools trained on VRChat's UdonSharp produce things like `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` and `SendCustomNetworkEvent`, none of which apply here. [UdonSharp Mapping](/wasm/udonsharp-mapping/) is the conversion reference. The same goes for `override void Interact()`, VRChat's interaction event, which doesn't exist in WASM; wire a `CVRInteractable` to the method through a UnityEvent and `[ExternallyVisible]` instead.

Assistants also assume `[WasmSerialized]` keeps runtime state between method calls. It is for save and load only, and runtime state belongs in plain fields.

## Verification checklist before you ship

1. The class is `public partial` and extends `WasmScripting.WasmBehaviour`.
2. Every method that a UnityEvent persistent listener targets is `public` and has `[ExternallyVisible]`, and the inspector wiring matches the names in the script exactly.
3. There are no imports of `System.IO`, `System.Net` or `System.Reflection.Emit`, and no heavy `System.Threading.Tasks` patterns.
4. Every Unity and CVR API call has a matching entry in `/wasm/api/cvr-bindings/` or `/wasm/api/unity-surface/`. A quick way to spot-check is to give the AI the script with the bindings pages in context and ask it to flag any call it can't trace.
5. Networked code uses `BufferWriter` and `BufferReader` and, on receive, checks `sender` against the expected source (the lowest network id authority, the prop spawner, a target id and so on).
6. `[WasmSerialized]` is only on fields that really need to survive a save and load, not on counters or selected[] arrays.
7. There are no hardcoded secrets. The threat model is the same as Lua: every byte of your script ships to every client.

## What to do when the AI is stuck

Show it the CCK stubs cited on each binding page (`CVR.Player`, for example), since those are the real method signatures. If that is not enough, ask it for a tiny test program that uses only the two or three bindings you're unsure about and upload that; the smaller the script, the faster you find the problem.

For dispatch problems, paste the build's `[RewireUnityEvents]` log lines and let the AI read them. A button that highlights on hover but never fires usually shows up there.

When a script compiles but misbehaves in game, give the AI the game's `Player.log`. The [AI assistants section of Compiler Errors and Debugging](/wasm/errors-and-debugging/#for-ai-assistants) has the workflow, how to find the log and which lines to search for.

If one tool stays stuck, try another. Claude, Gemini and ChatGPT have different blind spots, and a fresh second opinion often gets things moving.

## See also

[Quickstart](/wasm/quickstart/) covers writing a script by hand and [Authoring](/wasm/authoring/) the full lifecycle. [Unity Events Rewiring](/wasm/unity-events-rewiring/) explains `[ExternallyVisible]` end to end, and [Permissions](/wasm/permissions/) covers the linker split and the owner and scope checks. [UdonSharp Mapping](/wasm/udonsharp-mapping/) helps AIs (and people) coming from VRChat, and [Examples](/wasm/examples/) has patterns the AI can learn from.
