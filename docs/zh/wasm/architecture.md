---
title: 运行时架构
description: CVR 如何集成 Wasmtime、将宿主绑定分别注册到世界链接器和道具链接器，并为每个内容根对象配置独立的 Store。
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

每次游戏会话中，CVR 都会创建一个共享的 Wasmtime `Engine` 和两个 `Linker`，即世界链接器和道具链接器。世界模块通过世界链接器实例化，道具和 avatar 模块则使用道具链接器，后者省去了仅限世界的导入项。每个带有已编译模块的内容根对象都有独立的 `Store` 和 `Instance`，调用一旦超出以毫秒计的计算预算，Wasmtime 就会通过 epoch 机制中断执行。下文说明同一个调用为何在道具和世界中表现不同，以及句柄如何引用对象。

## 架构分层 [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| 层 | 职责与组成 |
| --- | --- |
| WASM 模块 | 从 `CVR`、`UnityEngine`、`UnityEngine.UI`、`TMPro`、`env` 和 `wasi_snapshot_preview1` 导入，向宿主导出 `_initialize`、`scripting_initialize`、`scripting_create_instance`、`scripting_alloc`、`scripting_raise_exception` 和 `scripting_call_*` 等入口点。 |
| Wasmtime ABI | `i32`、`i64`、`f32` 和 `f64` 类型的值，以及 WASM 模块的线性内存。 |
| `WasmVM`（宿主侧，每个内容根对象一个） | 保存单个世界、道具或 avatar 的 `Store`、`Module`、`Instance` 和 `VMData`。 |
| 世界链接器和道具链接器 | `BindingManager.BindWorld` 为世界注册绑定，`BindingManager.BindProp` 为道具和 avatar 注册绑定。 |
| `WasmManager` | 管理共享的 `Config` 和 `Engine`，通过 `CVR.Wasmtime` 包装层接入 Wasmtime。 |

## WasmManager 管理的共享对象 [#shared-objects-wasmmanager]

整个进程共用的 Wasmtime 对象均由 `WasmManager` 管理。

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` 会创建 `Config`，启用 epoch 中断、引用类型、多返回值、批量内存操作、调试信息、SIMD 和 WASM 异常，线程支持则始终关闭。随后创建 `Engine` 和两个链接器，通过 `BindingManager.Initialize` 注册异常表，为两个链接器注册绑定，再启动后台计时线程 `WasmEpochTimer`。在 Windows 上，为了让计算预算的计时更准确，还会将系统计时器的分辨率提高到 1 毫秒。

CVR 通过自有程序集 `CVR.Wasmtime`（`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`）封装 Wasmtime，`win-x64` 和 `android-aarch64` 的原生运行时位于 `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`。旧版 CCK 则随附 `Wasmtime.Dotnet` 34.0.2 软件包。

## 世界链接器和道具链接器 [#two-linkers-world-and-prop]

两个链接器的绑定都由 `WasmScripting.BindingManager` 注册，CCK 中也包含这个类。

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

`BindProp` 只添加与世界链接器相同的存根，再调用 `RegisterBindings.RegisterProp` 和 `BindManualShared`。其中，`BindManualShared` 注册两个链接器共用的 `Debug.Log*`、`Object.Destroy*`、`GameObject.GetComponent*` 和 CVR API。共用的 CVR API 包括 Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop 及 WasmUtils 的辅助方法。

各虚拟机使用哪个链接器，由 `WasmScriptingBridge` 根据内容类型决定。

| 内容 | 加载方式 | 链接器 |
| --- | --- | --- |
| 世界 | 场景加载后，由 `SetupWasmInScene` 加载模块 | `WasmManager.WorldLinker` |
| 道具 | 由内容加载任务中的 `SetupWasmOnGameObject` 加载模块 | `WasmManager.PropLinker` |
| avatar | 由内容加载任务中的 `SetupWasmOnGameObject` 加载模块 | `WasmManager.PropLinker` |

桥接层将选定的链接器传给 `WasmVM.Setup`。在 CCK 的编辑器测试模式中，`CVRAssetInfo.type` 同样决定链接器的选择，相关逻辑位于 `WasmScripting.WasmVM`。

### 世界链接器的专有接口 [#what-only-the-world-linker-has]

| 类别 | 成员 |
| --- | --- |
| 完整绑定类 | `Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`。兼容性导入项为道具链接器补充了 `Graphics.DrawMeshInstanced` 的一个重载和 `RenderParams.lightProbeProxyVolume`。 |
| 对象创建 | `Object.Instantiate*`、`GameObject.AddComponent`，`new GameObject`、`new Material`、`new Mesh`、`new Texture2D`（其中一个重载除外）、`new RenderTexture` 等构造函数，以及 `RenderTexture.GetTemporary`、`Sprite.Create`、`AudioClip.Create` 等方法。 |
| 全局状态写入 | `RenderSettings.*` 的属性写入方法、`Shader.SetGlobal*`、`Physics.gravity`、`Physics2D.gravity`、`Time.timeScale`、`QualitySettings` 的阴影设置、`Random.InitState`、`NavMesh` 数据和导航网格连接的注册，以及 `NavMeshSurface.BuildNavMesh`。 |
| 直接渲染 | `Camera.Render*`、摄像机命令缓冲区、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels`、`GraphicsBuffer.SetData` 和 `GetData`。 |
| CVR API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage`。 |

各类型的接口详见[绑定列表](api/bindings-surface.mdx)和 [UnityEngine 绑定范围](api/unity-surface.md)。

即使道具或 avatar 模块导入了仅限世界的函数，也能完成链接，因为 `WasmVM.FillNonLinkedWithEmptyStubs` 会用空存根补齐所有未解析的函数导入项，并将返回值清零。调用这些存根无效果，只会返回 `0`、`false` 或 `default`。如果函数返回对象，模块收到的句柄为 `0`，而表示空句柄的值只有 `-1`，因此模块会将收到的句柄包装成非空对象。这样一来，道具脚本可能要等到使用返回的对象时才会报错。

## 自动生成的绑定与手写绑定 [#generated-and-hand-written-bindings]

Unity 的自动生成绑定位于 `WasmScripting.Bindings.<Namespace>` 命名空间下，每个类型对应一个绑定类，游戏和 CCK 各自的 `Assembly-CSharp.dll` 都包含这些类，例如 `WasmScripting.Bindings.UnityEngine.TransformLinks`、`WasmScripting.Bindings.UnityEngine.UI.ImageLinks`、`WasmScripting.Bindings.TMPro.TMP_TextLinks` 和 `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`。每个绑定类都提供 `BindWorld` 和 `BindProp` 两个注册方法，`WasmScripting.Bindings.RegisterBindings` 会按类型调用其中一个。

需要特殊封送逻辑或额外访问限制的调用使用 `WasmScripting.Bindings.Manual` 下的手写绑定类（`DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks`）。CVR API 的绑定全部手写，例如 `WasmScripting.PlayerBindings`、`PropBindings` 和 `WorldBindings`，CCK 中也有对应的绑定副本。

风险较高的 Unity 调用会先经过保护类（`WasmEngineGuards`、`WasmGlobalStateGuards`、`WasmShaderGuards`、`WasmTextureGuards`、`WasmInputGate`），由这些类验证参数并将值限制在允许范围内。限制页的[保护机制](limits.md#guards)一节列出了这些保护类。

游戏还提供 Unity 2022 兼容绑定类 `WasmScripting.Bindings.Legacy2022.Legacy2022Links`。`RegisterWorld` 和 `RegisterProp` 都在末尾调用该类，并允许覆盖链接器中的同名定义。CCK 模块仍使用旧的导入名称，包括 `Rigidbody_get_velocity_1`、`PhysicMaterial_*`、`Object_fn_GetInstanceID_1` 和另外约 130 个名称。该绑定类将这些调用转给对应的 Unity 6 成员，在两个链接器中的行为相同。完整列表见[兼容性导入项](api/unity-surface.md#compatibility-imports)。

导入名称采用 `<Type>_<kind>_<Member>_<overload>` 格式，如 `Transform_get_position_1`、`Transform_set_position_1`、`Transform_fn_Find_1` 和 `GameObject_ctor_2`。CVR API 从 `CVR` 模块导入（如 `Player_fn_GetUserId_1`），Unity API 则从与各自命名空间同名的模块导入（如 `UnityEngine` 和 `TMPro`）。

## 内容根对象的运行时 WasmVM [#per-root-runtime-wasmvm]

每个带有 `WasmVMAnchor` 的根对象都挂载一个 `WasmVM`。`WasmVM` 管理 `Module` 和 `Store`，前者在模块字节的哈希与缓存记录一致时从磁盘缓存加载，后者基于共享的 `Engine` 创建。虚拟机还保存 `Instance`（由 `linker.Instantiate(store, module)` 创建）和 `VMData`。后者记录 `WasmAccessManager`、模块的 `memory`、模块导出项 `scripting_alloc` 和 `scripting_raise_exception`，以及指回虚拟机的引用。

所有绑定都会读取线程静态字段 `VMData.Current`，虚拟机在每次调用模块前都会设置该字段。在主线程之外执行绑定时会抛出 `InvalidOperationException`，检查由 `WasmBindingUtils.ThrowIfNotMainThread` 执行。

## 抢占式中断 [#preemption]

`WasmVM.StartEpochTimer` 从当前虚拟机的计算时间池算出本次调用还能执行多少毫秒，再调用 `WasmManager.StartEpochTimer(store, budgetMs)`，把 Store 的 epoch 截止值设为 1 并唤醒计时线程。如果预算用尽时模块仍在执行，计时线程就会调用 `Engine.IncrementEpoch()`，触发 WASM 陷阱并中断执行。世界的计算时间池比道具和 avatar 的更大，具体数值见限制页的[计算预算](limits.md#compute-budget)一节。

## 对象句柄 [#object-handles]

为在 ABI 两侧传递宿主对象，`WasmAccessManager` 会创建 64 位句柄，其中低 32 位是槽位索引，高 32 位是版本号，`-1` 表示空句柄。每个槽位还会记录对象在包装时的作用域（比如 `Self` 或 `ExternalContent`）。如果对象已销毁或被替换，再使用原句柄就会抛出 `WasmInvalidHandleException`（“Handle ... is stale”）。

## 构建阶段 [#build-time-summary]

在 CCK 中执行构建时，`WasmBuildProcessor` 会收集所有 `WasmBehaviour` 和 `CCKWasmProjectDescriptor` 中列出的脚本，随后生成 `WasmModule.csproj`、运行 `dotnet publish`，并将 `Assets/WasmModule.wasm` 存到根对象的 `WasmVMAnchor` 上。各步骤的细节见[构建流程](build-pipeline.md)。

## 来源 [#source]

| 类型 | 职责 |
| --- | --- |
| `WasmManager` | 管理 `Config`、`Engine`、两个链接器及 epoch 计时线程。 |
| `BindingManager` | 提供 `BindWorld`、`BindProp` 和 `BindManualShared`。 |
| `RegisterBindings` | 为各类型调用 `BindWorld` 或 `BindProp` 注册绑定。 |
| `WasmVM` | 管理 Store、模块缓存和计算时间池，并为未解析的导入项补齐存根。 |
| `WasmAccessManager` | 管理句柄表并解析对象的作用域。 |
| `WasmScriptingBridge` | 根据内容类型选用链接器。 |

## 相关页面 [#related]

模块从加载到销毁的过程见[运行时生命周期](runtime-lifecycle.md)。各绑定如何检查所有者和作用域见[权限](permissions.md)，计算预算、保护机制和配额见[限制](limits.md)。
