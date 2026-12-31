---
title: Serialization
description: Which inspector values reach the fields of a ChilloutVR WASM script, the supported types and attributes, references to objects and assets, UnityEvent fields, and what is not saved.
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
---

The values you set on a script in the Unity inspector are saved when you build, and the game puts them back into your fields when the content loads, before `Awake`. That is the only thing serialization does: it carries editor values into the game. Nothing your script changes while it runs is saved, and every load starts again from the inspector values. To keep data between visits, a world script has to write it with [File Storage](file-storage.md).

## Which fields are included

| Field | Included |
| --- | --- |
| `public` instance field of a supported type | Yes, unless it has `[NonWasmSerialized]` or `[System.NonSerialized]`. |
| `private`, `protected` or `internal` field with `[SerializeField]` | Yes, and Unity shows it in the inspector. |
| `private` field with `[WasmSerialized]` | Yes, but Unity neither shows nor saves it, so it only carries the value the field has in the editor when you build. |
| `static` and `const` fields | No. |
| Properties, including auto-properties | No. |
| `public readonly` field | The build fails with `CS0192`. Add `[NonWasmSerialized]` or drop `readonly`. |

For a private field you want to edit in the inspector, use `[SerializeField]`, exactly as in Unity. `[WasmSerialized]` is only useful for a value you compute in the editor, for example in `OnBeforeSerialize`.

A field that is not included is not empty in the game: it has whatever your field initializer or constructor gives it, because the game creates your script with `new` before it applies the saved values.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Supported types

| Kind | Types |
| --- | --- |
| C# values | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string`, and any `enum` |
| Unity values | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity objects | `GameObject`, any component including your other scripts, and assets such as `Material`, `Mesh`, `Texture2D` or `AudioClip` |
| Curves | `AnimationCurve`, `Gradient` |
| Events | `UnityEvent` compiles and keeps its listeners in the inspector, but they never run in the current CCK (see [UnityEvent fields](#unityevent-fields)) |
| Your own types | Classes and structs marked `[Serializable]` and `partial` (see below) |
| Collections | `T[]` and `List<T>` of any type above |

These are not supported, and fields of these types are skipped without a warning: `decimal`, `Dictionary` and the other collection types, arrays or lists of arrays or lists (`int[][]`, `List<int[]>`), generic classes of your own, and fields typed as an interface. `UnityEvent<T>` does not compile at all.

## Your own classes and structs

Mark a class or struct `[System.Serializable]` and `partial`. Unity needs `[Serializable]` to show the type in the inspector, and the build generates the code that saves it into the `partial` half. `[WasmSerialized]` on a class also works for the build, but Unity then neither shows nor saves the field, and it cannot be put on a struct at all.

Every instance field of the type must itself be included by the rules above: public and of a supported type, or marked `[SerializeField]`. One private helper field, one field marked `[NonSerialized]` or `[NonWasmSerialized]`, or one auto-property makes the whole type unsupported, and every field of that type is skipped without a warning. Keep helper state in the script instead, or in a second type that you do not serialize. Methods, `static` fields and `const` fields are fine.

## References to objects and assets

A reference field holds a handle to the object in the game (see [How Scripts Run](architecture.md#object-references-are-handles)). What you can do with it depends on what it points at:

| The field points at | In the game |
| --- | --- |
| An object or component inside your content | A live reference you may read and change. |
| Another of your scripts | That script object itself, with its fields and methods. |
| An asset such as a material, mesh, texture or audio clip | A reference you may read and change. |
| A prefab asset from your project | Unusable: every checked call on it fails, including `Instantiate`. Reference a copy in your scene or prop instead. |
| A ScriptableObject of your own | Not supported. The module has no copy of your asset's class or data, so keep shared data on a script instead. |

`AnimationCurve` and `Gradient` fields arrive as live references to the game's copy, so `speedCurve.Evaluate(t)` is a call into the game. Cache the results if you evaluate them often.

## UnityEvent fields

A `public UnityEvent` field compiles and shows the usual event list in the inspector, but in the current CCK the build does not connect the listeners you add there: calling `Invoke()` on the field does nothing, whatever the listeners are, and neither the build nor the game warns you. Call the methods you need from your script instead, for example through a field that references the other script.

The other direction, a UI button or CVR Interactable calling your script, works with arguments and is covered on [Calling Scripts from Unity Events](unity-events-rewiring.md).

## Running code around serialization

Two events let you hook in. `OnBeforeSerialize` runs in the Unity editor while you build, right before the values are read, so you can compute data that ends up in the build. `OnAfterDeserialize` runs in the game right after the values are applied and before `Awake`. An exception in `OnAfterDeserialize` stops the whole module, so keep it simple.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Inspector attributes

The module knows these Unity attributes, so you can use them on fields: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` and, on classes, `[RequireComponent]` and `[DefaultExecutionOrder]` (which compiles but has no effect, see [Execution order](events.md#execution-order)). Other Unity attributes such as `[TextArea]`, `[Min]`, `[ContextMenu]` or `[FormerlySerializedAs]` compile in Unity but fail the WASM build with `CS0246`. Hide them behind `#if !CVR_SCRIPTING_ENVIRONMENT` if you need them in the editor (see [Authoring](authoring.md#compile-defines)).

## What is not saved

| What | What you get instead |
| --- | --- |
| Changes your script makes while running | Lost when the content unloads. Save world data with [File Storage](file-storage.md). |
| State on other clients | Every client, including a late joiner, starts from the inspector values. Send state with [Networking](networking.md). |
| Field values of the original when you `Instantiate` it | The copy's scripts get the inspector values saved at build time. Set what you need on the copy after `Instantiate`. |
| `static` fields | Shared by all scripts of one content and reset each time the content loads. |
| Fields of unsupported types | Their initializer value. |

## Related

[Authoring](authoring.md) shows where these attributes fit when you write a script, [Script Lifecycle](runtime-lifecycle.md) when the values are applied, and [Events](events.md) the full list of events.
