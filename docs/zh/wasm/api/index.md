---
title: API 参考
description: CVR WASM 脚本可调用的接口、导入项的命名规则，以及世界脚本与道具、avatar 脚本之间的绑定差异。
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

C# 脚本可以调用 Unity 类型和少量 CVR 类型，例如 `CVR.Player`、`CVR.Prop` 和 `WasmScripting.Networking`。这些调用会逐一编译为 WASM 导入项，由游戏按内容类型解析：世界脚本使用世界链接器，道具和 avatar 脚本共用道具链接器。世界链接器涵盖道具链接器的全部绑定，还开放对象创建、全局渲染和物理状态、计算功能、`Input`，以及 World、WorldSettings、WorldPermissions 和 FileStorage API。

本节以 CCK 4.0.3-Preview.2-WASM（WASM 模块 0.0.86）搭配游戏的 public-scripting 2026-12-08 版本（构建 ID 27217775，即支持脚本的 2026.4.0 稳定版）时的行为为准。

## 本节页面 [#pages-in-this-section]

| 页面 | 内容 |
| --- | --- |
| [绑定列表](bindings-surface.mdx) | 按命名空间列出全部已绑定的 Unity 类型，标明世界和道具脚本能否使用 |
| [CVR 宿主函数](cvr-bindings.md) | 按 API 分组列出 `CVR` 模块的全部导入项及各项的访问检查 |
| [LocalPlayer.CharacterController](character-controller.md) | 本地玩家的移动、重力、跳跃和传送机制 |
| [UnityEngine 绑定范围](unity-surface.md) | 常用 Unity 类型的实际用法 |
| [未开放的 API](not-exposed.md) | 沙箱未开放的接口及其替代方案 |
| [可用特性](available-attributes.md) | WASM 工具链支持的特性 |
| [BufferReader 与 BufferWriter](buffer-reader-writer.md) | 将网络消息和文件数据打包成二进制数据的辅助工具 |
| [CVR 输入](cvr-input.md) | 通过 `CVR.CVRInput` 读取或覆盖本地玩家的输入 |
| [CVR 摄像机](cvr-camera.md) | `CVR.CVRCamera` 的存根及其在此游戏版本中的状态 |
| [世界设置](world-settings.md) | 通过 `CVR.WorldSettings` 控制本地客户端上道具和玩家的可见性 |

## 从脚本到游戏的调用流程 [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

编译时，CCK WASM 模块中的适配层将脚本对 Unity 或 CVR 成员的调用转换为 WASM 导入项，例如 `UnityEngine` 模块中的 `Transform_set_position_1`。游戏端由世界链接器或道具链接器中的宿主委托处理该导入项，先通过 `WasmAccessManager.CheckAccess` 核对所有者、作用域与目标作用域，再调用对应的 Unity 或 CVR 接口。

模块端的适配层随 CCK WASM 模块一同提供，CCK 会在构建时下载该模块。宿主端则为每个类型生成对应的 `WasmScripting.Bindings.<Namespace>.<Type>Links` 类，例如 `WasmScripting.Bindings.UnityEngine.TransformLinks`，这些类位于 `Assembly-CSharp.dll` 中，CCK 和游戏各有一份。少数 Unity 绑定采用手写实现，集中在 `WasmScripting.Bindings.Manual`。CVR API 则由 `WasmScripting.PlayerBindings` 等绑定类提供。

## 导入项命名 [#import-naming]

每个导入项都归入以所绑定类型的 C# 命名空间命名的 WASM 模块，例如 `UnityEngine`、`UnityEngine.AI`、`UnityEngine.Animations`、`UnityEngine.EventSystems`、`UnityEngine.Playables`、`UnityEngine.Rendering`、`UnityEngine.UI`、`Unity.AI.Navigation` 和 `TMPro`。CVR API 统一使用 `CVR` 模块，具体的导入项命名规则见下表。

| 格式 | 示例 | 含义 |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | 方法，`<n>` 表示重载编号 |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | 属性读取方法 |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | 属性写入方法 |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | 构造函数 |

嵌套类型的名称以下划线连接，例如 `ParticleSystem_MainModule`。这些名称由适配层生成，通常只有查看构建日志、WASM 陷阱消息或[绑定数据](bindings-surface.mdx)时才会见到。

## 世界链接器与道具链接器 [#world-linker-versus-prop-linker]

游戏启动时，`WasmManager` 在同一个 `Engine` 上创建两个 `Linker` 对象，分别由 `BindingManager.BindWorld` 和 `BindingManager.BindProp` 注册世界绑定和道具绑定。加载内容时，`WasmScriptingBridge` 通过 `WasmManager.WorldLinker` 实例化世界模块，通过 `WasmManager.PropLinker` 实例化 avatar 和道具模块。

| 绑定类别 | 世界脚本 | 道具脚本 | avatar 脚本 |
| --- | --- | --- | --- |
| 自动生成的 Unity 绑定（涵盖大多数类型） | 可用 | 通过访问检查后可用 | 抛出异常（见下文） |
| `Input`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`AvatarBuilder`、`RenderParams` 的构造函数，以及 `Graphics` 中除接受 12 个参数的 `DrawMeshInstanced` 重载外的所有调用 | 可用 | 仅有存根 | 仅有存根 |
| 共享类型中仅限世界的成员（对象构造函数、全局状态写入方法和直接渲染接口） | 可用 | 仅有存根 | 仅有存根 |
| `Object.Instantiate`、`GameObject.AddComponent`（手写绑定） | 可用 | 仅有存根 | 仅有存根 |
| Unity 2022 兼容性导入项（包括 `Rigidbody.velocity`、`drag`、`PhysicMaterial`、`Object.GetInstanceID` 等，见[兼容性导入项](unity-surface.md#compatibility-imports)） | 可用 | 通过访问检查后可用 | 抛出异常 |
| `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`（手写绑定，调用时不检查访问权限） | 可用 | 可用 | 可用 |
| `Object.Destroy`、`GameObject.GetComponent*`（手写绑定） | 可用 | 通过访问检查后可用 | 抛出异常 |
| `CVR`：Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop、WasmUtils | 可用 | 可用 | 可用（见下文） |
| `CVR`：World、WorldSettings、WorldPermissions、FileStorage | 提供绑定，其中 `World` 的所有成员均抛出 `NotImplementedException` | 仅有存根 | 仅有存根 |

共享类型中，只有世界脚本才能调用用于创建对象或修改全局状态的 Unity 成员，例如 `new GameObject()`、`new Material()`、`new Mesh()`、`new Texture2D()`（其中一个重载除外）、`new RenderTexture()`、`new AnimationClip()`、`RenderTexture.GetTemporary`、`Sprite.Create`、`RenderSettings` 的全部写入方法、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` 中用于写入阴影设置的方法、`NavMesh.AddNavMeshData`、`NavMeshSurface.BuildNavMesh`、`Camera.Render` 和命令缓冲区方法。各类型的成员见[绑定列表](bindings-surface.mdx)。

道具或 avatar 模块即使导入了仅限世界的函数也能加载，因为 `WasmVM.FillNonLinkedWithEmptyStubs` 会在实例化之前为每个未解析的导入项补上空存根。调用存根不会执行实际操作或抛出异常，只会返回 `0`、`false`、各字段均为零的结构体或空字符串。需要留意的是，原本应返回对象的调用只会得到句柄 `0`。由于只有 `-1` 表示空句柄，模块仍会将这个值包装成非空对象。此时判空会得到非空结果，但返回值并非调用所请求的对象。

此游戏版本的 `CVRScriptContext` 只识别 `CVRSpawnable`（道具）和 `CVRWorld`（世界）的根对象，因此 avatar 根对象的对象上下文和所有者上下文都会解析为 `None`。`CheckAccess` 要求所有者掩码至少包含脚本所有者上下文中的一个标志，而 `None` 不包含任何标志。因此，avatar 脚本调用任何带访问检查的绑定都会抛出 `WasmAccessDeniedException`，即使该检查允许任意目标也是如此。这一限制涵盖除 `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.GetHashCode` 和 `Object.ToString` 之外的所有 Unity 成员，以及所有用于修改状态的 CVR 方法。无需访问检查的成员仍可使用，包括 `Player`、`Avatar`、`AvatarPoint`、`Prop` 和 `Portal` 的读取方法、`LocalPlayer.CharacterController` 的读取方法、`Networking.SendMessage` 和 `Networking` 的其他调用，以及 `WasmUtils.GetOwnerContext`。约有 137 个已绑定成员可在 avatar 脚本中使用，[类型参考](types/)逐一标明了这些成员。`Vector3`、`Quaternion` 和 `Mathf` 的算术运算等完全不调用宿主的代码直接在模块内执行，因此适用于所有内容类型。

## 访问检查 [#access-checks]

`CheckAccess` 有三个参数：绑定要求的所有者掩码、绑定要求的作用域掩码，以及目标对象的作用域。对象上下文已由世界和道具链接器的分工确定，无需作为单独的检查维度。

| 检查维度 | 取值 | 取值依据 |
| --- | --- | --- |
| 所有者 | `Self`、`Other`、`Any` | 道具在生成者的客户端上为 `Self`，在其他客户端上为 `Other`。世界固定为 `Any`，avatar 固定为 `None`。 |
| 作用域 | `Self`、`ExternalContent`、`GameInternal`、`Any` | 按句柄判定：脚本所在内容内的对象为 `Self`，其他内容中的对象为 `ExternalContent`，预制件资源为 `None` |

Unity 的读取方法通常要求作用域符合 `Self | ExternalContent`，写入方法则通常要求 `Self`，因此脚本可以读取其他内容，却只能修改自身所在的内容。静态成员和值类型的成员通常没有目标对象，只检查所有者上下文，所以世界和道具脚本均可通过检查，avatar 脚本仍会抛出异常。类型参考将这类成员标为「任意目标」。详见[权限](../permissions.md)。

## 表格字段与类型 [#reading-the-tables]

| 列名 | 含义 |
| --- | --- |
| 导入项 | `CVR` 模块内的名称，省略模块前缀。 |
| 所有者／作用域 | 传给 `CheckAccess` 的掩码。`none` 表示绑定无需调用 `CheckAccess`。 |

签名采用 WASM 类型。`i32` 为 32 位值，也用于表示模块内存中的指针和长度，`i64` 则为 64 位值，用于表示对象句柄。`f32` 和 `f64` 均为浮点类型。

## 句柄和内存 [#handles-and-memory]

宿主以 64 位句柄向模块传递对象，其中低 32 位存放槽位索引，高 32 位存放版本号。句柄映射表由 `WasmAccessManager` 管理。

句柄只用于标识对象，不具备指针语义，因而不得用于算术运算或持久化存储。槽位释放后版本号随之变化，继续使用旧句柄会抛出 `WasmInvalidHandleException`（「Handle ... is stale」）。空句柄的值为 `-1`。

返回字符串、数组等变长数据时，宿主会先调用模块导出项 `scripting_alloc(size)`，再将数据写入该调用返回的缓冲区，最后把指针和长度传回模块。宿主通过 `scripting_raise_exception` 在模块内引发异常，C# 脚本可用 `try`／`catch` 捕获。

## 源码参考 [#source]

| 类型 | 相关成员 |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`、`BindProp`、`BindManualShared`。 |
| `WasmManager` | `WorldLinker`、`PropLinker`。 |
| `WasmScriptingBridge` | 各内容类型对应的链接器。 |
| `CVRScriptContext` | 对象上下文与所有者上下文的判定逻辑。 |
| `WasmAccessManager` | 句柄管理、作用域判定与 `CheckAccess`。 |
| `RegisterBindings` | `RegisterWorld` 和 `RegisterProp`。 |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | 注册到两个链接器的 Unity 2022 兼容性导入项。 |

## 相关页面 [#related]

另见[架构](../architecture.md)、[权限](../permissions.md)和[限制](../limits.md)。
