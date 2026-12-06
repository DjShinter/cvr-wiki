---
title: 序列化
description: "WasmBehaviour 字段在 Inspector 中的设置如何传给运行中的脚本，以及如何用特性指定哪些字段参与序列化。"
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Unity 的 Inspector 窗口中为 `WasmBehaviour` 设置的初始值会在构建时序列化到构建产物中，待脚本行为实例化时，再由 WASM 模块反序列化，供脚本使用。默认情况下，类型受支持的公共字段会参与序列化。要纳入私有字段或自定义类，可加上 `[WasmSerialized]`，要排除公共字段，则加上 `[NonWasmSerialized]`。

## 默认序列化规则 [#default-behavior]

未添加特性的字段，必须是类型受支持的公共实例字段才会参与序列化。该字段可以直接声明在 `WasmBehaviour` 的子类中，也可以位于通过该子类逐层引用的对象中，前提是引用链上的各个类也符合序列化条件。下表所列的受支持类型来自 `WasmSerializedAttribute` 的文档注释。

| 类别 | 类型 |
| --- | --- |
| C# 基本类型 | `bool`、`byte`、`sbyte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`、`float`、`double`、`decimal`、`char`、`string` |
| Unity 对象 | `UnityEngine.Object` 的子类（例如 `GameObject`、`Component`、`ScriptableObject` 和资源对象） |
| 容器 | `T[]`、`IList<T>`、`IDictionary<K,V>`，要求元素类型 `T`、键类型 `K` 和值类型 `V` 本身均可序列化 |

只要在 WASM 绑定范围内，Unity 结构体也可按 Unity 类型的规则序列化，常见的 `Vector3`、`Quaternion`、`Color`、`Bounds` 等结构体均已绑定。

## 序列化特性 [#the-attributes]

以下两个特性均定义在 `WasmScripting` 命名空间中，完整类型名分别为 `WasmScripting.WasmSerializedAttribute` 和 `WasmScripting.NonWasmSerializedAttribute`。

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### 字段上的 `[WasmSerialized]` [#wasmserialized-on-a-field]

在非公共字段上标注此特性，即可将该字段纳入序列化。

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### 类上的 `[WasmSerialized]` [#wasmserialized-on-a-class]

要序列化自定义类（非 Unity 类型）的字段，必须在类本身加上此特性。否则，外层序列化器只会访问该引用，跳过引用所指对象中的所有字段。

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

### 公共字段上的 `[NonWasmSerialized]` [#nonwasmserialized-on-a-public-field]

对于存放临时 UI 状态或调试状态的公共字段，可用此特性将其排除在序列化之外。

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## 序列化与反序列化流程 [#when-serialization-happens]

1. 构建时，`WasmBuildProcessor.BuildScripts` 会对场景中的每个 `WasmBehaviour` 调用 `WasmSerializer.SerializeBehaviour(component, eventContext)`，将 Inspector 中的状态打包成 `WasmSerializedObject`，其中包含 `references[]` 和一个二进制数据块。结果写入替换组件上的 `WasmRuntimeBehaviour.serializationData`。
2. 在运行时的虚拟机初始化阶段，先通过 `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` 为每个脚本行为分配 WASM 句柄，再由 `MarshalSerializedObject(vmData)` 将序列化数据块复制到模块内存并返回指针，最后通过 `_deserializeInstance(handle, ptr)` 让模块从该地址读取数据并恢复字段状态。

序列化数据还包含 Unity 对象引用数组 `references[]`，因此 GameObject 和 Component 字段在运行时仍会引用构建时指定的对象。

## 序列化不保留的数据 [#what-does-not-survive-serialization]

| 数据 | 运行时状态 |
| --- | --- |
| 类型不受支持且未标注 `[WasmSerialized]` 的字段 | 反序列化后，字段值始终为 null。 |
| 方法的局部变量 | 仅在运行时存在。 |
| 静态字段 | 属于模块的全局状态，由各脚本行为共享，虚拟机重启后不会保留。 |
| 委托、函数指针、原生裸指针 | 这些值不会随序列化数据传入模块。 |

## UnityEvent 持久化调用 [#unityevents]

构建时，CCK 会将 Inspector 中配置的持久化调用（例如 `Button.onClick` 上添加的调用）改接到 `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`。CCK 仅替换调用目标，原有的 `m_Arguments` 和 `m_Mode` 序列化状态都会保留。具体过程见 [Unity 事件重新绑定](unity-events-rewiring.md)。

## 标记接口 [#interface]

序列化器根据标记接口 `IWasmSerialized`（即 `WasmScripting.IWasmSerialized` 和 `IWasmSerialized` 两种形式）识别哪些对象参与序列化，`WasmBehaviour` 隐式实现了该接口。

## 字段配置建议 [#practical-guidance]

| 数据 | 配置方式 |
| --- | --- |
| 需在 Inspector 中显示的数据 | 使用公共字段，便于编辑并能保留设定值。 |
| 需在多次运行之间保留的私有辅助字段 | 标注 `[WasmSerialized]`。 |
| 在 `Start` 或 `OnEnable` 中重建的缓存或 UI 状态 | 在公共字段上标注 `[NonWasmSerialized]`，或使用未标注 `[WasmSerialized]` 的私有字段。 |
| 自定义数据类型 | 为类标注 `[WasmSerialized]`，类中的字段仍按序列化的默认规则及各字段上的特性处理。 |

## 相关页面 [#related]

[编写 WASM 脚本](authoring.md)说明这些特性在常规编写流程中的用途，[运行时生命周期](runtime-lifecycle.md)则梳理了 `_deserializeInstance` 的调用路径。如需在序列化前或反序列化后转换状态，参见[事件](events.md)中的 `OnBeforeSerialize` 和 `OnAfterDeserialize` 回调。
