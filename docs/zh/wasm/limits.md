---
title: 限制
description: 介绍 CVR WASM 脚本可用的时间、内存、存储空间和带宽，哪些 Unity 调用受限，以及哪些 WASM 功能未启用。
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

每次调用脚本时，都会从其虚拟机的计算时间池中划出一笔以毫秒计的预算。世界的时间池容量为 10 秒，每次调用可用 10 到 200 ms。道具和角色的时间池容量为 0.5 秒，每次调用可用 2 到 50 ms。调用超时会触发 WASM 陷阱。保护类还会限制部分风险较高的 Unity 调用。每个世界的默认存储配额是 4 MB，每个虚拟机的网络发送速率上限是 8 KB/s。

## 计算预算

这套机制由 `WasmScripting.WasmVM`（`StartEpochTimer`、`StopEpochTimer`）实现。CCK 中对应的类使用下表中的局部变量名。

每个 `WasmVM` 都有一个以毫秒计的计算时间池。调用开始前，系统根据距上次调用经过的实际时间补充时间池，最多补到容量上限。单次调用的预算取时间池的余额，同时受表中的最低值和最高值限制。调用返回后，再扣除实际耗时。

| 设置 | 世界虚拟机 | 道具或角色虚拟机 |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 每秒 200 ms | 每秒 50 ms |
| `minEpochTime`（单次调用下限） | 10 ms | 2 ms |
| `maxEpochTime`（单次调用上限） | 200 ms | 50 ms |

实际运行时，世界脚本每经过一秒平均可用 200 ms 的计算时间（20%），道具或角色脚本则是 50 ms（5%）。如果持续用得更多，时间池就会耗尽，后续调用只能拿到最低预算。首帧过后，即使时间池已空，单次调用的预算也始终落在上下限之间。

首帧是例外。在第一次 `PostFixedUpdate` 分发完成前，单次调用可以使用时间池里的全部余额，不受单次上下限约束。新建虚拟机的时间池一开始就是满的，所以初始化（`scripting_initialize`、`scripting_create_instance`、`scripting_deserialize_instance`）加上首帧的事件，世界最多可用 10 秒，道具或角色最多可用 0.5 秒。预算按进入 WASM 模块到调用返回之间经过的实际时间计算，因此在宿主绑定中花的时间也会计入。

`WasmManager` 中的 `WasmEpochTimer` 线程负责执行这一限制。它等到预算耗尽时调用 `Engine.IncrementEpoch()`。Store 的 epoch 截止值是 1，因此模块会在下一次检查 epoch 时触发 WASM 陷阱。

### 触发 WASM 陷阱后会怎样

结果取决于触发时机。如果在初始化（`CreateInstance` 或 `DeserializeInstance`）期间触发，虚拟机会捕获 `TrapException`、记录日志并设置 `IsCrashed = true`。崩溃的虚拟机不再接收事件。

如果在分发事件（`Update`、物理事件、游戏事件或脚本事件）时触发，当前游戏版本的 `WasmVM` 不会捕获这类异常。异常会写入 Unity 日志，虚拟机仍会收到后续事件。脚本如果每帧都超时，就会每帧触发 WASM 陷阱。

如果你要主动停止虚拟机，可以用 `WasmUtils.CrashVM()`（`WasmUtils_fn_CrashVM_1`）将其标记为已崩溃。

### FixedUpdate 频率因客户端而异

在 CVR 中，`Time.fixedDeltaTime` 随用户的显示器刷新率变化，各客户端上的值可能不同。请读取 `Time.fixedDeltaTime`，避免直接套用 Unity 的默认值 `0.02`。

## WASM 功能开关

以下开关由 `WasmManager.Awake()` 设置。

| 功能 | 设置 |
| --- | --- |
| epoch 中断 | 已启用 |
| 引用类型 | 已启用 |
| 多值 | 已启用 |
| 批量内存操作 | 已启用 |
| 调试信息 | 已启用 |
| SIMD | 已启用 |
| WASM 异常 | 已启用（在 `CVR.Wasmtime` 配置中设置 `WithWasmExceptions(true)`） |
| 线程 | 未启用 |

## 内存

游戏没有配置内存上限或Store 的资源限制器，因此使用 Wasmtime 的默认设置。如果 `memory.grow` 不断扩大内存，就只有 Wasmtime 自身的限制和宿主进程能约束它。

## 保护机制

生成的绑定会让部分 Unity 成员先经过 `WasmScripting` 命名空间中的保护类，CCK 也附带了这些类。违反限制时会抛出 `InvalidOperationException`，你的脚本会像处理普通异常一样收到它。

| 保护类 | 限制和处理方式 |
| --- | --- |
| `WasmTextureGuards` | 纹理每个维度最大为 16384，每张纹理或渲染纹理最多占 1 GiB。禁止创建未初始化的纹理（`createUninitialized: true`）。游戏会跟踪 `RenderTexture.GetTemporary` 返回的纹理，在世界卸载时释放。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` 只接受用 `Shader.PropertyToID` 取得的属性 ID，且名称必须以 `_CCK`、`_AudioTexture` 或 `_Udon` 开头。世界卸载时会重置写入过的全局属性。 |
| `WasmGlobalStateGuards` | `Physics.gravity` 和 `Physics2D.gravity` 的大小上限为 1000，阴影距离限制在 0 到 10000 之间，级联分割点限制在 0 到 1 之间。数值必须有限。游戏会跟踪脚本创建的 NavMesh 数据、链接和代理设置。 |
| `WasmEngineGuards` | `Light.cullingMask` 总会清除第 13 到 15 层对应的位（掩码 `57344`）。`AudioClip.Create` 要求声道数为 1 到 8，采样率为 1000 到 192000 Hz，采样数与声道数的乘积不得超过 48,000,000。`AddComponent<AudioSource>` 将音源路由到世界的 SFX 混音器组。`Destroy` 会把对象从该内容的清理列表中移除。 |
| `WasmInputGate` | 设置了 `WasmInputGate.BlockInput` 时，`Input.GetKey`、`GetAxis`、`GetMouseButton` 等方法会返回默认值。 |

世界卸载时，`WorldManager` 会调用 `WasmGlobalStateGuards.RestoreAll()`。它会把 `Time.timeScale` 重置为 1，把重力重置为 `(0, -9.81, 0)`，恢复 2D 层碰撞遮罩和阴影设置，并移除脚本创建的 NavMesh 数据、链接和代理设置。

大部分受保护的成员也仅限世界使用，详见[运行时架构](architecture.md#what-only-the-world-linker-has)。

## 文件存储

[文件存储](file-storage.md)列出了完整 API。下表列出各项限制。

| 限制 | 值 |
| --- | --- |
| 默认配额 | 每个世界 `4194304` 字节（4 MB），由 `WorldPermissions.FileStorageStorageLimit` 指定。用户可以在世界权限页面修改配额。 |
| 权限 | 需要世界权限 `FileStorageApiAllowed`，且 API 仅在世界链接器中提供。当前游戏版本中，创建文件还需要 `FileStorageReadRawFiles`。 |
| 文件名和文件数量 | `MaxFileNameCharacterLimit` 为 100 个字符，`MaxFileLimit` 为 1000 个文件（`FileStorageManager`）。检查长度前会去掉 `Path.GetInvalidFileNameChars()` 返回的字符。 |

## 网络通信

下表的常量来自 `WasmNetworkManager`。[网络通信](networking.md)介绍了队列和批处理如何使用这些常量。

| 常量 | 值 | 含义 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | 每个虚拟机的持续发送速率。已发送字节计数会按这个速率递减。 |
| `MaxBytesSendSpike` | 32768 | 如果发出一批消息会让计数超过这个值，就暂缓发送。 |
| `MaxBytesQueued` | 262144 | 如果将消息加入队列会使该虚拟机的队列超过这个大小，消息就会被丢弃。 |
| `MaxBatchBytes` | 8128 | 单批消息的最大字节数。单条消息连同 15 字节的消息头必须能放进一批，因此载荷超过 8113 字节的消息会被丢弃。 |

## 首次构建和加载的开销

在一台机器上首次用 CCK 构建时，CCK 会把 .NET SDK、WASI SDK 和 CCK WASM 模块下载到 CVR 构建工具文件夹，以后的构建会复用这些工具。客户端也会复用首次加载的结果。第一次加载时，它会编译模块并将序列化的副本写入缓存。之后直接反序列化缓存中的副本，加载就快得多。

## 应避免的写法

| 应避免的写法 | 原因和替代做法 |
| --- | --- |
| 在单个事件中执行耗时很长的循环 | 道具和角色的单次调用上限是 50 ms，计算时间池用完后只剩 2 ms。 |
| 每帧分配大型数组 | 模块内存只会增长，不会缩小。 |
| 每个脚本行为每帧多次调用宿主 | 每次调用都要跨越模块和宿主的边界。缓存读取的值，尽量批量处理。 |
| 每帧轮询所有玩家 | 通过 `OnPlayerJoined` 和 `OnPlayerLeft` 自行维护玩家列表。 |

## 源码参考

| 类型 | 用途 |
| --- | --- |
| `WasmVM` | 计算时间池和 WASM 陷阱处理。 |
| `WasmManager` | 功能开关和 epoch 计时线程。 |
| `WasmTextureGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmEngineGuards`、`WasmScripting.WasmInputGate` | 保护机制。 |
| `WasmNetworkManager` | 网络通信常量。 |
| `FileStorageManager` | 文件数量和文件名长度限制。 |

## 相关页面

[运行时架构](architecture.md)介绍计时器和链接器的位置，[运行时生命周期](runtime-lifecycle.md)列出消耗计算时间池预算的调用，[性能](performance.md)介绍如何让脚本在预算内运行。
