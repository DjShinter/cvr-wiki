---
title: 可用特性
description: "ChilloutVR WASM 脚本中的 C# 特性：哪些字段会传入脚本、按钮可以调用哪些方法，以及哪些特性会导致构建失败。"
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

WASM 脚本中的特性决定两件事：Inspector 中设置的哪些字段值会传入游戏中的脚本，以及按钮或其他 UnityEvent 可以调用哪些方法。CVR 添加的 `[WasmSerialized]`、`[NonWasmSerialized]` 和 `[ExternallyVisible]` 均位于 `WasmScripting` 命名空间中。部分 Unity 特性也能使用，但有几个常用特性会导致构建失败。

## 传入脚本的字段 [#which-fields-reach-your-script]

Inspector 中设置的值会在构建时保存，并在 `Awake` 运行前赋给相应的字段。以下字段会参与保存：

| 字段 | 是否保存 |
| --- | --- |
| `public` | 是，除非标记了 `[NonWasmSerialized]` 或 `[NonSerialized]` |
| `private` 字段，标记了 `[WasmSerialized]` 或 `[SerializeField]` | 是 |
| 其他 `private` 字段 | 否，初始值为默认值 |

| 字段类型 | 是否保存 |
| --- | --- |
| 数值、`bool`、枚举以及 `Vector3`、`Color` 或 `LayerMask` 等 Unity 结构体 | 是 |
| `string` | 是 |
| Unity 对象的引用，包括组件、游戏对象、材质、音频剪辑和其他资源 | 是 |
| `UnityEvent` | 是 |
| 标记了 `[WasmSerialized]` 或 `[Serializable]`、声明为 `partial` 且不是泛型的自定义类 | 是，逐个保存字段，但该类的所有实例字段都必须符合上述保存规则。只要有一个字段不符合规则（未标记 `[SerializeField]` 或 `[WasmSerialized]` 的私有字段、标记了 `[NonSerialized]` 或 `[NonWasmSerialized]` 的字段、字典或自动属性），就会跳过所有以该类为类型的字段，且不会发出警告 |
| 以上类型的数组和 `List<T>` | 是 |
| 字典、声明为 `IList<T>` 等接口类型的字段，以及未标记上述任一特性的类 | 否 |

`[WasmSerialized]` 的注释将 `IList` 和 `IDictionary` 列为默认保存的类型。在当前 CCK 中，`List<T>` 字段会保存，但声明为 `IList<T>` 等接口类型的字段以及所有字典都会被跳过。详情见[序列化](../serialization.md)。

## CVR 特性 [#cvr-attributes]

| 特性 | 适用对象 | 用途 |
| --- | --- | --- |
| `[WasmSerialized]` | 字段或类 | 用在私有字段上时保存其值，用在类上时允许保存以该类为类型的字段 |
| `[NonWasmSerialized]` | 字段 | 跳过公共字段 |
| `[ExternallyVisible]` | 方法 | 允许按钮的 `onClick` 等 UnityEvent 按名称调用方法 |

### 类上的 `[WasmSerialized]` [#wasmserialized-on-a-class]

用作字段类型的类必须标记 `[WasmSerialized]` 或 `[Serializable]`，并声明为 `partial`，因为 CCK 会向类本身添加保存字段值的代码。如果没有声明 `partial`，只要字段有值，CCK 就会在构建时抛出 `InvalidCastException`。此外，Unity 会为 Inspector 中显示的每个 `[Serializable]` 字段填充值。需要在 Inspector 中编辑这些值时，添加 `[Serializable]`，因为 Unity 在这里仅显示标记了 `[Serializable]` 的类。

该类的每个实例字段都必须符合上述保存规则。只要有一个私有辅助字段、一个标记了 `[NonSerialized]` 或 `[NonWasmSerialized]` 的字段，或者一个自动属性，CCK 就会跳过所有以该类为类型的字段，且不会发出警告。即使类仍因 `[Serializable]` 而显示在 Unity 的 Inspector 中，情况也是如此。将辅助状态保存在脚本行为中即可。类中的方法、`static` 字段和 `const` 字段不受此限制（见[序列化](../serialization.md#your-own-classes-and-structs)）。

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

### `[ExternallyVisible]` [#externallyvisible]

UnityEvent 调用的每个方法都需要此特性，包括 `Button.onClick`、`Toggle.onValueChanged`、`Slider.onValueChanged` 和内容中其他 UnityEvent 的持久化监听器。构建时，无论方法是否有此特性，CCK 都会重新绑定监听器，使其按名称调用方法。但在游戏中，只有标记了此特性的方法才能按名称找到。缺少此特性时，Inspector 中的按钮看起来已绑定方法，但按下后不会执行任何操作，也不会报错。[Unity 事件重新绑定](../unity-events-rewiring.md)列出了方法可以接收的实参类型。

Unity 消息（`Start`、`Update`、`OnTriggerEnter` 等）、CVR 事件（`OnPlayerJoined`、`OnInputReady` 等）、通过委托订阅的事件（如 `Networking.OnReceiveMessage`），以及自定义脚本行为之间的调用都不需要此特性。

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

CCK 供 Unity 使用的 API 中将此特性声明为占位特性，没有任何代码读取它，WASM 构建所用的 API 也没有它。因此，使用此特性的脚本会因 CS0246 错误而构建失败。

## Unity 特性 [#unity-attributes]

| 特性 | 在 WASM 脚本中的效果 |
| --- | --- |
| `[SerializeField]` | 在 Inspector 中显示私有字段，并像 `[WasmSerialized]` 一样保存其值 |
| `[Serializable]` | 在 Inspector 中显示自定义类，配合 `partial` 保存其值（见上文） |
| `[NonSerialized]` | 与 `[NonWasmSerialized]` 一样，跳过公共字段 |
| `[Header]`、`[Tooltip]`、`[Range]`、`[Space]`、`[ColorUsage]`、`[HideInInspector]`、`[RequireComponent]` | 可以通过构建，仅在 Unity 编辑器中生效。标记了 `[HideInInspector]` 的公共字段仍会保存，值为 Unity 保留的值 |
| `[TextArea]`、`[Multiline]`、`[Min]`、`[FormerlySerializedAs]`、`[ContextMenu]` | 仅存在于 Unity 中，会导致构建失败。按照示例，将它们放在 `#if !CVR_SCRIPTING_ENVIRONMENT` 内 |
| `[RuntimeInitializeOnLoadMethod]`、`[Preserve]` | WASM 构建中不存在，会导致构建失败。即使存在，也没有代码会使用这些特性 |
| `[DefaultExecutionOrder]` | 可以通过构建，但在游戏中无效。每个脚本行为的执行顺序值相同，同一内容中的各脚本行为之间没有固定的执行顺序 |
| `[DllImport]` | 可以通过构建，但游戏中没有可加载的原生代码，调用该方法会抛出 `PlatformNotSupportedException`（`Lazy PInvoke resolution is not supported when targeting WebAssembly.`） |

如果一个脚本行为必须先于另一个运行，可从前者调用后者，以确保顺序。例如，让一个脚本行为的 `Update` 调用另一个脚本行为的方法。

## 相关页面 [#related]

[序列化](../serialization.md)介绍哪些值会保存以及保存的时机，[Unity 事件重新绑定](../unity-events-rewiring.md)说明为何需要 `[ExternallyVisible]`，[脚本编写](../authoring.md)介绍这些特性在编写流程中的用途。
