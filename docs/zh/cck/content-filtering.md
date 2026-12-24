---
title: "内容过滤"
description: "加载 avatar、道具或世界时的处理方式，包括玩家过滤设置、屏蔽内容与替代 avatar、着色器过滤、非 SPI 内容处理、旧版内容修复和材质实例化。"
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

所有 avatar、道具和世界加入场景前都会经过内容过滤器。游戏会移除不允许的组件及观看者已关闭的组件，必要时替换着色器，并为加载的副本复制材质。了解这些规则，有助于排查为何编辑器中可用的内容进入游戏后会消失，以及如何保留预期效果。

## 加载流程 [#the-load-pipeline]

1. 检查佩戴者 avatar 的屏蔽原因，包括个人屏蔽设置、内容标签和可见性，同时检查玩家设置的最大下载大小。如果实例中无人会显示该 avatar，游戏不会下载，佩戴者将使用替代 avatar。
2. 挂载资源包。从 API 读取内容兼容性版本，并从资源包头部确认是否用 Unity 2019 构建。两项信息共同决定适用的旧版内容修复，详见下文。
3. 执行一次**源资源过滤**。游戏在每个资源包的预制体上移除没有对应内容类型规则的组件，白名单见[允许使用的组件](/cck/allowed-components)。同时禁用不允许的 UnityEvent 调用，将所有 GameObject 标签重置为 `Untagged`，修正层并准备可读的碰撞体网格。
4. 以非活动状态实例化各副本，并执行**实例过滤**。此阶段应用观看者的过滤设置、检查每个副本的数量限制、将 avatar 移到玩家层并复制材质。任务分帧执行，所有加载任务共享每帧 3 毫秒的预算。
5. 在实例过滤抛出异常时替换 avatar。替代 avatar 显示 `Error`。如果只有单个组件在过滤时抛出异常，则销毁该组件并继续处理其余内容。

世界会对场景同时执行两轮过滤，对之后生成的预制体也会重新执行两轮过滤。下列观看者过滤设置均不从世界中移除内容。

## 过滤设置 [#filter-settings]

每位玩家可分别设置 avatar 和道具的过滤规则。每个过滤项有三个整数值。

| 值 | 含义 |
|-------|---------|
| `0` | 对所有人均执行移除。 |
| `1` | 除好友的内容外均移除。avatar 按佩戴者判定，道具按生成者判定。本地玩家自己的 avatar 和道具按好友内容处理。 |
| `2` | 始终保留。 |

下表列出每项设置移除的内容、组件规则中对应的 `Removable` 标志以及默认值。除表中另有说明外，avatar 的设置键为 `ContentFilter<Name>`，道具为 `ContentFilterProps<Name>`。

| 过滤项（`Name`） | `Removable` 标志 | 处理内容 | Avatar 默认值 | 道具默认值 |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio`（1），同时包括 `AudioFilters` | `AudioSource`、[CVR Particle Sound](/cck/components/cvr-particle-sound) 和所有音频滤镜 | 2 | 2 |
| `AudioFilters` | `AudioFilters`（2） | Unity 音频滤镜（合唱、失真、回声、高通、低通、混响）和 `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio`（4） | Spatial Blend 小于 `1` 的所有 `AudioSource` | 2 | 2 |
| `ParticleSystems` | `Particles`（8） | `ParticleSystem` 及其渲染器和力场 | 2 | 2 |
| `Cameras` | `Cameras`（16） | `Camera`、`Projector`、[CVR Blitter](/cck/components/cvr-blitter)、[CVR Blitter Controller](/cck/components/cvr-blitter-controller)、[CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)、[CVR Material Data Provider](/cck/components/cvr-material-data-provider)、[CVR Render Controller](/cck/components/cvr-render-controller)、[CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights`（32） | 移除 `Light`，同时关闭粒子系统的 Lights 模块 | 2 | 2 |
| `Collider` | `Colliders`（64） | 盒形、胶囊、球形和网格碰撞体，avatar 还包括车轮碰撞体 | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`、`InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders`（128） | avatar 上除本地 avatar 的触发器外的所有碰撞体。道具上移除实体碰撞体，保留触发器和车轮碰撞体，但它们不再与本地玩家碰撞 | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision`（256） | 本地玩家自己 avatar 上的实体碰撞体 | 仅本地 avatar | |
| `InteractionPhysicsCollisionEnabled`、`InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision`（512） | 粒子与本地玩家层的碰撞 | 2 | 2 |
| `DynamicBone` | `DynamicBones`（1024） | Dynamic Bone 及 Magica Cloth 骨骼布料和骨骼弹簧 | 2 | 2 |
| `DynamicMesh` | `DynamicMesh`（2048） | Magica Cloth 网格布料 | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders`（4096） | Dynamic Bone 和 Magica Cloth 碰撞体 | 2 | 2 |
| `InteractionMovementParentEnabled`（共用） | `MovementParent`（8192） | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer`（16384） | [CVR Video Player](/cck/components/cvr-video-player) | 仅道具 | 1 |
| `WindZones` | `WindZone`（32768） | Unity 和 Magica Cloth 风区 | 仅道具 | 2 |
| `FluidVolumes` | `FluidVolume`（65536） | [Fluid Volume](/cck/components/fluid-volume) | 仅道具 | 2 |
| `GravityZones` | `GravityZone`（131072） | [Gravity Zone](/cck/components/gravity-zone) | 仅道具 | 1 |
| `CustomShaders` | `CustomShaders`（262144） | 替换着色器，保留组件，详见下文 | 2 | 2 |
| `Scripts` | `Scripts`（524288） | Lua 脚本不会启动 | 1 | 1 |

玩家在个人屏蔽设置中对 avatar 选择 **Show** 时，即使过滤器原本会移除摄像机、灯光、动态骨骼、动态网格、动态碰撞体和脚本，游戏也会保留这些类别。音频、粒子、碰撞体和着色器过滤仍然生效。

脚本过滤仅适用于脚本分支。默认的 `public` 分支未将 Lua 和 WASM 组件列入白名单，会从所有 avatar、道具和世界中移除它们。

avatar 上保留下来的碰撞体如果没有刚体，会获得一个不受重力影响的运动学 `Rigidbody`。本地玩家自己的 avatar 上，髋部骨骼下的实体碰撞体始终会移除，避免推动本地玩家。avatar 和道具上的粒子碰撞不会命中第 2 层（`Ignore Raycast`），碰撞体作用力上限为 `1000000`。

## 过滤时执行的数量限制 [#limits-applied-while-filtering]

部分组件按加载的副本计数，超出上限的组件会被移除。avatar 和道具各允许 100 个音源和 100 个音频滤镜，每个道具仅允许一个视频播放器。其他数值及玩家可启用的实验性 Advanced Safety 限制见[内容限制](/cck/content-limits)。

## 内容屏蔽与替代 Avatar [#blocked-content-and-the-fallback-avatar]

avatar 无法加载或不允许加载时，佩戴者会使用游戏的替代 avatar，屏蔽原因会以文字显示在替代 avatar 上。原因由标志枚举 `ABI_RC.Systems.ContentLoading.BlockReasons` 定义。

| 原因 | 值 | 替代 Avatar 上显示的文字 | 触发条件 |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | 玩家位于登录房间。 |
| `AvatarRemoved` | 2 | Avatar Removed | Avatar 已不可用。 |
| `LoadFailed` | 4 | Failed to load Avatar | 从资源包生成失败。 |
| `BundleLoadFailed` | 8 | Bundle Load Failure | 无法加载资源包。 |
| `AsyncError` | 16 | Async Error | 过滤后的一项初始化任务失败。 |
| `FilterError` | 32 | Error | 内容过滤器抛出异常。 |
| `Incompatible` | 64 | Content Incompatible | API 将 avatar 标记为不兼容，例如平台错误、版本不受支持或没有有效密钥。 |
| `MaxSize` | 128 | Blocked by Max Size | 文件超出玩家的 `ContentFilterMaxDLSize`，单位为 MB，`0` 表示不限。 |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | 观看者屏蔽了佩戴者或该 avatar。 |
| `Hidden` | 1024 | Avatar Blocked by Visibility | 观看者强制隐藏该 avatar。 |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | 内容标有 `Explicit` 或 `Gore`，观看者未启用成人内容。 |
| `Visibility` | 4096 | Avatar Blocked by Visibility | 观看者的 `ContentFilterVisibility` 隐藏非好友或所有玩家的 avatar。 |
| `Explicit` 至 `Jumpscare` | 8192 至 1048576 | Avatar Blocked by（标签名称） | Avatar 带有观看者过滤的标签，详见下文。 |

替代 avatar 使用与常规 avatar 相同的玩家层，也会经过同样的实例过滤。道具没有替代模型，遭屏蔽时不会生成，原因会显示在 HUD 中，例如「Prop Blocked by Self Moderation」「Blocked by Max Size」或相关标签名称。道具大小上限使用 `ContentFilterPropsMaxDLSize`。本地玩家自己的道具跳过可见性过滤，系统生成的道具不会被屏蔽。

## 成人内容和内容标签 [#mature-content-and-content-tags]

内容上传时设置的元数据标签包括 `Gore`、`Horror`、`Jumpscare`、`Explicit`（裸体）、`Suggestive`、`Violence`、`FlashingEffects`、`LoudAudio`、`ScreenEffects` 和 `LongRangeAudio`。游戏按以下顺序检查。

1. 检查是否强制隐藏。已强制隐藏的 avatar 或道具会以 `Hidden` 为由屏蔽。
2. 检查 `Explicit` 或 `Gore` 成人内容标签。玩家的账号必须已解锁成人内容并开启相应选项，否则会以 `MatureContent` 为由屏蔽，个人屏蔽设置中的强制显示无法解除此限制。
3. 显示已通过前两项检查且被强制显示的内容。
4. 检查 `Explicit`、`Suggestive`、`FlashingEffects`、`ScreenEffects`、`Violence`、`Gore`、`Horror` 和 `Jumpscare`。只要其中任何标签对应的过滤器会移除该佩戴者或生成者的内容，便屏蔽该内容。`Explicit` 和 `Gore` 默认为 `0`，其余默认为 `2`。
5. 应用可见性过滤。

`LoudAudio` 和 `LongRangeAudio` 标签不会屏蔽整个 avatar 或道具。无论内容是否带有这些标签，上表中的音频过滤项均直接作用于组件。

avatar 的 [Advanced Tagging](/cck/components/cvr-avatar) 允许为单个 GameObject 设置标签。实例过滤时，带有观看者所过滤标签的条目会被销毁，并启用对应的 `fallbackGameObject`。观看者关闭成人内容时，标有 `Explicit` 或 `Gore` 的条目也会移除。如果账号未解锁成人内容，游戏会提前在源资源过滤时移除它们。

## 自定义着色器过滤 [#custom-shader-filtering]

对 avatar 或道具应用 `CustomShaders` 过滤时，该副本的每个材质都会获得独立实例。游戏通过 `Shader.Find` 按名称重新查找材质使用的着色器，找到同名着色器时便使用它，否则回退到 Unity 的 `Standard` 着色器。仅通过动画切换使用的材质也会处理，因此不能通过切换材质恢复原着色器。菜单中的 avatar 预览只应用粒子和自定义着色器过滤。

`Standard` 会保留同名属性，因此材质如果也将主纹理保存在 `_MainTex`、颜色保存在 `_Color`，回退后通常仍可维持大致外观。

## 不支持单通道实例化的着色器 [#shaders-without-single-pass-instanced-support]

ChilloutVR 的 VR 模式采用单通道实例化（SPI）立体渲染。为旧版双倍宽度立体渲染路径编写的着色器可能只在一只眼中显示。API 为每个 avatar、道具和世界指定兼容性版本，标为 `NotSpi` 的内容会获得 `ShaderReplacement` 修复。具体处理方式取决于当前世界，由 `ABI_RC.Core.LegacyMitigation.NonSpiHelper` 决定。

| 当前世界 | 游玩模式 | 策略 | 效果 |
|---------------|-----------|----------|--------|
| 非 SPI | VR 或桌面 | 手动多通道渲染 | VR 模式下，每只眼由独立摄像机渲染，全局着色器关键字 `CVR_NON_SPI_HACK` 开启。非 SPI avatar 和道具保留原着色器。游戏不会替换世界本身的着色器。 |
| SPI | VR | 着色器替换 | 非 SPI avatar 和道具使用与自定义着色器过滤相同的按名称查找流程。 |
| SPI | 桌面 | 无 | 保持原样。 |

切换桌面模式或 VR 时，游戏会重新选择策略，并为仍等待处理的内容替换着色器。API 也可以将非 SPI 资源包标为跳过旧版兼容处理，例如服务器已处理该资源包时，游戏会将其视为现代内容。桌面模式无需这些处理，因此应始终在支持 SPI 的现代世界中以 VR 模式测试非 SPI 内容。

## 旧版内容修复 [#legacy-content-fixes]

挂载时，每个资源包都会获分配一组 `ContentFixes`。

| 修复项 | 值 | 应用范围 | 作用 |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | 所有资源包 | 若 `MeshCollider` 的网格不可读，则为其创建可读副本，使用默认烘制选项且为等比缩放的情况除外。 |
| `ShaderReplacement` | 2 | 兼容性版本为 `NotSpi` | 允许执行上述着色器替换。 |
| `TerrainFoliage` | 4 | 用 Unity 2019 构建的资源包 | 在有地形的世界中，将加载成 `Legacy Shaders/Diffuse` 的草地材质恢复为资源包中的 `Hidden/TerrainEngine/Details/WavingDoublePass` 着色器。 |

用 Unity 6 之前的版本构建的世界，还会按着色器名称重新查找 TextMeshPro 材质所用的着色器。

## 材质实例化 [#material-instancing]

avatar 和道具的副本不一定会分别复制每个材质。实验性设置 `ExperimentalContentFilterMinimalInstancing` 默认开启，此时通常只为使用渲染纹理的材质创建独立实例。如果内容含有 Lua 或 WASM 脚本、正在执行着色器替换（自定义着色器过滤或非 SPI 替换），或玩家关闭此设置，则复制所有材质。其余材质直接取自资源包，由同一 avatar 或道具的所有加载副本共享。

复制后的材质所引用的渲染纹理、摄像机目标纹理和视频播放器输出纹理也会分别复制。实时 Custom Render Texture 改由游戏调度更新。只要有材质被复制，Animator Controller 也会复制，让材质切换动画指向副本。世界不使用按副本实例化的材质。

写入共享材质会影响实例中的所有副本。[CVR Material Driver](/cck/components/cvr-material-driver) 写入的就是共享材质。需要各 avatar 保持独立外观时，可通过动画修改渲染器上的材质属性，Unity 会将变更应用到各渲染器自身。

## 过滤器始终执行的其他处理 [#other-things-the-filter-always-does]

| 内容 | 变更 |
|----|--------|
| 所有内容 | 将每个 GameObject 的标签设为 `Untagged`。禁用无目标的 UnityEvent 调用、调用该内容类型不允许的类型或方法，以及调用内容外部对象的条目。 |
| Avatar 和道具 | 渲染器的排序层设为 `0`，排序顺序最大为 `1`。移除没有目标纹理的 `Camera`，摄像机深度限制在 `1` 到 `99`。Spatial Blend 为 `1` 的音源采用空间化处理。 |
| 世界 | 禁用没有目标纹理的 `Camera`。保留层上的对象移到 `Default`，见[层](/cck/layers)。场景没有 `CVRWorld` 时禁用所有 UnityEvent 调用。 |
| 道具 | 不允许用于道具的层上的对象移到 `Default`，见[层](/cck/layers)。 |
| Avatar | 所有对象移到本地或远端玩家层。 |

## 适应过滤规则的制作方式 [#making-your-content-survive-the-filter]

| 使用的功能 | 配置建议 |
|------------|---------|
| 音频 | 除非声音确实需要传遍整个场景，否则将 Spatial Blend 设为 `1`，并将音源控制在 100 个以内。避免依赖音频滤镜，因为大多数玩家仅允许好友使用。 |
| 摄像机和投影器 | 为每台摄像机指定目标渲染纹理，并确保摄像机被过滤后内容仍能正常显示。 |
| 自定义着色器 | 填写 `_MainTex` 和 `_Color`，让 `Standard` 回退效果合理，并使用支持 SPI 的着色器。 |
| 旧版上传内容 | 用当前 CCK 重新上传。标记为非 SPI 或用 Unity 2019 构建的内容会经过上述旧版兼容流程。 |
| 带标签的部位 | 如实标记 avatar，并在 Advanced Tagging 条目中指定 `fallbackGameObject`，以便为被过滤的部位提供替代对象。 |
| 碰撞体、布料和灯光 | 将这些功能视为可选项，观看者可以分别关闭它们。 |
| 脚本 | 确保不运行脚本时内容仍可使用。默认只允许好友的脚本，稳定版分支会直接移除脚本。 |
| 文件大小 | 控制资源包大小，玩家可能设有最大下载大小。 |
| GameObject 标签 | 避免依赖这些标签，所有标签都会重置为 `Untagged`。 |
| UnityEvents | 只调用自身内容中允许使用的目标。 |
| 共享材质 | 未实例化的材质一经修改，所有副本都可能显示变更，详见上文。 |

## 渲染到纹理的摄像机 [#cameras-that-render-to-a-texture]

任意摄像机首次渲染到 `targetTexture` 时，游戏会为其 GameObject 添加 `Assembly-CSharp.dll` 中的 `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard`。该 GameObject 停用时，如果摄像机仍处于启用状态，保护组件会先禁用摄像机。GameObject 重新激活时，保护组件会重新启用摄像机，即使期间有脚本或动画将摄像机禁用。因此，在 GameObject 处于非活动状态时禁用该摄像机组件，重新激活 GameObject 后摄像机仍会开启。

## 相关内容 [#related]

各类内容可保留的组件见[允许使用的组件](/cck/allowed-components)，各类内容的上限见[内容限制](/cck/content-limits)，层规则见[层](/cck/layers)。[CCK 组件](/cck/components/)下的各组件页面会注明对应的过滤类别。

## 源码 [#source]

相关实现位于 `Assembly-CSharp.dll`，包括 `ABI_RC.Core.Util.ContentFiltering.ContentFilter`、`ContentPermissions`、`ContentProfiles`、`Removable`、`ContentFixes`、`ABI_RC.Systems.ContentLoading.BlockReasons`、`ABI_RC.Systems.ContentLoading.AvatarLoader` 和 `ABI_RC.Core.LegacyMitigation.NonSpiHelper`。
