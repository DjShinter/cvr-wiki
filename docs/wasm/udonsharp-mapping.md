---
title: UdonSharp ↔ CVR WASM Mapping
description: "Porting reference for VRChat creators: how UdonSharp base classes, events, networking, ownership and input map onto CVR WASM scripting."
tags: [wasm, udonsharp, porting, mapping]
---

If you are coming from VRChat, most of what you know about UdonSharp carries over. UdonSharp compiles a restricted C# subset to VRChat's Udon bytecode, while CVR WASM scripting compiles a broader C# surface to WebAssembly through NativeAOT and runs it in Wasmtime. Both have you subclass a base behaviour, and both give you a `Player`-like API, player, prop and world events, and networked messaging.

The two differ sharply in two places. Udon syncs fields for you, while WASM needs explicit messages for any shared state. And WASM handles generics, LINQ, inheritance, try/catch and binary serialization, none of which Udon does. The tables below map one onto the other so you can port scripts piece by piece.

The comparison is based on UdonSharp (https://github.com/vrchat-community/UdonSharp) and, for the CVR side, the `CVR` and `WasmScripting` stub classes (`Assembly-CSharp.dll`) that ship with the CCK Wasm package.

## High-level architecture

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Base class | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (must be `partial`) |
| Runtime | Udon VM (custom, stack-based) | Wasmtime 34 with epoch preemption |
| Language subset | C# subset; no generics, no delegates (mostly), no LINQ, no try/catch | Full C# via NativeAOT (generics, LINQ, try/catch, async on single thread) |
| Compile output | Udon assembly, stored in a `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Per-object script count | One `UdonSharpBehaviour` per component | One VM per content root (avatar/prop/world), shared by many behaviours |
| Reflection | Emulated via compiler-generated stubs | Disabled by default (`<IlcDisableReflection>true</IlcDisableReflection>`); opt-in per project |
| Threading | Single-thread | Single-thread (WASM threads disabled) |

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

The one thing people forget is `partial`. It is required on `WasmBehaviour` subclasses because the source generator emits a companion partial for the serialization plumbing (see [Authoring](authoring.md#create-a-behaviour)).

## Concepts

| Concept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Local player | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Remote players | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Player display name | `player.displayName` | `player.GetUsername()` |
| Persistent user ID | `player.userId` (deprecated in public; not stable across sessions) | `player.GetUserId()`, requires `AccessUserIdentity` world permission |
| Network ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| World / scene | `VRC.SDKBase.Utilities.IsValid(...)` | Scene is always "Self" scope from a world script; world getters on `CVR.World` |
| Is owner? | `Networking.IsOwner(gameObject)` or `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | No per-GameObject ownership. In a world, every client picks the same authority itself, the player with the lowest network id (see [Authority patterns](networking.md#authority-patterns)); `Networking.GetInstanceOwner()` returns no real player in the current game build. In a prop, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (the spawner) |
| Transfer ownership | `Networking.SetOwner(player, gameObject)` | No first-class equivalent. With the lowest network id authority, the handoff happens on its own in `OnPlayerLeft` when the authority leaves. |
| Log | `Debug.Log(...)` | `Debug.Log(...)` (bound manually by `WasmScripting.Bindings.Manual.DebugLinks`) |

The full player API is under [Player in CVR Host Functions](api/cvr-bindings.md#player), and the ownership and scope rules are on [Permissions](permissions.md).

## Event callbacks

| UdonSharp event | CVR WASM equivalent | Notes |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Same names | WASM also exposes `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` for running after Unity and CVR systems (see [Execution order](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Same names | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parameter type differs |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Note the `-ed` suffix |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Single argument in CVR, so it does not tell you which trigger. Use Unity's `OnTriggerEnter(Collider)` for per-trigger dispatch (see [Player events](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Same | Unity physics event, identical semantics |
| `OnCollisionEnter(Collision)` | Same | |
| `OnPickup`, `OnDrop` (VRCPickup) | No direct equivalent | CVR interaction is wired via `CVRPointer` / `CVRInteractable` + persistent UnityEvents |
| `OnPreSerialization`, `OnDeserialization` | No equivalent | Udon has auto-sync; CVR uses explicit `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` exists, but `Networking.GetInstanceOwner()` returns no real player in the current game build, so build authority on the lowest network id and hand it over in `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: read `CVRInput.GetButtonDown(CVRButton.Jump)` in `Update`, or subscribe to `OnInputReady` |
| `OnAvatarEyeHeightChanged` | No direct equivalent | Read `LocalPlayer.PlayerObject.GetCurrentHeight()` and diff it yourself |
| `OnStationEntered(VRCPlayerApi)` | No direct equivalent | CVR uses chair / seat components, not a built-in station API |
| `VRCPlayerApi.IsUserInVR()` | No direct binding. `LocalPlayer.GetPlaySpaceOffset()` works as a heuristic, because `PlayerSetup.GetPlayerPlaySpaceOffset` returns `Vector3.zero` when `isUsingVr == false`, so it is always zero on desktop and non-zero once a VR user moves in their playspace. A stationary VR user at the exact tracking centre also reads zero. |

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
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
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
// CVR WASM — wrap the event name yourself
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
| `Input.GetKey(KeyCode.Space)` (in U# runs, though VRC restricts) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC input events (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Read `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, etc. from `Update` |
| Input set via `UdonInputEventArgs.floatValue` | Write with `CVRInput.SetMovement(...)`; only takes effect from world scripts |

[CVR Input](api/cvr-input.md) explains the double-buffered memory model and which scripts may write.

## Storage

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Persistent world save | None built-in; abuse URL/VRCString via external services | `WasmScripting.FileStorage`: world-only, per-world quota, encrypted on disk |
| Per-player persistence | None built-in | Same as above; partition by `Player.GetUserId()` inside your save file |
| In-session state | `[UdonSynced]` fields | `[WasmSerialized]` on private fields + `Networking.SendMessage` for cross-client sync |

For persistence inside a single world, CVR's storage is a real advantage. See [File Storage](file-storage.md) and the [Idle](examples/world/idle.md) and [RPG](examples/world/rpg.md) examples.

## HTTP / external I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Web requests | `VRCImageDownloader` / `VRCStringDownloader`, limited and domain-gated | No HTTP host function exists in this build. The `HttpApiAllowed` and `HttpAllowedDomains` world permissions are already stored. See [World Permissions](world-permissions.md). |
| Load textures from URL | `VRCImageDownloader.DownloadImage` | Not possible yet; ship the textures with the world |
| Raw sockets | Not possible | Not possible |

## Language features

| Feature | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generics (`List<T>`, `Dictionary<K,V>`) | Partial: built-ins only, no custom generics | Fully supported (via NativeAOT) |
| LINQ | Not supported | Fully supported |
| `try` / `catch` / `finally` | Limited / disabled | Fully supported; exceptions cross the WASM boundary back to the host |
| `async` / `await` | Not supported | Supported at C# level but single-threaded (continuations on same invocation) |
| Custom classes (non-behaviour) | Via `[System.Serializable]` with specific rules | Via `[WasmSerialized]` on the class; fields serialize per normal rules |
| Interfaces | Not supported | Supported |
| Inheritance | Only direct `UdonSharpBehaviour` subclass (no intermediate abstract types) | Arbitrary inheritance chain, including abstract intermediates |
| `struct` | Partial | Fully supported incl. readonly structs and record structs |
| Delegates / `Action` / `Func` | Not supported | Supported |
| Unsafe / pointers | Not supported | Not supported (blocked by WASM; no raw pointers anyway) |
| Reflection | Emulated for `GetProgramVariable` / `SendCustomEvent` only | Disabled by default (`IlcDisableReflection=true`); opt-in per project |
| `Span<T>` / `ReadOnlySpan<T>` | Not supported | Fully supported; used throughout the sandbox |

As a rule of thumb, if you hit a limitation in UdonSharp, the plain C# version probably works in WASM. The opposite is rarer.

## Attributes

| UdonSharp attribute | CVR WASM equivalent |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | No equivalent. Use explicit networking |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | N/A |
| `[FieldChangeCallback("PropertyName")]` | Write it yourself by wrapping the field in a property whose setter has the side effects |
| `[RecursiveMethod]` | Not needed, WASM supports ordinary recursion |
| `[SerializeField]` | Works the same as in Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Supported, but stripped from the WASM module unless `UNITY_EDITOR_ATTRIBUTES` is added to the project defines. See [Available Attributes](api/available-attributes.md). |
| `[ExternallyVisible]` | Required on any method the host calls by name: UnityEvent persistent listeners (Button.onClick etc.), `CVRInteractable`, animation events. Leave it off and the call silently does nothing. Lifecycle events (`Start`, `Update`, ...) and game events (`OnPlayerJoined`, `OnPlayerLeft`, ...) are found by enum-name scans and do not need it. See [Unity Events Rewiring](unity-events-rewiring.md#externallyvisible-is-required). |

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
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

The [Networked Counter example](examples/06-networked-counter.md) has the full CVR version to compare side by side.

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
| URL loading | CVR has no HTTP binding yet, only the world permission flags for it. Rewrite downloads as bundled content for now. |
| `OnPlayerHeldItemPickupDrop` | No equivalent. |

## Things CVR has that Udon doesn't

| Feature | What it gives you |
| --- | --- |
| `FileStorage` | Per-world persistent save data. |
| Broad C# language surface | Generics, LINQ, async and full try/catch. |
| Fine-grained events | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, which run after all Unity and CVR systems. |
| `BufferWriter` / `BufferReader` | Compact binary packing for network messages. |
| `WorldPermissions` API | User-approved capability tier (identity / HTTP / storage quota). |
| `CVRInput` with write access (world scripts only) | Drive the local player's input programmatically. |
| One VM per content root (not per component) | Lets a world have hundreds of coordinated behaviours sharing state without VM-per-component overhead. |
| Source-generator-driven serialization | Tighter than Udon's reflection-based sync. |

## Is a "translation layer" feasible?

A literal code translator from UdonSharp to WASM is not practical, because the runtimes differ in fundamental ways. Udon's per-GameObject ownership has no clean WASM equivalent, and the right replacement depends on whether you want a single authority (the lowest network id), spawner authority or distributed peer-to-peer. Each `[UdonSynced]` field needs design choices (broadcast cadence, delta or snapshot, late-joiner handling) that a translator cannot guess. And since Udon disables generics, LINQ and try/catch, Udon code never exercises them; going the other direction risks breakage.

What is practical is porting by hand, with this page as the guide and the examples alongside. The [examples](/wasm/examples/) show patterns you will recognise from Udon (click counter, turn-based, networked state, file storage), and the [script validator](validator.mdx) flags the most common slips when porting from UdonSharp: property access (`player.displayName` instead of `player.GetUsername()`), ownership calls and unbound types.

## Related

[Architecture](architecture.md) explains how the WASM runtime is put together, and [Permissions](permissions.md) covers the linker split plus owner and scope checks. [Events](events.md) is the full event catalog with signatures, and [Networking](networking.md) covers sending and receiving messages. [Examples](/wasm/examples/) has ready-to-test patterns for common gameplay needs, and [Not Exposed](api/not-exposed.md) lists what the sandbox denies on the CVR side.
