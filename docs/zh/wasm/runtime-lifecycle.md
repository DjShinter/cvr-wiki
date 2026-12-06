---
title: 运行时生命周期
description: CVR WASM 脚本的运行时流程，从 WasmVMAnchor 上的模块加载，到宿主分发事件和虚拟机销毁。
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

内容根对象上的 `WasmVMAnchor` 保存了编译好的 `WasmModuleAsset`，是脚本运行时的入口。加载内容时，CVR 会添加 `WasmVM`，加载或编译模块，再用世界链接器或道具链接器实例化模块，并为每个脚本行为调用 `scripting_create_instance` 和 `scripting_deserialize_instance`。初始化完成后，宿主调用 `scripting_call_*` 导出项，将 Unity、物理和游戏事件分发给脚本。

## 生命周期阶段 [#stages]

1. 在[构建流程](build-pipeline.md)中，CCK 将 C# 代码编译为 `Assets/WasmModule.wasm`，用 `WasmRuntimeBehaviour` 替换每个 `WasmBehaviour`，并填充 `WasmVMAnchor` 的 `behaviourInfos`、`moduleAsset`、`definedGameEvents` 和 `bindingVersion` 字段。
2. 加载内容时，`WasmScriptingBridge` 按内容类型接入两条路径。道具和 avatar 由内容加载任务 `SetupWasmOnGameObject` 使用 `WasmManager.PropLinker` 执行 `WasmVM.Setup`。世界则在场景加载事件之后执行 `SetupWasmInScene`，通过 `WasmManager.WorldLinker` 为过滤世界时收集的所有 `WasmRuntimeBehaviour` 执行初始化。
3. 初始化虚拟机时，依次加载模块、创建 Store、实例化模块并调用初始化导出项，随后创建各个脚本行为并反序列化其状态。
4. 分发事件时，宿主通过 `WasmVM` 和 `WasmRuntimeBehaviour` 上的 Unity 回调以及 CVR 游戏事件调用模块内的函数。
5. 销毁虚拟机时，由 `WasmVM.OnDestroy` 释放 Store 和 Module。退出游戏时，则由 `WasmManager.OnDestroy` 释放链接器、Engine 和 Config。

如果世界的处理时机过晚（`FilteredInCVRWorldAwake` 为 false），桥接代码会写入日志「World processing was done late, WASM will not be available for this world.」，并跳过该世界的整个 WASM 初始化流程。

## 单个虚拟机的初始化 [#setup-per-vm]

以下是 `WasmVM` 的初始化代码，节选自 `WasmVM.Setup`。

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

对于道具和 avatar，内容加载器在后台任务中加载模块并补齐存根，而模块实例化和所有进入模块的调用都在主线程上执行。初始化期间一旦抛出异常，运行时就会将异常写入日志，并设置虚拟机的 `IsCrashed` 标记。

### 模块缓存 [#module-cache]

`LoadCachedWasmModule` 先用 FNV-1a 计算模块字节数据的哈希值，再到该内容的缓存路径下查找已序列化的模块。命中缓存时，通过 `Module.DeserializeFile` 加载模块，如果客户端运行在 Wine 或 Proton 下，则改用 `Module.Deserialize` 从字节数组加载。未命中缓存时，通过 `Module.FromBytes` 编译模块，并将 `module.Serialize()` 的结果写回缓存。读取缓存失败时，也会改为编译模块。

### 未绑定导入项的存根 [#stub-filling]

`FillNonLinkedWithEmptyStubs` 会遍历模块的函数导入项，为链接器未定义的函数补上存根。调用这些存根时，存根会将存放返回值的槽位清零。这样，即使道具模块导入了仅限世界的函数，仍可正常加载，用较新 CCK 构建的模块也仍能在较旧的客户端上运行。

## 脚本行为的实例化 [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` 表示脚本行为所属类在本次构建中的索引。`WasmBuildProcessor` 按类名的 FNV-1a 哈希值排序并从 0 开始为各类编号，模块据此创建对应的子类实例。如果实例化或反序列化调用触发 WASM 陷阱，运行时会写入日志「WasmVM threw a trap exception」，设置 `IsCrashed` 标记并禁用 `WasmVM` 组件。

运行时通过 `WasmUtils.AddWasmBehaviour` 添加的脚本行为，则改由 `WasmRuntimeBehaviour.LateInitialize` 初始化。

## 事件导出项 [#event-export-table]

`WasmVM.InitializeEvents` 只查找一次下列模块导出项，并缓存查找结果。

### Unity 生命周期 [#unity-lifecycle]

针对单个脚本行为的事件（`Awake`、`Start`、`OnEnable`、`OnDisable`、`OnDestroy`、渲染和鼠标事件等）统一通过 `scripting_call_event(handle, scriptEventId)` 分发，具体事件由 `scriptEventId` 指定，其值取自 `WasmScripting.Enums.ScriptEvent`。

更新类事件则只需调用一次导出项，就能分发给所有处于活动状态的脚本行为。

| 模块导出项 | 调用入口 |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` 指向存放脚本行为句柄的 `long[count]` 数组，宿主每次调用时都会在模块内存中为该数组分配空间。

### 物理事件 [#physics]

| 模块导出项 | 物理回调 |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` 取自 `TypeMap`，供模块按碰撞体的具体类型创建包装对象。

### 脚本事件 [#script-events]

重新绑定的 UnityEvent 与 `TriggerScriptEvent` 均通过下列导出项触发脚本事件。

| 模块导出项 | 实参或用途 |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | 无事件实参 |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool（以 i32 传递） |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | 经包装的对象 |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | 宿主端订阅的事件 |

### 游戏事件 [#game-events]

| 模块导出项 | 事件或用途 |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`，以及与玩家有关的触发器和碰撞事件 |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`、`OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | 道具触发器事件 |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | 道具碰撞事件 |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`、`OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | 仅当实例所有者变更时才分发 `OnInstanceOwnerChange`。当前游戏版本中的 `Networking.GetInstanceOwner()` 不会返回有效的玩家，因此不应据此选定权威端，详见[网络通信](networking.md#authority-patterns)。 |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | 接收网络消息 |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | 只用于世界的虚拟机 |
| `CVR_Input_GetInputPointer() -> i32` | 初始化时只读取一次，用来确定宿主应将 `CVRInputStruct` 写入哪个地址 |

只有模块中至少有一个脚本行为定义了某个游戏事件，宿主才会订阅该事件，订阅依据是 `WasmVMAnchor.definedGameEvents`。脚本可用的完整事件列表见[事件](events.md)。

## 事件分发的调用顺序 [#per-call-sequence]

宿主按以下顺序分发各类事件。

1. 检查虚拟机状态。如果已设置 `IsCrashed` 标记，就立即返回。分发更新事件或游戏事件时，如果没有处于活动状态的脚本行为，也会立即返回。
2. 调用 `StartEpochTimer()`，由其设置 `VMData.Current`，补充计算时间池并开始按本次预算计时，详见[限制](limits.md#compute-budget)。
3. 将实参封送到模块内存，再调用对应的导出项。
4. 调用 `StopEpochTimer()`，从计算时间池扣除本次调用耗时，并使计时线程进入等待状态。

当前游戏版本只在初始化、创建实例和反序列化时捕获 `TrapException`。常规事件分发期间触发的 WASM 陷阱会写入 Unity 日志，虚拟机不会被标记为已崩溃。

## 异常处理流程 [#exception-flow]

各绑定均通过 `try` 和 `catch` 捕获实现代码抛出的异常，再交由 `WasmBindingUtils.RaiseException` 处理。

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` 先将异常作为错误写入日志，再沿异常类型的继承链查找对应的数字 ID，接着用 `scripting_alloc` 在模块内存中分配空间并写入 UTF-8 消息，最后调用 `scripting_raise_exception(id, msgPtr, msgLen)`。当前游戏版本中，`BindingManager.Initialize` 只注册了 ID 为 1 的 `System.Exception`，因此脚本收到的始终是携带宿主消息的通用异常。捕获此类异常时，应根据消息内容区分具体错误。

## 销毁与清理 [#teardown]

如果脚本行为定义了 `OnDestroy`，`WasmRuntimeBehaviour` 会将该事件转发给模块。随后，`WasmVM.OnDestroy` 设置 `Disposed` 标记，取消对帧驱动器、游戏事件、输入和世界权限的订阅，移除宿主端的事件处理程序，再清除 `VMData.Current`、释放 Store 和 Module，最后调用 `WasmNetworkManager.UnregisterVM`。退出游戏时，`WasmManager.OnDestroy` 还会释放两个链接器以及 Engine 和 Config，并停止计时线程。

世界卸载时，`WasmGlobalStateGuards.RestoreAll()` 还会恢复世界脚本修改过的全局状态，具体规则见[限制](limits.md#guards)。

## 源码参考 [#source]

| 源码类型 | 职责 |
| --- | --- |
| `WasmVM` | 虚拟机初始化、模块缓存、事件分发、计算时间池及销毁与清理 |
| `WasmRuntimeBehaviour` | 单个脚本行为的 Unity 回调 |
| `VMData` | 绑定所读取的虚拟机数据，每个虚拟机各有一份 |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | 接入内容加载流程，并按内容类型选择链接器 |

## 相关页面 [#related]

[事件](events.md)列出脚本可响应的事件，[运行时架构](architecture.md)说明各组件之间的静态连接关系，[权限与访问控制](permissions.md)则介绍绑定可能抛出的异常。
