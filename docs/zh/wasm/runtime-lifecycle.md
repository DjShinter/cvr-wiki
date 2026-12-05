---
title: 运行时生命周期
description: 了解 CVR WASM 脚本如何从 WasmVMAnchor 加载模块、接收宿主分发的事件，以及销毁时如何清理。
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

脚本从内容根对象上的 `WasmVMAnchor` 开始运行，该组件持有编译好的 `WasmModuleAsset`。加载内容时，CVR 会添加一个 `WasmVM`，加载或编译模块，通过世界链接器或道具链接器将模块实例化，并为每个脚本行为调用 `scripting_create_instance` 和 `scripting_deserialize_instance`。之后，宿主通过调用 `scripting_call_*` 导出项，把 Unity、物理和游戏事件分发给脚本。

## 生命周期阶段

1. 构建时，[构建流程](build-pipeline.md)将你的 C# 代码编译为 `Assets/WasmModule.wasm`，用 `WasmRuntimeBehaviour` 替换每个 `WasmBehaviour`，并填充 `WasmVMAnchor` 中的字段（`behaviourInfos`、`moduleAsset`、`definedGameEvents`、`bindingVersion`）。
2. 内容加载时，`WasmScriptingBridge` 接入两条加载路径。道具和角色通过内容加载任务（`SetupWasmOnGameObject`）使用 `WasmManager.PropLinker` 执行 `WasmVM.Setup`。世界则在场景加载事件之后执行 `SetupWasmInScene`，使用 `WasmManager.WorldLinker` 处理过滤世界时收集到的所有 `WasmRuntimeBehaviour`。
3. 初始化虚拟机时，先加载模块，再创建 Store 并实例化模块，然后调用用于初始化的导出项，最后创建并反序列化各个脚本行为。
4. 分发事件时，`WasmVM` 和 `WasmRuntimeBehaviour` 上的 Unity 回调，以及 CVR 游戏事件，都会调用模块中的函数。
5. 销毁时，`WasmVM.OnDestroy` 释放 Store 和 Module。退出游戏时，`WasmManager.OnDestroy` 释放链接器、Engine 和 Config。

如果世界处理得太晚（`FilteredInCVRWorldAwake` 为 false），桥接代码会记录日志「World processing was done late, WASM will not be available for this world.」，并跳过整个初始化过程。

## 初始化单个虚拟机

下面是 `WasmVM` 中 `WasmVM.Setup` 的简化代码。

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

道具和角色的模块加载与存根填充由内容加载器的后台任务完成。实例化以及对模块的所有调用都在主线程上执行。初始化时抛出的任何异常都会被记录到日志中，虚拟机的 `IsCrashed` 也会被设为 true。

### 模块缓存

`LoadCachedWasmModule` 用 FNV-1a 计算模块字节的哈希值，然后在内容的缓存路径下查找已序列化的模块。命中缓存时，用 `Module.DeserializeFile` 加载模块。如果客户端在 Wine 或 Proton 下运行，则用 `Module.Deserialize` 从字节数组加载。未命中缓存时，用 `Module.FromBytes` 编译模块，再把 `module.Serialize()` 的结果写回缓存。读取缓存失败时，也会重新编译。

### 填充存根

`FillNonLinkedWithEmptyStubs` 遍历模块的函数导入项，为链接器未定义的每个导入项补上一个存根，调用时将返回值清零。因此，道具模块即使导入了仅限世界使用的函数也能加载，用新版 CCK 构建的模块也能在旧版客户端上运行。

## 实例化各个脚本行为

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` 是行为所属类在本次构建中的索引。`WasmBuildProcessor` 按类名的 FNV-1a 哈希值给各个类排序，从 0 开始编号。模块根据这个 ID 创建对应的子类实例。任一调用触发 WASM 陷阱时，系统都会记录「WasmVM threw a trap exception」，设置 `IsCrashed` 并禁用 `WasmVM` 组件。

用 `WasmUtils.AddWasmBehaviour` 在运行时添加的行为会走另一条路径，由 `WasmRuntimeBehaviour.LateInitialize` 初始化。

## 事件导出项

`WasmVM.InitializeEvents` 只查找一次以下模块导出项，然后将它们缓存起来。

### Unity 生命周期

各个行为的事件（`Awake`、`Start`、`OnEnable`、`OnDisable`、`OnDestroy`、渲染和鼠标事件等）都通过同一个导出项 `scripting_call_event(handle, scriptEventId)` 分发，其中 `scriptEventId` 取自 `WasmScripting.Enums.ScriptEvent`。

更新类事件每次只调用一次，就能分发给所有处于活动状态的行为。

| 模块导出项 | 调用方 |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` 指向一个存放行为句柄的 `long[count]` 数组。宿主每次调用时都会在模块内存中分配这个数组。

### 物理事件

| 模块导出项 | 对应事件 |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` 取自 `TypeMap`，模块据此用对应的具体类型包装碰撞体。

### 脚本事件

重新绑定后的 UnityEvents 和 `TriggerScriptEvent` 使用以下导出项。

| 模块导出项 | 实参 |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | 无 |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | 以 i32 传递的 bool |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | 包装后的对象 |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | 宿主端事件订阅 |

### 游戏事件

| 模块导出项 | 用途 |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`，以及玩家触发器和碰撞事件 |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`、`OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | 道具触发器事件 |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | 道具碰撞事件 |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`、`OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | 仅在所有者变更时触发 `OnInstanceOwnerChange`。当前游戏构建版本中，`Networking.GetInstanceOwner()` 不会返回有效的玩家，无法用它选定权威端，详见[网络通信](networking.md#authority-patterns)。 |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | 收到的网络消息 |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | 仅限世界虚拟机 |
| `CVR_Input_GetInputPointer() -> i32` | 仅在初始化时读取一次，取得宿主写入 `CVRInputStruct` 的位置 |

只有模块中至少有一个行为定义了某个游戏事件，宿主才会订阅它（`WasmVMAnchor.definedGameEvents`）。完整的脚本事件清单见[事件](events.md)。

## 每次调用的执行顺序

每次分发事件都经过以下四步。

1. 如果设定了 `IsCrashed`，直接返回。如果是更新事件或游戏事件，且没有活动的行为，也直接返回。
2. 调用 `StartEpochTimer()`，设置 `VMData.Current`，补充计算时间池并启动本次调用的预算计时，详见[限制](limits.md#compute-budget)。
3. 将实参封送到模块内存，然后调用导出项。
4. 调用 `StopEpochTimer()`，从时间池中扣除本次调用花费的时间，并让计时线程进入等待状态。

在当前构建版本中，只有初始化、创建实例和反序列化三个环节会捕获 `TrapException`。普通事件中触发的 WASM 陷阱会写入 Unity 日志，虚拟机仍可继续运行。

## 异常处理流程

每个绑定都用 `try`／`catch` 包住其实现，并把异常交给 `WasmBindingUtils.RaiseException`。

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` 将异常作为错误写入日志，沿继承链查找对应异常类型的数字 ID，用 `scripting_alloc` 分配模块内存并写入 UTF-8 消息，然后调用 `scripting_raise_exception(id, msgPtr, msgLen)`。当前构建版本中，`BindingManager.Initialize` 只注册了 `System.Exception`，ID 为 1，所以你的脚本收到的总是带有宿主消息的通用异常。捕获这类异常后，可以根据消息判断具体原因。

## 销毁与清理

如果行为定义了 `OnDestroy`，`WasmRuntimeBehaviour` 就会将其转发给模块。随后，`WasmVM.OnDestroy` 设置 `Disposed`，取消对帧驱动器、游戏事件、输入和世界权限的订阅，移除宿主事件处理程序，清除 `VMData.Current`，释放 Store 和 Module，最后调用 `WasmNetworkManager.UnregisterVM`。退出游戏时，`WasmManager.OnDestroy` 会释放两个链接器、Engine 和 Config，并停止计时线程。

卸载世界时，`WasmGlobalStateGuards.RestoreAll()` 还会还原世界脚本改动过的全局状态，详见[限制](limits.md#guards)。

## 源码参考

| 类型 | 职责 |
| --- | --- |
| `WasmVM` | 初始化、模块缓存、事件、计算时间池和销毁清理 |
| `WasmRuntimeBehaviour` | 各个行为的 Unity 回调 |
| `VMData` | 供绑定读取的各虚拟机数据 |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | 接入内容加载流程并选择链接器 |

## 相关页面

[事件](events.md)列出了脚本可用的事件，[运行时架构](architecture.md)介绍各部分如何连接，[权限与访问控制](permissions.md)说明绑定可能抛出哪些异常。
