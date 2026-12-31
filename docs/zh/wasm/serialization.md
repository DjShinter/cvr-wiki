---
title: 序列化
description: "ChilloutVR WASM 脚本字段可接收的 Inspector 设置值：支持的类型、对象和资源引用、UnityEvent 字段及不会保存的数据。"
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

构建内容时，CCK 会保存 Unity 的 Inspector 窗口中为脚本配置的值。游戏加载内容时，会在 `Awake` 之前将这些值恢复到脚本字段中。序列化的作用仅限于将编辑器中设置的值传入游戏。脚本运行期间所作的任何修改都不会保存，每次加载都会重新使用 Inspector 中的设置值。要在多次访问之间保留数据，世界脚本必须通过[文件存储](file-storage.md)写入数据。

## 参与序列化的字段 [#which-fields-are-included]

| 字段 | 是否参与序列化 |
| --- | --- |
| 类型受支持的 `public` 实例字段 | 是，但标注了 `[NonWasmSerialized]` 或 `[System.NonSerialized]` 的字段除外。 |
| `private`、`protected` 或 `internal` 字段，标注了 `[SerializeField]` | 是，Unity 也会在 Inspector 窗口中显示该字段。 |
| `private` 字段，标注了 `[WasmSerialized]` | 是，但 Unity 不会显示或保存该字段，因此只能传入构建时该字段在编辑器中的值。 |
| `static` 和 `const` 字段 | 否。 |
| 属性，包括自动实现的属性 | 否。 |
| `public readonly` 字段 | 构建失败，报错 `CS0192`。添加 `[NonWasmSerialized]` 或去掉 `readonly`。 |

需要在 Inspector 窗口中编辑私有字段时，和 Unity 中的常规做法一样使用 `[SerializeField]` 即可。`[WasmSerialized]` 仅适用于在编辑器中计算得出的值，例如在 `OnBeforeSerialize` 中计算的值。

未参与序列化的字段在游戏中并非没有值。游戏应用已保存的值之前，会先用 `new` 创建脚本，因此这类字段会保留字段初始化器或构造函数赋予的值。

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

## 受支持的类型 [#supported-types]

| 类别 | 类型 |
| --- | --- |
| C# 值 | `bool`、`byte`、`sbyte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`、`char`、`float`、`double`、`string` 及任意 `enum` |
| Unity 值 | `Vector2`、`Vector3`、`Vector4`、`Vector2Int`、`Vector3Int`、`Quaternion`、`Color`、`Color32`、`Rect`、`RectInt`、`Bounds`、`BoundsInt`、`Matrix4x4`、`LayerMask`、`Plane`、`Ray`、`Ray2D` |
| Unity 对象 | `GameObject`、任意组件（包括其他自定义脚本）及 `Material`、`Mesh`、`Texture2D` 或 `AudioClip` 等资源 |
| 曲线 | `AnimationCurve`、`Gradient` |
| 事件 | `UnityEvent` 可以编译并在 Inspector 窗口中保留监听器，但这些监听器在当前 CCK 中不会执行（见 [UnityEvent 字段](#unityevent-fields)） |
| 自定义类型 | 标注了 `[Serializable]` 和 `partial` 的类及结构体（见下文） |
| 集合 | 上述任意类型的 `T[]` 和 `List<T>` |

以下类型不受支持，构建时会直接跳过这些类型的字段，不会发出警告：`decimal`、`Dictionary` 及其他集合类型，元素为数组或列表的数组或列表（`int[][]`、`List<int[]>`），自定义泛型类，以及以接口为类型的字段。`UnityEvent<T>` 则完全无法编译。

## 自定义类与结构体 [#your-own-classes-and-structs]

为类或结构体添加 `[System.Serializable]` 和 `partial`。Unity 需要 `[Serializable]` 才会在 Inspector 窗口中显示该类型，构建时会在 `partial` 声明的另一部分生成保存数据所需的代码。在类上添加 `[WasmSerialized]` 也能正常构建，但 Unity 不会显示或保存该字段，而且结构体完全无法使用此特性。

该类型的每个实例字段都必须符合上述序列化规则，即为类型受支持的公共字段，或标注了 `[SerializeField]`。只要存在一个私有辅助字段、一个标注了 `[NonSerialized]` 或 `[NonWasmSerialized]` 的字段，或一个自动实现的属性，整个类型就不再受支持。属于该类型的所有字段都会被跳过，且不会发出警告。辅助状态应保留在脚本中，或放在另一个不参与序列化的类型中。方法、`static` 字段和 `const` 字段不影响序列化。

## 对象与资源引用 [#references-to-objects-and-assets]

引用字段保存的是游戏中对象的句柄（见[脚本的运行方式](architecture.md#object-references-are-handles)）。能对该对象执行哪些操作取决于引用指向的内容。

| 字段引用的对象 | 在游戏中的行为 |
| --- | --- |
| 脚本所在内容中的对象或组件 | 可读取和修改的有效引用。 |
| 另一个自定义脚本 | 脚本对象本身，可以访问其字段和方法。 |
| 材质、网格、纹理或音频片段等资源 | 可读取和修改的引用。 |
| 项目中的预制件资源 | 无法使用，所有涉及访问检查的调用都会失败，包括 `Instantiate`。应改为引用场景或道具中的预制件副本。 |
| 自定义 ScriptableObject | 不受支持。模块中没有该资源的类或数据副本，因此应将共享数据放在脚本中。 |

`AnimationCurve` 和 `Gradient` 字段持有游戏中相应副本的有效引用，因此 `speedCurve.Evaluate(t)` 会调用游戏中的方法。如果求值频繁，应缓存结果。

## UnityEvent 字段 [#unityevent-fields]

`public UnityEvent` 字段可以编译，并在 Inspector 窗口中显示常规的事件列表。但当前 CCK 在构建时不会连接其中添加的监听器，因此无论配置了哪些监听器，调用字段的 `Invoke()` 都没有效果，构建和游戏运行时均不会发出警告。应直接从脚本调用所需的方法，例如通过引用其他脚本的字段来调用相应方法。

反过来，UI 按钮或 CVR Interactable 可以调用脚本并传入实参，具体方式见[从 Unity 事件调用脚本](unity-events-rewiring.md)。

## 序列化相关事件 [#running-code-around-serialization]

可以通过两个事件在序列化前后执行代码。`OnBeforeSerialize` 在构建期间的 Unity 编辑器中运行，时机在读取设置值之前，因此可以计算需要保存到构建产物中的数据。`OnAfterDeserialize` 在游戏中应用完设置值后立即运行，早于 `Awake`。`OnAfterDeserialize` 中出现异常会导致整个模块停止运行，因此应尽量保持代码简单。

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

## Inspector 特性 [#inspector-attributes]

模块支持以下 Unity 特性，可用于字段：`[SerializeField]`、`[HideInInspector]`、`[Header]`、`[Space]`、`[Tooltip]`、`[Range]`、`[ColorUsage]`。类上还可使用 `[RequireComponent]` 和 `[DefaultExecutionOrder]`（后者可以编译，但没有效果，见[执行顺序](events.md#execution-order)）。其他 Unity 特性如 `[TextArea]`、`[Min]`、`[ContextMenu]` 或 `[FormerlySerializedAs]` 在 Unity 中可以编译，但会导致 WASM 构建失败并报错 `CS0246`。如需在编辑器中使用，可通过 `#if !CVR_SCRIPTING_ENVIRONMENT` 将其排除在 WASM 构建之外（见[编写 WASM 脚本](authoring.md#compile-defines)）。

## 不会保存的数据 [#what-is-not-saved]

| 数据 | 实际行为 |
| --- | --- |
| 脚本运行期间所作的修改 | 内容卸载时丢失。通过[文件存储](file-storage.md)保存世界数据。 |
| 其他客户端上的状态 | 每个客户端（包括后加入的玩家的客户端）都从 Inspector 中的设置值开始运行。通过[网络通信](networking.md)发送状态。 |
| 用 `Instantiate` 复制对象时原对象的字段值 | 副本上的脚本会取得构建时保存的 Inspector 设置值。在 `Instantiate` 之后为副本设置所需的值。 |
| `static` 字段 | 由同一内容中的所有脚本共享，每次加载内容时重置。 |
| 类型不受支持的字段 | 保留字段初始化器赋予的值。 |

## 相关页面 [#related]

[编写 WASM 脚本](authoring.md)介绍脚本编写过程中这些特性的用途，[脚本生命周期](runtime-lifecycle.md)说明设置值的应用时机，[事件](events.md)列出了所有事件。
