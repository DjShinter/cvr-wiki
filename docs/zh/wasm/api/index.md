---
title: API 参考
description: 介绍 CVR WASM 脚本可以调用哪些接口、导入项如何命名，以及世界、道具和角色脚本各自有哪些绑定。
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

你可以在 C# 脚本中调用 Unity 类型和少量 CVR 类型，例如 `CVR.Player`、`CVR.Prop` 和 `WasmScripting.Networking`。每个这类调用都会编译成一个 WASM 导入项。游戏用世界链接器解析世界脚本的导入项，用道具链接器解析道具和角色脚本的导入项。世界链接器包含道具链接器的全部绑定，还提供对象创建、全局渲染和物理状态、计算功能、`Input`，以及 World、WorldSettings、WorldPermissions 和 FileStorage API。

本节以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）和游戏的 public-scripting 2026-11-28 版本（构建 ID 27001621）为准。

## 本节页面

| 页面 | 内容 |
| --- | --- |
| [绑定列表](bindings-surface.mdx) | 按命名空间列出所有已绑定的 Unity 类型，并标明它们能否在世界和道具中使用 |
| [CVR 宿主函数](cvr-bindings.md) | 按 API 列出 `CVR` 模块中的所有导入项和访问检查 |
| [LocalPlayer.CharacterController](character-controller.md) | 本地玩家的移动、重力、跳跃和传送 |
| [UnityEngine 绑定范围](unity-surface.md) | 常用 Unity 类型的用法 |
| [未开放的 API](not-exposed.md) | 沙箱中不可用的接口及可用的替代方案 |
| [可用的特性](available-attributes.md) | WASM 工具链识别的特性 |
| [BufferReader 与 BufferWriter](buffer-reader-writer.md) | 将网络消息和文件数据打包为二进制的辅助工具 |
| [CVR 输入](cvr-input.md) | 用 `CVR.CVRInput` 读取和覆盖本地玩家的输入 |
| [CVR 摄像机](cvr-camera.md) | `CVR.CVRCamera` 存根及其在当前版本中的状态 |
| [世界设置](world-settings.md) | 用 `CVR.WorldSettings` 控制道具和玩家在本地的可见性 |

## 调用如何传到游戏

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

编译时，脚本引用 CCK WASM 模块提供的适配层。适配层把对 Unity 或 CVR 成员的调用转换成 WASM 导入项，例如模块 `UnityEngine` 中名为 `Transform_set_position_1` 的导入项。在游戏端，世界链接器或道具链接器中的宿主委托负责处理这个导入项。它先调用 `WasmAccessManager.CheckAccess` 检查所有者、作用域和目标作用域，再调用实际的 Unity 或 CVR 接口。

模块端的适配层随 CCK WASM 模块提供，由 CCK 在构建时下载。宿主端按类型生成 `WasmScripting.Bindings.<Namespace>.<Type>Links` 类，例如 `WasmScripting.Bindings.UnityEngine.TransformLinks`。这些类位于 `Assembly-CSharp.dll` 中，CCK 和游戏各有一份。少数 Unity 绑定是手写的，位于 `WasmScripting.Bindings.Manual`。CVR API 则位于 `WasmScripting.PlayerBindings` 等绑定类中。

## 导入项命名 [#import-naming]

各 WASM 导入模块以其绑定类型的 C# 命名空间命名，包括 `UnityEngine`、`UnityEngine.AI`、`UnityEngine.Animations`、`UnityEngine.EventSystems`、`UnityEngine.Playables`、`UnityEngine.Rendering`、`UnityEngine.UI`、`Unity.AI.Navigation`、`TMPro`，以及供 CVR API 使用的 `CVR`。导入项按下表命名。

| 格式 | 示例 | 含义 |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | 方法，`<n>` 是重载编号 |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | 属性的读取方法 |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | 属性的写入方法 |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | 构造函数 |

嵌套类型用下划线连接，例如 `ParticleSystem_MainModule`。适配层会处理这些名称。你通常只会在构建日志、WASM 陷阱消息或[绑定数据](bindings-surface.mdx)中看到它们。

## 世界链接器与道具链接器 [#world-linker-versus-prop-linker]

启动时，`WasmManager` 在同一个 `Engine` 上创建两个 `Linker` 对象。`BindingManager.BindWorld` 向世界链接器注册绑定，`BindingManager.BindProp` 向道具链接器注册绑定。加载内容时，`WasmScriptingBridge` 用 `WasmManager.WorldLinker` 实例化世界模块，用 `WasmManager.PropLinker` 实例化角色和道具模块。

| 绑定类别 | 世界脚本 | 道具脚本 | 角色脚本 |
| --- | --- | --- | --- |
| 自动生成的 Unity 绑定（大多数类型） | 可用 | 通过访问检查后可用 | 抛出异常（见下文） |
| `Input`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`AvatarBuilder`、`RenderParams` 的构造函数和所有 `Graphics` 调用 | 可用 | 仅有存根 | 仅有存根 |
| 共享类型中仅限世界的成员（对象构造函数、全局状态写入方法、直接渲染） | 可用 | 仅有存根 | 仅有存根 |
| `Object.Instantiate`、`GameObject.AddComponent`（手写绑定） | 可用 | 仅有存根 | 仅有存根 |
| `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`（手写绑定，无访问检查） | 可用 | 可用 | 可用 |
| `Object.Destroy`、`GameObject.GetComponent*`（手写绑定） | 可用 | 通过访问检查后可用 | 抛出异常 |
| `CVR`：Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop、WasmUtils | 可用 | 可用 | 可用（见下文） |
| `CVR`：World、WorldSettings、WorldPermissions、FileStorage | 有绑定（所有 `World` 成员都会抛出 `NotImplementedException`） | 仅有存根 | 仅有存根 |

共享类型中仅限世界的 Unity 成员可创建对象或修改全局状态，例如 `new GameObject()`、`new Material()`、`new Mesh()`、`new Texture2D()`、`new RenderTexture()`、`new AnimationClip()`、`RenderTexture.GetTemporary`、`Sprite.Create`、`RenderSettings` 的所有写入方法、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` 中写入阴影设置的方法、`NavMesh.AddNavMeshData`、`NavMeshSurface.BuildNavMesh`、`Camera.Render` 和命令缓冲区方法。[绑定列表](bindings-surface.mdx)按类型列出了这些成员。

导入了仅限世界的函数，道具或角色模块仍能加载。实例化之前，`WasmVM.FillNonLinkedWithEmptyStubs` 会用空存根补齐所有未解析的导入项。调用这些存根不会执行实际操作，也不会抛出异常，只会返回 `0`、`false`、各字段为零的结构体或空字符串。要特别留意返回对象的调用。此时模块拿到的是句柄 `0`，而只有 `-1` 表示空句柄，所以模块会把它包装成非空对象。即使判空检查通过，你也没有拿到请求的对象。

在这个游戏版本中，`CVRScriptContext` 只识别 `CVRSpawnable`（道具）和 `CVRWorld`（世界）的根对象，因此角色根对象的对象上下文和所有者上下文都是 `None`。`CheckAccess` 要求所有者掩码和脚本的所有者上下文至少有一项重合，而 `None` 与任何掩码都不重合。因此，角色脚本调用任何执行访问检查的绑定都会抛出 `WasmAccessDeniedException`，即使检查允许任意目标也一样。受影响的包括所有 CVR 修改方法，以及除 `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.GetHashCode` 和 `Object.ToString` 之外的所有 Unity 成员。无需检查的成员仍可用，包括 `Player`、`Avatar`、`AvatarPoint`、`Prop` 和 `Portal` 的读取方法，`LocalPlayer.CharacterController` 的读取方法，`Networking.SendMessage` 和其他 `Networking` 调用，以及 `WasmUtils.GetOwnerContext`。大约有 137 个已绑定成员可在角色脚本中调用，[类型参考](types/)逐一标明了这些成员。`Vector3`、`Quaternion` 和 `Mathf` 等完全无需调用宿主的运算在模块内执行，所有内容类型都能使用。

## 访问检查

`CheckAccess` 接受三个参数，分别是要求的所有者掩码、要求的作用域掩码和目标对象的作用域。对象上下文已由前述链接器的分工区分，因此无需再单独检查。

| 检查维度 | 取值 | 取值依据 |
| --- | --- | --- |
| 所有者 | `Self`、`Other`、`Any` | 道具在生成者的客户端上为 `Self`，在其他客户端上为 `Other`。世界为 `Any`，角色为 `None` |
| 作用域 | `Self`、`ExternalContent`、`GameInternal`、`Any` | 按句柄判定。你自己的内容为 `Self`，其他内容为 `ExternalContent`，预制件资源为 `None` |

Unity 的读取方法通常要求作用域为 `Self | ExternalContent`，写入方法通常要求 `Self`。因此，你可以读取其他内容，但只能修改自己的内容。静态成员和值类型的成员通常没有目标对象。它们只检查所有者上下文，所以在世界和道具脚本中都能通过，在角色脚本中仍会抛出异常。类型页面会把这类成员标为「任意目标」。详见[权限](../permissions.md)。

## 表格说明

| 列名 | 含义 |
| --- | --- |
| 导入项 | 导入项在 `CVR` 模块中的名称，不带模块前缀。 |
| 所有者／作用域 | 传给 `CheckAccess` 的掩码。`none` 表示该绑定完全不调用 `CheckAccess`。 |

函数签名使用 WASM 类型。`i32` 是 32 位值，也用于模块内存指针和长度。`i64` 是 64 位值，用于对象句柄。`f32` 和 `f64` 是浮点数。

## 句柄和内存

宿主对象以 64 位句柄的形式跨越宿主和模块的边界。句柄的低 32 位是槽位索引，高 32 位是版本号。映射表位于 `WasmAccessManager` 中。

句柄不具有指针的语义，请勿对它做算术运算或持久化保存。槽位释放后，版本号会改变。继续使用旧句柄会抛出 `WasmInvalidHandleException`（「Handle ... is stale」）。空句柄为 `-1`。

对于字符串和数组等变长结果，宿主会调用模块导出项 `scripting_alloc(size)`，将数据写入返回的缓冲区，再传回指针和长度。宿主通过 `scripting_raise_exception` 在模块中引发异常，因此你可以在 C# 里用 `try`／`catch` 捕获。

## 源码参考

| 类型 | 相关成员 |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`、`BindProp`、`BindManualShared`。 |
| `WasmManager` | `WorldLinker`、`PropLinker`。 |
| `WasmScriptingBridge` | 为各内容类型选择链接器。 |
| `CVRScriptContext` | 判定对象上下文和所有者上下文。 |
| `WasmAccessManager` | 句柄、作用域判定和 `CheckAccess`。 |
| `RegisterBindings` | `RegisterWorld` 和 `RegisterProp`。 |

## 相关页面

参阅[架构](../architecture.md)、[权限](../permissions.md)和[限制](../limits.md)。
