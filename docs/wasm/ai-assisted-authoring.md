---
title: "AI-assisted Authoring"
description: "How to use Claude, Gemini, ChatGPT, or Ollama to write CVR WASM scripts that actually compile and dispatch: sandbox constraints, system prompts to paste, and verification checklists."
tags: [wasm, ai, authoring]
---

TL;DR: Give the assistant the system prompt below and the CVR-specific surface snapshot before it writes code, then check its output against the checklist at the end. The usual failures are missing `[ExternallyVisible]`, VRChat-isms, and world-only calls in prop or avatar scripts.

CVR WASM scripts are C# compiled by NativeAOT down to a `.wasm` module, executed inside [Wasmtime](https://wasmtime.dev) under the CVR client. The host surface is small and well-defined; AI assistants assume the *full* .NET BCL is available and will happily produce code that compiles fine in a normal C# project but fails the CCK build's validator or silently no-ops at runtime. This page is the briefing the AI needs first.

## Give the assistant the raw pages

Web fetch tools often return a summary of a rendered page and drop its code blocks. Point the assistant at the Markdown copies instead: add `.md` to any page address (for example https://cvr.wiki/wasm/api/cvr-input.md), or give it https://cvr.wiki/wasm/llms-full.txt and https://cvr.wiki/wasm/api/llms-full.txt for whole sections, and https://cvr.wiki/llms.txt for the page index. For a prop script, the [Prop Scripting Guide](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) is the shortest correct briefing: member level availability for Physics, Camera, Input and the CVR APIs, and a working raycast pattern.

## What the AI must understand before it writes a line

Paste this into the system prompt (Claude project instructions, Gemini Gem context, ChatGPT custom instructions, Ollama Modelfile `SYSTEM`).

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

## CVR-specific binding surface (snapshot)

> Snapshot reflects **CCK 4.0.2 Preview.3-Wasm.44** (WASM module 0.0.86). Re-check it after each new CCK. The Unity side is listed on [Bindings Surface](/wasm/api/bindings-surface/), with world-only types marked.

**Most of the API is Unity**: Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D, etc. behave as in the Unity docs, except that world-only members do nothing in props and avatars. The classes below are the ones that don't show up in Unity docs because CVR added them. AI tools should defer to Unity docs for everything else.

For each class, the table shows just enough to know **(1) it exists**, **(2) what it accepts**, and **(3) what it returns**. Full prose lives on the per-API pages; link the AI to those before it writes complex flows.

### `WasmScripting` namespace: base behaviour and runtime services

`WasmBehaviour` is the base class your scripts extend.

| Member | Signature | Notes |
|---|---|---|
| `[ExternallyVisible]` (attribute on methods) | none | Required on any public method targeted by Unity persistent events / `TriggerScriptEvent`. Without it the call no-ops. |
| `[WasmSerialized]` (attribute on fields) | none | Persists field across save/load. NOT for runtime state between callbacks. |

`Networking`: message bus between clients running the same content. Available in worlds, props and avatars; none of its calls run an access check, so they also work in avatar scripts.

| Member | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (assignable event) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` |
| `Ping` | property `int` |
| `GetServerStartTime` | `() → long` (unix ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (the first two both go unreliable) |

`BufferWriter` (class, `IDisposable`) and `BufferReader` (`ref struct`): packing message bytes. Full reference: [BufferReader and BufferWriter](/wasm/api/buffer-reader-writer/).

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

`FileStorage`: world-only key-value-ish API, gated by `WorldPermissions.FileStorageApiAllowed`. Files live in `ChilloutVR/WorldData/<worldId>/LocalStorage/` under the local application data folder.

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

`WorldPermissions`: request runtime capabilities from the user.

| Member | Signature |
|---|---|
| `CurrentPermissions` | static `WorldPermissions` (current granted state) |
| `Request` | `static (WorldPermissions permissions) → void` (once per session) |
| Fields: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (default 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils`: context introspection. See `/wasm/permissions/` for what each context means.

| Member | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fixed at build time by the `CVR_SCRIPTING_CONTEXT_*` define; no host call) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (worlds `Any`; props `Self` on the spawner, `Other` elsewhere; avatars `None` in the current game build) |

### `CVR` namespace: game-side surface

`LocalPlayer` (static): the human running this client. Available in worlds and props. In avatars only the members without an access check run (`PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` and the `CharacterController` getters).

| Member | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (camera must be inside your content) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (static): movement and physics of the local player. About 140 members; full list on [LocalPlayer.CharacterController](/wasm/api/character-controller/).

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

`Player`: remote or local player handle.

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

`Avatar`, `Prop`, `Portal`: UGC handles. Names follow the `Get*()` convention.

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

`AvatarPoint`: the View / Voice positions on a player. The view point is parented to the avatar's head bone, so its forward turns with the head bone, not exactly with the camera; use `Camera.main` for crosshair aim. Details on [CVR Host Functions](api/cvr-bindings.md#avatarpoint).

| Member | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` (current world handle, world-only). Every member throws `NotImplementedException` in the current game build, so catch it or skip it:

| Member | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | property `string` |

`WorldSettings` (static, world-only):

| Member | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (static): player input for every content type. `Set*` overrides reach the game only from the world VM, inside `OnInputReady`. See [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` and `CVRPortableCamera` still exist as CCK stubs, but this CCK and game build bind none of their members. Don't use them. See [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Member | Signature |
|---|---|
| `IsDestroyed` (extension on `object`) | `() → bool` (returns true when a `UnityEngine.Object` proxy points at a destroyed asset) |

That's the entire CVR-specific surface. Anything else your AI tries to call should be either standard UnityEngine, standard `WasmScripting` (above), or a hallucination, and it should refuse to write the third one.

## URLs to feed the AI (or have it fetch)

Pages that pay back their context budget:

| Page | What it gives the AI |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Every host function in the `CVR` import module, organized by category. |
| `/wasm/api/unity-surface/` | The ~280-binding Unity API subset that's actually exposed. |
| `/wasm/api/not-exposed/` | What the sandbox explicitly denies. Saves an entire class of "why doesn't `File.WriteAllText` work" rounds. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]`, etc. |
| `/wasm/events/` | Exact event names + signatures from the `ScriptEvent` enum. |
| `/wasm/permissions/` | Linker split plus owner and scope checks. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity`, etc. |
| `/wasm/unity-events-rewiring/` | Explains `[ExternallyVisible]` end to end and shows the failure mode. |
| `/wasm/serialization/` | `[WasmSerialized]` semantics, what counts as runtime state vs persisted. |
| `/wasm/networking/` | `Networking.SendMessage` shapes, `BufferWriter` / `BufferReader` patterns, send-types. |
| `/wasm/api/buffer-reader-writer/` | Exact pack/unpack syntax (AI tools tend to invent overloads). |
| `/wasm/errors-and-debugging/` | Every validator id with its fix, and how to read the game log when a script compiles but fails. |
| `/wasm/examples/` and `/wasm/examples/ports/` | Specific worked patterns (UdonSharp → WASM conversions). |

If your tool supports browsing (Claude with WebFetch, Gemini with grounding, ChatGPT with browsing), instruct it to fetch these URLs rather than rely on training data.

## Tool-specific notes

### Claude

Project-level instructions hold the constraint block well. Add the URLs as a "References" section in the same block. Enable WebFetch and tell Claude to read the bindings page before answering API questions. It will.

Claude tends to add multi-paragraph XML-doc comments. Tell it "one-line comments only, no docstrings, no `<summary>` blocks." It is strong with `BufferWriter` / `BufferReader` patterns once it sees one example.

### Gemini

Gems with the constraint block work, but Gemini drifts back to "I'll just use `System.Net.Http`" faster than Claude does. Re-grounding every few turns helps. Grounding from the public docs URL is reliable.

Gemini sometimes confuses CVR's `Player` class with VRChat's `VRCPlayerApi` and mixes their methods. Catch it early.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Use Custom Instructions or a Project for the constraint block. Reasoning models (o1, o3) plan the message-tag table well; ask them to enumerate the wire format before writing the code. 4o is fine for single-file scripts; longer multi-behaviour designs benefit from a planning pass.

### Ollama / local models

Put the constraint block in the Modelfile `SYSTEM`. Keep it tight, because local models drop context faster. Avoid models below ~8B parameters for non-trivial scripts.

For larger work split into "plan the API surface" → "write" → "self-review" passes; each fits in a smaller context window than asking the model to do all three at once.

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

The "list bindings, confirm, then write" pattern catches the majority of hallucinations.

## Common pitfalls AI assistants fall into

**`UnityEngine.Input.GetKey(...)`** is bound only for world scripts. In props and avatars use `CVR.CVRInput.GetButtonDown(CVRButton.X)` or read `CVRInput.Movement` / `Look` axes.

**`System.IO.File`, `StreamReader`, `Path.Combine`** are not available. Persistence goes through `WasmScripting.FileStorage`. Some AIs invent a `FileStorage.WriteAllText` helper; only `WriteFile(name, ReadOnlySpan<byte>)` exists.

**`HttpClient`, `UnityWebRequest`** are not in the binder. CVR has world-permission-gated HTTP; see `/wasm/world-permissions/`.

**`async Task` everywhere** doesn't help, because the guest is single-threaded. `async/await` works but doesn't get you parallelism. Don't try to spawn worker threads.

**`UnityEngine.Object.Find` / `GameObject.Find` patterns at runtime** are bound but slow and discouraged. Inspector-wired references work better.

**VRChat-isms.** AI tools trained on VRChat's UdonSharp will produce `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()`, `SendCustomNetworkEvent`. None apply. The [UdonSharp Mapping](/wasm/udonsharp-mapping/) page is the conversion reference.

**`override void Interact()`** is VRChat's interaction event. It doesn't exist in WASM. Wire `CVRInteractable` → method via UnityEvent + `[ExternallyVisible]`.

**Calling `[WasmSerialized]` runtime state.** Assistants assume it persists across method calls automatically. It's for save/load only; runtime state should be plain fields.

**Forgetting `[ExternallyVisible]` on Button targets.** Single most common silent failure. The AI's code "looks right," compiles fine, deploys, and clicks no-op. Always grep the AI's output for every `Button.onClick` target and confirm the attribute is on it.

## Verification checklist before you ship

1. **Class is `public partial`** and extends `WasmScripting.WasmBehaviour`.
2. **Every method targeted by a UnityEvent persistent listener** is `public` and carries `[ExternallyVisible]`. Double-check the inspector wiring matches the names in the script exactly.
3. **No imports of `System.IO`, `System.Net`, `System.Reflection.Emit`, `System.Threading.Tasks` heavy patterns.**
4. **Every Unity / CVR API call** has a matching entry in `/wasm/api/cvr-bindings/` or `/wasm/api/unity-surface/`. Quick spot-check: paste the script into the AI with the bindings pages in context and ask it to flag any call it can't trace.
5. **Networked code** uses `BufferWriter` / `BufferReader` and validates `sender` against the expected source (instance owner, target id, etc.) on receive.
6. **`[WasmSerialized]`** only appears on fields that genuinely need to survive a save/load, not on counters or selected[] arrays.
7. **No hardcoded secrets.** Same threat model as Lua: every byte of your script ships to every client.

## What to do when the AI is stuck

Show it the CCK stub paths cited on each binding page (e.g. `CVR.Player`). Those are real method signatures from a real file.

Ask it to write a tiny test program that exercises only the two or three bindings you're worried about, then deploy that. Smaller surface = faster diagnosis.

For dispatch issues, paste in the build's `[RewireUnityEvents]` log lines and let the AI read them. Most hover-but-not-firing bugs are visible in the rewire logs.

When a script compiles but misbehaves in game, give the AI the game's `Player.log`. [Compiler Errors and Debugging](/wasm/errors-and-debugging/#for-ai-assistants) has the workflow, the steps to find the log and the lines to search for.

Switch tools when one is stuck. Claude / Gemini / ChatGPT have different blind spots, and a clean second opinion often unblocks.

## See also

[Quickstart](/wasm/quickstart/) covers the manual authoring path and [Authoring](/wasm/authoring/) the full lifecycle. [Unity Events Rewiring](/wasm/unity-events-rewiring/) explains `[ExternallyVisible]` end to end, and [Permissions](/wasm/permissions/) covers the linker split plus owner and scope checks. [UdonSharp Mapping](/wasm/udonsharp-mapping/) is for AIs (or humans) coming from VRChat, and [Examples](/wasm/examples/) has patterns the AI can study.
