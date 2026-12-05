---
title: 可用的特性
description: 了解 CVR WASM 脚本用哪些 C# 特性控制序列化和 UnityEvent 调用，以及运行时会忽略哪些 Unity 特性。
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR 在 `WasmScripting` 命名空间中添加了四个特性，分别是 `[WasmSerialized]`、`[NonWasmSerialized]`、`[ExternallyVisible]`，以及用作占位的 `[WasmRuntimeInitializeOnLoadMethod]`。你可以用前三个特性控制哪些数据会序列化到模块里，以及宿主可以按名称调用哪些方法。Unity 的 Inspector 特性在编辑器里仍然有效，CVR 运行时不会读取它们。CCK 4.0.3-Preview.2-WASM 的行为与此前一致。

## CVR 特性

CCK 的实现位于 Assembly-CSharp.dll 的 `WasmScripting` 命名空间。游戏自身的 `WasmScripting` 命名空间中也有对应的实现（`WasmScripting.WasmSerializedAttribute`、`WasmScripting.NonWasmSerializedAttribute`、`WasmScripting.ExternallyVisibleAttribute`、`WasmScripting.WasmRuntimeInitializeOnLoadMethod`）。

| 特性 | 适用对象 | 用途 |
| --- | --- | --- |
| `[WasmSerialized]` | 字段、类 | 加在私有字段上时，将该字段纳入序列化。加在类上时，允许序列化以该类为类型的字段。 |
| `[NonWasmSerialized]` | 字段 | 将公共字段排除在序列化之外。 |
| `[ExternallyVisible]` | 方法 | 让宿主能按名称调用方法，例如响应 UnityEvent 或脚本事件时。 |
| `[WasmRuntimeInitializeOnLoadMethod]` | 无限制 | 占位特性。源码中留有 TODO，目前没有代码读取它。 |

### `[WasmSerialized]`

此特性在 `WasmScripting.allow` 中定义。根据它的文档注释，C# 基本类型（如 `int`、`bool`、`string`）、Unity 对象、数组、`IList` 和 `IDictionary` 默认会序列化。如果字段的类型是未加 `[WasmSerialized]` 的自定义类，整个字段都会被跳过，你在 Inspector 里设置的值也不会写入模块。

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

序列化器（`WasmScripting.Serialization.WasmSerializer`）在构建时运行，将每个脚本行为的字段值写入对应的 `WasmRuntimeBehaviour`。参见[序列化](../serialization.md)。

### `[NonWasmSerialized]`

这个特性也在 `WasmScripting.allow` 中。把它加到无需写入模块的公共字段上，例如调试用的字段或仅在编辑器中使用的状态。

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

`WasmScripting.ExternallyVisibleAttribute` 的声明使用了 `[AttributeUsage(AttributeTargets.Method)]`。

凡是宿主按名称调用的方法，都需要加上此特性。这包括持久化的 UnityEvent 监听器（如 `Button.onClick`、`Toggle.onValueChanged`、`Slider.onValueChanged` 和动画事件），也包括宿主通过方法名触发的脚本事件。构建处理器总会重新绑定监听器。缺少这个特性时，模块内的事件分发器找不到对应的方法名，调用也就不会执行。你会看到按钮在 Inspector 里已经绑定了方法，实际按下去却没有反应。

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unity 生命周期和物理回调（如 `Start`、`Update`、`OnTriggerEnter`）、CVR 游戏事件（如 `OnPlayerJoined`、`OnPlayerLeft`）、通过委托订阅的事件（如 `Networking.OnReceiveMessage`），以及你自己的脚本行为之间的直接调用，都无需此特性。参见 [Unity 事件重新绑定](../unity-events-rewiring.md)。

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` 目前只有类声明和一条待实现的 TODO。CCK 构建流程和游戏都不读取它，因此它永远不会触发。

## Unity 特性

| 特性 | 在 WASM 脚本中的效果 |
| --- | --- |
| `[SerializeField]` | 让私有字段显示在 Inspector 中。默认只序列化公共字段，因此还要加上 `[WasmSerialized]`，该字段的值才会写入模块。 |
| `[Serializable]` | 让自定义类可以在 Inspector 中编辑。和 `[WasmSerialized]` 一起用，才能序列化其中的值。 |
| `[Header]`、`[Tooltip]`、`[Range]`、`[Space]`、`[TextArea]`、`[ColorUsage]`、`[HideInInspector]`、`[FormerlySerializedAs]` | 仅在编辑器中生效，影响你编写 `WasmBehaviour` 时 Inspector 的显示。 |
| `[ContextMenu]` | 只在编辑器中执行。 |
| `[DefaultExecutionOrder]` | 不会改变虚拟机相对于 Unity 或 CVR 系统的执行时机。对于 `Update`、`LateUpdate` 和 `FixedUpdate`，宿主每次只向各虚拟机发起一次调用，并传入所有活跃脚本行为的句柄。各行为的执行顺序由模块运行时决定，参考源码未包含这部分实现。编写脚本时不要依赖此特性控制顺序。 |
| `[RuntimeInitializeOnLoadMethod]` | WASM 运行时不会调用通过 Unity 这个特性标记的方法。 |
| `[DllImport]` | 无法使用。模块只能导入 CVR 链接器定义的函数。 |
| `[Preserve]` | 不影响 NativeAOT 的代码裁剪。 |

## 相关页面

[脚本编写](../authoring.md)介绍在什么环节使用这些特性，[序列化](../serialization.md)说明哪些数据会序列化以及如何序列化，[Unity 事件重新绑定](../unity-events-rewiring.md)解释为什么需要 `[ExternallyVisible]`。
