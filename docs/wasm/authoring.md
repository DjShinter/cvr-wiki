---
title: Authoring a WASM Script
description: "Writing a CVR WASM script from scratch: create the C# file, subclass WasmBehaviour, hook events and register it with the project descriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
---

A WASM script is a C# class that subclasses `WasmBehaviour`. You create it in a Unity project that has the CCK Wasm package (`Assets > Create > CVR Wasm Behavior (C#)`), put a `CCKWasmProjectDescriptor` on the avatar, prop or world root, and then either drop the component on any child or add the script to the descriptor's `includedScripts` list. Methods named after a value of the `UnityEvents` or `GameEvents` enums are detected automatically and called at runtime.

## Prerequisites

You need the Unity version that matches the CVR CCK, with the `CVR.CCK.Wasm` package imported into your project. The first build also needs an internet connection, because the pipeline downloads the .NET 10 preview SDK, WASI SDK 25 and CCK WASM module 0.0.86 into `ChilloutVR/CVRBuildTools/` under your local application data folder (`%LOCALAPPDATA%` on Windows).

## Create a behaviour

In Unity, use Assets > Create > CVR Wasm Behavior (C#). The new file starts from this template.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

The class must inherit `WasmBehaviour`, directly or through another class. If you want instances on GameObjects it cannot be abstract, since `WasmBuildProcessor` skips abstract types from the descriptor list.

Keep the `partial` keyword. Both the `WasmBehaviour` subclass and any custom class you mark `[WasmSerialized]` must be partial, because the build pipeline generates the other half of the class to plug it into the serializer. A `WasmBehaviour` class without `partial` still compiles, but it won't serialize correctly, which makes this an easy mistake to miss.

A file-scoped namespace works, as does a single top-level type per file. The CCK pipeline only compiles the paths it collects, not an entire Unity `asmdef`.

## Hook events

The build processor finds events by method name. Give a public or private method the name of a value in either enum and it gets called automatically.

### Unity events (subset)

These are the common ones. The full list is on the [Events](./events.md) page.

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

`OnInstanceOwnerChange` only fires when the owner changes, and `Networking.GetInstanceOwner()` returns no real player in the current game build, so neither tells a script who the owner is. To give one player authority over shared state, use the lowest network id pattern from [Networking](networking.md#authority-patterns).

### Disallowed Unity events

`WasmBehaviour` stubs out `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` and `OnApplicationPause(bool)`, so these never run even if you define them. The stubs are in the `#if !CVR_SCRIPTING_ENVIRONMENT` block of `WasmScripting.WasmBehaviour`.

## Serialize state

Public fields serialize by default, and the attributes in `WasmScripting` change that per field.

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

Without an attribute, C# primitives (`int`, `bool`, `string`, `float`, ...), `UnityEngine.Object` references, arrays, `IList<T>` and `IDictionary<K,V>` serialize by default (source: `WasmScripting.allow`). [Serialization](serialization.md) has the full rules.

## Attach to a content root

The root GameObject of the avatar, prop or world must carry a `CCKWasmProjectDescriptor`. Add it from the inspector with `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. These are its fields (`WasmScripting.CCKWasmProjectDescriptor`):

| Field | Purpose |
| --- | --- |
| `enableDebugging` | Build in `Debug` config (slower, includes symbols). Also toggled automatically in Play Mode. |
| `enableReflection` | Omit `<IlcDisableReflection>true</IlcDisableReflection>` from the generated csproj. Enables runtime reflection at the cost of a much bigger `.wasm`. |
| `includedScripts[]` | C# scripts compiled into the module even if no component using them is present in the hierarchy. Each entry: `isActive` + `MonoScript` reference. |
| `projectDefines[]` | Custom preprocessor defines (`isActive` + `define`). Names are auto-sanitized to valid identifiers. |
| `externalProjectPath` | Path to your own `.csproj`; if set, the pipeline invokes `dotnet publish` on it directly (skipping csproj generation) and includes its output as the module. |

The pipeline picks up a script in one of two ways. The usual one is to drop your `WasmBehaviour` subclass onto any GameObject inside the root, since the build processor scans the hierarchy. The other is to add the `MonoScript` to `includedScripts`, which is what you want for utility types or for callbacks you invoke dynamically but never add as a component.

## Compile defines

The generated csproj always defines exactly one of `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` or `CVR_SCRIPTING_CONTEXT_WORLD`, depending on the content type being built, plus any custom defines from `projectDefines`.

The context define matters more than it used to. Since CCK 4.0.2 Preview.3 a world module links against the world linker, while prop and avatar modules link against the prop linker, which has no object creation, global render and physics settings, `Input`, compute, `World`, `WorldSettings`, `WorldPermissions` or `FileStorage`. Calls to those from a prop or avatar compile but do nothing at runtime, so put world-only code behind `#if CVR_SCRIPTING_CONTEXT_WORLD`. The [linker section of Permissions](permissions.md#layer-1-the-linker) explains the split.

Inside the script environment `CVR_SCRIPTING_ENVIRONMENT` is defined as well (`WasmScripting.WasmBehaviour` uses it at the top of the file). It lets you separate in-editor Unity tooling from code compiled for WASM, for example by hiding editor-only types behind `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Invoke and call

Calls inside your script are ordinary C# method calls. Calls that come from Unity's `UnityEvent` system (`Button.onClick`, for example) into your behaviour are handled for you: the build processor rewrites persistent calls so they go through `TriggerScriptEvent(...)`. [Unity Events Rewiring](unity-events-rewiring.md) explains how.

## Current limitations

As covered above, every `WasmBehaviour` subclass and every `[WasmSerialized]` custom class must be `partial`, because the serialization generator needs it.

Scripts on Prefabs outside the main scene are not built into the WASM module; this is a CCK limitation. Put the objects you need in the main scene, leave them inactive until needed and instantiate them from there. Crawling Prefabs outside a scene also throws permission errors, because the scope resolver tags prefab contents as `CVRScriptScopeContext.None` and every access check rejects that.

Avatar scripts fail access checks in the current client. An avatar root resolves to owner context `None`, so any binding that calls `CheckAccess` throws for avatars. The [script context section of Permissions](permissions.md#layer-2-the-script-context) has the background.

`ScriptableObject` fields are not supported. Keep shared data in serialized fields on a `WasmBehaviour` component instead.

`[DefaultExecutionOrder]` does not change when your scripts run relative to Unity's or CVR's built-in systems, and you should not rely on the order between behaviours in one VM either. When you need something to run after everything else, use `PostUpdate`, `PostLateUpdate` or `PostFixedUpdate` (see [Execution order in Events](events.md#execution-order)).

An `Animator` cannot animate fields on a `WasmBehaviour`, so drive that state by calling methods from script.

`StartCoroutine` and async patterns run on the single WASM thread and don't yield back to Unity between awaits. Do periodic work in `Update` or `FixedUpdate`.

## Before you build

Check that the root has a `CCKWasmProjectDescriptor` and that every referenced `MonoScript` type inherits `WasmBehaviour` and is `partial`. The script should not use unavailable APIs such as `Application`, `System.IO` and `System.Net`, or world-only APIs in a prop or avatar ([Not Exposed](api/not-exposed.md) has the list), and it should not rely on the disallowed Unity events above.

State that has to carry over into play must live on fields that either follow the default serialization rules or have `[WasmSerialized]`. Any GameObject you instantiate at runtime must already be in the main scene (disabled is fine), and the `WasmBehaviour` must not have `ScriptableObject` fields.

## Source

| Source | Contents |
| --- | --- |
| `WasmScripting.WasmBehaviour` | The `MonoBehaviour` base class WASM scripts inherit from. It also contains the empty stubs for `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| The `WasmScripting` namespace (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Descriptor fields (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | The template used by `Assets > Create > CVR Wasm Behavior (C#)`. |

## Related

[Events](events.md) has the full event catalog with signatures, [Permissions](permissions.md) explains why a call might throw `WasmAccessDeniedException`, and [Build Pipeline](build-pipeline.md) describes what happens when you press the CCK build button.
