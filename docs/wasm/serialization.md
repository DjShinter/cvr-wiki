---
title: Serialization
description: "How WasmBehaviour state is serialized across build/play and scene reload: defaults, attributes, supported types."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
---

TL;DR: A `WasmBehaviour`'s state is serialized during build (for baking initial values set in the Unity inspector) and deserialized into the WASM guest at instantiation. Public fields of supported types serialize by default. Use `[WasmSerialized]` to include private fields or custom classes, `[NonWasmSerialized]` to exclude a public field.

## Default behavior

Without any attribute, a field is serialized only if **both** of these are true: it is a **public instance field** on a `WasmBehaviour` subclass (or a chain of classes that are themselves serialization-eligible), and its type is one of the built-in supported shapes below.

Supported types (from the `WasmSerializedAttribute` doc comment):

| Category | Types |
| --- | --- |
| C# primitives | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity objects | `UnityEngine.Object` subclasses (`GameObject`, `Component`, `ScriptableObject`, assets) |
| Containers | `T[]`, `IList<T>`, `IDictionary<K,V>` where `T`/`K`/`V` are themselves serializable |

Unity-specific structs (`Vector3`, `Quaternion`, `Color`, `Bounds`, ...) are supported via the Unity type path as long as the type is bound into the WASM surface, which the standard ones are.

## The attributes

Source: `WasmScripting.allow`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` on a field

Opts a non-public field into serialization.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` on a class

Required for any custom (non-Unity) class whose fields you want serialized. Without it, the outer serializer visits the reference but skips its contents entirely.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` on a public field

Suppresses serialization for transient UI/debug state.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## When serialization happens

1. **Build time**: `WasmBuildProcessor.BuildScripts` calls `WasmSerializer.SerializeBehaviour(component, eventContext)` on each in-scene `WasmBehaviour`, capturing the inspector state as a `WasmSerializedObject` (`references[]` + a blob). This is stored on the replacement `WasmRuntimeBehaviour.serializationData`.
2. **Runtime**: on VM setup, for each behaviour, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` gives a WASM handle. `MarshalSerializedObject(vmData)` then copies the serialized blob into guest memory and returns a pointer, and `_deserializeInstance(handle, ptr)` asks the guest to reconstruct its field state.

Because the blob also carries `references[]` (an array of Unity object references), GameObject/Component fields stay live across the build→runtime boundary.

## What does **not** survive serialization

| What | Why |
| --- | --- |
| Fields of types not in the supported list and without `[WasmSerialized]` | Always null after deserialization. |
| Local variables in methods | They only exist at runtime. |
| Static fields | Not per-instance, treated as global guest state (persist across behaviours but not across VM restarts). |
| Delegates / function pointers / raw native pointers | Not carried over. |

## UnityEvents

Persistent calls added via the Unity inspector (e.g. `Button.onClick`) are rewritten at build time to call `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. The original `m_Arguments`/`m_Mode` serialized state is preserved; the runtime just reroutes the target. See [Unity Events Rewiring](unity-events-rewiring.md).

## Interface

The marker interface `IWasmSerialized` (in both `WasmScripting.IWasmSerialized` and `IWasmSerialized`) lets the serializer identify participants. `WasmBehaviour` implements it implicitly.

## Practical guidance

| Data | What to do |
| --- | --- |
| Anything you want to show in the inspector | Put it on a public field. It both persists and edits cleanly. |
| Private helpers you need to keep across play sessions | `[WasmSerialized]`. |
| Caches / UI state you rebuild in `Start` or `OnEnable` | `[NonWasmSerialized]` on public, or just keep private without `[WasmSerialized]`. |
| Custom data types | Mark the class with `[WasmSerialized]`. Fields follow the normal public/attribute rule. |

## Related

[Authoring](authoring.md) shows where these attributes fit in the normal workflow, and [Runtime Lifecycle](runtime-lifecycle.md) follows the `_deserializeInstance` call path. See [Events](events.md) for the `OnBeforeSerialize` / `OnAfterDeserialize` hooks if you need to transform state.
