---
title: UnityEngine 绑定范围
description: "Unity API 在 ChilloutVR WASM 脚本中的行为：仅限世界的成员、纹理、着色器、物理与音频的安全限制及 Unity 2022 名称。"
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

脚本使用常规的 Unity API，包括 `UnityEngine`、`UnityEngine.UI`、`TMPro`、`UnityEngine.AI`、`Unity.AI.Navigation`、`UnityEngine.Animations`、`UnityEngine.Rendering`、`UnityEngine.Playables` 和 `UnityEngine.EventSystems`，其中大部分接口的行为与 Unity 一致。本页介绍其中的差异，包括可以修改哪些对象、哪些接口仅限世界脚本、游戏对部分调用施加的限制，以及编写脚本时必须使用的旧版 Unity 名称。[绑定列表](bindings-surface.mdx)列出了所有已绑定成员，每个类型在[类型参考](/wasm/api/types/)中都有独立的页面。

## 读取和修改对象 [#reading-and-changing-objects]

读取成员（属性读取方法及只返回数据的方法）可用于脚本自身的内容和场景中的其他内容。修改成员（属性写入方法以及 `SetActive`、`AddForce` 或 `Play` 等方法）要求对象属于脚本所在的内容，传入的对象也会受到同样的检查。因此执行 `renderer.sharedMaterial = material` 时，渲染器和材质都必须属于自身内容。`Physics.Raycast`、`Time.time` 或 `Camera.main` 等静态成员没有目标对象，在所有世界和道具脚本中均有效。[API 参考](index.md#your-own-content)解释了自身内容的判定规则。

脚本通过字段引用的资源（材质、网格、纹理、音频片段）均视为自身内容。从其他对象读取的资源则归该对象所属的内容。例如从另一个道具的渲染器读取的材质属于其他内容，可以读取其属性，但无法修改材质或将其赋给自身内容的渲染器。

调用被拒绝时会抛出异常，消息类似 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`。当前游戏版本中，avatar 脚本调用任何执行访问检查的成员都会抛出异常，读取成员也不例外。只有 `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.ToString` 和 `Object.GetHashCode` 能在其中运行。

### 射线检测和重叠检测返回的对象 [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`、`OverlapSphere` 等查询可以返回玩家、avatar、其他道具以及游戏自身的碰撞体。无论碰撞体属于谁，都可以读取其 `transform`、`gameObject`、`parent` 或 `position`。如果尝试修改属于其他内容的碰撞体，或者对象在查询之后已销毁，则调用会抛出异常。修改命中的对象之前，先检查 `WasmUtils.GetScopeContext(hit.collider)`。[道具脚本指南](../prop-scripting.md)中有完整的射线检测示例。

## 仅限世界的类型 [#world-only-types]

这些类型的成员仅在世界脚本中有效。在道具和 avatar 中，它们可以通过编译，但调用无效果。

| 类型 | 用途 |
| --- | --- |
| `Input` | 读取键盘、鼠标和按键输入（见[输入](#input)） |
| `ComputeBuffer`、`ComputeShader`、`GraphicsBuffer` | GPU 缓冲区及计算任务调度，包括 `GraphicsBuffer.SetData` 和 `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` 和 `BuildGenericAvatar` |
| `Graphics` | 直接绘制和 `Blit`。其中有一个共用重载，即接受 12 个参数的 `DrawMeshInstanced`，最后三个参数为 `Camera`、`LightProbeUsage`、`LightProbeProxyVolume`。在道具中调用时，网格、材质、属性块、摄像机和探针代理体必须属于自身内容或为 `null` |
| `RenderParams` | 所有构造函数和属性，只有 `lightProbeProxyVolume` 例外，道具也可使用该属性 |

## 仅限世界的成员 [#world-only-members]

共用类型中的以下成员仅在世界脚本中有效。它们用于创建对象、修改整个实例共用的状态或直接渲染。在道具和 avatar 中可以通过编译，但调用无效果。

| 类别 | 成员 |
| --- | --- |
| 对象创建 | `Object.Instantiate`（所有重载）和 `GameObject.AddComponent` |
| 对象创建 | 以下类型的构造函数：`GameObject`、`Material`、`Mesh`、`Texture2D`（除 `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` 外的所有重载）、`Texture2DArray`、`Texture3D`、`Cubemap`、`CubemapArray`、`RenderTexture`、`CustomRenderTexture`、`AnimationClip`、`AnimatorOverrideController`、`AvatarMask`、`Font`、`TextAsset`、`ComputeBuffer`、`GraphicsBuffer`、`RenderParams` |
| 对象创建 | `Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` 和 `ReleaseTemporary`、`Texture2D.PackTextures`、`Collider2D.CreateMesh` |
| 共用状态 | `RenderSettings` 的所有属性写入方法（雾效、环境光、天空盒、太阳和反射） |
| 共用状态 | `Shader.SetGlobal*` |
| 共用状态 | `Physics.gravity`、`Physics2D.gravity`、`Physics2D.SetLayerCollisionMask` |
| 共用状态 | `Time.timeScale`、`Random.InitState` |
| 共用状态 | `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split` |
| 共用状态 | `NavMesh.AddNavMeshData`、`AddLink`、`RemoveNavMeshData`、`RemoveLink`、`RemoveAllNavMeshData`、`CreateSettings`、`RemoveSettings`、`SetAreaCost`、`CalculateTriangulation` 和 `avoidancePredictionTime` 的写入方法 |
| 共用状态 | `NavMeshSurface.BuildNavMesh`、`UpdateNavMesh`、`AddData`、`RemoveData` |
| 共用状态 | `Canvas.ForceUpdateCanvases`、`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 直接渲染 | `Camera.Render`、`RenderWithShader`、`RenderToCubemap`、`RenderDontRestore`、`SetTargetBuffers`、`SetupCurrent`、`CopyFrom`，以及 `AddCommandBuffer`、`AddCommandBufferAsync`、`RemoveCommandBuffer`、`RemoveCommandBuffers`、`GetCommandBuffers` |
| 直接渲染 | `ReflectionProbe.RenderProbe`、`BlendCubemap`、`UpdateCachedState` |
| 直接渲染 | `Texture2D.ReadPixels` |
| 音频设置 | `AudioSource.priority` 和 `AudioSource.spatialize` 的写入方法 |

上述属性仍可在道具中读取，例如 `RenderSettings.fogColor`、`Time.timeScale` 或 `AudioSource.priority`，只有写入操作仅限世界。采用旧版 Unity 2022 名称的两个成员虽然属于仅限世界的类别，但在道具中也有效：`new PhysicMaterial(...)` 和接受 8 个参数的 `Texture2D` 构造函数。`new MaterialPropertyBlock()`、`new Gradient()` 或 `new Keyframe(...)` 等值构造函数也可在道具中使用。

`AudioSource.SetSpatializerFloat` 在任何内容类型中均无效果，并返回 `false`（见[未开放的 API](not-exposed.md#in-the-module-but-not-callable)）。

## 限制和安全规则 [#limits-and-safety-rules]

游戏会检查部分调用的参数，或将参数限制在指定范围内。值超出限制时，调用会抛出异常并显示下表中的消息（游戏将其记为 `InvalidOperationException`），或直接将值限制在允许范围内而不提示。

| 类别 | 规则 | 超出限制时的行为 |
| --- | --- | --- |
| 纹理大小 | 宽度、高度和深度均为 1 到 16384，每张纹理或渲染纹理最多占用 1 GiB（包括 mipmap 链） | 抛出异常 `Texture dimensions are out of range: ...`、`Texture size is too large to be constructed at runtime: ...`，渲染纹理则为 `RenderTexture size is too large: ...` |
| 未初始化的纹理 | 拒绝 `createUninitialized: true` | 抛出异常 `Uninitialized texture creation is not allowed ...` |
| 全局着色器属性 | `Shader.SetGlobal*` 只接受通过 `Shader.PropertyToID` 获取的 ID，且名称必须以 `_CCK`、`_AudioTexture` 或 `_Udon` 开头。只提供接受 ID 的重载 | 抛出异常 `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| 重力 | `Physics.gravity` 和 `Physics2D.gravity` 必须为有限值，向量的模长不得超过 1000 | 抛出异常 `Physics.gravity magnitude is capped at 1000.` 或 `Physics.gravity must be a finite number.`（`Physics2D.gravity magnitude is capped at 1000.` 和 `Physics2D.gravity must be a finite number.` 对应 `Physics2D.gravity`） |
| 阴影 | `QualitySettings.shadowDistance` 限制在 0 到 10000 之间，阴影级联分割点限制在 0 到 1 之间 | 限制在允许范围内 |
| 层和区域 | `Physics2D.SetLayerCollisionMask` 的层索引和 `NavMesh.SetAreaCost` 的区域索引均为 0 到 31 | 抛出异常 `Layer index must be 0..31.` 或 `Area index must be 0..31.` |
| 导航网格 | `NavMesh.avoidancePredictionTime` 限制在 0 到 60 之间。`NavMesh.RemoveSettings` 只能移除当前世界创建的代理设置 | 限制在允许范围内，或抛出异常 `Only agent settings created by this world's scripts can be removed.` |
| 光源 | `Light.cullingMask` 会排除游戏保留的第 13、14 和 15 层 | 清除相应的位 |
| 音频片段 | `AudioClip.Create` 要求通道数为 1 到 8，采样率为 1000 到 192000 Hz，所有通道合计最多 48,000,000 个采样 | 抛出异常 `AudioClip.Create: invalid length/channels/frequency.` 或 `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` 以完全 3D 的方式播放音频片段，音量限制在 0 到 1，通过世界音效输出播放。游戏会根据发起播放的脚本类型，按游戏自身的世界音频或道具音频配置其优先级和空间化。世界脚本为 `AudioSource` 调用 `AddComponent` 添加组件后，该组件 也通过世界音效输出播放。

以下世界脚本控制一个全局着色器属性，世界中的任何材质都可以通过 `_CCKPulse` 读取该属性：

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## 卸载世界时重置的状态 [#what-resets-when-the-world-unloads]

玩家离开世界时，游戏会恢复共用状态，以免影响下一个世界。`Time.timeScale` 恢复为 1，3D 和 2D 重力恢复为 `(0, -9.81, 0)`，所有 2D 层碰撞遮罩恢复为包含全部层，阴影距离恢复为 50，采用四级阴影级联和默认分割点。脚本写入的全局着色器属性会被清除，未释放的临时渲染纹理会被释放，脚本添加的导航网格数据、连接和代理设置也会被移除。本地玩家的移动设置同样会重置，见 [LocalPlayer.CharacterController](character-controller.md)。在当前世界内，这些状态不会自动重置，因此脚本控制的环节结束时需要自行恢复设置。

## 输入 [#input]

`UnityEngine.Input`（`GetKey`、`GetKeyDown`、`GetAxis`、`GetButton`、`GetMouseButton`、`anyKey`、`inputString` 等）仅在世界脚本中有效。当前游戏版本不会屏蔽这些读取操作，因此即使玩家在使用菜单时按键，脚本也能读到输入。如果这会造成问题，可以在脚本自身的 UI 未使用时主动忽略按键。`Input` 无法有效读取 VR 手柄输入，在道具和 avatar 中也不可用，因此通常更适合使用 [CVR 输入](cvr-input.md)。

## Unity 2022 名称 [#unity-2022-names]

CCK 的 WASM 模块基于 Unity 2022 制作，而游戏运行在 Unity 6，部分成员已更名。脚本必须使用 Unity 2022 的名称，游戏会将调用转给相应的 Unity 6 成员。这些成员在世界和道具内遵循常规的自身内容访问规则，在 avatar 中则与所有执行访问检查的成员一样会抛出异常。

| 脚本中使用的名称 | 游戏中对应的成员 |
| --- | --- |
| `Rigidbody.velocity`、`ArticulationBody.velocity`、`Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`、`angularDrag`，以及 `Rigidbody2D`、`AreaEffector2D` 和 `PointEffector2D` 中的同名属性 | `linearDamping`、`angularDamping` |
| `PhysicMaterial` 及其构造函数和所有属性 | `PhysicsMaterial` |
| `Physics2D.velocityThreshold`（只读） | `Physics2D.bounceThreshold` |

以下接口也可按 Unity 2022 的形式使用：`Object.GetInstanceID`、`RaycastHit.colliderInstanceID`、`ColliderHit.instanceID`、`Rigidbody.SetDensity`、`Rigidbody2D.isKinematic`、`Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`、`Light.shape` 和 `cookieSize`、`ParticleSystem.SetTrails`、`Sprite.GetPhysicsShapeCount` 和 `GetPhysicsShapePointCount`、`Physics.BakeMesh`、`Physics` 和 `Physics2D` 中的 `autoSyncTransforms` 读取方法、`Physics2D` 中的 `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc`、`LinecastNonAlloc`、`RaycastNonAlloc` 和 `GetRayIntersectionNonAlloc` 检测方法、`OffMeshLink`、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner` 和 `valid`、`NavMeshLink.costModifier`（在脚本中为 `int` 类型）、`GlobalKeyword` 的构造函数、`Create`、`name` 和 `ToString`，以及 `CommandBuffer` 中接受该类型的关键字相关方法、`TMP_Text`、`TMP_Asset`、`TMP_FontAsset`、`TMP_SpriteAsset` 和 `TMP_CharacterInfo` 的成员（如 `TMP_Text.enableWordWrapping` 和 `enableKerning`），还有 `TMP_Text.SetText(string, bool)`、`TMP_Dropdown.OptionData(string, Sprite)`、`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` 和 `BaseMeshEffect.ModifyMesh(Mesh)` 重载。

| 情况 | 结果 |
| --- | --- |
| 使用 Unity 6 名称，如 `linearVelocity`、`linearDamping`、`textWrappingMode` 或 `PhysicsMaterial` | 模块中没有对应成员，构建失败 |
| 对其他内容调用 `Object.GetInstanceID`、`TMP_Asset` 的 `hashCode`、`instanceID` 和 `materialHashCode` 读取方法、`TMP_FontAsset.version` 或 `TMP_SpriteAsset.version` | 抛出异常，这些读取操作要求对象属于自身内容。可改用 `==` 比较对象，或使用 `GetHashCode()` |
| `TMP_TextInfo.Clear` 或 `ClearLineInfo` | 能运行，但不会清除任何内容 |

## 相关页面 [#related]

[绑定列表](bindings-surface.mdx)列出所有已绑定的类型和成员，[未开放的 API](not-exposed.md)介绍缺少的接口，[CVR API](cvr-bindings.md)介绍 ChilloutVR 类型。
