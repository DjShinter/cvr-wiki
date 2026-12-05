---
title: UnityEngine 绑定范围
description: 介绍游戏如何生成和命名 Unity 与 TMPro 绑定，哪些绑定仅供世界脚本使用，以及访问检查和保护机制如何限制调用。
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

脚本调用 Unity 类型的接口时，会经过自动生成的绑定类。每个已绑定类型都有一个 `<Type>Links` 类，通过 `BindWorld` 和 `BindProp` 分别向两个链接器注册绑定。世界脚本可以调用约 6,970 个 Unity 函数，角色和道具脚本可以调用约 6,640 个。对象创建、全局状态、GPU 计算和直接渲染方面的差异来自仅对世界开放的接口。每次调用都会检查作用域，风险较高的调用还会经过保护类，由它限制取值范围或拒绝不符合要求的值。

[绑定列表](bindings-surface.mdx)列出了所有已绑定的类型。本页介绍这些绑定的工作方式。

## 绑定类的位置

| 位置 | 命名空间（均位于 `Assembly-CSharp.dll`） | 内容 |
| --- | --- | --- |
| CCK 和游戏 | `WasmScripting.Bindings.<Namespace>`（如 `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`） | 每个类型对应一个自动生成的绑定类 |
| CCK 和游戏 | `WasmScripting.Bindings.Manual` | 手写的 `DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks` |
| CCK 和游戏 | `WasmScripting` | 保护类 |
| 仅游戏的 public-nightly 版 | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 兼容导入项，public-scripting 构建版本不注册这些导入项 |

`WasmScripting.Bindings.RegisterBindings` 调用所有绑定类，其文件头标明代码由工具自动生成。CCK 带有一份副本，供编辑器测试模式运行脚本。游戏客户端使用的是游戏里的一份。

## 导入模块和命名

Unity 绑定定义在 WASM 导入模块中，模块名与对应的 .NET 命名空间相同。

| 导入模块 | 函数数量（世界链接器） |
| --- | --- |
| `UnityEngine` | 约 5,110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

表中统计的是游戏构建版本中自动生成的函数。手写绑定类还提供少量额外函数，例如 `Debug_fn_Log_1` 和 `Object_fn_Instantiate_1`。

函数名遵循 `<Type>_<kind>_<Member>_<overload>` 格式。

| 类别 | 示例 | 含义 |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | 属性读取方法 |
| `set` | `Transform_set_position_1` | 属性写入方法 |
| `fn` | `Transform_fn_Find_1`、`RenderTexture_fn_GetTemporary_3` | 方法，末尾的数字是重载编号 |
| `ctor` | `GameObject_ctor_1`、`Material_ctor_2` | 构造函数 |

对于嵌套类型，类型名部分用下划线连接，如 `ParticleSystem_MainModule_get_duration_1`。CCK 下载的模块运行时（模块 0.0.86）会把这些函数包装成普通的 Unity API，你写脚本时无需使用这些名称。

## 两个链接器

`BindingManager` 每次会话只创建一次链接器。

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` 只调用 `RegisterBindings.RegisterProp` 和共用的手写绑定类。世界内容使用 `WasmManager.WorldLinker` 链接，角色和道具都使用 `WasmManager.PropLinker`（`WasmScriptingBridge`）。角色没有独立的绑定范围，角色脚本看到的接口与道具脚本完全相同。

链接器缺少某个函数时，加载仍能继续。实例化前，`WasmVM` 会给每个未解析的导入项补上将返回值清零的存根。因此，道具脚本调用仅限世界的函数时，会收到 `0`、`false`、字段全为零值的结构体或空字符串，且不会抛出异常。返回对象时，模块收到的是句柄 `0`。只有 `-1` 表示空句柄，所以模块会把这个句柄包装成非空对象，但这并不是你请求的对象。如果共用代码可能在道具里运行，请先检查内容类型，再调用仅限世界的接口。

## 仅限世界的类型

有七个绑定类的 `BindProp` 是空的，分别是 `Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` 和 `AvatarBuilder`。手写的 `GraphicsBuffer.SetData` 和 `GetData` 也仅限世界使用。旧版通过 Unity 2022 兼容绑定类向道具提供其中两个接口，一个是接受 12 个参数的 `Graphics.DrawMeshInstanced` 重载（最后三个参数是 `Camera`、`LightProbeUsage`、`LightProbeProxyVolume`），另一个是 `RenderParams.lightProbeProxyVolume`。当前游戏构建版本已取消注册这个兼容绑定类。这两个接口都已没有绑定，道具中的所有 `Graphics` 调用也都只会走空存根。

## 仅限世界的成员

即使是共用的绑定类，也有一些成员不会注册到道具链接器中。这些成员涉及对象创建、全局状态和直接渲染。

| 类别 | 成员 |
| --- | --- |
| 对象创建 | `Object.Instantiate`（全部四个重载）和 `GameObject.AddComponent`（手写绑定，`BindWorldOnly`） |
| 对象创建 | 构造函数包括 `GameObject`、`Material`、`Mesh`、`Texture2D`（所有重载）、`Texture2DArray`、`Texture3D`、`Cubemap`、`CubemapArray`、`RenderTexture`、`CustomRenderTexture`、`AnimationClip`、`AnimatorOverrideController`、`AvatarMask`、`Font`、`TextAsset`、`ComputeBuffer`、`GraphicsBuffer`、`RenderParams`。旧版曾通过兼容绑定类为道具提供 `new PhysicMaterial(...)`。当前游戏构建版本已不在任何链接器中绑定它。 |
| 对象创建 | 工厂方法包括 `Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` 和 `ReleaseTemporary`、`Texture2D.PackTextures`、`Collider2D.CreateMesh` |
| 全局状态 | `RenderSettings` 的所有写入方法（雾效、环境光照、天空盒、太阳、反射） |
| 全局状态 | `Shader.SetGlobal*` |
| 全局状态 | `Physics.gravity`、`Physics2D.gravity`、`Physics2D.SetLayerCollisionMask` |
| 全局状态 | `Time.timeScale`、`Random.InitState` |
| 全局状态 | `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split` |
| 全局状态 | `NavMesh.AddNavMeshData`、`AddLink`、`RemoveNavMeshData`、`RemoveLink`、`RemoveAllNavMeshData`、`CreateSettings`、`RemoveSettings`、`SetAreaCost`、`CalculateTriangulation`、`avoidancePredictionTime` |
| 全局状态 | `NavMeshSurface.BuildNavMesh`、`UpdateNavMesh`、`AddData`、`RemoveData` |
| 全局状态 | `Canvas.ForceUpdateCanvases`、`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 直接渲染 | `Camera.Render`、`RenderWithShader`、`RenderToCubemap`、`RenderDontRestore`、`SetTargetBuffers`、`SetupCurrent`、`CopyFrom`，以及 `AddCommandBuffer` 和 `RemoveCommandBuffer` 系列方法 |
| 直接渲染 | `ReflectionProbe.RenderProbe`、`BlendCubemap`、`UpdateCachedState` |
| 直接渲染 | `Texture2D.ReadPixels` |

所有内容类型仍可读取这些属性，例如 `RenderSettings.fogColor` 或 `Time.timeScale`。只有写入操作限于世界脚本。

## 访问检查

每个自动生成的函数都会先解析句柄，调用 `CheckAccess`，再访问 Unity。下面是一个例子。

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

链接器已经决定了脚本能调用哪些接口，因此检查不再接收内容类型参数。它会检查以下两项。

| 检查项 | 取值 |
| --- | --- |
| 本次调用涉及的每个句柄的作用域 | `Self`（你的内容内部）、`ExternalContent`（场景中的其他对象，包括 CVR 对象）或 `None`（始终无法访问的预制件资源） |
| 正在运行的脚本的所有者 | 道具为 `Self` 或 `Other`，世界为 `Any` |

自动生成的绑定类使用下列掩码。

| 成员类别 | 作用域掩码 | 效果 |
| --- | --- | --- |
| 读取方法和只读方法 | `Self` 或 `ExternalContent` | 除了预制件资源，你可以读取场景中的任何对象，包括玩家和游戏自身的对象。 |
| 写入方法和修改方法 | `Self` | 你只能修改自己内容中的对象。作为参数传入的对象也会接受检查。 |
| 静态成员 | `Self`，或同时包含 `Self` 和 `ExternalContent` | 传入的目标作用域为 `Any`，所以作用域检查总会通过，只检查所有者。 |

所有自动生成的绑定类都传入所有者掩码 `Any`。不过，在这个游戏构建版本中，`CVRScriptContext` 只识别 `CVRSpawnable`（道具）和 `CVRWorld`（世界）。角色根对象的所有者上下文因此是 `None`，即使用 `Any` 掩码也无法通过检查。所以角色脚本执行任何会调用 `CheckAccess` 的 Unity 调用都会被拒绝。参阅[权限](../permissions.md)。

检查失败时，WASM 模块中会抛出 `WasmAccessDeniedException`，消息形如 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`。在主线程以外调用任何绑定，也会抛出 `InvalidOperationException`。

### 射线检测和重叠查询返回的对象

`Physics.Raycast`、`OverlapSphere` 和其他查询可以返回属于玩家、角色、其他道具以及游戏自身的碰撞体。`WasmScripting.WasmAccessManager.GetWrappedObjectScope` 会将场景中仍然有效的对象标为 `Self`（在你的内容内）或 `ExternalContent`（其余对象，包括标记为 `ABI_INTERNAL_OBJECT` 的对象）。因此在当前游戏构建版本中，读取这类碰撞体的 `transform`、`gameObject`、`parent` 或 `position` 能通过检查。游戏的枚举还声明了 `GameInternal`，但实际没有给任何对象赋这个值。

调用在三种情况下会抛出异常。句柄的作用域是 `None`（预制件资源），对象在你拿到句柄后已被销毁（句柄失效，抛出 `WasmInvalidHandleException`），或者你对对象调用了需要 `Self` 作用域的写入方法。遍历命中对象的层级前，用 `WasmUtils.GetScopeContext(obj)` 做一次检查，可以低成本地防范这三种情况。参阅道具脚本指南的[从道具发射射线](../prop-scripting.md#raycasting-from-a-prop)一节。

## 保护机制

一些绑定会先经过保护类，再调用 Unity。保护类包括 `WasmScripting.WasmEngineGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmTextureGuards` 和 `WasmScripting.WasmInputGate`。CCK 的 `WasmScripting` 命名空间（Assembly-CSharp.dll）也包含对应的副本。

| 保护类 | 具体限制 |
| --- | --- |
| `WasmTextureGuards` | 纹理构造函数和 `RenderTexture.GetTemporary` 会拒绝任一维度超过 16384 或大小超过 1 GiB 的纹理。尝试创建未初始化的纹理（`createUninitialized: true`）会抛出异常。脚本没释放的临时资源会在世界卸载时释放。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` 只接受由 `Shader.PropertyToID` 为以 `_CCK`、`_AudioTexture` 或 `_Udon` 开头的名称生成的 ID。写入的全局着色器属性会在世界卸载时重置。 |
| `WasmGlobalStateGuards` | 重力大小必须是有限值，上限为 1000。阴影距离限制在 0 至 10000，级联分割值限制在 0 至 1。层索引和区域索引必须在 0 至 31 之间。系统会跟踪脚本添加的导航网格数据、连接和导航代理设置。`RemoveSettings` 只能删除当前世界创建的设置。 |
| `WasmEngineGuards` | 写入 `Light.cullingMask` 时会去掉第 13 至 15 层（掩码为 `57344`）。`AudioClip.Create` 要求 1 至 8 个声道，采样率为 1000 至 192000 Hz，总采样数最多为 48,000,000。`AudioSource.PlayClipAtPoint` 和 `GameObject.AddComponent<AudioSource>` 会将输出路由到世界的音频混音器组。`Destroy` 还会把对象从该内容的清理列表中移除。 |
| `WasmInputGate` | CVR 屏蔽输入时，例如菜单获得焦点时，读取 `Input` 会返回 `0`、`false` 或空字符串。 |

世界卸载时，`WasmGlobalStateGuards.RestoreAll` 会恢复全局状态，包括将 `Time.timeScale = 1`、将重力恢复为 `(0, -9.81, 0)`，并重置所有 2D 层碰撞遮罩、阴影距离和级联设置，同时完成上面提到的着色器、纹理和导航网格清理。

## 兼容导入项

早期游戏构建版本会调用 `Legacy2022Links.Register` 来注册兼容绑定，调用位置在 `RegisterWorld` 和 `RegisterProp` 的末尾，并允许覆盖链接器中的同名定义。这个绑定类定义了旧版 Unity 2022 绑定中的约 130 个导入名称，让按旧接口构建的模块仍能链接。其中包括 `PhysicMaterial_*` 系列名称（Unity 6 将该类型称为 `PhysicsMaterial`）、`OffMeshLink_*`、`NavMeshLinkInstance_*`、旧版 `Physics2D` 和 `Rigidbody2D` 成员，以及几个 `TMP_Text` 成员。这个绑定类一直只存在于游戏中，CCK 没有提供它。

本站跟踪的 public-scripting 构建版本已取消注册该绑定类，public-nightly 仍会注册。CCK WASM 模块仍会导入这些名称，因此游戏会补上空存根。用到这些接口的脚本仍可编译和加载，但调用不会产生效果，只会返回默认值。具体清单和替代接口见[未开放的 API](not-exposed.md#unity-2022-names-the-game-no-longer-binds)。

## 相关页面

[绑定列表](bindings-surface.mdx)列出了所有已绑定类型，并标出了仅限世界的类型。[未开放的 API](not-exposed.md)介绍没有绑定的接口。[权限](../permissions.md)说明完整的作用域和所有者规则，[CVR 宿主函数](cvr-bindings.md)介绍 `CVR` 导入模块。
