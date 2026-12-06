---
title: 限制
description: CVR WASM 脚本的执行时间、内存、存储和带宽限制，以及受限的 Unity 调用和未启用的 WASM 功能。
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

每次调用脚本时，运行时都会从该虚拟机的计算时间池中分配以毫秒计的执行预算。世界脚本单次调用可从容量为 10 秒的时间池中获得 10 到 200 ms，道具和 avatar 脚本则可从容量为 0.5 秒的时间池中获得 2 到 50 ms。调用超出预算就会触发 WASM 陷阱，部分风险较高的 Unity 调用还会受到保护类限制。每个世界的默认存储配额为 4 MB，每个虚拟机的网络发送速率上限为 8 KB/s。

## 计算预算 [#compute-budget]

计算预算由 `WasmScripting.WasmVM` 中的 `StartEpochTimer` 和 `StopEpochTimer` 管理，下表采用 CCK 中对应类的局部变量名。

每个 `WasmVM` 都维护一个以毫秒计的计算时间池。调用开始前，虚拟机按距上次调用经过的实际时间补充时间池，最多补到容量上限，再根据池内余额分配本次调用的预算，并将预算限制在单次调用的上下限之间。调用返回后，虚拟机从时间池中扣除实际耗时。

| 设置 | 世界虚拟机 | 道具或 avatar 虚拟机 |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 每秒 200 ms | 每秒 50 ms |
| `minEpochTime`（单次调用的最低预算） | 10 ms | 2 ms |
| `maxEpochTime`（单次调用的最高预算） | 200 ms | 50 ms |

按实际时间计算，世界脚本平均每秒可用 200 ms 的计算时间（20%），道具或 avatar 脚本则可用 50 ms（5%）。如果脚本的消耗超过补充速率，时间池就会耗尽，后续调用只能获得最低预算。首帧结束后，即使时间池已空，单次调用的预算仍会限制在设定的上下限之间。

直到首帧的 `PostFixedUpdate` 分发完毕，单次调用都可以使用时间池的全部余额，不受上述上下限约束。由于新建虚拟机的时间池起初是满的，初始化（`scripting_initialize`、`scripting_create_instance`、`scripting_deserialize_instance`）和首帧事件加起来，世界脚本最多可用 10 秒，道具或 avatar 脚本最多可用 0.5 秒。预算按进入 WASM 模块到调用返回之间经过的实际时间计算，因此执行宿主绑定的耗时也会计入。

`WasmManager` 中的 `WasmEpochTimer` 线程会在预算用完时调用 `Engine.IncrementEpoch()`。Store 的 epoch 截止值为 1，因此模块会在下一次检查 epoch 时触发 WASM 陷阱。

### WASM 陷阱的处理 [#what-a-trap-does]

处理方式取决于陷阱触发的时机。若在初始化（`CreateInstance` 或 `DeserializeInstance`）期间触发，虚拟机会捕获 `TrapException`，将异常写入日志，并设置 `IsCrashed = true`，此后便不再接收事件。

如果陷阱在分发事件（`Update`、物理事件、游戏事件和脚本事件）时触发，当前游戏版本的 `WasmVM` 不会捕获相应异常。异常会写入 Unity 日志，但虚拟机仍会接收后续事件，因此脚本如果每帧都超时，就会每帧触发 WASM 陷阱。

要主动停止虚拟机，可调用 `WasmUtils.CrashVM()`（`WasmUtils_fn_CrashVM_1`），将其标记为已崩溃。

### FixedUpdate 频率与显示器刷新率 [#variable-fixedupdate-rate]

CVR 中的 `Time.fixedDeltaTime` 取决于用户的显示器刷新率，因此各客户端的值可能不同。应从 `Time.fixedDeltaTime` 读取当前值，避免直接套用 Unity 的默认值 `0.02`。

## WASM 功能开关 [#wasm-feature-flags]

`WasmManager.Awake()` 负责配置下表中的功能开关。

| 功能 | 状态 |
| --- | --- |
| epoch 中断 | 已启用 |
| 引用类型 | 已启用 |
| 多值 | 已启用 |
| 批量内存操作 | 已启用 |
| 调试信息 | 已启用 |
| SIMD | 已启用 |
| WASM 异常 | 已启用（在 `CVR.Wasmtime` 配置中调用 `WithWasmExceptions(true)`） |
| 线程 | 未启用 |

## 内存限制 [#memory]

游戏未配置内存上限，也未为 Store 配置资源限制器，因此采用 Wasmtime 的默认设置。如果 `memory.grow` 持续扩大内存，增长幅度仅受 Wasmtime 自身和宿主进程的限制。

## 保护机制 [#guards]

自动生成的绑定会将部分 Unity 成员的调用交给 `WasmScripting` 命名空间中的保护类处理，CCK 也附带了这些类。调用违反限制时，保护类会抛出 `InvalidOperationException`，脚本可以按普通异常处理。

| 保护类 | 限制与处理方式 |
| --- | --- |
| `WasmTextureGuards` | 纹理每个轴上的尺寸上限为 16384，单张纹理或渲染纹理最多占用 1 GiB。禁止以 `createUninitialized: true` 创建未初始化的纹理。游戏会跟踪 `RenderTexture.GetTemporary` 返回的纹理，并在世界卸载时释放。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` 仅接受通过 `Shader.PropertyToID` 获取的属性 ID，对应的属性名必须以 `_CCK`、`_AudioTexture` 或 `_Udon` 开头。游戏在卸载世界时重置脚本写入过的全局属性。 |
| `WasmGlobalStateGuards` | `Physics.gravity` 和 `Physics2D.gravity` 的向量长度最大为 1000，阴影距离限制在 0 到 10000 之间，阴影级联分割点限制在 0 到 1 之间，且这些数值均须为有限值。游戏还会跟踪脚本创建的导航网格数据、导航网格连接和导航代理设置。 |
| `WasmEngineGuards` | `Light.cullingMask` 始终清除第 13 至 15 层对应的位（掩码为 `57344`）。`AudioClip.Create` 要求声道数在 1 到 8 之间、采样率在 1000 到 192000 Hz 之间，且采样数与声道数相乘不得超过 48,000,000。`AddComponent<AudioSource>` 将音源接入世界的 SFX 混音器组，`Destroy` 则将对象从其所属内容的清理列表中移除。 |
| `WasmInputGate` | 启用 `WasmInputGate.BlockInput` 后，`Input.GetKey`、`GetAxis`、`GetMouseButton` 等方法都会返回默认值。 |

世界卸载时，`WorldManager` 会调用 `WasmGlobalStateGuards.RestoreAll()`，将 `Time.timeScale` 重置为 1、重力重置为 `(0, -9.81, 0)`，恢复 2D 层碰撞遮罩和阴影设置，并移除脚本创建的导航网格数据、导航网格连接和导航代理设置。

受保护的成员大多仅限世界使用，具体范围见[运行时架构](architecture.md#what-only-the-world-linker-has)。

## 文件存储 [#file-storage]

完整的 API 说明见[文件存储](file-storage.md)，各项存储限制如下表所示。

| 限制项 | 说明 |
| --- | --- |
| 默认配额 | 每个世界默认可用 `4194304` 字节（4 MB），对应 `WorldPermissions.FileStorageStorageLimit`。用户可以在世界权限页面调整配额。 |
| 权限要求 | 这套 API 仅由世界链接器提供，调用须获得世界权限 `FileStorageApiAllowed`。当前游戏版本还要求获得 `FileStorageReadRawFiles` 才能创建文件。 |
| 文件名长度与文件数量 | `MaxFileNameCharacterLimit` 将文件名限制为 100 个字符，`MaxFileLimit` 将文件总数限制为 1000 个（`FileStorageManager`）。检查文件名长度前，会先移除 `Path.GetInvalidFileNameChars()` 返回的字符。 |

## 网络通信 [#networking]

下表列出的常量由 `WasmNetworkManager` 定义。队列和批处理如何应用这些限制，见[网络通信](networking.md)。

| 常量 | 值 | 作用 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | 每个虚拟机的持续发送速率，已发送字节计数按此速率递减。 |
| `MaxBytesSendSpike` | 32768 | 如果发送当前批次会使已发送字节计数超出该值，就暂缓发送这一批次。 |
| `MaxBytesQueued` | 262144 | 如果消息入队会使该虚拟机的队列超出这一大小，消息就会被丢弃。 |
| `MaxBatchBytes` | 8128 | 单批消息的字节数上限。由于单条消息连同 15 字节的消息头必须能装入一批，载荷超过 8113 字节的消息会被丢弃。 |

## 首次构建与加载的开销 [#startup-cost]

在一台机器上首次使用 CCK 构建时，CCK 会将 .NET SDK、WASI SDK 和 CCK WASM 模块下载到 CVR 构建工具目录，供后续构建复用。客户端首次加载时会编译模块，并将序列化后的副本写入缓存，之后直接反序列化缓存中的副本，加载速度便会快得多。

## 高开销写法与替代做法 [#things-to-avoid]

| 应避免的写法 | 原因与替代做法 |
| --- | --- |
| 在一次事件处理中运行长时间循环 | 道具和 avatar 的单次调用最多可用 50 ms，计算时间池耗尽后，每次调用只能用 2 ms。 |
| 每帧分配大数组 | WASM 模块的内存只会增大，不会缩小。 |
| 同一脚本行为每帧多次调用宿主 | 每次调用都要跨越模块和宿主的边界。可缓存已读取的值，尽量批量处理。 |
| 逐帧轮询所有玩家 | 根据 `OnPlayerJoined` 和 `OnPlayerLeft` 事件维护玩家列表。 |

## 源码参考 [#source]

| 类型 | 职责 |
| --- | --- |
| `WasmVM` | 管理计算时间池并处理 WASM 陷阱。 |
| `WasmManager` | 配置功能开关，管理 epoch 计时线程。 |
| `WasmTextureGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmEngineGuards`、`WasmScripting.WasmInputGate` | 对绑定调用实施保护。 |
| `WasmNetworkManager` | 定义网络通信的限制常量。 |
| `FileStorageManager` | 限制文件数量及文件名长度。 |

## 相关页面 [#related]

[运行时架构](architecture.md)说明计时器和链接器在运行时中的位置，[运行时生命周期](runtime-lifecycle.md)列出使用计算时间池预算的调用，[性能](performance.md)介绍如何控制开销，使脚本在预算内运行。
