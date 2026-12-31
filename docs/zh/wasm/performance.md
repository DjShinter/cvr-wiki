---
title: 性能
description: "优化 ChilloutVR WASM 脚本性能：调用游戏接口的开销、缓存和批处理、避免每帧分配及性能测量方法。"
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

脚本内的纯 C# 代码执行速度很快。耗时主要来自每一次从脚本调用 Unity 或 CVR 接口，因此本页的优化建议大多可以归结为三个习惯：缓存读取结果，尽量使用一次完成多项操作的接口，并避免在逐帧执行的代码中分配内存。这些开销都计入[限制](limits.md#compute-budget)中介绍的时间额度。

## 调用游戏接口的开销 [#what-a-call-into-the-game-costs]

脚本在独立的沙箱中运行。访问任何 Unity 或 CVR 成员时，即使只是读取 `transform.position` 这样的属性，也需要跨越沙箱边界。游戏会接收复制过来的参数，检查脚本是否有权访问目标对象，执行实际的 Unity 调用，再将结果复制回脚本。对 `Vector3`、`Quaternion` 和 `Mathf` 的数学运算、字符串处理、集合操作以及对脚本自身数据执行的 LINQ 操作都在脚本内部完成，无需这类往返调用。

道具或 avatar 脚本每次调用最多有 50 ms，每秒约有 50 ms 的时间额度。世界脚本每次调用最多有 200 ms，每秒约有 200 ms。如果消耗速度超过补充速度，脚本就会耗尽额度，此后每次调用只能使用 2 ms（世界脚本为 10 ms），直到额度得到补充。

## 读取结果的缓存 [#cache-what-you-fetched]

每次使用某个值时都重新读取游戏中的属性，就要反复承担往返调用的开销。只读取一次并存入局部变量，后续直接复用即可。

### 不推荐的写法 [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 推荐的写法 [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

根据数据的有效期，尽量延长缓存的作用范围。

| 作用范围 | 缓存内容 |
|-------|---------------|
| 在 `Start` 中缓存一次 | 脚本使用的组件（`Rigidbody`、`Animator`、`TextMeshProUGUI`）、脚本所在对象的 `transform` 以及不会变化的值。 |
| 每次事件缓存一次 | 本次事件处理函数需要多次使用的数据，例如碰撞体的 `gameObject` 或某位玩家的 avatar。 |
| 避免每帧查找 | `GameObject.Find` 和 `GetComponent` 只需查找一次，然后保留结果。 |

缓存的 Unity 对象可能在运行期间被销毁。使用前通过 `== null`（或 `IsDestroyed()`）检查对象，并及时刷新可能变化的引用，例如玩家在桌面模式和 VR 之间切换时的 `Camera.main`。

## 批量调用 [#use-calls-that-do-more-at-once]

一次调用传递全部数据，比多次分别传递所需数据的开销更低。

| 原写法 | 推荐写法 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`、`a.position.y`、`a.position.z` | 只读取一次 `a.position`，存入局部 `Vector3` 变量。 |
| 在循环中修改 `mesh.vertices[i]`（每次读取 `mesh.vertices` 都会复制整个数组） | 保留脚本自己的 `Vector3[]` 或 `List<Vector3>`，在脚本内修改数据，再一次性传给 `mesh.SetVertices(...)`。 |
| 对多个 Renderer 调用 `renderer.material.SetFloat(...)`（每次访问 `.material` 都会复制材质） | 保留一个 `MaterialPropertyBlock`，设置其中的值，再通过 `renderer.SetPropertyBlock(block)` 应用。 |

## 脚本内计算 [#push-the-work-into-your-script]

数学运算、字符串处理、排序、解析以及对脚本自身集合执行的 LINQ 操作都在脚本内部完成。一次读取所需的值，完成计算后再一次性写回结果。

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

对比下面的写法，每读取一个分量都要再次调用游戏接口。

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 每帧内存分配 [#keep-allocations-out-of-per-frame-code]

每次使用 `new T[]`、拼接或插值字符串，以及调用 LINQ 的 `.ToArray()` 都会分配内存。垃圾回收与脚本运行在同一个线程上，一次大规模回收可能使调用超过时限。只要内容仍处于加载状态，脚本扩充后占用的内存就不会归还。

| `Update` 或 `FixedUpdate` 中的代码 | 开销 |
|------|------|
| `$"{a} / {b}"` | 分配字符串。将文本的更新频率降低到每秒几次，避免逐帧更新（见[04：计圈竞速系统](examples/04-racing-system.md)）。 |
| `list.ToArray()`、`list.ToList()` | 分配新的集合。 |
| 使用 `new` 创建类的实例 | 分配内存。短期使用的值优先采用结构体。 |
| 捕获局部变量的 Lambda 表达式（`() => localVar`） | 每次都会分配一个闭包。 |

如果每帧都需要临时存储空间，可以一次性分配缓冲区，并将其保存在脚本行为中。缓冲区属于运行时状态，无需添加 `[WasmSerialized]`。

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 每帧执行的事件 [#what-runs-every-frame-anyway]

只要内容中至少有一个已启用的脚本行为，游戏每帧就会调用该内容的 `Update`、`PostUpdate`、`LateUpdate` 和 `PostLateUpdate`，并在每个物理步调用 `FixedUpdate` 和 `PostFixedUpdate`。每次调用都会遍历内容中所有已启用的脚本行为，无论该行为是否定义了对应的方法。单个行为的开销很小，但数量达到几百个时，累计开销就会增大。因此应禁用暂时无事可做的脚本行为（或其所在对象），并将逐帧逻辑集中在少量脚本行为中。

其他事件仅对定义了对应方法的脚本行为执行，包括碰撞与触发事件（Stay 类事件在持续接触期间每个物理步执行一次）、`OnWillRenderObject` 和 `OnRenderObject`（每台渲染该对象的摄像机各执行一次），以及玩家和道具事件。即使遗留的 `OnTriggerStay` 或 `OnCollisionStay` 没有任何代码，也会在每个物理步被调用，因此应删除不再使用的事件方法。

## 采样阶段的选择 [#sample-at-the-right-phase]

| 更新阶段 | 适用场景 |
|-------|---------|
| `PostLateUpdate` | avatar IK 和网络 IK 完成后，采样玩家的最终位姿。`Update` 和 `LateUpdate` 读取的是这两项 IK 执行前的位姿。 |
| `FixedUpdate` | 物理相关逻辑。物理更新频率随各玩家的刷新率变化（每秒 30 至 144 个物理步），应使用 `Time.fixedDeltaTime`，避免假定频率固定为 50 Hz。 |
| `Update` | 画面、输入以及其他与物理无关的逻辑。 |

以 60 Hz 为例，20 个简单的 `Update` 脚本行为每次各调用两次游戏接口，每秒合计 2400 次调用，通常完全可以承受。如果有 200 个 `Update` 脚本行为，每次各调用 20 次，每秒就会达到 24 万次调用，此时已能测出开销。

## 性能测量 [#measuring]

脚本没有专用的性能分析器，因此需要用计时器测量。在被测代码段的首尾各读取一次 `Time.realtimeSinceStartup`，每次读取只需一次调用，相对于被测代码的开销可以忽略。脚本内的 `System.Diagnostics.Stopwatch` 也可以计时，而且无需调用 Unity。测量时尽量少用 `Debug.Log`，因为每条日志也需要一次调用，游戏还要将其写入 `Player.log`。

在游戏中测量性能，进行 Build & Test 时关闭 `CCKWasmProjectDescriptor` 上的 Enable Debugging 选项。Unity 中的 CCK 测试模式始终构建 Debug 模块，启用 Enable Debugging 也是如此。Debug 模块未经优化，并且需要在每条语句执行时记录额外信息以生成错误报告，因此速度低于实际上传的模块。

## 实例 [#worked-example]

以下写法来自 CVR 团队的指导建议。

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

这种写法只需六次调用，逻辑也更易读。直接写 `transform.position = Camera.current.transform.position;`，再以同样的方式设置 `rotation`，则需要十次调用。

## 相关文档 [#related]

[限制](limits.md)介绍计算预算以及调用超时后的行为，[运行时生命周期](runtime-lifecycle.md)说明各事件的执行时机，[事件](events.md)介绍阶段后事件及其执行顺序。
