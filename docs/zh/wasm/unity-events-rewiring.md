---
title: Unity 事件重新绑定
description: 介绍 CCK 如何在构建时改写 Unity 的持久化监听器，让 UI 按钮、开关和滑动条能够调用 WASM 脚本行为上的方法。
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

在 Inspector（检视面板）里把按钮连到脚本时，Unity 的 `UnityEvent`（如 `Button.onClick`、`Slider.onValueChanged` 和 CCK 触发器所用的事件）会把这项配置保存为「持久化调用」，也就是指向特定 `Object` 和方法名的序列化数据。CCK 在构建时会替换每个 `WasmBehaviour`，也会改写以它为目标的所有持久化调用。目标会改为替换后的 `WasmRuntimeBehaviour`，调用的方法则换成一组固定的跳板方法之一，由它按方法名将调用分发到 WASM 模块。

## 改写映射表

构建处理器按 `WasmBuildProcessor.RewireMap` 中的映射改写调用。

| 原实参类型（`m_Mode`） | 写入方法 | 触发方法 | 序列化实参字段 |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

`m_Mode` 的取值来自 Unity 的 `PersistentListenerMode` 枚举。

| 值 | 名称 | 改写方式 |
| --- | --- | --- |
| 0 | EventDefined | 使用事件的泛型实参类型，改为对应的写入方法和触发方法。事件不带实参时，改为无实参的 `TriggerScriptEvent`。 |
| 1 | Void | 无实参，改为一次 `TriggerScriptEvent("MethodName")` 调用。 |
| 2 | Object | 改为 `set__InternalEventObjectArg` 和 `TriggerScriptEventObject`。 |
| 3 | Int | 改为 `set__InternalEventIntArg` 和 `TriggerScriptEventInt`。 |
| 4 | Float | 改为 `set__InternalEventFloatArg` 和 `TriggerScriptEventFloat`。 |
| 5 | String | 改为 `set__InternalEventStringArg` 和 `TriggerScriptEventString`。 |
| 6 | Bool | 改为 `set__InternalEventBoolArg` 和 `TriggerScriptEventBool`。 |

## 依次写入实参和触发调用

只要事件模式带有实参，构建处理器就会把原本的一次序列化调用展开为两次连续调用。

1. 写入方法 `set__InternalEventXxxArg(value)` 把固定实参或事件传入的实参存到运行时行为上。
2. 触发方法 `TriggerScriptEventXxx("MethodName")` 把调用分发到 WASM 模块，由模块取出刚存下的实参并调用相应方法。

写入调用的模式值（2 至 6）表示原实参的类型。触发调用一律使用模式 `5`（String），因为它的序列化实参是方法名字符串。

## 固定实参与事件传入的实参

固定实参直接保存在序列化的持久化调用中。例如，你在 Inspector 里为整数事件填入 `42`，此时 `isHardcoded = true`，写入方法收到的就是这个预先保存的值。

事件也可以在运行时传入实参，例如 `Slider.onValueChanged(float)` 会传入滑动条的当前值。此时 `isHardcoded = false`，构建时会将写入方法的实参字段清零，运行时再填入实际值。

## `m_TargetAssemblyTypeName`

改写后的每个调用都会将此字段设为 `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`，也就是宿主侧运行时行为类型的程序集限定名。这样，即使原来的 MonoScript 已被替换，Unity 也能在运行时通过反射找到对应的方法。

## 必须加上 `[ExternallyVisible]`

`WasmScripting.ExternallyVisibleAttribute`（`WasmScripting.ExternallyVisibleAttribute`）标记可从 WASM 模块外部调用的方法。宿主通过 `TriggerScriptEvent(methodName)` 发起这类调用。从 Preview.11-WASM 开始，宿主只能通过这条路径按名称调用方法。

因此，你接到 UnityEvent 持久化监听器上的每个方法都必须是 `public`，并带有 `[ExternallyVisible]`。常见例子有 Button.onClick、Toggle.onValueChanged、Slider.onValueChanged、动画事件和 CVRInteractable。

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### 哪些方法需要加特性

持久化 UnityEvent 监听器引用的方法都需要加，即使监听器不带实参，例如 `UnityEngine.UI.Button.onClick`。凡是由宿主按名称调用的方法也一样，包括 `CVRInteractable` 的方法调用、经 `TriggerScriptEvent` 转发的 `CVRPointer` 事件以及动画事件回调。

### 哪些方法可以省略

Unity 生命周期方法（`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`、`OnDestroy` 以及 `OnTrigger*`／`OnCollision*` 系列）由 `WasmBuildProcessor.ScanForUnityEvents` 按枚举值的名称查找。游戏事件（`OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnPropSpawned/Despawned`、`OnPlayerTriggerEnter/Stay/Exit`、`OnPlayerCollisionEnter/Stay/Exit`、`OnPropTrigger*`、`OnPropCollision*`、`OnPortalCreated/Destroyed`、`OnInstanceOwnerChange`、`OnInputReady`、`OnWorldPermissionsChanged`）也由 `ScanForGameEvents` 用相同方式查找。`OnInstanceOwnerChange` 同样会被识别，但当前游戏版本的 `Networking.GetInstanceOwner()` 无法返回实际的玩家。需要选出权威端时，请参照[网络通信](networking.md#authority-patterns)中的做法。

订阅委托时也可以省略该特性，例如 `Networking.OnReceiveMessage += HandleMessage`。宿主通过委托指针调用处理方法，省去了按名称查找这一步。同一虚拟机里的脚本行为也可直接互相调用（`other.RunMethod()`），这类普通 C# 调用全程在模块内完成。

### 漏加特性时的表现

如果 UnityEvent 指向的方法漏加了特性，Unity 编辑器和 CCK 构建都不会报错。重新绑定仍会把监听器换成 `TriggerScriptEvent("YourMethod")`，但 CCK 工具链生成的模块内事件分发器缺少该方法名对应的条目，运行时会静默跳过调用。Inspector 里看起来已经连好的按钮，按下去却不会执行你的代码。

## 支持的方法签名

重新绑定只支持最多带一个参数的方法。

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Unity 的持久化调用本身就只支持最多一个参数。要调用带多个参数的方法，请先用单参数处理方法接收数据，再在其中调用目标方法。

## 在构建流程中的位置

`WasmBuildProcessor.BuildScripts` 分三步执行，重新绑定在最后一步。

1. 将 `WasmBehaviour` 替换为 `WasmRuntimeBehaviour`，并记下替换前后的实例 ID 对应关系。
2. `RemapWasmBehaviourReferences(...)` 将所有指向旧脚本行为的序列化对象引用改为指向新的运行时行为。
3. `RewireUnityEvents(...)` 递归扫描每个组件中类型为 `PersistentCall` 的 `SerializedProperty` 条目，找出目标实例 ID 已被替换的调用，再按上表改写。

## 调试日志

构建处理器会为每次改写输出日志，例如下面这两行。

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

如果你怀疑某个持久化调用没有被改写，可以在 CCK 构建完成后到 Unity Console 里找对应的日志。

## 要避开的用法

用 `UnityEvent.AddListener(lambda)` 动态注册的监听器只存在于 C# 运行时，WASM 运行时行为没有对应机制。请在 Inspector 中配置持久化调用，或在模块内自己实现事件分发。UI 调用要能重新绑定，方法最多只能有一个参数，参数类型也必须在改写表中。改写只支持表中 Unity 能序列化的基本类型和 `Object`，因此自定义结构体等无法用于这种调用。

## 源码参考

| 类型 | 用途 |
| --- | --- |
| `WasmBuildProcessor` | 包含 `RewireUnityEvents`、`RecursiveRewire`、`RewireCall`、`RewireVoidTarget`、`RewireEventDefinedTarget`，以及将各模式映射到对应写入方法和触发方法的 `RewireMap` 字典。 |
| `WasmRuntimeBehaviour` | 提供重新绑定所指向的 `_InternalEventXxxArg` 写入方法和 `TriggerScriptEvent`／`TriggerScriptEvent{String,Int,Float,Bool,Object}` 跳板方法。 |
| `WasmScripting.ExternallyVisibleAttribute` | 模块内的事件分发器按此特性识别可由宿主调用的方法。 |

## 相关文档

[事件](events.md)列出了构建处理器通过另一套机制扫描的 Unity 事件和游戏事件。[运行时生命周期](runtime-lifecycle.md)介绍接收这些调用的 `scripting_call_trigger_script_event*` 导出项，[编写 WASM 脚本](authoring.md)则列出了脚本行为推荐使用的方法签名。
