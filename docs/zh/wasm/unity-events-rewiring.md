---
title: Unity 事件重新绑定
description: CCK 在构建时改写 Unity 事件的持久化调用，使 UI 按钮、开关和滑动条能够调用 WASM 脚本行为中的方法。
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

在 Inspector 窗口中将按钮绑定到脚本方法时，Unity 会将 `UnityEvent` 的监听器配置（例如 `Button.onClick`、`Slider.onValueChanged` 和 CCK 触发器使用的配置）保存为持久化调用，也就是记录目标 `Object` 和方法名的序列化数据。

CCK 在构建时会替换每个 `WasmBehaviour`，同时改写所有指向这些脚本行为的持久化调用。改写后的调用以对应的 `WasmRuntimeBehaviour` 为目标，改用一组预设跳板方法中的一个，按原方法名将调用分发到 WASM 模块。

## 调用改写映射 [#the-rewrite-map]

构建处理器根据 `WasmBuildProcessor.RewireMap` 选择相应的写入方法和触发方法。

| 原实参类型（`m_Mode`） | 写入方法 | 触发方法 | 序列化实参字段 |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

`m_Mode` 对应 Unity 的 `PersistentListenerMode` 枚举，具体改写方式取决于枚举值。

| 值 | 名称 | 改写方式 |
| --- | --- | --- |
| 0 | EventDefined | 按事件泛型参数所指定的类型选择对应的写入方法和触发方法。事件不传值时，只改写为 `TriggerScriptEvent` 调用。 |
| 1 | Void | 目标方法不接收实参，只需调用一次 `TriggerScriptEvent("MethodName")`。 |
| 2 | Object | 依次调用 `set__InternalEventObjectArg`、`TriggerScriptEventObject`。 |
| 3 | Int | 依次调用 `set__InternalEventIntArg`、`TriggerScriptEventInt`。 |
| 4 | Float | 依次调用 `set__InternalEventFloatArg`、`TriggerScriptEventFloat`。 |
| 5 | String | 依次调用 `set__InternalEventStringArg`、`TriggerScriptEventString`。 |
| 6 | Bool | 依次调用 `set__InternalEventBoolArg`、`TriggerScriptEventBool`。 |

## 实参写入与调用触发 [#the-two-call-pattern]

只要调用模式带有实参，构建处理器就会将原先序列化的一次调用改写为两次连续调用。

1. 调用写入方法 `set__InternalEventXxxArg(value)`，将固定实参或事件传入的实参保存在运行时行为中。
2. 调用触发方法 `TriggerScriptEventXxx("MethodName")`，将调用分发到 WASM 模块，由模块取出已保存的实参并传给目标方法。

写入方法的调用模式用 2 至 6 表示原实参的类型，而触发方法的序列化实参是方法名字符串，因此一律使用模式 `5`（String）。

## 固定实参与事件传入的实参 [#hardcoded-vs-event-defined-arguments]

固定实参会随持久化调用一并序列化。例如，在 Inspector 窗口中为整数事件填入 `42` 后，`isHardcoded = true`，写入方法收到的就是预先保存的这个值。

事件传入的实参在触发时才确定，例如 `Slider.onValueChanged(float)` 会传入滑动条的当前值。这种情况下，`isHardcoded = false`，CCK 在构建时将写入方法的实参字段置零，实际值由运行时填入。

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

改写时，CCK 会将每个调用的这一字段设为 `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`，即宿主侧运行时行为类型的程序集限定名。这样，即使原来的 MonoScript 已不存在，Unity 也能在运行时通过反射找到对应的方法。

## `[ExternallyVisible]` 使用要求 [#externallyvisible-is-required]

`WasmScripting.ExternallyVisibleAttribute` 用于标记可从 WASM 模块外部调用的方法。带有 `WasmScripting.ExternallyVisibleAttribute` 的方法可由宿主通过 `TriggerScriptEvent(methodName)` 调用，自 Preview.11-WASM 起，这也是宿主按名称调用方法的唯一途径。

因此，绑定给 UnityEvent 持久化监听器的方法都必须声明为 `public` 并加上 `[ExternallyVisible]`，例如由 Button.onClick、Toggle.onValueChanged、Slider.onValueChanged、动画事件或 CVRInteractable 调用的方法。

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### 需要此特性的方法 [#what-needs-the-attribute]

只要方法由 UnityEvent 持久化监听器引用，即使监听器不传实参（例如 `UnityEngine.UI.Button.onClick`），该方法也需要此特性。宿主按名称调用的其他方法同样需要此特性，包括 `CVRInteractable` 调用的方法、经 `TriggerScriptEvent` 转发的 `CVRPointer` 事件处理方法，以及动画事件回调。

### 无需此特性的方法 [#what-doesnt]

Unity 生命周期方法（`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`、`OnDestroy`，以及 `OnTrigger*` 和 `OnCollision*` 系列）无需此特性，因为 `WasmBuildProcessor.ScanForUnityEvents` 会按枚举成员的名称查找这些方法。游戏事件（`OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnPropSpawned/Despawned`、`OnPlayerTriggerEnter/Stay/Exit`、`OnPlayerCollisionEnter/Stay/Exit`、`OnPropTrigger*`、`OnPropCollision*`、`OnPortalCreated/Destroyed`、`OnInstanceOwnerChange`、`OnInputReady`、`OnWorldPermissionsChanged`）则由 `ScanForGameEvents` 以同样的方式识别。`OnInstanceOwnerChange` 也在识别范围内，但当前游戏版本的 `Networking.GetInstanceOwner()` 不会返回实际玩家，因此不能依赖实例所有者来确定权威端，可采用[网络通信](networking.md#authority-patterns)中适用的方案。

通过委托订阅事件时（例如 `Networking.OnReceiveMessage += HandleMessage`），宿主会通过委托指针直接调用处理方法，分发器无需按名称查找，因此也可省略此特性。同一虚拟机中脚本行为之间的直接调用（`other.RunMethod()`）同样无需此特性，因为这类普通 C# 调用不会跨越模块与宿主的边界。

### 缺少特性时的运行表现 [#failure-mode]

UnityEvent 指向的方法即使缺少此特性，编辑器和构建过程也都不会报错。CCK 仍会将监听器改写为 `TriggerScriptEvent("YourMethod")`，但工具链生成的模块内事件分发器没有该方法名对应的条目，运行时会直接跳过调用。因此，按钮在 Inspector 窗口中看似已正确绑定，点击后却不会执行对应的脚本方法。

## 支持的方法签名 [#supported-signatures]

只有参数数量不超过一个的方法才能重新绑定。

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

Unity 的持久化调用本身无法绑定多参数方法，因此需要用只接收一个参数的处理方法封装调用，将所需数据放在这个参数中。

## 构建流程中的重新绑定 [#integration-in-the-build-flow]

`WasmBuildProcessor.BuildScripts` 分三步处理，Unity 事件的重新绑定在最后一步完成。

1. 将 `WasmBehaviour` 替换为 `WasmRuntimeBehaviour`，并记录新旧实例 ID 的对应关系。
2. 调用 `RemapWasmBehaviourReferences(...)`，让原先指向旧脚本行为的所有序列化对象引用改为指向新的运行时行为。
3. 调用 `RewireUnityEvents(...)`，递归检查每个组件中类型为 `PersistentCall` 的 `SerializedProperty` 条目，找出仍以被替换实例的 ID 为目标的调用，再按上表改写。

## 调试日志 [#debug-logging]

构建处理器会逐一记录改写结果，日志格式如下。

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

如需确认某个持久化调用是否已改写，可在 CCK 构建完成后到 Unity 的 Console 窗口查找对应的日志。

## 不支持的绑定方式 [#what-to-avoid]

通过 `UnityEvent.AddListener(lambda)` 动态注册的监听器只存在于 C# 运行时，不属于持久化调用，WASM 运行时行为也没有对应机制。需要绑定事件时，可在 Inspector 窗口中配置持久化调用，或在 WASM 模块内自行实现事件分发。UI 调用多参数方法，或传入自定义结构体等无法序列化的实参时，CCK 无法重新绑定，因为改写表只涵盖上表所列的 Unity 可序列化基本类型和 `Object`。

## 源码参考 [#source]

| 类型 | 用途 |
| --- | --- |
| `WasmBuildProcessor` | 提供 `RewireUnityEvents`、`RecursiveRewire`、`RewireCall`、`RewireVoidTarget`、`RewireEventDefinedTarget`，并通过 `RewireMap` 字典将各模式映射到对应的写入方法和触发方法。 |
| `WasmRuntimeBehaviour` | 提供改写后调用的 `_InternalEventXxxArg` 写入方法，以及 `TriggerScriptEvent` 和 `TriggerScriptEvent{String,Int,Float,Bool,Object}` 跳板方法。 |
| `WasmScripting.ExternallyVisibleAttribute` | 供模块内的事件分发器识别宿主可调用的方法。 |

## 相关文档 [#related]

[事件](events.md)列出了构建处理器另行扫描的 Unity 事件和游戏事件。[运行时生命周期](runtime-lifecycle.md)说明 `scripting_call_trigger_script_event*` 导出项如何接收改写后的调用，[编写 WASM 脚本](authoring.md)则列出了脚本行为推荐使用的方法签名。
