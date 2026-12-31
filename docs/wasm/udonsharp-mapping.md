---
title: UdonSharp ↔ CVR WASM Mapping
description: "Porting reference for VRChat creators: how UdonSharp base classes, events, networking, ownership and input map onto CVR WASM scripting."
tags: [wasm, udonsharp, porting, mapping]
---

If you are coming from VRChat, most of what you know about UdonSharp carries over. UdonSharp compiles a restricted C# subset to VRChat's Udon bytecode, while CVR WASM scripting compiles nearly full C# to WebAssembly and the game runs it in a sandbox with a time limit per call. Both have you subclass a base behaviour, and both give you a `Player`-like API, player, prop and world events, and networked messaging.

The two differ sharply in two places. Udon syncs fields for you, while WASM needs explicit messages for any shared state. And WASM handles generics, LINQ, inheritance, try/catch and binary serialization, none of which Udon does. The tables below map one onto the other so you can port scripts piece by piece.

The comparison is based on UdonSharp (https://github.com/vrchat-community/UdonSharp) and, for the CVR side, the `CVR` and `WasmScripting` classes that scripts compile against, which ship with the CCK's WASM module.

## High-level architecture

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Base class | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (must be `partial`) |
| Runtime | Udon VM (custom, stack-based) | WebAssembly in a sandbox, with a time limit per call (see [Limits](limits.md#compute-budget)) |
| Language subset | C# subset; no generics, no delegates (mostly), no LINQ, no try/catch | Nearly full C# compiled ahead of time (generics, LINQ, try/catch, async on a single thread) |
| Compile output | Udon assembly, stored in a `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Per-object script count | One `UdonSharpBehaviour` per component | One script module per content (world, prop or avatar), shared by all its behaviours, with one time budget and one network channel |
| Reflection | Emulated via compiler-generated stubs | Off by default; turn on `enableReflection` on the `CCKWasmProjectDescriptor` and accept a larger module |
| Threading | Single-thread | Single-thread, no worker threads |

On the CVR side, [Architecture](architecture.md), [Runtime Lifecycle](runtime-lifecycle.md) and [Authoring](authoring.md) go into each of these in more depth.

## Base class mapping

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

The one thing people forget is `partial`. It is required on `WasmBehaviour` subclasses because the CCK generates the other half of the class, which restores inspector values and dispatches events (see [Authoring](authoring.md#create-a-behaviour)).

## Concepts

| Concept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Local player | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Remote players | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Player display name | `player.displayName` | `player.GetUsername()` |
| Persistent user ID | `player.userId` (deprecated in public; not stable across sessions) | `player.GetUserId()`, requires `AccessUserIdentity` world permission |
| Network ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Destroyed objects | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` or `obj.IsDestroyed()`. A world script may change anything in its own world scene. |
| Is owner? | `Networking.IsOwner(gameObject)` or `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | No per-GameObject ownership. In a world, every client picks the same authority itself, the player with the lowest network id (see [Authority patterns](networking.md#authority-patterns)); `Networking.GetInstanceOwner()` returns no real player in the current game build. In a prop, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (the spawner) |
| Transfer ownership | `Networking.SetOwner(player, gameObject)` | No first-class equivalent. With the lowest network id authority, the handoff happens on its own in `OnPlayerLeft` when the authority leaves. |
| Log | `Debug.Log(...)` | `Debug.Log(...)`, written to the game's `Player.log` (see [Compiler Errors and Debugging](errors-and-debugging.md#where-the-log-is)) |

The full player API is under [Player on the CVR API page](api/cvr-bindings.md#player), and the ownership and scope rules are on [Permissions](permissions.md).

## Event callbacks

| UdonSharp event | CVR WASM equivalent | Notes |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Same names | WASM also exposes `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` for running after Unity and CVR systems (see [Execution order](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Same names | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parameter type differs |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Note the `-ed` suffix |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Single argument in CVR, so it does not say which collider was entered, and Unity's `OnTriggerEnter(Collider)` never fires for player colliders. Put each trigger zone on its own GameObject with its own script (see [Player events](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Same | Unity physics event, identical semantics |
| `OnCollisionEnter(Collision)` | Same | |
| `OnPickup`, `OnDrop` (VRCPickup) | No direct equivalent | CVR interaction is wired via `CVRPointer` / `CVRInteractable` + persistent UnityEvents |
| `OnPreSerialization`, `OnDeserialization` | No equivalent | Udon has auto-sync; CVR uses explicit `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` exists, but `Networking.GetInstanceOwner()` returns no real player in the current game build, so build authority on the lowest network id and hand it over in `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: read `CVRInput.GetButtonDown(CVRButton.Jump)` in `Update`, or subscribe to `OnInputReady` |
| `OnAvatarEyeHeightChanged` | No direct equivalent | Read `LocalPlayer.PlayerObject.GetCurrentHeight()` and diff it yourself |
| `OnStationEntered(VRCPlayerApi)` | No direct equivalent | CVR uses chair / seat components, not a built-in station API |
| `VRCPlayerApi.IsUserInVR()` | No direct equivalent. `LocalPlayer.GetPlaySpaceOffset()` works as a heuristic: the game always reports a zero offset on desktop, and a non-zero one once a VR user moves in their playspace. A VR user standing still at the exact tracking centre also reads zero. |

The full CVR event catalog is on [Events](events.md).

## Networking

Networking is where the two differ most.

### Networked state: Udon's approach

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon handles the wire format, the serialization schedule and late-joiner sync for you. In CVR you write that part yourself.

### Networked state: CVR's approach

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

You design the protocol, pick the SendType and check that the sender has authority. The CVR team considers this a feature, since bandwidth is predictable and nothing churns behind your back, but it is more boilerplate. The [Networked Counter example](examples/06-networked-counter.md) is a complete version, [BufferReader and BufferWriter](api/buffer-reader-writer.md) covers packing, and [Networking](networking.md) has the budgets and drop rules.

### Ownership model

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Granularity | Per-`GameObject` | None built in; your script picks one authority for the whole instance |
| Take ownership | `Networking.SetOwner(player, gameObject)` | Can't; the authority is whoever has the lowest network id |
| Release ownership | Implicit on disconnect | Implicit on disconnect; the next lowest network id takes over in `OnPlayerLeft` |
| Query | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Your own `GetAuthority()` / `IsAuthority()` helper over `Player.GetAllPlayers()` |
| Handoff event | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, passing the leaving player as the one to ignore |

CVR does have an instance owner, but the script API can't read it in the current game build. `Networking.GetInstanceOwner()` is a placeholder that returns no real player, and `OnInstanceOwnerChange` only fires on a change, so neither works for authority. [Authority patterns](networking.md#authority-patterns) explains the lowest network id helper that replaces them. Network ids are the same on every client, but the order of `Player.GetAllPlayers()` is not, so never hand out roles by list position.

For props, "is this my prop?" becomes `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, meaning you spawned it. Avatar scripts resolve to owner context `None` in the current client (see [Permissions](permissions.md)).

### Custom events across clients

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

To send only to the authority, take the player from your `GetAuthority()` helper and pass `new short[] { owner.GetNetworkId() }` as `playerIds`.

## Input

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (in U# runs, though VRC restricts) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, compared with `WasButtonDown` to detect a press (`WasPressedThisFrame` also fires on release in the current CCK module) |
| VRC input events (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Read `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, etc. from `Update` |
| Input set via `UdonInputEventArgs.floatValue` | Write with `CVRInput.SetMovement(...)`; only takes effect from world scripts |

[CVR Input](api/cvr-input.md) explains when input values update and which scripts may write them.

## Storage

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Persistent world save | None built-in; abuse URL/VRCString via external services | `WasmScripting.FileStorage`: world scripts only, after the player allows it, within a quota they choose |
| Per-player persistence | None built-in | Built into the above: files live on each player's own computer, so every save is already per player |
| In-session state | `[UdonSynced]` fields | Plain fields, which every client keeps for itself, plus `Networking.SendMessage` to share them |

For persistence inside a single world, CVR's storage is a real advantage. See [File Storage](file-storage.md) and the [Idle](examples/world/idle.md) and [RPG](examples/world/rpg.md) examples.

## HTTP / external I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Web requests | `VRCImageDownloader` / `VRCStringDownloader`, limited and domain-gated | No HTTP API for scripts in the current game build. The `HttpApiAllowed` and `HttpAllowedDomains` world permissions exist but are only saved. See [World Permissions](world-permissions.md). |
| Load textures from URL | `VRCImageDownloader.DownloadImage` | Not possible yet; ship the textures with the world |
| Raw sockets | Not possible | Not possible |

## Language features

| Feature | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Partial: built-ins only, no custom generics | Fully supported (via NativeAOT) |
| LINQ | Not supported | Fully supported |
| `try` / `catch` / `finally` | Limited / disabled | Fully supported. Catch `Exception` and read `e.GetBaseException()`, because game errors and Debug builds change the exception type (see [Exceptions in your script](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Not supported | Compiles, but everything runs on one thread, so it gives no parallel work |
| Custom classes (non-behaviour) | Via `[System.Serializable]` with specific rules | Mark the class or struct `[System.Serializable]` and `partial`; every field in it must itself be serializable, or the whole type is skipped (see [Serialization](serialization.md#your-own-classes-and-structs)). `[WasmSerialized]` on a class also builds, but Unity then neither shows nor saves the field. |
| Interfaces | Not supported | Supported |
| Inheritance | Only direct `UdonSharpBehaviour` subclass (no intermediate abstract types) | Arbitrary inheritance chain, including abstract intermediates |
| `struct` | Partial | Fully supported incl. readonly structs and record structs |
| Delegates / `Action` / `Func` | Not supported | Supported |
| Unsafe / pointers | Not supported | Allowed; pointers point into your script's own memory |
| Reflection | Emulated for `GetProgramVariable` / `SendCustomEvent` only | Off by default; `enableReflection` on the `CCKWasmProjectDescriptor` turns it on |
| `Span<T>` / `ReadOnlySpan<T>` | Not supported | Fully supported; network messages and file contents arrive as spans |

As a rule of thumb, if you hit a limitation in UdonSharp, the plain C# version probably works in WASM. The opposite is rarer.

## Attributes

| UdonSharp attribute | CVR WASM equivalent |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | No equivalent. Use explicit networking |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | N/A |
| `[FieldChangeCallback("PropertyName")]` | Write it yourself by wrapping the field in a property whose setter has the side effects |
| `[RecursiveMethod]` | Not needed, WASM supports ordinary recursion |
| `[SerializeField]` | Works the same as in Unity: the private field shows in the inspector and its value reaches the script |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Supported, but stripped from the WASM module unless `UNITY_EDITOR_ATTRIBUTES` is added to the project defines. See [Available Attributes](api/available-attributes.md). |
| `[ExternallyVisible]` | Required on any method the game calls by name: UnityEvent persistent listeners (Button.onClick etc.) and `CVRInteractable` Method Call actions, on a public method with no argument or one `int`, `float`, `string`, `bool` or `Object` argument. Leave it off and the call silently does nothing. Animation events cannot call a script directly, because the game strips every animation event except a short built-in list; name the event `CustomTrigger` and put a `CVRInteractable` on the Animator's object, with an On Custom Trigger action that does a Method Call. Lifecycle events (`Start`, `Update`, ...) and game events (`OnPlayerJoined`, `OnPlayerLeft`, ...) are found by their names and do not need it. See [Unity Events Rewiring](unity-events-rewiring.md#externallyvisible-is-required). |

## Common porting patterns

### Manual sync counter

Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (one authority, the lowest network id):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

The [Networked Counter example](examples/06-networked-counter.md) walks through the authority pattern step by step.

### Player-list scoreboard

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` works in worlds, props and avatars. For a list you keep around, update it from the `OnPlayerJoined` / `OnPlayerLeft` game events rather than polling.

### Station / chair

Udon has built-in stations (`VRCStation`) and CVR does not. Instead you use CVR's own chair and seat components (CCK `CVRSeat`), wired to a `WasmBehaviour` through UnityEvents. Your WASM script does not manage the sitting itself; it only listens for the UnityEvent.

## Things that don't port cleanly

| Udon feature | CVR situation |
| --- | --- |
| Udon's sync smoothing | `[UdonSynced(UdonSyncMode.Linear)]` and `Smooth` interpolate synced floats. CVR has no equivalent, so interpolate yourself from local timing and the received state. |
| VRChat's interactable layer (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR uses `CVRPointer` / `CVRInteractable` CCK components wired through persistent UnityEvents. |
| Stations | No CVR built-in. Use CCK seat components. |
| VRChat's quest-compat concept | WASM scripts ship identically on every platform, with no per-platform variants. |
| URL loading | CVR has no HTTP API for scripts yet, only the world permission flags for it. Rewrite downloads as bundled content for now. |
| `OnPlayerHeldItemPickupDrop` | No equivalent. |

## Things CVR has that Udon doesn't

| Feature | What it gives you |
| --- | --- |
| `FileStorage` | Per-world persistent save data. |
| Broad C# language surface | Generics, LINQ, async and full try/catch. |
| Fine-grained events | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, which run after all Unity and CVR systems. |
| `BufferWriter` / `BufferReader` | Compact binary packing for network messages. |
| `WorldPermissions` API | Capabilities the player approves per world: real user IDs, file storage and its quota. |
| `CVRInput` with write access (world scripts only) | Drive the local player's input programmatically. |
| One script module per content (not per component) | Behaviours in a world share state directly, without a separate program per component. |
| Inspector values baked at build time | Field values from the inspector reach the script without reflection. |

## Is a "translation layer" feasible?

A literal code translator from UdonSharp to WASM is not practical, because the runtimes differ in fundamental ways. Udon's per-GameObject ownership has no clean WASM equivalent, and the right replacement depends on whether you want a single authority (the lowest network id), spawner authority or distributed peer-to-peer. Each `[UdonSynced]` field needs design choices (broadcast cadence, delta or snapshot, late-joiner handling) that a translator cannot guess. And since Udon disables generics, LINQ and try/catch, Udon code never exercises them; going the other direction risks breakage.

What is practical is porting by hand, with this page as the guide and the examples alongside. The [examples](/wasm/examples/) show patterns you will recognise from Udon (click counter, turn-based, networked state, file storage), and the [script validator](validator.mdx) flags the most common slips when porting from UdonSharp: property access (`player.displayName` instead of `player.GetUsername()`), ownership calls and unbound types.

## Related

[Architecture](architecture.md) explains how the WASM runtime is put together, and [Permissions](permissions.md) covers what worlds, props and avatars may call and touch. [Events](events.md) is the full event catalog with signatures, and [Networking](networking.md) covers sending and receiving messages. [Examples](/wasm/examples/) has ready-to-test patterns for common gameplay needs, and [Not Exposed](api/not-exposed.md) lists what the sandbox denies on the CVR side.
