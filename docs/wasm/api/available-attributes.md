---
title: Available Attributes
description: The C# attributes that matter in CVR WASM scripts, for serialization and UnityEvent calls, and which Unity attributes the runtime ignores.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
---

CVR adds four attributes of its own in the `WasmScripting` namespace: `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` and the placeholder `[WasmRuntimeInitializeOnLoadMethod]`. You use the first three to control what gets serialized into your module and which methods the host can call by name. Unity's inspector attributes keep working in the editor, but CVR's runtime never reads them. None of this changed in CCK 4.0.2 Preview.3-Wasm.44.

## CVR attributes

The CCK sources are in the `WasmScripting` namespace (Assembly-CSharp.dll), and the game has matching copies in its own `WasmScripting` namespace (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribute | Targets | Purpose |
| --- | --- | --- |
| `[WasmSerialized]` | field, class | Opts a private field into serialization. On a class, allows fields of that class type to be serialized. |
| `[NonWasmSerialized]` | field | Excludes a public field from serialization. |
| `[ExternallyVisible]` | method | Makes a method callable by name from the host (UnityEvents, script events). |
| `[WasmRuntimeInitializeOnLoadMethod]` | not restricted | Placeholder. The source carries a TODO and nothing reads it. |

### `[WasmSerialized]`

Defined in `WasmScripting.allow`. According to its doc comment, C# basic types (`int`, `bool`, `string`, ...), Unity objects, arrays, `IList` and `IDictionary` are serialized by default. A field whose type is a custom class without `[WasmSerialized]` is skipped entirely, so whatever you set on it in the inspector never reaches the module.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

The serializer (`WasmScripting.Serialization.WasmSerializer`) runs at build time and writes each behaviour's values into its `WasmRuntimeBehaviour`. See [Serialization](../serialization.md).

### `[NonWasmSerialized]`

This one is also in `WasmScripting.allow`. Put it on a public field that should stay out of the module, such as debug or editor-only state.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Defined in `WasmScripting.ExternallyVisibleAttribute` as `[AttributeUsage(AttributeTargets.Method)]`.

Every method the host calls by name needs it. That includes persistent UnityEvent listeners (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animation events) and any script event the host triggers by method name. The build processor rewires the listener whether or not the attribute is there, but without it the guest dispatcher has no entry for the name and the call does nothing. The button looks wired up in the inspector and does nothing when pressed.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

You don't need it for Unity lifecycle and physics methods (`Start`, `Update`, `OnTriggerEnter`, ...), CVR game events (`OnPlayerJoined`, `OnInstanceOwnerChange`, ...), delegate subscriptions such as `Networking.OnReceiveMessage`, or direct calls between your own behaviours. See [Unity Events Rewiring](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` only declares the class, with a TODO to implement it. Nothing in the CCK build or the game reads it, so it never fires.

## Unity attributes

| Attribute | Effect in a WASM script |
| --- | --- |
| `[SerializeField]` | Shows a private field in the inspector. To get its value into the module you still need `[WasmSerialized]`, because only public fields are serialized by default. |
| `[Serializable]` | Makes a custom class editable in the inspector. Pair it with `[WasmSerialized]` so the values get serialized. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Editor only. They shape the inspector while you author the `WasmBehaviour`. |
| `[ContextMenu]` | Runs in the editor only, never in CVR. |
| `[DefaultExecutionOrder]` | Never changes when the VM runs relative to Unity or CVR systems. The host sends each `Update`, `LateUpdate` and `FixedUpdate` as one call per VM carrying the handles of all active behaviours, so any ordering between behaviours happens inside the guest runtime, which is not part of the reference sources. Don't rely on it. |
| `[RuntimeInitializeOnLoadMethod]` | Unity's version is never invoked by the WASM runtime. |
| `[DllImport]` | Cannot work. A module can only import what the CVR linker defines. |
| `[Preserve]` | Has no effect on NativeAOT trimming. |

## Related

[Authoring](../authoring.md) shows where these attributes fit in the workflow, [Serialization](../serialization.md) covers what gets serialized and how, and [Unity Events Rewiring](../unity-events-rewiring.md) explains why `[ExternallyVisible]` is required.
