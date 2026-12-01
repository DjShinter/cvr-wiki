---
title: UdonSharp ↔ CVR WASM Mapping
description: "Mapping between VRChat's UdonSharp and CVR's WASM scripting: base classes, events, networking, ownership, input, and porting patterns."
tags: [wasm, udonsharp, porting, mapping]
---

TL;DR: **UdonSharp** compiles a restricted C# subset to VRChat's Udon bytecode. **CVR WASM scripting** compiles a broader C# surface to WebAssembly via NativeAOT and runs it through Wasmtime. Both subclass a base behaviour; both expose a `Player`-like API, player/prop/world events, and networked messaging. They diverge sharply on **state synchronization** (Udon auto-syncs fields; WASM requires explicit messages) and **supported language features** (WASM handles generics, LINQ, inheritance, try/catch, and binary serialization; Udon does not). This page is a porting reference for creators coming from VRChat.

The reference sources are UdonSharp (https://github.com/vrchat-community/UdonSharp) and the CVR CCK stubs: the `CVR` and `WasmScripting` stub classes (`Assembly-CSharp.dll`), which ship with the CCK Wasm package and are the source of truth for the CVR side.

## High-level architecture

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Base class | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (must be `partial`) |
| Runtime | Udon VM (custom, stack-based) | Wasmtime 34 with epoch preemption |
| Language subset | C# subset; no generics, no delegates (mostly), no LINQ, no try/catch | Full C# via NativeAOT (generics, LINQ, try/catch, async on single thread) |
| Compile output | Udon bytecode assembly (`.uasset`) | `Assets/WasmModule.wasm` |
| Per-object script count | One `UdonSharpBehaviour` per component | One VM per **content root** (avatar/prop/world), many behaviours share it |
| Reflection | Emulated via compiler-generated stubs | Disabled by default (`<IlcDisableReflection>true</IlcDisableReflection>`); opt-in per project |
| Threading | Single-thread | Single-thread (WASM threads disabled) |

Related on the CVR side: [Architecture](architecture.md) · [Runtime Lifecycle](runtime-lifecycle.md) · [Authoring](authoring.md).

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

Key difference: the `partial` keyword is **required** on `WasmBehaviour` subclasses (the source generator emits a companion partial for serialization plumbing). See [Authoring](authoring.md#create-a-behaviour).

## Concepts

| Concept | UdonSharp | CVR WASM |
| --- | --- | --- |
| Local player | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Remote players | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Player display name | `player.displayName` | `player.GetUsername()` |
| Persistent user ID | `player.userId` (deprecated in public; not stable across sessions) | `player.GetUserId()`, requires `AccessUserIdentity` world permission |
| Network ID | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| World / scene | `VRC.SDKBase.Utilities.IsValid(...)` | Scene is always "Self" scope from a world script; world getters on `CVR.World` |
| Is owner? | `Networking.IsOwner(gameObject)` or `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | No per-GameObject ownership. Use `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` for instance-level authority, or `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` for prop-level (the spawner) |
| Transfer ownership | `Networking.SetOwner(player, gameObject)` | No first-class equivalent. Design around instance-owner authority + `OnInstanceOwnerChange`. |
| Log | `Debug.Log(...)` | `Debug.Log(...)` (bound manually by `WasmScripting.Bindings.Manual.DebugLinks`) |

Related: [CVR Host Functions → Player](api/cvr-bindings.md#player) · [Permissions](permissions.md).

## Event callbacks

| UdonSharp event | CVR WASM equivalent | Notes |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Same names | WASM also exposes `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` for ordering after Unity + CVR systems (see [Events → Execution order](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Same names | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parameter type differs |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Note the `-ed` suffix |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Single-arg in CVR; does **not** tell you which trigger; use Unity's `OnTriggerEnter(Collider)` for per-trigger dispatch. See [Events → Player events](events.md#player-events). |
| `OnTriggerEnter(Collider)` | Same | Unity physics event, identical semantics |
| `OnCollisionEnter(Collision)` | Same | |
| `OnPickup`, `OnDrop` (VRCPickup) | No direct equivalent | CVR interaction is wired via `CVRPointer` / `CVRInteractable` + persistent UnityEvents |
| `OnPreSerialization`, `OnDeserialization` | No equivalent | Udon has auto-sync; CVR uses explicit `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnInstanceOwnerChange(CVR.Player)` | CVR tracks instance-level ownership, not per-GameObject |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: read `CVRInput.GetButtonDown(CVRButton.Jump)` in `Update`, or subscribe to `OnInputReady` |
| `OnAvatarEyeHeightChanged` | No direct equivalent | Read `LocalPlayer.PlayerObject.GetCurrentHeight()` and diff it yourself |
| `OnStationEntered(VRCPlayerApi)` | No direct equivalent | CVR uses chair / seat components, not a built-in station API |
| `VRCPlayerApi.IsUserInVR()` | No direct binding; use `LocalPlayer.GetPlaySpaceOffset()` as a heuristic: it's `Vector3.zero` unconditionally in desktop and a non-zero offset once a VR user moves in their playspace. Source: `PlayerSetup.GetPlayerPlaySpaceOffset` returns `Vector3.zero` when `isUsingVr == false`. Edge case: a stationary VR user at their exact tracking centre also reads zero. |

Full CVR event catalog: [Events](events.md).

## Networking

This is the biggest divergence.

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

Udon handles the wire format, serialization schedule, and late-joiner sync for you.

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

    public void OnClicked()
    {
        Player owner = Networking.GetInstanceOwner();
        Player me    = LocalPlayer.PlayerObject;
        if (owner != me) return;                 // instance-owner authority
        count++;
        Broadcast();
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
        if (sender != Networking.GetInstanceOwner()) return;
        r.Read(out count);
    }
}
```

You design the protocol, you choose the SendType, you verify sender authority. The CVR team considers this a feature (predictable bandwidth, no surprise churn), but it's more boilerplate. See [Networked Counter example](examples/06-networked-counter.md), [BufferReader and BufferWriter](api/buffer-reader-writer.md), [Networking](networking.md).

### Ownership model

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Granularity | Per-`GameObject` | Per-instance (one "instance owner" for the whole session) |
| Take ownership | `Networking.SetOwner(player, gameObject)` | Can't; the instance owner is assigned by CVR's matchmaker |
| Release ownership | Implicit on disconnect | Implicit on disconnect; new owner is chosen by CVR |
| Query | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | `Networking.GetInstanceOwner()` |
| Handoff event | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnInstanceOwnerChange(Player newOwner)` |

For props, the question "is this my prop?" maps to `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (you spawned it). Avatar scripts resolve to owner context `None` in the current client. See [Permissions](permissions.md).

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

To target only the owner, resolve their `short` network ID and pass `new short[] { owner.GetNetworkId() }` as `playerIds`.

## Input

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (in U# runs, though VRC restricts) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC input events (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Read `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight`, etc. from `Update` |
| Input set via `UdonInputEventArgs.floatValue` | Write with `CVRInput.SetMovement(...)`; only takes effect from world scripts |

See [CVR Input](api/cvr-input.md) for the double-buffered memory model and the write-gating rules.

## Storage

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Persistent world save | None built-in; abuse URL/VRCString via external services | `WasmScripting.FileStorage`: world-only, per-world quota, encrypted on disk |
| Per-player persistence | None built-in | Same as above; partition by `Player.GetUserId()` inside your save file |
| In-session state | `[UdonSynced]` fields | `[WasmSerialized]` on private fields + `Networking.SendMessage` for cross-client sync |

CVR's storage is a real advantage for single-world persistence. See [File Storage](file-storage.md) and the [Idle](examples/world/idle.md) / [RPG](examples/world/rpg.md) examples.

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

Practical rule: **if you hit a limitation in UdonSharp, chances are the direct C# version works in WASM**. The opposite is rarer.

## Attributes

| UdonSharp attribute | CVR WASM equivalent |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | **No equivalent**: explicit networking |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | N/A |
| `[FieldChangeCallback("PropertyName")]` | Implement yourself: wrap the field in a property with setter side-effects |
| `[RecursiveMethod]` | Not needed: WASM supports ordinary recursion |
| `[SerializeField]` | Same: works as in Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Supported but **stripped from the WASM module** unless `UNITY_EDITOR_ATTRIBUTES` is added to project defines. See [Available Attributes](api/available-attributes.md). |
| `[ExternallyVisible]` | **Required** on any method the host calls by name: UnityEvent persistent listeners (Button.onClick etc.), `CVRInteractable`, animation events. Omitting it silently no-ops the call. Lifecycle events (`Start`, `Update`, ...) and game events (`OnPlayerJoined`, `OnInstanceOwnerChange`, ...) are picked up by enum-name scans and don't need it. See [Unity Events Rewiring](unity-events-rewiring.md#externallyvisible-is-required). |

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

CVR (owner-authoritative):

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    public void Bump()
    {
        if (Networking.GetInstanceOwner() != LocalPlayer.PlayerObject) return;
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(System.Player sender, System.Span<byte> msg) { /* verify + apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

Compare side-by-side: [Networked Counter example](examples/06-networked-counter.md).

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

`Player.GetAllPlayers()` works in worlds, props and avatars. For long-lived lists, prefer the `OnPlayerJoined` / `OnPlayerLeft` game events over polling.

### Station / chair

Udon has built-in stations (`VRCStation`). CVR does not. You use CVR's native chair/seat components (CCK `CVRSeat`) wired to `WasmBehaviour` via UnityEvents. No code inside your WASM script manages the sit itself; you just listen for the UnityEvent.

## Things that don't port cleanly

| Udon feature | CVR situation |
| --- | --- |
| Udon's sync smoothing | `[UdonSynced(UdonSyncMode.Linear)]` and `Smooth` interpolate synced floats. No CVR equivalent; interpolate yourself using local timing + received state. |
| VRChat's interactable layer (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR uses `CVRPointer` / `CVRInteractable` CCK components wired through persistent UnityEvents. |
| Stations | No CVR built-in. Use CCK seat components. |
| VRChat's quest-compat concept | WASM scripts ship identically across platforms; no per-platform variants. |
| URL loading | CVR has no HTTP binding yet, only the world permission flags for it. Rewrite downloads as bundled content for now. |
| `OnPlayerHeldItemPickupDrop` | No equivalent. |

## Things CVR has that Udon doesn't

| Feature | What it gives you |
| --- | --- |
| `FileStorage` | Per-world persistent save data. |
| Broad C# language surface | Generics, LINQ, async, full try/catch. |
| Fine-grained events | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, which run after all Unity + CVR systems. |
| `BufferWriter` / `BufferReader` | Compact binary packing for network messages. |
| `WorldPermissions` API | User-approved capability tier (identity / HTTP / storage quota). |
| `CVRInput` with write access (world scripts only) | Drive the local player's input programmatically. |
| One VM per content root (not per component) | Lets a world have hundreds of coordinated behaviours sharing state without VM-per-component overhead. |
| Source-generator-driven serialization | Tighter than Udon's reflection-based sync. |

## Is a "translation layer" feasible?

A literal UdonSharp → WASM code translator is not practical. The runtimes differ in fundamental ways.

Udon's per-GameObject ownership has no clean WASM equivalent; the "right" answer depends on whether you want instance-owner authority, spawner authority, or distributed peer-to-peer. `[UdonSynced]` needs a design choice for each field (broadcast cadence, delta vs. snapshot, late-joiner handling) that the translator can't guess. Udon's disabled features (generics, LINQ, try/catch) mean Udon code doesn't exercise them; going the other direction risks breakage.

What *is* practical is this mapping page as a porting guide, plus side-by-side examples: the [examples](/wasm/examples/) demonstrate patterns you'd recognize from Udon (click counter, turn-based, networked state, file storage). The [script validator](validator.mdx) also flags the most common UdonSharp-to-WASM drift: property access (`player.displayName` vs `player.GetUsername()`), ownership calls, unbound types.

## Related

[Architecture](architecture.md) explains how the WASM runtime is put together, and [Permissions](permissions.md) covers the linker split plus owner and scope checks. [Events](events.md) is the full event catalog with signatures, and [Networking](networking.md) covers sending and receiving messages. [Examples](/wasm/examples/) has ready-to-test patterns for common gameplay needs, and [Not Exposed](api/not-exposed.md) lists what the sandbox denies on the CVR side.
