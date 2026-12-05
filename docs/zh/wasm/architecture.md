---
title: 运行时架构
description: 说明 CVR 如何嵌入 Wasmtime、将宿主绑定分到世界链接器和道具链接器，以及如何为每个内容根对象运行一个 Store。
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

每次会话中，CVR 都会创建一个共享的 Wasmtime `Engine` 和两个 `Linker`，分别是世界链接器和道具链接器。世界用世界链接器实例化。道具和角色用道具链接器实例化，它提供的是去掉世界专用导入项后的一组绑定。每个带有已编译模块的内容根对象都有自己的 `Store` 和 `Instance`。调用超出以毫秒计的计算预算时，Wasmtime 会用 epoch 机制中断调用。如果你想知道同一个调用为什么在道具和世界中的表现不同，或者句柄是怎么回事，可以从这里查起。

## 分层

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| 层 | 包含的内容 |
| --- | --- |
| 你的 WASM 模块（模块侧） | 从 `CVR`、`UnityEngine`、`UnityEngine.UI`、`TMPro`、`env` 和 `wasi_snapshot_preview1` 导入。导出 `_initialize`、`scripting_initialize`、`scripting_create_instance`、`scripting_alloc`、`scripting_raise_exception` 和 `scripting_call_*` 入口点。 |
| Wasmtime ABI | `i32`、`i64`、`f32` 和 `f64` 值，以及模块的线性内存。 |
| `WasmVM`（宿主侧，每个内容根对象一个） | 单个世界、道具或角色的 `Store`、`Module`、`Instance` 和 `VMData`。 |
| 世界链接器和道具链接器 | 由 `BindingManager.BindWorld` 和 `BindingManager.BindProp` 填充。世界使用前者，道具和角色使用后者。 |
| `WasmManager` | 共享的 `Config` 和 `Engine`，通过 `CVR.Wasmtime` 包装层使用。 |

## WasmManager 管理的共享对象

`WasmManager` 管理整个进程共享的 Wasmtime 对象。

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` 创建 `Config`，启用 epoch 中断、引用类型、多值、批量内存操作、调试信息、SIMD 和 WASM 异常。WASM 线程始终禁用。随后它创建 `Engine` 和两个链接器，注册异常表（`BindingManager.Initialize`），为两个链接器注册绑定，并启动后台 `WasmEpochTimer` 线程。在 Windows 上，它还将系统计时器的分辨率提高到 1 毫秒，让预算计时更准确。

Wasmtime 的包装层是 CVR 自己的 `CVR.Wasmtime` 程序集（`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`）。`win-x64` 和 `android-aarch64` 的原生运行时位于 `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/` 下。旧版 CCK 随附的是 `Wasmtime.Dotnet` 34.0.2 包。

## 世界链接器和道具链接器

`WasmScripting.BindingManager` 为链接器注册绑定。CCK 也带有同一个类。

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` 只设置同样的存根，再调用 `RegisterBindings.RegisterProp` 和 `BindManualShared`。`BindManualShared` 提供两个链接器共有的 `Debug.Log*`、`Object.Destroy*`、`GameObject.GetComponent*` 和 CVR API。这些 CVR API 包括 Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop 和 WasmUtils 辅助方法。

`WasmScriptingBridge` 决定虚拟机使用哪个链接器。

| 内容 | 加载方式 | 链接器 |
| --- | --- | --- |
| 世界 | 世界场景加载后调用 `SetupWasmInScene` | `WasmManager.WorldLinker` |
| 道具 | `SetupWasmOnGameObject`（内容加载任务） | `WasmManager.PropLinker` |
| 角色 | `SetupWasmOnGameObject`（内容加载任务） | `WasmManager.PropLinker` |

CCK 的编辑器测试模式也会根据 `CVRAssetInfo.type` 做出同样的选择（`WasmScripting.WasmVM`）。

### 世界链接器独有的接口

| 类别 | 成员 |
| --- | --- |
| 整个绑定类 | `Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`。 |
| 对象创建 | `Object.Instantiate*`、`GameObject.AddComponent`，以及 `new GameObject`、`new Material`、`new Mesh`、`new Texture2D`、`new RenderTexture` 等构造函数和 `RenderTexture.GetTemporary`、`Sprite.Create`、`AudioClip.Create` 等方法。 |
| 全局状态写入 | `RenderSettings.*` 的写入方法、`Shader.SetGlobal*`、`Physics.gravity`、`Physics2D.gravity`、`Time.timeScale`、`QualitySettings` 的阴影设置、`Random.InitState`、`NavMesh` 数据和连接注册，以及 `NavMeshSurface.BuildNavMesh`。 |
| 直接渲染 | `Camera.Render*`、摄像机命令缓冲区、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels`、`GraphicsBuffer.SetData` 和 `GetData`。 |
| CVR API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage`。 |

按类型整理的清单见[绑定列表](api/bindings-surface.mdx)和 [UnityEngine 绑定范围](api/unity-surface.md)。

道具或角色模块导入仅限世界的函数时仍然能完成链接，因为 `WasmVM.FillNonLinkedWithEmptyStubs` 会给每个未解析的函数导入项补上一个将返回值清零的存根。调用不会产生效果，只会返回 `0`、`false` 或 `default`。如果返回的是对象，模块会收到句柄 `0`。由于只有 `-1` 表示空句柄，模块会把它包装成非空对象。所以在道具里调用仅限世界的函数，有时要等你用到返回的对象才会出错。

## 自动生成和手写的绑定

自动生成的 Unity 绑定在 `WasmScripting.Bindings.<Namespace>` 中，每个类型对应一个类。游戏和 CCK 的 `Assembly-CSharp.dll` 中都包含这些绑定，例如 `WasmScripting.Bindings.UnityEngine.TransformLinks`、`WasmScripting.Bindings.UnityEngine.UI.ImageLinks`、`WasmScripting.Bindings.TMPro.TMP_TextLinks` 和 `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`。每个类都有 `BindWorld` 和 `BindProp` 方法。`WasmScripting.Bindings.RegisterBindings` 会为每个类型调用其中一个方法。

需要特殊数据封送或调用限制的接口用手写绑定，对应类位于 `WasmScripting.Bindings.Manual`（`DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks`）。CVR 的绑定全是手写的，如 `WasmScripting.PlayerBindings`、`PropBindings` 和 `WorldBindings`。CCK 中也有对应的副本。

风险较高的 Unity 调用经过保护类（`WasmEngineGuards`、`WasmGlobalStateGuards`、`WasmShaderGuards`、`WasmTextureGuards`、`WasmInputGate`）。这些类会验证参数并将值限制在允许范围内。具体有哪些限制，参阅限制页的[保护机制](limits.md#guards)一节。

早期构建版本还会在两个链接器中注册 Unity 2022 兼容绑定类 `Legacy2022Links`。当前游戏构建版本已取消注册，因此旧的导入名称现在会解析为空存根。清单见[未开放的 API](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds)。

导入名称遵循 `<Type>_<kind>_<Member>_<overload>` 格式，例如 `Transform_get_position_1`、`Transform_set_position_1`、`Transform_fn_Find_1` 和 `GameObject_ctor_2`。CVR API 用 `CVR` 导入模块（如 `Player_fn_GetUserId_1`），Unity API 则用与命名空间同名的模块（如 `UnityEngine` 和 `TMPro`）。

## 每个根对象的运行时 WasmVM

每个带有 `WasmVMAnchor` 的根对象都会获得一个 `WasmVM` 组件（`WasmVM`）。虚拟机持有一个 `Module`，模块字节的哈希匹配时就从磁盘缓存加载。虚拟机还持有一个 `Store`，它基于共享的 `Engine` 创建。虚拟机还持有一个 `Instance`，由 `linker.Instantiate(store, module)` 生成，另有一个 `VMData`。其中记录了 `WasmAccessManager`、模块的 `memory`、模块导出的 `scripting_alloc` 和 `scripting_raise_exception`，以及指回虚拟机的引用。

`VMData.Current` 是线程静态字段，供所有绑定读取。虚拟机每次调用 WASM 模块前都会设置这个字段。如果绑定在主线程以外执行，就会抛出 `InvalidOperationException`（`WasmBindingUtils.ThrowIfNotMainThread`）。

## 抢占式中断

`WasmVM.StartEpochTimer` 根据该虚拟机的计算时间池算出本次调用可用的毫秒数，再调用 `WasmManager.StartEpochTimer(store, budgetMs)`，将 Store 的 epoch 截止值设为 1，并唤醒计时线程。如果预算耗尽时模块还在执行，线程就会调用 `Engine.IncrementEpoch()`，触发 WASM 陷阱并中止执行。世界的计算时间池比道具和角色的大，具体数值见限制页的[计算预算](limits.md#compute-budget)一节。

## 对象句柄

宿主对象通过 `WasmAccessManager` 创建的 64 位句柄跨 ABI 传递。低 32 位是槽位索引，高 32 位是版本号，`-1` 为空句柄。每个槽位还记录对象在包装时的作用域（如 `Self` 和 `ExternalContent`）。对象已销毁或替换后，再用原句柄就会触发 `WasmInvalidHandleException`（“Handle ... is stale”）。

## 构建阶段

用 CCK 构建时，`WasmBuildProcessor` 会收集所有 `WasmBehaviour` 和 `CCKWasmProjectDescriptor` 中列出的脚本，生成 `WasmModule.csproj`，运行 `dotnet publish`，再将 `Assets/WasmModule.wasm` 存到根对象的 `WasmVMAnchor` 上。每一步的细节见[构建流程](build-pipeline.md)。

## 来源

| 类型 | 职责 |
| --- | --- |
| `WasmManager` | `Config`、`Engine`、两个链接器和 epoch 计时线程。 |
| `BindingManager` | `BindWorld`、`BindProp`、`BindManualShared`。 |
| `RegisterBindings` | 按类型调用 `BindWorld` 或 `BindProp` 完成注册。 |
| `WasmVM` | Store、模块缓存、计算时间池和存根填充。 |
| `WasmAccessManager` | 句柄表和作用域解析。 |
| `WasmScriptingBridge` | 按内容类型选择链接器。 |

## 相关页面

[运行时生命周期](runtime-lifecycle.md)介绍模块从加载到销毁的过程，[权限](permissions.md)说明每个绑定中的所有者和作用域检查，[限制](limits.md)列出了计算预算、保护机制和配额。
