---
title: Serialization
description: "Which WasmBehaviour fields carry their inspector values into the running script, and how to include or exclude fields with attributes."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
---

The values you set on a `WasmBehaviour` in the Unity inspector reach your script through serialization. The state is serialized during the build, which bakes those initial values, and deserialized into the WASM guest when the behaviour is instantiated. Public fields of supported types are included by default. Add `[WasmSerialized]` to include private fields or custom classes, and `[NonWasmSerialized]` to leave a public field out.

## Default behavior

Without any attribute, a field is serialized only when both of these hold: it is a public instance field on a `WasmBehaviour` subclass (or on a chain of classes that are themselves serialization-eligible), and its type is one of the supported shapes below. The list comes from the `WasmSerializedAttribute` doc comment.

| Category | Types |
| --- | --- |
| C# primitives | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity objects | `UnityEngine.Object` subclasses (`GameObject`, `Component`, `ScriptableObject`, assets) |
| Containers | `T[]`, `IList<T>`, `IDictionary<K,V>` where `T`/`K`/`V` are themselves serializable |

Unity structs (`Vector3`, `Quaternion`, `Color`, `Bounds`, ...) are supported through the Unity type path as long as the type is bound into the WASM surface, and the standard ones are.

## The attributes

Both live in the `WasmScripting` namespace, as `WasmScripting.WasmSerializedAttribute` and `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` on a field

On a field, the attribute opts a non-public field into serialization.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` on a class

Any custom (non-Unity) class whose fields you want serialized needs the attribute on the class itself. Without it the outer serializer visits the reference but skips everything inside.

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

Use this to keep transient UI or debug state out of serialization.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## When serialization happens

1. At build time, `WasmBuildProcessor.BuildScripts` calls `WasmSerializer.SerializeBehaviour(component, eventContext)` on each in-scene `WasmBehaviour`. That captures the inspector state as a `WasmSerializedObject` (`references[]` plus a blob), which is stored on the replacement `WasmRuntimeBehaviour.serializationData`.
2. At runtime, during VM setup, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` gives each behaviour a WASM handle. `MarshalSerializedObject(vmData)` then copies the serialized blob into guest memory and returns a pointer, and `_deserializeInstance(handle, ptr)` asks the guest to rebuild its field state from it.

Because the blob also carries `references[]` (an array of Unity object references), GameObject and Component fields stay live from the build through to runtime.

## What does not survive serialization

| What | Why |
| --- | --- |
| Fields of types not in the supported list and without `[WasmSerialized]` | Always null after deserialization. |
| Local variables in methods | They only exist at runtime. |
| Static fields | Not per-instance. They are global guest state, so they persist across behaviours but not across VM restarts. |
| Delegates / function pointers / raw native pointers | Not carried over. |

## UnityEvents

Persistent calls you add in the Unity inspector (for example on `Button.onClick`) are rewritten at build time to call `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. The original `m_Arguments`/`m_Mode` serialized state is kept and only the target is rerouted. [Unity Events Rewiring](unity-events-rewiring.md) has the details.

## Interface

The serializer recognises participants by the marker interface `IWasmSerialized` (in both `WasmScripting.IWasmSerialized` and `IWasmSerialized`), which `WasmBehaviour` implements implicitly.

## Practical guidance

| Data | What to do |
| --- | --- |
| Anything you want to show in the inspector | Put it on a public field, which both persists and edits cleanly. |
| Private helpers you need to keep across play sessions | `[WasmSerialized]`. |
| Caches / UI state you rebuild in `Start` or `OnEnable` | `[NonWasmSerialized]` on public, or just keep private without `[WasmSerialized]`. |
| Custom data types | Mark the class with `[WasmSerialized]`. Fields follow the normal public/attribute rule. |

## Related

[Authoring](authoring.md) shows where these attributes fit in the normal workflow, and [Runtime Lifecycle](runtime-lifecycle.md) follows the `_deserializeInstance` call path. If you need to transform state on the way in or out, [Events](events.md) has the `OnBeforeSerialize` / `OnAfterDeserialize` hooks.
