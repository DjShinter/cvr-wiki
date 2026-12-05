---
title: 性能
description: "减少跨虚拟机边界的调用，缓存读取结果，并避免每帧分配内存，让 CVR WASM 脚本运行得更快。"
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR WASM 脚本的性能开销主要来自模块与宿主之间的调用。每次调用 Unity 或 CVR API，都要通过绑定层进行数据封送。相比之下，在模块内用 `Mathf`、`Vector3` 做运算，或用 LINQ 处理模块内的集合，开销要小得多。缓存读取结果，有批量 API 就优先用，并把内存分配移出每帧执行的代码。

## 跨边界调用的开销

脚本调用 Unity 或 CVR API 时，大致会经过下面这些步骤。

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

每次往返都有这笔开销，而且全部计入虚拟机的计算预算。道具和角色的预算为单次调用最多 50 ms，每秒最多 50 ms。世界则是单次调用最多 200 ms，每秒最多 200 ms。如果脚本消耗预算的速度快于补充速度，计算时间池就会耗尽，之后每次调用只能使用最低额度（2 ms 或 10 ms）。详见[限制](limits.md#compute-budget)。

## 缓存读取结果

每次从宿主读取属性都要经过一次跨边界往返。把属性读入局部变量，之后复用该变量。

### 重复读取

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 缓存后复用

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

在数据保持有效的前提下，尽量延长缓存的使用时间。

| 缓存时机 | 缓存内容 |
|-------|---------------|
| Start 时读取一次 | 脚本自己使用的组件引用（`Rigidbody`、`Animator`、`TextMeshProUGUI`）、自身根对象的 `transform` 和初始位置。 |
| 每次事件读取一次 | 只在本次事件处理期间使用的对象（如碰撞体的 `gameObject`、玩家的角色句柄）。 |
| 避免在 Update 中查找 | 把 `GameObject.Find` 一类的查找移出每帧执行的代码。 |

## 使用批量 API

一次调用就把数据传齐，比把数据拆开、多次跨边界调用的开销更小。

| 原写法 | 批量写法 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| 反复调用 `Material.SetFloat`、`SetColor` 或 `SetVector` | 构建一个 `MaterialPropertyBlock`，再用 `Renderer.SetPropertyBlock` 一次应用 |
| 逐个读写大型数组的元素 | 调用一次 `ReadBlock` 或 `WriteBlock`，传入 `Span<T>` |
| `a.position.x`、`a.position.y`、`a.position.z` | 将 `a.position` 读入一个局部 `Vector3` 变量 |

逐个访问属性之前，先在 [API 参考](/wasm/api/)里看看有没有批量接口。

## 把计算放在模块内

数学运算、字符串处理、排序、解析，以及用 LINQ 处理模块内的集合，这些纯 C# 操作完全在 WASM 模块内部运行，无需调用宿主，速度和经过 AOT 编译的 .NET 代码相当。一次读入所需的值，在模块里算完，再一次写回结果。

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

下面的写法则会为每个分量访问宿主。

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 留意每帧的内存分配

使用 `new T[]`、`string` 插值或 LINQ 的 `.ToArray()` 都会分配内存。垃圾回收器就在模块的单一线程上运行。一次耗时较长的回收可能让调用触发 epoch 中断。

### 避免在 `Update` 或 `FixedUpdate` 中进行的分配

| 代码 | 开销 |
|------|------|
| `$"{a} / {b}"` | 字符串插值会分配内存。把 HUD 的更新频率限制在约 10 Hz，见[04：计圈竞速系统](examples/04-racing-system.md)。 |
| `list.ToArray()` 或 `list.ToList()` | 会分配内存。 |
| 用 `new` 创建引用类型的实例 | 会分配内存。优先使用值类型结构体。 |
| 捕获局部变量的闭包（`() => localVar`） | 会分配一个闭包实例。 |

如果每帧都需要临时空间，只分配一次缓冲区，然后把它保存在脚本行为的字段里。

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 只订阅用得上的事件

构建时，扫描器会为找到的每个事件方法名设置一个标志位。只要该位启用，宿主就会把对应事件分发给你的虚拟机。如果你在与触发器无关的脚本行为里定义了 `OnPlayerTriggerEnter(Player)`，每当有玩家穿过内容根对象下的任一触发器，脚本仍会承担事件分发的开销。空方法或遗留的事件方法在运行时也有开销，删掉用不上的方法。

## 在合适的更新阶段采样

| 阶段 | 用途 |
|-------|---------|
| `PostLateUpdate` | 在角色 IK 和网络 IK 完成后，采样玩家的最终位姿。别在 `Update` 或 `LateUpdate` 中采样最终位姿。 |
| `FixedUpdate` | 处理由物理系统驱动的逻辑。在 CVR 中，`Time.fixedDeltaTime` 随显示器刷新率（30 Hz 到 144 Hz）变化，因此不要假定更新频率是 50 Hz。 |
| `Update` | 处理画面、输入以及与物理无关的响应逻辑。 |

举个例子，20 个简单的 `Update` 行为以 60 Hz 运行，每次各调用宿主两次，每秒就是 2400 次宿主调用，通常轻松应付。如果有 200 个 `Update` 行为，每次各调用宿主 20 次，每秒就有 240 000 次宿主调用，开销已经能测出来。

## 性能分析

模块内还没有性能分析器，可以先手动计时。在一段代码的开头和结尾各读取一次 `Time.realtimeSinceStartup`。每次读取只需一次宿主调用，相对于被测代码的开销通常可以忽略。你也可以在模块内用 `System.Diagnostics.Stopwatch` 测量单次调用内经过的时间。它读取的是 WASI 时钟（`clock_time_get`，由 `WasmStubs` 定义）。测量时少用 `Debug.Log`，因为写日志也会调用宿主。

## 示例：官方写法

下面的写法来自 CVR 团队的建议。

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

这种写法代码更容易读，且只调用宿主四次。直接逐项读写则会调用六次或更多。

## 相关页面

[限制](limits.md)介绍计算预算以及哪些情况会耗尽预算。[运行时生命周期](runtime-lifecycle.md)说明事件在哪个环节分发。[事件](events.md)介绍阶段后事件和执行顺序。
