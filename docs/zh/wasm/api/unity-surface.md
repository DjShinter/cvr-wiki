---
title: UnityEngine 绑定范围
description: Unity 和 TMPro 绑定的生成方式与命名规则、仅限世界的接口，以及访问检查和保护机制施加的限制。
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

脚本访问 Unity 类型时，调用会经过自动生成的绑定类。每个已绑定的类型都有一个 `<Type>Links` 类，通过 `BindWorld` 和 `BindProp` 将绑定分别注册到两个链接器。世界脚本可调用约 7,100 个 Unity 函数，而 avatar 和道具脚本可调用约 6,770 个，差异来自仅限世界的对象创建、全局状态、GPU 计算和直接渲染接口。每次调用都会检查作用域，风险较高的调用还会经过保护类，由它们将参数限制在允许的范围内，或拒绝不符合要求的值。

完整的类型清单见[绑定列表](bindings-surface.mdx)。本页介绍这些绑定如何注册、调用及限制访问。

## 绑定类的位置 [#where-the-binders-live]

| 位置 | 命名空间（均位于 `Assembly-CSharp.dll`） | 内容 |
| --- | --- | --- |
| CCK 和游戏 | `WasmScripting.Bindings.<Namespace>`（例如 `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`） | 按类型生成，每种类型一个绑定类 |
| CCK 和游戏 | `WasmScripting.Bindings.Manual` | 手写绑定类 `DebugLinks`、`ObjectLinks`、`GameObjectLinks` 和 `GraphicsBufferLinks` |
| CCK 和游戏 | `WasmScripting` | 保护类 |
| 仅游戏 | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 兼容性导入项，注册到两个链接器 |

所有绑定类均由 `WasmScripting.Bindings.RegisterBindings` 调用。该类文件开头标明代码为自动生成，CCK 随附的副本供编辑器测试模式运行脚本，游戏随附的副本则在客户端运行。

## 导入模块与命名规则 [#import-modules-and-names]

Unity 绑定位于 WASM 导入模块中，各模块以对应的 .NET 命名空间命名。

| 导入模块 | 函数数量（世界链接器） |
| --- | --- |
| `UnityEngine` | 约 5,200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

表中的数量按游戏构建版本里自动生成的函数统计，其中包括[兼容性导入项](#compatibility-imports)。手写绑定类另外提供少量函数，如 `Debug_fn_Log_1` 和 `Object_fn_Instantiate_1`。

各函数采用 `<Type>_<kind>_<Member>_<overload>` 格式命名。

| 成员类别 | 示例 | 含义 |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | 属性读取方法 |
| `set` | `Transform_set_position_1` | 属性写入方法 |
| `fn` | `Transform_fn_Find_1`、`RenderTexture_fn_GetTemporary_3` | 方法，以末尾数字区分重载 |
| `ctor` | `GameObject_ctor_1`、`Material_ctor_2` | 构造函数 |

嵌套类型的名称在类型部分用下划线连接，如 `ParticleSystem_MainModule_get_duration_1`。CCK 下载的模块运行时（版本 0.0.86）已将导入函数封装为常规的 Unity API，编写脚本时无需直接使用这些名称。

## 世界链接器和道具链接器 [#two-linkers]

`BindingManager` 每次会话都会为两个链接器各配置一次绑定。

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

`BindProp` 只调用 `RegisterBindings.RegisterProp` 和共用的手写绑定类。`WasmManager.WorldLinker` 用于链接世界模块，`WasmManager.PropLinker` 则同时用于链接 avatar 和道具模块（由 `WasmScriptingBridge` 选择）。avatar 没有专用的绑定范围，脚本可见的接口与道具脚本完全相同。

即使链接器缺少某个函数，模块也能加载，因为 `WasmVM` 会在实例化前用将返回值清零的存根补齐所有未解析的导入项。因此，道具脚本调用仅限世界的函数时不会抛出异常，而是收到 `0`、`false`、所有字段均为零值的结构体或空字符串。若函数返回对象，模块收到的实际是句柄 `0`。因为只有 `-1` 表示空句柄，模块仍会将其包装为非空对象，却得不到原本请求的对象。如果共用代码可能在道具中运行，应先检查内容类型，再使用仅限世界的接口。

## 仅限世界的类型 [#world-only-types]

以下七个类型的绑定类都将 `BindProp` 留空，分别是 `Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` 和 `AvatarBuilder`。手写的 `GraphicsBuffer.SetData` 和 `GetData` 同样只供世界脚本使用。兼容绑定类将相同的函数注册到两个链接器，因此道具脚本也可调用 `Graphics.DrawMeshInstanced` 接受 12 个参数的重载（最后三个参数为 `Camera`、`LightProbeUsage` 和 `LightProbeProxyVolume`），以及 `RenderParams.lightProbeProxyVolume`。道具脚本调用该 `DrawMeshInstanced` 重载时，传入的网格、材质、属性块、摄像机和光照探针代理体都必须属于道具自身的内容，或为空。道具脚本对 `Graphics` 的其他调用以及对 `RenderParams` 构造函数的调用均解析为空存根。

## 仅限世界的成员 [#world-only-members]

即使是两个链接器共用的绑定类，也有一些成员仅注册到世界链接器，主要涉及对象创建、全局状态和直接渲染。

| 类别 | 成员 |
| --- | --- |
| 对象创建 | `Object.Instantiate` 的全部四个重载，以及 `GameObject.AddComponent` 的手写绑定（`BindWorldOnly`） |
| 对象创建 | 构造函数包括 `GameObject`、`Material`、`Mesh`、`Texture2D`（除 `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` 外的所有重载）、`Texture2DArray`、`Texture3D`、`Cubemap`、`CubemapArray`、`RenderTexture`、`CustomRenderTexture`、`AnimationClip`、`AnimatorOverrideController`、`AvatarMask`、`Font`、`TextAsset`、`ComputeBuffer`、`GraphicsBuffer`、`RenderParams`。兼容绑定类会将 `new PhysicMaterial(...)` 和接受 8 个参数的 `Texture2D` 构造函数注册到两个链接器，因此道具脚本也可调用这两个构造函数。 |
| 对象创建 | `Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` 和 `ReleaseTemporary`、`Texture2D.PackTextures`、`Collider2D.CreateMesh` 等工厂方法 |
| 全局状态 | `RenderSettings` 的所有属性写入方法，涉及雾效、环境光、天空盒、太阳及反射 |
| 全局状态 | `Shader.SetGlobal*` |
| 全局状态 | `Physics.gravity`、`Physics2D.gravity`、`Physics2D.SetLayerCollisionMask` |
| 全局状态 | `Time.timeScale`、`Random.InitState` |
| 全局状态 | `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split` |
| 全局状态 | `NavMesh.AddNavMeshData`、`AddLink`、`RemoveNavMeshData`、`RemoveLink`、`RemoveAllNavMeshData`、`CreateSettings`、`RemoveSettings`、`SetAreaCost`、`CalculateTriangulation`、`avoidancePredictionTime` |
| 全局状态 | `NavMeshSurface.BuildNavMesh`、`UpdateNavMesh`、`AddData`、`RemoveData` |
| 全局状态 | `Canvas.ForceUpdateCanvases`、`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 直接渲染 | `Camera.Render`、`RenderWithShader`、`RenderToCubemap`、`RenderDontRestore`、`SetTargetBuffers`、`SetupCurrent`、`CopyFrom`，以及 `AddCommandBuffer` 和 `RemoveCommandBuffer` 的相关方法 |
| 直接渲染 | `ReflectionProbe.RenderProbe`、`BlendCubemap`、`UpdateCachedState` |
| 直接渲染 | `Texture2D.ReadPixels` |

所有内容类型仍可读取这些属性，例如 `RenderSettings.fogColor` 或 `Time.timeScale`，但只有世界脚本能写入。

## 访问检查 [#access-checks]

自动生成的函数会先解析句柄并调用 `CheckAccess`，通过检查后才访问 Unity。以下示例演示了这一过程。

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

由于链接器已经决定脚本能调用哪些接口，访问检查无需再接收内容类型参数，只检查以下两项。

| 检查项 | 取值 |
| --- | --- |
| 调用涉及的各个句柄的作用域 | `Self`（脚本所在内容的内部对象）、`ExternalContent`（场景中的其他对象，包括 CVR 对象）或 `None`（始终不可访问的预制件资源） |
| 正在运行的脚本的所有者上下文 | 道具为 `Self` 或 `Other`，世界为 `Any` |

自动生成的绑定类会根据成员类别使用相应的作用域掩码。

| 成员类别 | 作用域掩码 | 效果 |
| --- | --- | --- |
| 属性读取方法和只读方法 | `Self` 或 `ExternalContent` | 可读取场景中的对象，包括玩家和游戏自身的对象，预制件资源除外。 |
| 属性写入方法和修改方法 | `Self` | 只能修改脚本所在内容中的对象，作为参数传入的对象也会接受检查。 |
| 静态成员 | `Self`，或同时包含 `Self` 和 `ExternalContent` | 目标作用域一律按 `Any` 传入，因此始终通过作用域检查，只需检查所有者。 |

所有自动生成的绑定类都传入所有者掩码 `Any`，但当前游戏版本的 `CVRScriptContext` 只识别 `CVRSpawnable`（道具）和 `CVRWorld`（世界）。因此，avatar 根对象的所有者上下文为 `None`，即使掩码为 `Any` 也无法通过检查。只要 Unity 接口会执行 `CheckAccess`，avatar 脚本的调用就会被拒绝。具体规则见[权限](../permissions.md)。

访问检查失败时，模块内会抛出 `WasmAccessDeniedException`，错误消息例如 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`。如果在主线程之外调用绑定，无论调用哪一个，都会抛出 `InvalidOperationException`。

### 射线检测与重叠检测的返回对象 [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`、`OverlapSphere` 等物理查询可能返回玩家、avatar、其他道具或游戏自身的碰撞体。`WasmScripting.WasmAccessManager.GetWrappedObjectScope` 会把场景中仍然有效的对象划为 `Self`（脚本所在内容的内部对象）或 `ExternalContent`（其他对象，包括带有 `ABI_INTERNAL_OBJECT` 标记的对象），因此当前游戏版本允许读取这类碰撞体的 `transform`、`gameObject`、`parent` 或 `position`。游戏的枚举虽还定义了 `GameInternal`，但这个值实际并未分配给任何对象。

如果句柄的作用域是 `None`（预制件资源）、句柄指向的对象已在获取句柄后销毁（句柄失效，抛出 `WasmInvalidHandleException`），或尝试调用外部对象的属性写入方法（要求 `Self` 作用域），调用就会抛出异常。遍历命中对象的层级前，可先用 `WasmUtils.GetScopeContext(obj)` 做一次开销很低的检查，以免遇到这三类异常。相关用法见道具脚本指南的[从道具发射射线](../prop-scripting.md#raycasting-from-a-prop)一节。

## 保护机制 [#guards]

部分绑定需要先通过保护类，再调用 Unity 接口。这些类包括 `WasmScripting.WasmEngineGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmTextureGuards` 和 `WasmScripting.WasmInputGate`，CCK 的 `WasmScripting` 命名空间（Assembly-CSharp.dll）中也有对应的副本。

| 保护类 | 具体限制 |
| --- | --- |
| `WasmTextureGuards` | 纹理构造函数和 `RenderTexture.GetTemporary` 会拒绝任一维度大于 16384 或总大小超过 1 GiB 的纹理。创建未初始化的纹理（`createUninitialized: true`）会抛出异常。世界卸载时会释放脚本尚未释放的临时纹理。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` 只接受 `Shader.PropertyToID` 为特定属性名称生成的 ID，名称必须以 `_CCK`、`_AudioTexture` 或 `_Udon` 开头。通过此接口写入的全局着色器属性会在世界卸载时重置。 |
| `WasmGlobalStateGuards` | 重力的模长必须是有限值且不超过 1000。阴影距离会限制在 0 至 10000 之间，级联分割点限制在 0 至 1 之间。层和区域的索引必须在 0 至 31 之间。系统会跟踪脚本添加的导航网格数据、导航网格连接和导航代理设置，因此 `RemoveSettings` 只能移除当前世界创建的设置。 |
| `WasmEngineGuards` | 写入 `Light.cullingMask` 时，保护类会清除第 13 至 15 层对应的位（掩码 `57344`）。`AudioClip.Create` 要求声道数为 1 至 8，采样率为 1000 至 192000 Hz，总采样数不超过 48,000,000。`AudioSource.PlayClipAtPoint` 和 `GameObject.AddComponent<AudioSource>` 的音频输出会送到世界的音频混音器组。调用 `Destroy` 还会将对象从该内容的清理列表中移除。 |
| `WasmInputGate` | 当 CVR 屏蔽输入时，例如菜单获得焦点时，读取 `Input` 得到的是 `0`、`false` 或空字符串。 |

世界卸载时，`WasmGlobalStateGuards.RestoreAll` 会恢复全局状态，其中 `Time.timeScale = 1`，重力恢复为 `(0, -9.81, 0)`，所有 2D 层碰撞遮罩、阴影距离及阴影级联设置也会重置。此外，还会执行前文所述的着色器、纹理和导航网格清理。

## 兼容性导入项 [#compatibility-imports]

CCK WASM 模块基于 Unity 2022 生成，游戏则运行在 Unity 6 上，其中部分成员已改名或变更签名。`RegisterBindings.RegisterWorld` 和 `RegisterBindings.RegisterProp` 都在末尾调用 `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register`，并允许覆盖链接器内的同名定义，因此世界链接器和道具链接器都会注册相同的 134 个函数。该绑定类只随游戏提供，public-scripting 和 public-nightly 两个版本均会注册。

这些函数大多补充 Unity 6 绑定类未定义的导入项，并将调用转给改名后的成员。

| CCK 模块中的名称 | 游戏实际调用的成员 |
| --- | --- |
| `Rigidbody.velocity`、`ArticulationBody.velocity`、`Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`、`angularDrag`（`Rigidbody2D`、`AreaEffector2D`、`PointEffector2D` 也有这两个属性） | `linearDamping`、`angularDamping` |
| `PhysicMaterial`（构造函数和所有属性） | `PhysicsMaterial` |
| `Physics2D.velocityThreshold`（只读） | `Physics2D.bounceThreshold` |

其余函数调用同名成员，包括 `Object.GetInstanceID`、`RaycastHit.colliderInstanceID`、`ColliderHit.instanceID`、`Rigidbody.SetDensity`、`Rigidbody2D.isKinematic`、`Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`、`Light.shape` 和 `cookieSize`、`ParticleSystem.SetTrails`、`Sprite.GetPhysicsShapeCount` 和 `GetPhysicsShapePointCount`、`Physics.BakeMesh`，以及 `Physics` 和 `Physics2D` 的 `autoSyncTransforms` 读取方法。其他同名成员还包括 `Physics2D` 的 `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc` 和 `LinecastNonAlloc` 检测方法，以及 `RaycastNonAlloc` 的 4 个重载和 `GetRayIntersectionNonAlloc` 的 2 个重载。`OffMeshLink`、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner` 和 `valid`，以及 `TMP_Text`、`TMP_Asset`、`TMP_FontAsset`、`TMP_SpriteAsset` 和 `TMP_CharacterInfo` 的成员也在此列。这类函数还包括 `TMP_Text.SetText(string, bool)`、`TMP_Dropdown.OptionData(string, Sprite)`、接受 8 个参数的 `Texture2D` 构造函数和 `BaseMeshEffect.ModifyMesh(Mesh)` 等重载。`TMP_TextInfo.Clear` 和 `ClearLineInfo` 已绑定，但调用时只执行访问检查，不会清除任何数据。

有 9 个函数会覆盖自动生成的绑定，因为模块调用时使用了不同的签名。其中包括 `NavMeshLink.costModifier`（模块中为整数，Unity 6 中为浮点数）、`CommandBuffer` 的 `EnableKeyword`、`DisableKeyword` 和 `SetKeyword` 中接受 `GlobalKeyword` 的重载，以及 `GlobalKeyword` 的构造函数、`Create`、`name` 和 `ToString`。模块以句柄表示 `GlobalKeyword`，因此兼容版本也按句柄接收它。

所有兼容函数都使用所有者掩码 `Any` 和常规作用域掩码。大多数读取方法接受处于 `Self` 或 `ExternalContent` 作用域的目标，属性写入和修改状态的方法则要求 `Self`。少数读取操作也要求 `Self`，包括 `Object.GetInstanceID`、`TMP_Asset` 的 `hashCode`、`instanceID` 和 `materialHashCode` 读取方法，以及 `TMP_FontAsset.version` 和 `TMP_SpriteAsset.version`。因此，对其他玩家或其他道具的对象调用 `GetInstanceID` 会抛出异常。在 avatar 脚本中，这些函数与其他执行访问检查的函数一样，调用时均会抛出异常。

## 相关页面 [#related]

[绑定列表](bindings-surface.mdx)收录了全部已绑定的类型，并标明哪些类型仅限世界使用。[未开放的 API](not-exposed.md)介绍未绑定的接口，完整的作用域和所有者规则见[权限](../permissions.md)。[CVR 宿主函数](cvr-bindings.md)介绍 `CVR` 导入模块。
