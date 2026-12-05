---
title: 序列化
description: "了解 WasmBehaviour 的哪些字段会将 Inspector 中设置的值带到运行时，以及如何通过特性指定要保留或排除的字段。"
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

你在 Unity Inspector 中为 `WasmBehaviour` 设置的值，通过序列化传给运行中的脚本。构建时会把这些初始值序列化到构建产物中。行为实例创建后，WASM 模块会将这些值反序列化。类型受支持的公共字段默认会被序列化。用 `[WasmSerialized]` 纳入私有字段或自定义类，用 `[NonWasmSerialized]` 排除公共字段。

## 默认行为

字段未加任何特性时，必须同时满足两个条件才会被序列化。它必须是 `WasmBehaviour` 子类的公共实例字段，或者是该子类下沿着一连串可序列化的类所访问到的公共实例字段。字段类型也必须属于下表中的一种。这份列表来自 `WasmSerializedAttribute` 的文档注释。

| 类别 | 类型 |
| --- | --- |
| C# 基本类型 | `bool`、`byte`、`sbyte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`、`float`、`double`、`decimal`、`char`、`string` |
| Unity 对象 | `UnityEngine.Object` 的子类，包括 `GameObject`、`Component`、`ScriptableObject` 和资源 |
| 容器 | `T[]`、`IList<T>`、`IDictionary<K,V>`，其中 `T`、`K` 和 `V` 本身必须可序列化 |

Unity 结构体（`Vector3`、`Quaternion`、`Color`、`Bounds` 等）也可以按 Unity 类型处理，前提是该类型在 WASM 绑定范围内。常用的 Unity 结构体都已绑定。

## 序列化特性

这两个特性都位于 `WasmScripting` 命名空间，完整名称分别是 `WasmScripting.WasmSerializedAttribute` 和 `WasmScripting.NonWasmSerializedAttribute`。

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### 将 `[WasmSerialized]` 用于字段

给非公共字段加上这个特性，就会将它纳入序列化。

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### 将 `[WasmSerialized]` 用于类

如果要序列化自定义类（非 Unity 类型）的字段，把特性加在类本身上。缺少这个特性时，外层序列化器会访问该引用，但会跳过引用对象中的所有字段。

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

### 将 `[NonWasmSerialized]` 用于公共字段

用这个特性可以排除临时的 UI 状态或调试状态。

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## 序列化何时发生

1. 构建时，`WasmBuildProcessor.BuildScripts` 对场景中的每个 `WasmBehaviour` 调用 `WasmSerializer.SerializeBehaviour(component, eventContext)`，将 Inspector 中的状态保存成一个 `WasmSerializedObject`，其中包含 `references[]` 和一个二进制数据块。结果保存在用于替换原组件的 `WasmRuntimeBehaviour.serializationData` 中。
2. 运行时，虚拟机初始化期间，`AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` 为每个行为分配一个 WASM 句柄。随后，`MarshalSerializedObject(vmData)` 把序列化的数据块复制到模块内存，并返回一个指针。`_deserializeInstance(handle, ptr)` 让模块用这份数据还原各字段的状态。

数据块还包含 `references[]`，也就是一个 Unity 对象引用数组。因此，GameObject 和 Component 字段在运行时仍会引用构建时指定的对象。

## 哪些数据不会通过序列化保留

| 数据 | 原因 |
| --- | --- |
| 类型不受支持且未使用 `[WasmSerialized]` 的字段 | 反序列化后始终为 null。 |
| 方法中的局部变量 | 只在方法运行时存在。 |
| 静态字段 | 归模块的全局状态所有，由各行为共享。虚拟机重启后，值就会丢失。 |
| 委托、函数指针、未经封装的原生指针 | 序列化不会传递这些值。 |

## UnityEvents

你在 Unity Inspector 中添加的持久化调用（例如在 `Button.onClick` 上添加的调用）会在构建时被改为调用 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`。重新绑定只改动调用目标，并保留原来的 `m_Arguments` 和 `m_Mode` 序列化状态。细节见[Unity 事件重新绑定](unity-events-rewiring.md)。

## 接口

序列化器通过标记接口 `IWasmSerialized` 识别参与序列化的对象。这个接口有 `WasmScripting.IWasmSerialized` 和 `IWasmSerialized` 两种形式，`WasmBehaviour` 会隐式实现它。

## 实用建议

| 数据 | 做法 |
| --- | --- |
| 需要显示在 Inspector 中的数据 | 放在公共字段中，方便编辑，也能保留设置的值。 |
| 需要在多次运行间保留的私有辅助字段 | 加上 `[WasmSerialized]`。 |
| 在 `Start` 或 `OnEnable` 中重建的缓存或 UI 状态 | 公共字段加上 `[NonWasmSerialized]`，或者使用不加 `[WasmSerialized]` 的私有字段。 |
| 自定义数据类型 | 在类上加 `[WasmSerialized]`。类里的字段仍遵循公共字段和特性的常规规则。 |

## 相关页面

[编写 WASM 脚本](authoring.md)介绍在常规流程中何时使用这些特性，[运行时生命周期](runtime-lifecycle.md)介绍 `_deserializeInstance` 的调用路径。如果你需要在序列化前或反序列化后转换状态，可以参阅[事件](events.md)中的 `OnBeforeSerialize` 和 `OnAfterDeserialize` 回调。
