---
title: Available Attributes
description: The C# attributes that matter in ChilloutVR WASM scripts, which fields reach your script and which methods buttons can call, and which Unity attributes build, do nothing or break the build.
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
---

Attributes decide two things in a WASM script: which field values from the inspector reach your script in the game, and which methods a button or other UnityEvent can call. CVR adds `[WasmSerialized]`, `[NonWasmSerialized]` and `[ExternallyVisible]` in the `WasmScripting` namespace. Several Unity attributes work too, and a few common ones break the build.

## Which fields reach your script

The values you set in the inspector are saved when you build, and your fields hold them before `Awake` runs. These fields are saved:

| Field | Saved |
| --- | --- |
| `public` | Yes, unless it has `[NonWasmSerialized]` or `[NonSerialized]` |
| `private` with `[WasmSerialized]` or `[SerializeField]` | Yes |
| Any other `private` field | No, it starts with its default value |

| Field type | Saved |
| --- | --- |
| Numbers, `bool`, enums and Unity structs such as `Vector3`, `Color` or `LayerMask` | Yes |
| `string` | Yes |
| References to Unity objects: components, game objects, materials, audio clips and other assets | Yes |
| `UnityEvent` | Yes |
| Your own classes marked `[WasmSerialized]` or `[Serializable]`, declared `partial` and not generic | Yes, field by field, but only if every instance field of the class is saved by these rules. If even one would not be (a private field without `[SerializeField]` or `[WasmSerialized]`, a `[NonSerialized]` or `[NonWasmSerialized]` field, a dictionary, an auto-property), every field of that class type is skipped without a warning |
| Arrays and `List<T>` of the types above | Yes |
| Dictionaries, fields typed as an interface such as `IList<T>`, and classes with neither attribute | No |

The comment on `[WasmSerialized]` lists `IList` and `IDictionary` as saved by default. In the current CCK a `List<T>` field is saved, but a field typed as an interface such as `IList<T>` and any dictionary are skipped. [Serialization](../serialization.md) covers the details.

## CVR attributes

| Attribute | Goes on | What it does |
| --- | --- | --- |
| `[WasmSerialized]` | Field or class | On a private field, saves its value. On a class, lets fields of that class type be saved |
| `[NonWasmSerialized]` | Field | Leaves a public field out |
| `[ExternallyVisible]` | Method | Lets a UnityEvent, such as a button's `onClick`, call the method by name |

### `[WasmSerialized]` on a class

A class you use as a field type must be marked `[WasmSerialized]` or `[Serializable]`, and it must be declared `partial`, because the CCK adds the saving code to the class itself. Without `partial` the CCK throws an `InvalidCastException` as you build whenever the field holds a value, and Unity fills in every `[Serializable]` field it shows in the inspector. Add `[Serializable]` if you want to edit the values in the inspector, since Unity only shows `[Serializable]` classes there.

Every instance field of the class must itself be saved by the rules above. One private helper field, one `[NonSerialized]` or `[NonWasmSerialized]` field or one auto-property makes the CCK skip every field of that class type without a warning, even though Unity still shows a `[Serializable]` class in the inspector. Keep helper state in the behaviour instead; methods, `static` fields and `const` fields are fine (see [Serialization](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]`

Every method a UnityEvent calls needs it: persistent listeners on `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` and the other UnityEvents in your content. When you build, the CCK rewires such a listener to call your method by name whether or not the attribute is there, but only methods with the attribute can be found by name in the game. Without it the button looks wired up in the inspector and does nothing when pressed, with no error. [Unity Events Rewiring](../unity-events-rewiring.md) lists the argument types a method can take.

You don't need it for Unity messages (`Start`, `Update`, `OnTriggerEnter` and the rest), CVR events (`OnPlayerJoined`, `OnInputReady` and the rest), delegates you subscribe to such as `Networking.OnReceiveMessage`, or calls between your own behaviours.

### `[WasmRuntimeInitializeOnLoadMethod]`

The CCK's Unity copy declares this attribute as a placeholder, nothing reads it, and the build's API does not have it, so a script that uses it fails to build with CS0246.

## Unity attributes

| Attribute | In a WASM script |
| --- | --- |
| `[SerializeField]` | Shows a private field in the inspector and saves its value, like `[WasmSerialized]` |
| `[Serializable]` | Shows your class in the inspector, and with `partial` saves it (see above) |
| `[NonSerialized]` | Leaves a public field out, like `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Build, and only matter in the Unity editor. A public field with `[HideInInspector]` is still saved, with whatever value Unity kept for it |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Exist only in Unity, so the build fails. Put them inside `#if !CVR_SCRIPTING_ENVIRONMENT`, as in the example |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Not in the build, so the build fails. Nothing would call them anyway |
| `[DefaultExecutionOrder]` | Builds, but has no effect in the game: every behaviour gets the same order, and behaviours of the same content run in no fixed order relative to each other |
| `[DllImport]` | Builds, but there is no native code to load in the game: calling the method throws `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

If one behaviour must run before another, call the second from the first instead of relying on order: let one behaviour's `Update` call a method on the other.

## Related

[Serialization](../serialization.md) covers what gets saved and when, [Unity Events Rewiring](../unity-events-rewiring.md) explains why `[ExternallyVisible]` is required, and [Authoring](../authoring.md) shows where these attributes fit in the workflow.
