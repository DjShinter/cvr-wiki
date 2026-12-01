---
title: Authoring a WASM Script
description: "How to author a CVR WASM script: create the C# file, subclass WasmBehaviour, hook events, and register with the project descriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
---

TL;DR: Open Unity with the CCK Wasm package. Create a C# script via `Assets > Create > CVR Wasm Behavior (C#)` and subclass `WasmBehaviour`. Add a `CCKWasmProjectDescriptor` to your avatar/prop/world root and either drop the component on any child or add the script to the descriptor's `includedScripts` list. Methods named after the `UnityEvents` or `GameEvents` enums are auto-detected and dispatched at runtime.

## Prerequisites

You need the Unity version that matches the CVR CCK, with the `CVR.CCK.Wasm` package imported into your project. You also need an internet connection: on first build the pipeline downloads the .NET 10 preview SDK, WASI SDK 25 and CCK WASM module 0.0.86 into `ChilloutVR/CVRBuildTools/` under your local application data folder (`%LOCALAPPDATA%` on Windows).

## Create a behaviour

Unity menu: **Assets > Create > CVR Wasm Behavior (C#)**.

Template (`Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template`):

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

The class must inherit `WasmBehaviour` (directly or transitively). It cannot be abstract if you want instances on GameObjects (`WasmBuildProcessor` skips abstract types from the descriptor list).

**`partial` is required.** Both the `WasmBehaviour` subclass and any custom class you mark `[WasmSerialized]` must be partial. The build pipeline emits a generated partial half that plugs into the serializer. A non-partial `WasmBehaviour` class compiles but won't serialize correctly.

A file-scoped namespace or a single top-level type per file works; the CCK pipeline only compiles the paths it collects, not an entire Unity `asmdef`.

## Hook events

The build processor finds events by method name. Define a public or private method whose name matches a value in either enum and it will be dispatched automatically.

### Unity events (subset)

The full list is on the [Events](./events.md) page.

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Game events

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

### Disallowed Unity events

These are explicitly stubbed out on `WasmBehaviour` so they never dispatch, even if you define them: `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` and `OnApplicationPause(bool)`.

Source: `WasmScripting.WasmBehaviour` (the `#if !CVR_SCRIPTING_ENVIRONMENT` block).

## Serialize state

Public fields serialize by default. Use the attributes in `WasmScripting`:

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Without annotation, these serialize by default: C# primitives (`int`, `bool`, `string`, `float`, ...), `UnityEngine.Object` references, arrays, `IList<T>` and `IDictionary<K,V>`.

Source: `WasmScripting.allow`.

More detail: [Serialization](serialization.md).

## Attach to a content root

A root GameObject (the avatar/prop/world root) must carry a `CCKWasmProjectDescriptor`. Add it from the inspector menu `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`.

Descriptor fields (`WasmScripting.CCKWasmProjectDescriptor`):

| Field | Purpose |
| --- | --- |
| `enableDebugging` | Build in `Debug` config (slower, includes symbols). Also toggled automatically in Play Mode. |
| `enableReflection` | Omit `<IlcDisableReflection>true</IlcDisableReflection>` from the generated csproj. Enables runtime reflection at the cost of a much bigger `.wasm`. |
| `includedScripts[]` | C# scripts compiled into the module even if no component using them is present in the hierarchy. Each entry: `isActive` + `MonoScript` reference. |
| `projectDefines[]` | Custom preprocessor defines (`isActive` + `define`). Names are auto-sanitized to valid identifiers. |
| `externalProjectPath` | Path to your own `.csproj`; if set, the pipeline invokes `dotnet publish` on it directly (skipping csproj generation) and includes its output as the module. |

Two ways to surface a script to the pipeline:

1. **Component pickup**: drop your `WasmBehaviour` subclass onto any GameObject inside the root. The build processor scans the hierarchy.
2. **Descriptor list**: add the `MonoScript` to `includedScripts`. Use this for utility types or callbacks you invoke dynamically but never add as a component.

## Compile defines

The generated csproj always defines one of the following based on the content type being built: `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` or `CVR_SCRIPTING_CONTEXT_WORLD`. It also adds any custom defines from `projectDefines`.

The context define matters more than before: since CCK 4.0.2 Preview.3 a world module links against the world linker, while prop and avatar modules link against the prop linker, which lacks object creation, global render and physics settings, `Input`, compute, `World`, `WorldSettings`, `WorldPermissions` and `FileStorage`. Calls to those from a prop or avatar compile but do nothing at runtime. Guard world-only code with `#if CVR_SCRIPTING_CONTEXT_WORLD`. See [Permissions](permissions.md#layer-1-the-linker).

Inside the script environment, `CVR_SCRIPTING_ENVIRONMENT` is additionally defined (`WasmScripting.WasmBehaviour` uses it at the top of the file). Use it to branch code between "in-editor Unity tooling" and "compiled-for-WASM", for example by hiding editor-only types behind `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Invoke and call

Direct, intra-script calls work as normal C# method calls. Calls that cross from Unity's `UnityEvent` system (e.g. `Button.onClick`) into your behaviour are handled automatically: the build processor rewrites persistent calls to route through `TriggerScriptEvent(...)`. See [Unity Events Rewiring](unity-events-rewiring.md).

## Current limitations

**All `WasmBehaviour` subclasses and `[WasmSerialized]` custom classes must be `partial`.** The serialization generator requires it.

**Scripts on Prefabs outside the main scene are not built into the WASM module** (CCK limitation). Place referenced objects in the main scene and leave them inactive until needed; instantiate them from there.

**Crawling Prefabs outside a scene throws permission errors.** The scope resolver tags prefab contents as `CVRScriptScopeContext.None` and every access check rejects them.

**Avatar scripts fail access checks in the current client.** An avatar root resolves to owner context `None`, so bindings that call `CheckAccess` throw for avatars. See [Permissions](permissions.md#layer-2-the-script-context).

**`ScriptableObject` fields are not supported.** Store shared data as serialized fields on a `WasmBehaviour` component instead.

**`[DefaultExecutionOrder]` does not change when your scripts run relative to Unity's or CVR's built-in systems**, and the order between behaviours in one VM is not something to rely on. For "after-everything" semantics use `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`; see [Events: Execution order](events.md#execution-order).

**You cannot animate fields on a `WasmBehaviour` via an `Animator`.** Drive state by calling methods from script.

**`StartCoroutine` and async patterns run on the single WASM thread.** They don't yield back to Unity between awaits. Use `Update` / `FixedUpdate` for periodic work.

## Quick sanity checklist before build

Before you build, check that the root has a `CCKWasmProjectDescriptor` and that all referenced `MonoScript` types inherit `WasmBehaviour` and are `partial`.

Make sure the script uses no unavailable APIs (`Application`, `System.IO`, `System.Net`, and world-only APIs in props or avatars; see [Not Exposed](api/not-exposed.md)) and none of the disallowed Unity events above.

State you want to persist into play must be on fields that use the default serialization rules or `[WasmSerialized]`. Any referenced runtime-instantiated GameObject must already be in the main scene (disabled is fine), and the `WasmBehaviour` must have no `ScriptableObject` fields.

## Source

| Source | Contents |
| --- | --- |
| `WasmScripting.WasmBehaviour` | The `MonoBehaviour` base class WASM scripts inherit from. It also contains the empty stubs for `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| The `WasmScripting` namespace (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Descriptor fields (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | The template used by `Assets > Create > CVR Wasm Behavior (C#)`. |

## Related

[Events](events.md) has the full event catalog with signatures, and [Permissions](permissions.md) explains why a call might throw `WasmAccessDeniedException`. [Build Pipeline](build-pipeline.md) covers what happens when you press the CCK build button.
