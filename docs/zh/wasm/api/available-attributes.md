---
title: 可用特性
description: CVR WASM 脚本中用于控制序列化和 UnityEvent 调用的 C# 特性，以及 WASM 运行时会忽略的 Unity 特性。
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR 在 `WasmScripting` 命名空间中定义了四个特性。用 `[WasmSerialized]` 和 `[NonWasmSerialized]` 控制哪些数据会序列化到模块，用 `[ExternallyVisible]` 指定宿主可以按名称调用的方法，`[WasmRuntimeInitializeOnLoadMethod]` 则是预留的占位特性。Unity 用来控制 Inspector 的特性仍在编辑器中生效，但 CVR 运行时不会读取这些特性。CCK 4.0.3-Preview.2-WASM 沿用这些规则。

## CVR 特性 [#cvr-attributes]

这些特性在 CCK 中定义于 Assembly-CSharp.dll 的 `WasmScripting` 命名空间，游戏也在自己的 `WasmScripting` 命名空间中提供了对应的实现（`WasmScripting.WasmSerializedAttribute`、`WasmScripting.NonWasmSerializedAttribute`、`WasmScripting.ExternallyVisibleAttribute`、`WasmScripting.WasmRuntimeInitializeOnLoadMethod`）。

| 特性 | 适用对象 | 用途 |
| --- | --- | --- |
| `[WasmSerialized]` | 字段、类 | 标记私有字段后，该字段会参与序列化。用在类上时，可序列化该类型的字段。 |
| `[NonWasmSerialized]` | 字段 | 序列化时跳过标记了此特性的公共字段。 |
| `[ExternallyVisible]` | 方法 | 允许宿主在处理 UnityEvent 或脚本事件时按名称调用该方法。 |
| `[WasmRuntimeInitializeOnLoadMethod]` | 无限制 | 仅作占位，源码中留有 TODO，目前没有代码读取此特性。 |

### `[WasmSerialized]` [#wasmserialized]

此特性定义在 `WasmScripting.allow` 中。根据文档注释，默认参与序列化的类型包括 C# 基本类型（如 `int`、`bool`、`string`）、Unity 对象、数组、`IList` 和 `IDictionary`。如果字段的类型是自定义类，而该类没有标记 `[WasmSerialized]`，序列化器就会跳过整个字段，因此在 Inspector 中为该字段设置的值也不会写入模块。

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

构建时，序列化器 `WasmScripting.Serialization.WasmSerializer` 会将各脚本行为的字段值写入对应的 `WasmRuntimeBehaviour`。具体规则见[序列化](../serialization.md)。

### `[NonWasmSerialized]` [#nonwasmserialized]

此特性也定义在 `WasmScripting.allow` 中，用于标记不应写入模块的公共字段，例如调试字段或仅供编辑器使用的状态字段。

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

`WasmScripting.ExternallyVisibleAttribute` 用 `[AttributeUsage(AttributeTargets.Method)]` 将适用范围限定为方法。

凡是由宿主按名称调用的方法，都必须标记此特性。这既包括 UnityEvent 持久化监听器指向的方法（如 `Button.onClick`、`Toggle.onValueChanged`、`Slider.onValueChanged` 和动画事件绑定的方法），也包括宿主按方法名触发脚本事件时调用的方法。即使方法没有标记，构建处理器也会重新绑定监听器，但模块内的事件分发器找不到对应的方法名，因而无法执行调用。此时，Inspector 会显示按钮已绑定方法，点击按钮却不会执行该方法。

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unity 生命周期和物理回调（如 `Start`、`Update`、`OnTriggerEnter`）、CVR 游戏事件（如 `OnPlayerJoined`、`OnPlayerLeft`）以及通过委托订阅的事件（如 `Networking.OnReceiveMessage`）都无需此特性，项目中的脚本行为彼此直接调用时也一样。调用流程见 [Unity 事件重新绑定](../unity-events-rewiring.md)。

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` 目前只有类声明和一条待实现的 TODO。由于 CCK 构建流程和游戏都不会读取此特性，添加它也不会触发调用。

## Unity 特性 [#unity-attributes]

| 特性 | 在 WASM 脚本中的效果 |
| --- | --- |
| `[SerializeField]` | 在 Inspector 中显示私有字段。WASM 默认只序列化公共字段，因此还需加上 `[WasmSerialized]`，才能将私有字段的值写入模块。 |
| `[Serializable]` | 允许在 Inspector 中编辑自定义类的值。要序列化这些值，还需配合 `[WasmSerialized]`。 |
| `[Header]`、`[Tooltip]`、`[Range]`、`[Space]`、`[TextArea]`、`[ColorUsage]`、`[HideInInspector]`、`[FormerlySerializedAs]` | 仅在编辑器中生效，用于调整 `WasmBehaviour` 在 Inspector 中的显示。 |
| `[ContextMenu]` | 通过此特性配置的调用仅在编辑器内执行，游戏内不会执行。 |
| `[DefaultExecutionOrder]` | 不会改变虚拟机在 Unity 或 CVR 系统中的相对执行顺序。每次分发 `Update`、`LateUpdate` 或 `FixedUpdate` 时，宿主只调用每台虚拟机一次，同时传入所有处于活动状态的脚本行为的句柄。模块运行时负责安排这些行为的执行顺序，参考源码未包含这部分实现，因此不应依赖此特性控制顺序。 |
| `[RuntimeInitializeOnLoadMethod]` | WASM 运行时不会调用由此 Unity 特性标记的方法。 |
| `[DllImport]` | 此特性无法在 WASM 脚本中使用，因为模块只能导入 CVR 链接器定义的函数。 |
| `[Preserve]` | 此特性不会改变 NativeAOT 的代码裁剪结果。 |

## 相关页面 [#related]

[脚本编写](../authoring.md)介绍这些特性在编写流程中的用途，[序列化](../serialization.md)说明哪些数据会写入模块以及如何写入，[Unity 事件重新绑定](../unity-events-rewiring.md)则说明按名称调用时为何需要 `[ExternallyVisible]`。
