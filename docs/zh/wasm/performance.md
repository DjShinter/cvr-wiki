---
title: 性能
description: "通过缓存读取结果、减少跨虚拟机边界的调用，以及避免逐帧分配内存，提高 CVR WASM 脚本的运行效率。"
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR WASM 脚本的性能开销主要来自模块与宿主之间的调用，因为每次调用 Unity 或 CVR API，绑定层都要封送数据。在模块内用 `Mathf`、`Vector3` 运算，或用 LINQ 处理模块内的集合，开销则小得多。为减少这类开销，可将读取结果缓存起来，尽量使用现有的批量 API，同时把内存分配移出逐帧执行的代码。

## 跨边界调用开销 [#the-interop-cost-model]

脚本每次调用 Unity 或 CVR API，大致都会经过以下流程。

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

每次跨边界往返的开销都全额计入虚拟机的计算预算。道具和 avatar 的预算为每次调用最多 50 ms、每秒最多 50 ms，世界则为每次调用最多 200 ms、每秒最多 200 ms。如果脚本消耗预算的速度超过补充速度，计算时间池就会耗尽，此后每次调用只能使用最低额度（2 ms 或 10 ms）。完整规则见[限制](limits.md#compute-budget)。

## 读取结果的缓存 [#cache-what-you-fetched]

从宿主读取属性时，每读一次都要跨边界往返。需要反复使用同一个值时，只读一次并存入局部变量，后续直接使用该变量。

### 重复读取属性 [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 引用缓存与批量写入 [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

只要数据仍然有效，就尽量复用缓存。

| 适用范围 | 缓存或查找方式 |
|-------|---------------|
| 脚本启动时 | 在 Start 时读取一次脚本自身的组件引用（`Rigidbody`、`Animator`、`TextMeshProUGUI`）、脚本所在内容根对象的 `transform` 和初始位置。 |
| 单次事件处理期间 | 每次处理事件时，仅读取一次本次回调临时需要的对象或句柄，例如碰撞体的 `gameObject` 或玩家的 avatar 句柄。 |
| 逐帧更新 | 将 `GameObject.Find` 一类的查找移出 Update，避免每帧重复查找。 |

## 批量 API [#use-batched-apis]

用一次调用传递全部数据，可以省去逐项操作时多次跨边界的开销。

| 逐项操作 | 批量操作 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| 多次调用 `Material.SetFloat`、`SetColor` 或 `SetVector` | 将各项属性集中写入一个 `MaterialPropertyBlock`，再调用一次 `Renderer.SetPropertyBlock` 应用。 |
| 逐个读取或写入大型数组中的元素 | 用一次 `ReadBlock` 或 `WriteBlock` 完成读写，并传入 `Span<T>`。 |
| `a.position.x`、`a.position.y`、`a.position.z` | 只读取一次 `a.position`，并将结果存入局部 `Vector3` 变量。 |

需要逐项访问属性时，先查阅 [API 参考](/wasm/api/)，确认是否已有相应的批量接口。

## 模块内计算 [#push-computation-into-the-guest]

数学运算、字符串处理、排序、解析和对模块内集合执行的 LINQ 操作都属于纯 C# 运算，整个过程在 WASM 模块内完成，无须调用宿主，速度与经过 AOT 编译的 .NET 代码相当。先一次读入所需的值，在模块内完成计算，再一次写回结果。

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

如果改为逐个读取分量，如下例所示，每次读取都会再次访问宿主。

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 每帧内存分配 [#watch-per-frame-allocations]

无论是用 `new T[]` 创建数组、通过插值生成 `string`，还是调用 LINQ 的 `.ToArray()`，每次都会分配内存。垃圾回收与脚本共用模块内唯一的线程，因此回收耗时较长时，调用可能因超过时限而触发 epoch 中断。

### `Update` 和 `FixedUpdate` 中应避免的内存分配 [#allocation-offenders-to-avoid-in-update--fixedupdate]

| 写法 | 分配开销 |
|------|------|
| `$"{a} / {b}"` | 字符串插值会分配内存，因此可将 HUD 的更新频率限制在约 10 Hz，参见[示例 04：计圈竞速系统](examples/04-racing-system.md)。 |
| `list.ToArray()` 或 `list.ToList()` | 创建数组或列表时会分配内存。 |
| 使用 `new` 实例化引用类型 | 创建实例时会分配内存，宜优先使用值类型的结构体。 |
| 捕获局部变量的闭包（`() => localVar`） | 创建闭包实例时会分配内存。 |

如果每帧都需要临时存放数据，可一次性分配缓冲区，并将其保存在脚本行为的字段中供后续帧复用。

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 事件订阅开销 [#dont-subscribe-what-you-dont-need]

构建时，扫描器每识别出一个事件方法名，就会设置对应的标志位，宿主据此向虚拟机分发该事件。只要脚本行为定义了 `OnPlayerTriggerEnter(Player)`，即便它本身与触发器无关，每当有玩家经过内容根对象下的任一触发器，脚本也要承担事件分发的开销。即使事件方法没有写入任何处理逻辑，运行时也有分发开销，因此应删除未使用的事件方法，包括遗留的定义。

## 采样阶段的选择 [#sample-at-the-right-phase]

| 更新阶段 | 适用场景 |
|-------|---------|
| `PostLateUpdate` | 此时 avatar IK 和网络 IK 均已完成，适合采样玩家的最终位姿。应避免在 `Update` 或 `LateUpdate` 中采样最终位姿。 |
| `FixedUpdate` | 适合处理由物理系统驱动的逻辑。在 CVR 中，`Time.fixedDeltaTime` 会随显示器刷新率（30 Hz 至 144 Hz）变化，因此不能将更新频率视为固定的 50 Hz。 |
| `Update` | 适合处理画面、输入以及与物理无关的响应逻辑。 |

以 60 Hz 运行时，20 个简单的 `Update` 行为若每次各调用宿主两次，合计为每秒 2400 次宿主调用，通常不会造成明显负担。如果有 200 个 `Update` 行为，每次各调用宿主 20 次，每秒就达到 24 万次，已能测出开销。

## 性能分析 [#profiling]

WASM 模块内暂时没有性能分析器，可在被测代码段的首尾各读取一次 `Time.realtimeSinceStartup`，以时间差估算执行耗时。每次读取只需一次宿主调用，相对于被测代码，其开销通常可以忽略。也可以在模块中用 `System.Diagnostics.Stopwatch` 测量单次调用内经过的时间，因为它读取的是 WASI 时钟（`clock_time_get`，由 `WasmStubs` 定义）。测量时应减少 `Debug.Log` 的调用，因为写日志也会调用宿主。

## 官方推荐示例 [#worked-example-official-pattern]

以下示例采用 CVR 团队推荐的写法。

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

这种写法只需调用宿主四次，逻辑也更易读。直接逐项读写则需要调用六次或更多。

## 相关文档 [#related]

[限制](limits.md)说明计算预算与触发限制的条件，[运行时生命周期](runtime-lifecycle.md)列出各环节的事件分发时机，[事件](events.md)则介绍阶段后事件及其执行顺序。
