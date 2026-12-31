---
title: 限制
description: CVR WASM 脚本的执行时间、内存、存储和带宽额度，超限后的表现，游戏会限制或拒绝的 Unity 调用，以及如何避免超限。
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "1eb92271faed"
---

所有脚本都受到几类限制，包括每次调用脚本代码的时间额度、对风险较高的 Unity 调用实施的保护机制、每个世界的存储配额，以及每份内容的网络发送预算。本页列出具体的限制值、超限后的表现及避免超限的方法。

## 计算预算 [#compute-budget]

每个已加载的内容副本（世界、每个生成的道具、每个 avatar）都有独立的时间额度，由其中的所有脚本行为共享。每次调用脚本都会消耗额度，例如 `Update`、物理回调、玩家事件和消息接收。计入预算的是从进入脚本代码到调用返回所经过的实际时间，也包括调用 Unity 和 CVR 接口的耗时。

| 设置 | 世界 | 道具或 avatar |
| --- | --- | --- |
| 额度上限 | 10000 ms | 500 ms |
| 补充速率 | 每秒 200 ms | 每秒 50 ms |
| 单次调用的最低时间额度 | 10 ms | 2 ms |
| 单次调用的最高时间额度 | 200 ms | 50 ms |

每次调用开始前，游戏会根据距上次调用经过的时间补充额度，最多补至上限。本次调用可在剩余额度内运行，但分配的时间不能低于最低额度，也不能超过最高额度。调用结束后，游戏扣除实际耗时。因此，按每秒实际时间计算，世界脚本约可使用 200 ms 的计算时间（20%），道具或 avatar 脚本约可使用 50 ms（5%）。消耗超过这一速率，额度就会耗尽，之后每次调用只能获得最低额度。

首帧是个例外。在该内容执行完第一个物理帧之前，单次调用可以使用全部剩余额度，无须遵守单次调用的上限。因此，创建脚本行为、恢复字段值和处理第一轮事件在世界中最多可用 10 秒，在道具或 avatar 中最多可用 0.5 秒。

### 调用超时后的表现 [#what-a-call-that-runs-over-does]

游戏会中断正在执行的调用，日志中会出现 `TrapException`。后续的表现取决于中断时机。

| 时机 | 表现 |
| --- | --- |
| 创建脚本行为及恢复已保存的字段值期间 | 日志中出现 `WasmVM threw a trap exception:`，并附带具体原因。该内容的脚本会被标记为已崩溃，其中所有脚本行为都不会再收到事件。 |
| 之后的任何事件中 | 日志中出现 `TrapException`。游戏仍会调用该内容，但在代码执行途中被中断的模块无法恢复。之后每次调用该内容都会立即失败，再次产生 `TrapException`，其中所有脚本都无法继续运行，直到重新加载该内容。中断时正在更新的数据会停留在未完成的状态。 |

脚本代码中未处理的异常则由游戏在事件结束时捕获，记录到日志后继续运行（见[编译错误排查与运行时调试](errors-and-debugging.md#exceptions-in-your-script)）。如需主动停止该内容的脚本，可调用 `CVR` 命名空间中的 `CVRUtils.CrashVM()`。日志中会出现 `Purposely crashing the WasmVM.`，该内容中的所有脚本行为都不会再收到事件。`CVRUtils` 仅存在于 WASM 构建中，Unity 编译脚本时所用的 CCK API 副本并不包含此类型，因此需要将调用放在 `#if CVR_SCRIPTING_ENVIRONMENT` 内。

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### 物理更新频率 [#physics-rate]

`FixedUpdate` 并不按 Unity 通常的每秒 50 个物理步运行。在 VR 模式下，游戏根据头显刷新率设置 `Time.fixedDeltaTime`，而在桌面模式下则根据帧率上限设置（未设上限时按 144 计算）。物理更新频率为每秒 30 到 144 个物理步，帧耗时增加时会分档降低。这个频率因玩家而异，也可能在游戏运行期间变化，因此应读取 `Time.fixedDeltaTime` 来获取当前物理步长。

## 线程与内存 [#threads-and-memory]

脚本以单线程运行，没有工作线程。`async` 代码也会在同一线程上继续执行，因此使用 `await` 无法实现并行处理。

游戏本身没有为脚本设置内存上限。只要内容仍处于加载状态，脚本分配过的内存就不会归还，即使垃圾回收器已在脚本内部释放了这部分内存。因此，即便只分配一次大数组，相应的内存也会在整个会话期间一直保留。

## 保护机制 [#guards]

对于可能影响游戏或其他内容的 Unity 调用，游戏会检查其参数。调用被拒绝时，脚本会收到异常及下表中的消息（日志中的异常类型为 `InvalidOperationException`，捕获方式见[脚本中的异常](errors-and-debugging.md#exceptions-in-your-script)）。数值被限制时，游戏会直接调整数值，不会报错。这些调用大多仅供世界脚本使用。

| 调用 | 限制 | 拒绝调用时的消息 |
| --- | --- | --- |
| 创建纹理和渲染纹理 | 每边最多 16384 像素，每张纹理最多 1 GiB | `Texture dimensions are out of range: ...`、`Texture size is too large to be constructed at runtime: ...` 或 `RenderTexture size is too large: ...` |
| 使用 `createUninitialized: true` 创建纹理 | 拒绝 | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | 仅接受 `Shader.PropertyToID` 返回的 ID，名称必须以 `_CCK`、`_AudioTexture` 或 `_Udon` 开头 | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| 设置 `Physics.gravity` 或 `Physics2D.gravity` | 向量长度不得超过 1000，且必须为有限值 | `Physics.gravity magnitude is capped at 1000.`（或 `Physics2D`） |
| `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split`、NavMesh 区域代价及 `NavMesh.avoidancePredictionTime` | 必须为有限值。阴影距离限制在 0 到 10000 之间，级联分割点限制在 0 到 1 之间，预测时间限制在 0 到 60 之间 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`、`NavMesh.SetAreaCost` | 层或区域索引为 0 到 31 | `Layer index must be 0..31.` 或 `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | 仅限当前世界的脚本创建的导航代理设置 | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | 始终从遮罩中移除第 13 到 15 层 | 无，直接调整数值 |
| `AudioClip.Create` | 1 到 8 个声道，采样率为 1000 到 192000 Hz，至少有一个采样，采样数与声道数相乘不得超过 48,000,000 | `AudioClip.Create: invalid length/channels/frequency.` 或 `AudioClip.Create: clip is too large to be created at runtime.` |

脚本通过 `AddComponent` 添加的音源会接入游戏的世界音效混音器。`AudioSource.PlayClipAtPoint` 在世界脚本中算作世界音频，在其他脚本中则算作道具音频。

世界卸载时，游戏会撤销世界脚本对全局状态的修改。`Time.timeScale` 恢复为 1，重力恢复为 `(0, -9.81, 0)`，2D 层碰撞遮罩和阴影设置恢复为默认值。脚本写入的全局着色器属性会被重置，保留的临时渲染纹理会被释放，创建的 NavMesh 数据、连接及导航代理设置也会被移除。

## 文件存储 [#file-storage]

完整 API 见[文件存储](file-storage.md)。

| 限制项 | 值 |
| --- | --- |
| 配额 | 取决于玩家在权限页面选择的值。若玩家接受请求中的默认值，则为 4 MB，若从未回应，则为 0。每个保存的文件按数据大小、129 字节的额外开销及文件名大小之和计入配额。超出配额的写入会抛出异常，且不会写入任何数据。 |
| 文件数量 | 每个世界最多 1000 个，包括游戏自己的索引文件。 |
| 文件名 | 最多 100 个 ASCII 字符，不得包含 Windows 文件名中禁止使用的字符。 |
| 使用范围 | 仅限世界脚本，且玩家必须授予 File Storage 权限。当前游戏版本中，创建文件还需要 Read User Files 权限。 |

## 网络通信 [#networking]

[网络通信](networking.md)说明了队列及批处理如何应用这些限制。每个已加载的内容副本都有独立的发送预算。

| 限制项 | 值 | 超限后的表现 |
| --- | --- | --- |
| 消息大小 | 载荷为 8113 字节 | 调用 `SendMessage` 时直接丢弃消息，不报错 |
| 持续发送速率 | 每秒 8 KB | 消息在队列中等待 |
| 突发发送预算 | 32 KB | 消息等待额度补充 |
| 队列容量 | 256 KB | 丢弃新消息，不报错 |

## 首次构建与加载的开销 [#startup-cost]

在一台机器上首次使用 CCK 构建时，CCK 会将 .NET SDK、WASI SDK 和 CCK WASM 模块下载到 CVR 构建工具文件夹，供后续构建复用。游戏也采用类似的方式，首次加载内容时会编译模块并缓存编译结果，后续加载可以直接利用缓存，速度会快得多。

## 避免超限的方法 [#staying-inside-the-limits]

| 应避免的写法 | 原因与替代做法 |
| --- | --- |
| 在一次事件处理中执行长时间循环 | 道具和 avatar 的单次调用最多可运行 50 ms，额度耗尽后只有 2 ms。将任务分散到多个帧中处理。 |
| 每帧分配大数组 | 内存占用不断增加，且不会归还。分配一次后反复使用。 |
| 同一脚本行为每帧多次调用 Unity 或 CVR | 每次调用都要进入游戏侧执行，产生额外开销。缓存数值并批量处理任务（见[性能](performance.md)）。 |
| 每帧轮询所有玩家 | 根据 `OnPlayerJoined` 和 `OnPlayerLeft` 事件自行维护玩家列表。 |
| 每帧发送状态 | 仅在状态变化时发送，并尽量缩小频繁发送的消息。 |

## 相关页面 [#related]

[性能](performance.md)介绍如何在计算预算内运行，[运行时生命周期](runtime-lifecycle.md)列出会消耗计算预算的调用，[编译错误排查与运行时调试](errors-and-debugging.md)说明超限时产生的日志消息。
