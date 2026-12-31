---
title: 脚本的运行方式
description: "ChilloutVR WASM 脚本的运行环境、与其他脚本共享的内容、对象引用采用句柄的原因、每次调用的时间预算及异常。"
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

构建世界、道具或 avatar 时，CCK 会将其中的所有脚本编译到同一个 WebAssembly 模块，游戏会在内容旁的沙箱中运行该模块。本页介绍脚本之间可以共享哪些数据、可以访问哪些对象、对象引用与常规 Unity 的行为有何不同、一次调用能执行多久，以及代码抛出异常时游戏如何处理。

## 每份内容一个模块 [#one-module-per-content]

世界、道具或 avatar 的每个已加载副本都有独立运行的模块副本。

| 内容 | 运行的模块副本 |
| --- | --- |
| 世界 | 每个客户端各有一个，在世界加载期间持续运行。 |
| 道具 | 每个生成的道具，在加载该道具并允许其脚本运行的每个客户端上各有一个。同一道具的两个副本之间不共享任何数据。 |
| avatar | 每位佩戴该 avatar 的玩家，在加载其 avatar 并允许其脚本运行的每个客户端上各有一个。 |

同一份内容中的所有脚本共享模块。脚本可以在字段中保存彼此的引用，通过 `GetComponent<T>()` 查找其他脚本，调用彼此的公开方法，以及共享 `static` 字段。这些调用在模块内部完成，开销与普通 C# 调用相同。不同内容中的脚本彼此不可见，例如道具无法调用世界脚本，而对脚本类型使用 `GetComponent<T>()` 也只能找到自身内容中的脚本。

玩家的 Scripts 内容过滤设置决定 avatar 或道具中的脚本是否能在该玩家的客户端上运行。默认情况下，客户端只运行玩家自己及好友的 avatar 和道具脚本（见[脚本的执行端](runtime-lifecycle.md#who-runs-your-code)）。世界脚本始终运行。

每个客户端独立运行模块副本，因此 `Start` 会在每个客户端上各执行一次，不同客户端的随机数可能不同，字段的修改也只发生在执行代码的客户端上。确定由哪个客户端担任权威端（见[运行时生命周期](runtime-lifecycle.md#who-runs-your-code)），再通过[网络通信](networking.md)通知其他客户端。

## 脚本的访问范围 [#what-a-script-can-reach]

调用能否生效由三项规则决定。

内容类型决定可用的 API。世界脚本可以使用全部接口。道具和 avatar 脚本只提供其中一部分，缺少对象创建、全局设置、输入和世界服务相关接口，具体见下文。在道具或 avatar 中调用这些接口能够编译并加载，但无效果。

所有权规则决定哪些对象可以修改。只要能取得对象引用，大多数读取方法就可以使用，但属性写入方法和其他修改方法只对脚本所在内容中的对象有效。[权限与访问控制](permissions.md)介绍了规则及违反规则时抛出的异常。

当前游戏版本中的 avatar 脚本是特殊情况，凡是执行所有权检查的成员均会抛出异常，其中包括几乎所有 Unity 成员。见 [avatar 脚本](permissions.md#avatar-scripts)。

### 仅限世界脚本调用的接口 [#what-only-world-scripts-can-call]

| 类别 | 成员 |
| --- | --- |
| 输入和 GPU 操作 | `Input`、`Graphics`（道具仍可使用接受 12 个参数的 `Graphics.DrawMeshInstanced` 重载，最后三个参数为 `Camera`、`LightProbeUsage` 和 `LightProbeProxyVolume`）、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`。 |
| 对象创建 | `Object.Instantiate`、用于 Unity 组件的 `GameObject.AddComponent`，以及 `new GameObject`、`new Material`、`new Mesh`、`new RenderTexture`、大部分 `new Texture2D` 重载等构造函数、`RenderTexture.GetTemporary`、`Sprite.Create`、`AudioClip.Create`。 |
| 全局设置 | `RenderSettings` 的写入方法、`Shader.SetGlobal*`、`Physics.gravity`、`Physics2D.gravity`、`Time.timeScale`、`QualitySettings` 的阴影设置、`Random.InitState`、导航网格数据和连接、`NavMeshSurface.BuildNavMesh`。 |
| 按需渲染 | `Camera.Render` 及其变体、摄像机命令缓冲区、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels`、`GraphicsBuffer.SetData` 和 `GetData`。 |
| CVR 服务 | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage`。 |

当前游戏版本中，在世界和道具脚本中使用 `gameObject.AddComponent<MyScript>()` 添加自定义脚本都会抛出异常，日志显示 `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` 在 Unity 中将脚本挂到对象上，必要时先禁用，再通过代码启用。各类型的具体接口见[绑定列表](api/bindings-surface.mdx)。

在道具或 avatar 中调用仅限世界的接口时，返回的是默认值，如 `0`、`false`、零向量或 `null`。如果接口返回对象，得到的对象引用并非 `null`，但没有指向可用的目标，第一次对它发起调用就可能失败或作用于错误的对象。使用 `#if CVR_SCRIPTING_CONTEXT_WORLD` 将这类调用排除在道具和 avatar 的构建之外（见[编写 WASM 脚本](authoring.md#compile-defines)），不要依赖返回值来判断调用是否有效。

## 对象引用采用句柄 [#object-references-are-handles]

脚本中的 `GameObject`、`Transform`、`Player` 等游戏对象实际上是一个小型句柄，游戏会在每次调用时根据句柄查找对象。这带来三项影响。

`obj == null` 和 `if (obj)` 会询问游戏对象是否仍然存在，因此对象销毁后，`obj == null` 为真，`if (obj)` 为假，与 Unity 的行为相同。`obj is null`、`obj?.Member` 和 `obj ?? other` 只检查 C# 引用，无法识别已被销毁的对象。每次对游戏对象执行 `== null` 都需要调用游戏，因此不要每帧执行数千次这种检查。

即使两次引用来自不同的调用，只要指向同一个对象，使用 `==` 比较的结果就是相等。`ReferenceEquals` 无法用于这种比较。

句柄只在收到它的运行中模块内有效。不要用 `FileStorage` 保存句柄，也不要在网络消息中发送其值，因为其他客户端以及同一客户端重新加载后使用的句柄都不同。应发送稳定的标识，例如 `player.GetNetworkId()`、子对象索引或数组字段中的索引。

以下道具或世界脚本在运行期间保存 `Player` 引用，发送时只使用该玩家的网络 ID：

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## 单线程与逐次调用 [#one-thread-one-call-at-a-time]

游戏在 Unity 主线程上逐次调用模块，模块自身没有线程。因此无需使用锁，但也无法在一次调用内等待。`StartCoroutine`、`Invoke` 和 `InvokeRepeating` 均不存在，无法通过编译。如果 `async` 方法在某个 `await` 处需要等待，之后也没有机制让它恢复执行，因为游戏只在发送事件时运行模块。可在 `Update` 中自设计时器，将工作分摊到多个帧中执行。

每次调用绑定接口时都会检查当前是否处于主线程，否则会抛出 `InvalidOperationException`，消息为 `<member> must be called from the main thread.`。正常的事件代码不会遇到这种情况。

## 时间预算 [#the-time-budget]

游戏每次调用模块都有时间限制，例如对所有脚本执行一次 `Update` 或发送一次触发器事件。时长上限由随时间补充的预算决定。

| | 世界 | 道具或 avatar |
| --- | --- | --- |
| 单次调用最长时间 | 200 ms | 50 ms |
| 预算用尽时的最短时限 | 10 ms | 2 ms |
| 预算补充速率 | 每秒 200 ms | 每秒 50 ms |
| 预算容量 | 10 s | 0.5 s |

因此，世界脚本平均可占用实际时间的 20%，道具或 avatar 脚本则可占用 5%。在内容的第一帧执行结束前，单次调用可以使用全部预算，为加载过程和首次 `Start` 调用留出更多时间。计时从游戏进入模块开始，直到模块返回为止，所以调用游戏接口所花的时间也计入预算。详情见[限制](limits.md#compute-budget)。

调用超出时限时，游戏会立即中断执行。此后的任何代码均不会执行，包括 `catch` 和 `finally`，而此次调用中尚未轮到的脚本也会错过该次执行机会。游戏会记录 `TrapException` 并继续发送事件，但代码执行途中被中断的模块无法恢复。之后对该内容的每次调用都会立即失败并再次抛出 `TrapException`，因此必须重新加载内容，其中的脚本才能再次执行。应将时限视为不可逾越的上限，超时的后果远不止跳过一帧。如果游戏在创建脚本并应用 Inspector 字段值时超出时限，还会停止发送事件（见下文）。

## 脚本抛出异常时的行为 [#when-your-script-throws]

未被捕获的异常如何处理，取决于抛出异常的位置。

| 抛出位置 | 结果 |
| --- | --- |
| 单个事件，如 `Start`、`OnTriggerEnter` 或按钮调用的方法 | 调用结束，模块将异常记为错误，脚本仍可继续运行。 |
| 帧事件，如 `Update`、`LateUpdate`、`FixedUpdate` 或 `Post` 事件，或同时发给所有脚本的事件，如 `OnPlayerJoined`、`OnPropSpawned`、`OnInputReady` | 所有脚本的此次调用同时结束，尚未轮到的脚本会错过当前帧的该事件（见[执行顺序](events.md#execution-order)）。下次事件到来时，所有脚本仍会运行。 |
| 构造函数、字段初始化器或 `OnAfterDeserialize` | 整个模块停止。日志显示 `WasmVM threw a trap exception:`，重新加载内容之前，其中的任何脚本都不会再收到事件。 |

无论哪种情况，组件均保持启用状态，玩家也不会看到任何提示。使用 `try` 和 `catch` 包裹可能出错的代码，尽量简化构造函数和字段初始化器，将初始化工作放在 `Awake` 或 `Start` 中执行。

调用游戏接口失败时，例如尝试写入不属于自身内容的对象，游戏会记录 `<member> threw <ExceptionType>, dispatching to the wasm module to handle.`，随后向脚本抛出异常。在当前游戏版本中，无论游戏原先抛出什么异常，脚本收到的都是 `WasmScripting.WasmRemoteException`，因此 `catch (WasmAccessDeniedException)` 永远无法匹配，甚至无法通过构建。在 WASM 构建中，该类不在 `WasmScripting` 命名空间中，因此 CCK 构建会报错 `CS0246`。`WasmRemoteException` 仅存在于模块内部，直接引用该类也会导致 Unity 自身编译失败。应捕获 `Exception` 并读取消息，消息内容与游戏抛出的异常一致，例如 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`。在 Debug 构建中，`try` 块内的每个异常都会被另一层异常包装后才传入 `catch`（见[构建流程](build-pipeline.md#debug-and-release-builds)），因此应使用 `e.GetBaseException()` 读取异常，两种构建方式得到的都是同一个异常：

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

若要主动停止模块，可调用 `CVR.CVRUtils.CrashVM()`。游戏会记录 `Purposely crashing the WasmVM.`，之后不再向该内容发送事件。该类只存在于模块中，Unity 编辑器中没有这个类，因此应将调用放在 `#if CVR_SCRIPTING_ENVIRONMENT` 内。

## 反射默认关闭 [#reflection-is-off]

CCK 构建模块时会移除反射元数据，以减小模块体积。在运行时按名称查找类型或成员的代码，例如 `Type.GetType`、`GetMethod` 或 `Activator.CreateInstance`，均无法使用。改用 `switch` 或委托表，也可以在项目描述符中启用 Enable Reflection，但模块体积会大幅增加（见[构建流程](build-pipeline.md#project-descriptor)）。

## 相关页面 [#related]

[运行时生命周期](runtime-lifecycle.md)介绍脚本各部分的执行时机，[权限与访问控制](permissions.md)介绍所有权规则，[事件](events.md)列出所有可接收的事件，[限制](limits.md)列出时间、存储和网络通信方面的具体限额。
