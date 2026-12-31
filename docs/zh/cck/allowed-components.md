---
title: "允许使用的组件"
description: "当前游戏版本允许 avatar、道具和世界使用的 Unity、第三方及 CCK 组件，可保留的 Unity Event 和动画事件调用，以及其他组件和调用的处理方式。"
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
sourceHash: "d5c72fa6b23c"
---

游戏针对不同内容类型设有组件类型白名单，在加载内容时会销毁未列入白名单的组件。如果组件在编辑器内运行正常，进入游戏后却消失了，或计划在道具或 avatar 中使用可能仅限世界的组件，可先查阅本页。

清单取自 2026 年 12 月 31 日的稳定版（构建版本 27800784）。标明适用于脚本版的条目取自 public-scripting（构建版本 27800895）。[组件参考](/cck/components/)中的各组件标记也依据此清单。每个 avatar 最多 100 个音源等硬性上限见[内容限制](/cck/content-limits)。

## 白名单规则 [#how-the-allow-list-works]

游戏允许使用的每种组件类型都有一条规则，规定该组件可保留在哪些内容中（其他玩家的 avatar、本地玩家自己的 avatar、道具、世界以及菜单中的 avatar 预览），哪些观看者过滤类别可将其移除，以及适用的数量上限。没有对应规则的类型，每次加载时都会在所有客户端的各类内容中移除。

游戏会检查每个组件的确切类型。即使脚本继承了允许使用的组件，也必须有独立的规则才能保留，因此旧版指针子类会单独列出。自定义 C# 脚本没有对应规则，所有自定义 `MonoBehaviour` 都会被移除。脚本版中的 WASM 脚本是例外，CCK 在构建时将每个 `WasmBehaviour` 转换成游戏允许使用的组件，不过观看者仍可通过 Scripts 过滤项将其从 avatar 和道具中移除（见[观看者过滤类别](#viewer-filter-categories)）。脚本丢失的组件（其类已不存在于项目中）会被跳过，不会产生效果。

游戏移除组件时，同一 GameObject 上通过 `[RequireComponent]` 依赖该组件的所有组件也会被移除。如果被移除的是不允许使用的变换组件，则整个 GameObject 及其子对象都会被删除。这对 avatar 尤为重要，因为 avatar 不允许使用 `RectTransform`，其中的 UI 对象连同其所有下级对象都会被删除。

内容的根组件（avatar 的 `CVRAvatar` 或道具的 `CVRSpawnable`）始终会保留。层级下方若还有第二个 `CVRAvatar` 或 `CVRSpawnable`，会与其他组件一样接受检查并被移除。

## 被移除组件的排查 [#finding-out-what-was-removed]

组件被移除时，玩家不会收到提示，只会发现组件已消失。要查看具体原因，打开 Settings，进入 Experimental，在 Content Filter 下开启 Enable Verbose Logging。加载内容（avatar 或世界只需进行[本地测试构建](/cck/testing-and-performance#testing-local-builds)，但 Build & Test 不会生成道具，因此需要上传并生成道具），随后在 `Player.log` 中（见[游戏日志](/logs)）搜索下列日志。

| 日志行 | 含义 |
|----------|---------------|
| `Destroying <Type> on <GameObject>.` | 组件在当前内容类型中没有对应规则，或因观看者过滤、数量限制而被移除，也可能违反了[内容限制](/cck/content-limits)中的某项规则，例如 avatar 上的摄像机未设置 Target Texture。 |
| `UnityEvent calls without a target are not allowed.` | 持久化调用没有目标对象，因此被禁用。 |
| `UnityEvent calls to <Namespace.Type> are not whitelisted.` | 目标类型没有任何允许的调用。 |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted.` | 目标类型有效，但此方法或设置方法不在白名单中。 |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted for <Avatars, Props or Worlds>.` | 该调用在白名单中，但不允许用于当前内容类型。 |
| `UnityEvent calls to objects outside of the content are not allowed.` | 目标位于所属 avatar、道具或世界之外。 |
| `Error filtering component of type <Type> on GameObject <name>. This component is now being destroyed.` | 检查组件时发生错误，游戏出于安全考虑将其移除。即使关闭该设置，也会记录此日志。 |

该设置会为每次加载的 avatar、道具和世界记录日志，包括检查每项内容所需的时间，因此排查结束后应将其关闭。

## CCK 组件 [#cck-components]

点击组件名称可进入对应页面。方括号中标明了可以移除组件的观看者过滤类别（见[观看者过滤类别](#viewer-filter-categories)）。

| 允许使用的位置 | 组件 |
|------------|------------|
| 仅 avatar 根组件 | [CVR Avatar](/cck/components/cvr-avatar) |
| 道具根组件和世界 | [CVR Spawnable](/cck/components/cvr-spawnable) |
| avatar、道具和世界 | [CVR Animator Driver](/cck/components/cvr-animator-driver)、[CVR Asset Info](/cck/components/cvr-asset-info)、[CVR Audio Driver](/cck/components/cvr-audio-driver)、[CVR Data Store](/cck/components/data-store)、[CVR Distance Constrain](/cck/components/cvr-distance-constrain)、[CVR Face Tracking](/cck/components/cvr-face-tracking)、[CVR Leg](/cck/components/cvr-leg)、[CVR Particle Sound](/cck/components/cvr-particle-sound) [音频]、[CVR Blitter](/cck/components/cvr-blitter) [摄像机]、[CVR Blitter Controller](/cck/components/cvr-blitter-controller) [摄像机]、[CVR Camera Helper](/cck/components/cvr-camera-helper)、[CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) [摄像机]、[CVR Line Renderer Helper](/cck/components/cvr-line-renderer-helper)、[CVR Material Driver](/cck/components/cvr-material-driver)、[CVR Material Updater](/cck/components/cvr-material-updater)、[CVR Skybox Manipulator](/cck/components/cvr-skybox-manipulator)、[CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) [摄像机]、[Player Material Parser](/cck/components/player-material-parser)、[CVR Pointer](/cck/components/cvr-pointer)、[CVR Advanced Avatar Settings Pointer](/cck/components/cvr-advanced-avatar-settings-pointer)、[CVR Toggle State Pointer](/cck/components/cvr-toggle-state-pointer)、[CVR Movement Parent](/cck/components/cvr-movement-parent) [移动父级] |
| avatar 和道具 | [CVR Material Data Provider](/cck/components/cvr-material-data-provider) [摄像机]、[CVR Render Controller](/cck/components/cvr-render-controller) [摄像机] |
| 本地 avatar、道具和世界 | [CVR Parameter Stream](/cck/components/cvr-parameter-stream)、[CVR Snapping Point](/cck/components/cvr-snapping-point) |
| 本地 avatar 和世界 | [CVR Haptic Area Chest](/cck/components/cvr-haptic-area-chest) |
| 仅本地 avatar | [FPR Exclusion](/cck/components/fpr-exclusion)、[CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)、[CVR Toggle State Trigger](/cck/components/cvr-toggle-state-trigger) |
| 仅道具 | [CVR IK Angle Limit](/cck/components/cvr-ik-angle-limit)、[CVR IK Hinge Limit](/cck/components/cvr-ik-hinge-limit)、[CVR Movement Driver](/cck/components/cvr-movement-driver) |
| 道具和世界 | [CVR Attachment](/cck/components/cvr-attachment)、[CVR Canvas Wrapper](/cck/components/cvr-canvas-wrapper)、[CVR Damage Raycaster](/cck/components/cvr-damage-raycaster)、[Damage](/cck/components/damage)、[Fluid Volume](/cck/components/fluid-volume) [流体区域]、[Force Applicator](/cck/components/force-applicator)、[CVR Global Material Property Updater](/cck/components/cvr-global-material-property-updater)、[Gravity Zone](/cck/components/gravity-zone) [重力区]、[CVR Input Field Keyboard Handler](/cck/components/cvr-input-field-keyboard-handler)、[CVR Interactable](/cck/components/cvr-interactable)、[CVR Nav Controller](/cck/components/cvr-nav-controller)、[Object Health](/cck/components/object-health)、[Physics Influencer](/cck/components/physics-influencer)、[CVR Pickup Object](/cck/components/cvr-pickup-object)、[CVR Shared Physics Controller](/cck/components/cvr-shared-physics-controller)、[CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)、[CVR Video Player](/cck/components/cvr-video-player) [视频播放器]、[CVR Wheel Controller](/cck/components/cvr-wheel-controller)、[CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| 仅世界 | [CVR Audio Material Parser](/cck/components/cvr-audio-material-parser)、[CVR Avatar Pickup Marker](/cck/components/cvr-avatar-pickup-marker)、[Combat System](/cck/components/combat-system)、[CVR Content Placard](/cck/components/cvr-content-placard)、[Control Point](/cck/components/control-point)、[CVR Distance LOD](/cck/components/cvr-distance-lod)、[Game Instance Controller](/cck/components/game-instance-controller)、[CVR GI Material Updater](/cck/components/cvr-gi-material-updater)、[CVR Global Shader Updater](/cck/components/cvr-global-shader-updater)、[Gun Controller](/cck/components/gun-controller)、[CVR Haptic Zone](/cck/components/cvr-haptic-zone)、[CVR LTCGI Adapter](/cck/components/cvr-ltcgi-adapter)、[CVR Mirror](/cck/components/cvr-mirror)、[CVR Object Sync](/cck/components/cvr-object-sync)、[CVR Portal Marker](/cck/components/cvr-portal-marker)、[Score Board Controller](/cck/components/score-board-controller)、[Spawnable Pickup Marker](/cck/components/spawnable-pickup-marker)、[CVR Variable Buffer](/cck/components/cvr-variable-buffer)、[CVR World](/cck/components/cvr-world) |
| 仅脚本版的 avatar、道具和世界 | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) [脚本]，以及 WASM 脚本（CCK 构建后的 `WasmBehaviour` 组件） [脚本] |
| 不允许 | [CVR Action](/cck/components/cvr-action)、[CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper)、[CVR Builder Spawnable](/cck/components/cvr-builder-spawnable)、[CVR Object Library](/cck/components/cvr-object-library)、[CVR Timeline Sync](/cck/components/cvr-timeline-sync)、[CVR Translatable](/cck/components/cvr-translatable)、[CVR Warp Point](/cck/components/cvr-warp-point)、[CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| 仅限编辑器（CCK 构建时移除） | [CCK Build Action](/cck/components/build-action)、[CVR Description](/cck/components/cvr-description) |

稳定版中 Lua 和 WASM 脚本没有对应规则，因此会从所有 avatar、道具和世界中移除。两者只能在脚本版（public-scripting）运行。

## Unity 组件 [#unity-components]

| 允许使用的位置 | 组件 |
|------------|------------|
| avatar、道具和世界 | `Transform`、`Animator`、`AimConstraint`、`LookAtConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint`、`MeshFilter`、`MeshRenderer`、`SkinnedMeshRenderer`、`LineRenderer`、`TrailRenderer`、`LightProbeProxyVolume`、`Skybox` |
| avatar、道具和世界（受观看者过滤） | `Camera` 和 `Projector` [摄像机]、`Light` [灯光]、`AudioSource` [音频]、`AudioChorusFilter`、`AudioDistortionFilter`、`AudioEchoFilter`、`AudioHighPassFilter`、`AudioLowPassFilter`、`AudioReverbFilter` [音频滤镜]、`ParticleSystem`、`ParticleSystemRenderer`、`ParticleSystemForceField` [粒子]、`BoxCollider`、`CapsuleCollider`、`MeshCollider`、`SphereCollider` [碰撞体] |
| avatar、道具和世界（物理） | `Rigidbody`、`WheelCollider`、`CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`ConstantForce` |
| 道具和世界 | `RectTransform`、`WindZone` [风区]、`NavMeshAgent`、`NavMeshObstacle`、`OffMeshLink` |
| 道具和世界（UI） | `Canvas`、`CanvasGroup`、`CanvasRenderer`、`GraphicRaycaster`、`Button`、`Dropdown`、`Image`、`RawImage`、`InputField`、`Text`、`Toggle`、`Slider`、`Scrollbar`、`ScrollRect`、`Mask`、`RectMask2D`、`LayoutElement`、`HorizontalLayoutGroup`、`VerticalLayoutGroup`、`ContentSizeFitter`、`TextMeshPro`、`TextMeshProUGUI`、`TMP_Dropdown`、`TMP_InputField`、`MPImage` (Modern Procedural UI Kit) |
| 仅世界（渲染） | `BillboardRenderer`、`FlareLayer`、`LensFlare`、`LightProbeGroup`、`LODGroup`、`OcclusionArea`、`OcclusionPortal`、`ReflectionProbe`、`SortingGroup`、`SpriteMask`、`SpriteRenderer`、`SpriteShapeRenderer`、`TextMesh`、`Grid`、`Tilemap`、`TilemapRenderer`、`PostProcessLayer`、`PostProcessVolume`、`VideoPlayer` |
| 仅世界（音频和物理） | `AudioReverbZone`、`ArticulationBody`、`CharacterController`、`Cloth`、`Terrain`、`TerrainCollider`、`Tree`，以及所有 2D 物理类型：`Rigidbody2D`、`BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`CustomCollider2D`、`EdgeCollider2D`、`PolygonCollider2D`、`TilemapCollider2D`、`ConstantForce2D`、`AreaEffector2D`、`BuoyancyEffector2D`、`PlatformEffector2D`、`PointEffector2D`、`SurfaceEffector2D`、`DistanceJoint2D`、`FixedJoint2D`、`FrictionJoint2D`、`HingeJoint2D`、`RelativeJoint2D`、`SliderJoint2D`、`SpringJoint2D`、`TargetJoint2D`、`WheelJoint2D` |
| 仅世界（导航） | `NavMeshLink`、`NavMeshModifier`、`NavMeshModifierVolume`、`NavMeshSurface` |
| 仅世界（UI） | `AspectRatioFitter`、`CanvasScaler`、`EventTrigger`、`GridLayoutGroup`、`Outline`、`Shadow`、`PositionAsUV1`、`Selectable`、`ToggleGroup`、`PhysicsRaycaster`、`Physics2DRaycaster`、`PanelEventHandler`、`PanelRaycaster`、`SVGImage`、`MPImageBasic`、`TextContainer`、`TMP_ScrollbarEventHandler`、`TMP_SelectionCaret`、`TMP_SpriteAnimator`、`TMP_SubMesh` 和 `TMP_SubMeshUI` |

道具上的 `Canvas` 必须采用 World Space，avatar 和道具上的 `Camera` 必须设置 Target Texture。详见[内容限制](/cck/content-limits)。

## 第三方组件 [#third-party-components]

| 软件包 | avatar、道具和世界 | 道具和世界 | 仅世界 |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` [动态骨骼]、`DynamicBoneCollider`、`DynamicBonePlaneCollider` [动态碰撞体] | | |
| Magica Cloth 1 和 2 | `MagicaCloth` [动态骨骼或动态网格，取决于布料类型]、`MagicaBoneCloth`、`MagicaBoneSpring` [动态骨骼]、`MagicaMeshCloth` [动态网格]、`MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` [动态骨骼和动态网格同时过滤]、`MagicaCapsuleCollider`、`MagicaPlaneCollider`、`MagicaSphereCollider` [动态碰撞体] | `MagicaWindZone` [风区] | `MagicaAreaWind`、`MagicaDirectionalWind`、`MagicaAvatar`、`MagicaAvatarParts`、`MagicaPhysicsManager` |
| Final IK | `AimIK`、`BipedIK`、`CCDIK`、`FABRIK`、`FABRIKRoot`、`FullBodyBipedIK`、`GrounderBipedIK`、`GrounderIK`、`IKExecutionOrder`、`LimbIK`、`LookAtIK`、`RotationLimitAngle`、`RotationLimitHinge`、`RotationLimitPolygonal`、`RotationLimitSpline`、`TwistRelaxer`、`VRIK` | | `AimController`、`AimIKJ`、`AimPoser`、`Amplifier`、`ArmIK`、`BodyTilt`、`CCDIKJ`、`EditorIK`、`FBBIKArmBending`、`FBBIKHeadEffector`、`FingerRig`、`GenericPoser`、`GrounderFBBIK`、`GrounderQuadruped`、`GrounderVRIK`、`HandPoser`、`HitReaction`、`HitReactionVRIK`、`IKJBoneParams`、`Inertia`、`InteractionObject`、`InteractionSystem`、`InteractionTarget`、`InteractionTrigger`、`LegIK`、`LookAtController`、`OffsetPose`、`PenetrationAvoidance`、`RagdollUtility`、`Recoil`、`ShoulderRotator`、`TrigonometricIK`、`VRIKLODController`、`VRIKRootController` |
| Steam Audio | `SteamAudioSource` [音频滤镜] | | `SteamAudioAmbisonicSource`、`SteamAudioBakedListener`、`SteamAudioBakedSource`、`SteamAudioDynamicObject`、`SteamAudioGeometry`、`SteamAudioListener`、`SteamAudioProbeBatch`、`SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`、`RCC_DashboardInputs`、`RCC_DashboardObjects`、`RCC_Exhaust`、`RCC_Light`、`RCC_SuspensionArm`、`RCC_TrailerAttachPoint`、`RCC_TruckTrailer`、`RCC_UIDashboardObjects`、`RCC_WheelCollider` | 白名单中其余 `RCC_` 类型（AI、路径点、仪表板显示和按钮、轮胎痕迹、站点、传送器等） |
| Vegetation Studio Pro | | | `VegetationSystemPro`、`VegetationStudioManager`、`ColliderSystemPro`、`BiomeMaskArea`、`PersistentVegetationStorage`、`RuntimePrefabSpawner`、`RuntimeObjectInfo`、`VegetationItemInstanceInfo` 和 `UnityTerrain` |
| 环境资源包 | | | Azure Sky（`Azure*` 控制器和 `AzureWeatherZone`）、AQUAS（`AQUAS_Camera`、`AQUAS_Caustics`、`AQUAS_Container`、`AQUAS_Reflection`、`AQUAS_ReflectNot` 和 `AQUAS_UnderwaterParameters`）、The Vegetation Engine（`TVEManager` 和八种 `TVEGlobal*` 类型） |

自 2026.6.0 起，世界只会保留表中列出的 Vegetation Studio Pro、AQUAS 和 The Vegetation Engine 类型。Vegetation Studio Pro 的其他类型均无对应规则，会在世界加载时被移除，包括 `TerrainSystemPro`、`QualityManager`、`WindController`，以及遮罩、接触响应、网格地形和烘焙类型。缺少其余 AQUAS 类型后，浮力、涟漪、气泡、投影网格和水下效果均无法正常运行，The Vegetation Engine 也失去了 `TVEElement` 和 `TVEPrefab`。已移除的 AQUAS 类型和 `MapMagicInfiniteTerrain` 已彻底从游戏中删除，仍使用这些类型的世界会出现脚本丢失的组件，不会产生任何效果。

Magica Cloth 2 按布料类型划分过滤类别，Bone Cloth 和 Bone Spring 属于动态骨骼，Mesh Cloth 属于动态网格。

当前版本中，Cinemachine（包括 `GroupWeightManipulator`）、Gaia 和 Procedural Worlds、Beautify、Dynamic Fog and Mist 及 Volumetric Fog and Mist 均无对应规则。自 2026.6.0 起，Vegetation Studio Pro、AQUAS 和 The Vegetation Engine 的大部分类型也一样。因此，这些组件会与其他未列入白名单的类型一样从世界中移除。玩家摄像机也不再使用世界参考摄像机上的 Beautify 设置。

## 观看者过滤类别 [#viewer-filter-categories]

每位玩家都可以分别针对好友和其他所有玩家，选择从 avatar 和道具中移除哪些类别的组件。设置位于 Settings 的 Content Filters 选项卡，avatar 和道具各有一份清单。世界不受这类过滤影响。玩家强制显示某个 avatar 时（通过 Quick Menu 玩家列表中 Avatar Visibility 下的 Force Show），摄像机、灯光、动态骨骼、动态网格、动态碰撞体和脚本类别的过滤对该 avatar 不再生效。强制显示道具则不会解除任何类别的过滤。

| 类别 | 菜单设置 | 移除的内容 |
|----------|--------------|-----------------|
| 音频 | Loud Audio | 所有 `AudioSource` 和 [CVR Particle Sound](/cck/components/cvr-particle-sound)，与音量无关。过滤此类别时也会移除音频滤镜。 |
| 音频滤镜 | Audio Filters | Unity 的六种音频滤镜和 `SteamAudioSource`。 |
| 远距离音频 | Long Range Audio | 不移除组件。游戏将 avatar 和道具上的音源及粒子声音标记为短距离音频，供空间化插件处理（见[内容过滤](/cck/content-filtering#audio)）。 |
| 粒子 | Particle Systems | 粒子系统及其渲染器和力场。 |
| 摄像机 | Cameras | `Camera`、`Projector` 和上表中标为摄像机类别的渲染纹理组件。 |
| 灯光 | Lights | `Light` 及粒子系统的 Lights 模块。 |
| 碰撞体 | Collider/Trigger（道具对应的设置位于 Prop Animator Triggers Interaction 下） | 盒形、胶囊、网格和球形碰撞体，avatar 上的车轮碰撞体也会被移除。 |
| 动态骨骼 | Bone Dynamics | Dynamic Bone，以及 Magica Cloth 的骨骼布料和骨骼弹簧。 |
| 动态网格 | Cloth Dynamics | Magica Cloth 的网格布料。Magica Cloth 1 的网格弹簧、渲染变形器和虚拟变形器只有在动态网格与动态骨骼两个类别均被过滤时才会移除。 |
| 动态碰撞体 | Dynamics Colliders | Dynamic Bone 和 Magica Cloth 的碰撞体。 |
| 移动父级 | Interactions 选项卡中的 Enable Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent)。 |
| 视频播放器、风区、流体区域、重力区 | Video Players、Wind Zones、Fluid Volumes、Gravity Zones | 对应的道具组件。这些过滤类别仅适用于道具。 |
| 脚本 | Scripts | Lua 脚本会保留，但始终不会启动。在脚本版中，WASM 脚本会被移除，因此观看者客户端上的内容副本中完全不存在这些脚本。 |
| 自定义着色器 | Custom Shaders | 替换材质的着色器，不移除组件。 |

各项默认值和 Interactions 选项卡中的碰撞设置见[内容过滤](/cck/content-filtering#filter-settings)。

## Unity Event 目标 [#unity-event-targets]

加载内容时，会检查以下组件的 UnityEvent 持久化调用：[CVR Attachment](/cck/components/cvr-attachment)、[CVR Interactable](/cck/components/cvr-interactable)（Method Call 操作及座位事件）、[CVR Snapping Point](/cck/components/cvr-snapping-point)、[CVR Video Player](/cck/components/cvr-video-player)、[Combat System](/cck/components/combat-system)、[Game Instance Controller](/cck/components/game-instance-controller)、[Object Health](/cck/components/object-health)、uGUI 和 TextMeshPro 控件、`MPImage`、`SVGImage`、`EventTrigger`、`MagicaAvatar`、`MagicaPhysicsManager`、`RCC_UIDashboardObjects`、Final IK 的 `InteractionObject` 和 `VRIK` 的脚步事件，以及 `AzureTimeController`。

调用必须具有目标，目标的确切类型和方法必须列在下表中且允许用于当前内容类型，目标对象还必须位于同一个 avatar、道具或世界内，满足所有条件才会保留。其余调用会被禁用（调用状态设为 Off），条目仍会保留，详细日志中会记录原因（见[被移除组件的排查](#finding-out-what-was-removed)）。下表的属性名称表示其设置方法，与 Unity Event 下拉菜单中的显示一致。加载时会更新旧版 Rigidbody 的名称，将 `drag` 改为 `linearDamping`、`angularDrag` 改为 `angularDamping`，并将 GameObject 的 `active` 设置方法改为 `SetActive`。

| 目标 | 允许的调用 |
|--------|---------------|
| `GameObject` | `SetActive`、`active`；`name`（仅世界） |
| `Transform`、`RectTransform` | `LookAt`、`SetAsFirstSibling`、`SetAsLastSibling`、`SetSiblingIndex`；`SetParent`（仅世界） |
| `Animator` | `applyRootMotion`、`enabled`、`feetPivotActive`、`playbackTime`、`speed`、`stabilizeFeet`、`Play`、`PlayInFixedTime`、`ResetTrigger`、`SetTrigger`、`StartPlayback`、`StopPlayback`、`Update`、`WriteDefaultValues` |
| `AudioSource` | `bypassEffects`、`bypassListenerEffects`、`bypassReverbZones`、`clip`、`dopplerLevel`、`enabled`、`ignoreListenerPause`、`ignoreListenerVolume`、`loop`、`maxDistance`、`minDistance`、`mute`、`panStereo`、`pitch`、`playOnAwake`、`reverbZoneMix`、`spatialBlend`、`spatializePostEffects`、`spread`、`time`、`timeSamples`、`volume`、`Pause`、`Play`、`PlayDelayed`、`PlayOneShot`、`Stop`、`UnPause`；`spatialize`（仅世界）。`priority` 无法在任何内容中设置 |
| `ParticleSystem` | `time`、`useAutoRandomSeed`、`Clear`、`Emit`、`Pause`、`Play`、`Simulate`、`Stop`、`TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`、`allowRoll`、`cameraVelocityScale`、`enabled`、`lengthScale`、`material`、`maxParticleSize`、`mesh`、`minParticleSize`、`normalDirection`、`probeAnchor`、`receiveShadows`、`rendererPriority`、`shadowBias`、`sharedMaterial`、`velocityScale` |
| `ParticleSystemForceField` | `endRange`、`gravityFocus`、`length`、`multiplyDragByParticleSize`、`multiplyDragByParticleVelocity`、`startRange`、`vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`、`enabled`、`lightProbeProxyVolumeOverride`、`material`、`probeAnchor`、`receiveShadows`、`rendererPriority`、`sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`、`enabled`、`lightProbeProxyVolumeOverride`、`probeAnchor`、`receiveShadows`、`rendererPriority`、`rootBone`、`sharedMaterial`、`sharedMesh`、`skinnedMotionVectors`、`updateWhenOffscreen` |
| `LineRenderer` | `enabled`、`endWidth`、`loop`、`material`、`probeAnchor`、`receiveShadows`、`sharedMaterial`、`startWidth`、`useWorldSpace`、`widthMultiplier`、`Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`、`autodestruct`、`emitting`、`enabled`、`endWidth`、`material`、`minVertexDistance`、`probeAnchor`、`receiveShadows`、`sharedMaterial`、`startWidth`、`time`、`widthMultiplier`、`Clear` |
| `MeshFilter`、`LightProbeProxyVolume`、`ConstantForce` | `mesh`、`sharedMesh` 适用于 MeshFilter；`enabled` 适用于其余两个组件 |
| 盒形、球形、胶囊和网格碰撞体 | `enabled`、`isTrigger`、`material`、`sharedMaterial`，另有 `radius`（球形、胶囊）、`height` 和 `direction`（胶囊），以及 `convex`（网格） |
| `WheelCollider` | `brakeTorque`、`enabled`、`forceAppPointDistance`、`isTrigger`、`mass`、`material`、`motorTorque`、`radius`、`sharedMaterial`、`sprungMass`、`steerAngle`、`suspensionDistance`、`wheelDampingRate`、`ResetSprungMasses` |
| `Rigidbody` | `angularDamping`、`detectCollisions`、`linearDamping`、`freezeRotation`、`isKinematic`、`mass`、`maxAngularVelocity`、`maxDepenetrationVelocity`、`sleepThreshold`、`solverIterations`、`solverVelocityIterations`、`useGravity`、`ResetCenterOfMass`、`ResetInertiaTensor`、`SetDensity`、`Sleep`、`WakeUp` |
| 固定、铰链、弹簧、可配置和角色关节 | `autoConfigureConnectedAnchor`、`breakForce`、`breakTorque`、`connectedBody`、`connectedMassScale`、`enableCollision`、`enablePreprocessing`、`massScale`，另有 `connectedAnchor`（固定）、`useLimits`、`useMotor`、`useSpring`（铰链）、`damper`、`maxDistance`、`minDistance`、`spring`、`tolerance`（弹簧）、`configuredInWorldSpace`、`projectionAngle`、`projectionDistance`、`swapBodies`（可配置）、`enableProjection`、`projectionAngle`、`projectionDistance`（角色） |
| `Cloth` | `bendingStiffness`、`collisionMassScale`、`damping`、`enableContinuousCollision`、`enabled`、`friction`、`selfCollisionDistance`、`selfCollisionStiffness`、`sleepThreshold`、`stiffnessFrequency`、`useGravity`、`useTethers`、`useVirtualParticles`、`worldAccelerationScale`、`worldVelocityScale`、`ClearTransformMotion`、`SetEnabledFading` |
| `Terrain` | 29 个设置方法：`enabled`、`detailObjectDensity`、`detailObjectDistance`、`drawInstanced`、`drawTreesAndFoliage`、`treeBillboardDistance`、`treeDistance`、`terrainData`、`treeCrossFadeLength`、`treeMaximumFullLODCount`、`heightmapPixelError`、`heightmapMaximumLOD`、`basemapDistance`、`lightmapIndex`、`realtimeLightmapIndex`、`lightmapScaleOffset`、`realtimeLightmapScaleOffset`、`shadowCastingMode`、`reflectionProbeUsage`、`materialTemplate`、`drawHeightmap`、`allowAutoConnect`、`groupingID`、`patchBoundsMultiplier`、`treeLODBiasMultiplier`、`collectDetailPatches`、`editorRenderFlags`、`preserveTreePrototypeLayers`、`renderingLayerMask` |
| 六种约束组件 | `constraintActive`、`enabled`、`locked`、`weight`、`RemoveSource`，另有 `worldUpObject`（Aim 和 Look At），以及 `roll`、`useUpObject`（Look At） |
| `NavMeshAgent` | `acceleration`、`agentTypeID`、`angularSpeed`、`areaMask`、`autoBraking`、`autoRepath`、`avoidancePriority`、`baseOffset`、`enabled`、`height`、`isStopped`、`radius`、`speed`、`stoppingDistance`、`updatePosition`、`updateRotation`、`updateUpAxis`、`ResetPath` |
| Final IK | `LookAtIK`、`CCDIK`、`LimbIK`、`FullBodyBipedIK`、`FABRIK`、`FABRIKRoot`：`enabled`、`Disable`、`UpdateSolverExternal`。`VRIK` 另有 `AutoDetectReferences`、`GuessHandOrientations`。`BipedIK`：`enabled`、`Disable`、`InitiateBipedIK`、`SetSpineWeight`、`SetToDefaults`、`UpdateBipedIK`、`UpdateSolverExternal`。`GrounderIK`、`GrounderBipedIK`：`enabled`、`ResetPosition`。旋转限制组件：`enabled`、`Disable`，以及 `SetDefaultLocalRotation`（仅此方法不适用于多边形旋转限制组件）。`TwistRelaxer`：`enabled` |
| `Image` | `alphaHitTestMinimumThreshold`、`enabled`、`fillAmount`、`fillCenter`、`fillClockwise`、`fillOrigin`、`isMaskingGraphic`、`maskable`、`material`、`overrideSprite`、`pixelsPerUnitMultiplier`、`preserveAspect`、`raycastTarget`、`sprite`、`useSpriteMesh`、`CalculateLayoutInputHorizontal`、`CalculateLayoutInputVertical`、`DisableSpriteOptimizations`、`RecalculateClipping`、`RecalculateMasking`、`SetAllDirty`、`SetLayoutDirty`、`SetMaterialDirty`、`SetNativeSize`、`SetVerticesDirty` |
| `Text` | `alignByGeometry`、`enabled`、`font`、`fontSize`、`isMaskingGraphic`、`lineSpacing`、`maskable`、`material`、`raycastTarget`、`resizeTextForBestFit`、`resizeTextMaxSize`、`resizeTextMinSize`、`supportRichText`、`text`、以及与 `Image` 相同的布局和标记为需更新的方法，但不包括 `DisableSpriteOptimizations` |
| `RawImage` | `enabled`、`isMaskingGraphic`、`maskable`、`material`、`raycastTarget`、`texture`、`RecalculateClipping`、`RecalculateMasking`、`SetAllDirty`、`SetMaterialDirty`、`SetNativeSize`、`SetVerticesDirty` |
| `Canvas`、`GraphicRaycaster`、`CanvasGroup` | Canvas：`enabled`、`normalizedSortingGridSize`、`overridePixelPerfect`、`overrideSorting`、`pixelPerfect`、`planeDistance`、`referencePixelsPerUnit`、`scaleFactor`。GraphicRaycaster：`enabled`、`ignoreReversedGraphics`、`blockingObjects`、`blockingMask`。CanvasGroup（仅道具和世界）：`enabled`、`alpha`、`interactable`、`blocksRaycasts` |
| `Button`、`Toggle`、`Dropdown` | Button：`enabled`、`image`、`interactable`、`targetGraphic`。Toggle 另有 `group`、`isOn`、`SetIsOnWithoutNotify`。Dropdown：`alphaFadeSpeed`、`captionImage`、`captionText`、`enabled`、`image`、`interactable`、`itemImage`、`itemText`、`targetGraphic`、`value`、`Hide`、`RefreshShownValue`、`SetValueWithoutNotify`、`Show` |
| 布局 | `ContentSizeFitter`：`enabled`、`SetLayoutHorizontal`、`SetLayoutVertical`。`HorizontalLayoutGroup`、`VerticalLayoutGroup`：六个 `childControl`、`childForceExpand` 和 `childScale` 设置方法、`enabled`、`spacing` 和四种布局方法 |
| `TMP_InputField` | `enabled`、`text`、`SetTextWithoutNotify`、`ForceLabelUpdate`、`MoveTextEnd`、`MoveTextStart` |
| 仅允许 `enabled` 的 CCK 组件 | Animator Driver、Material Driver、Material Updater、Movement Parent、Face Tracking、Particle Sound、Distance Constrain、Haptic Area Chest、所有指针和触发器组件、Spawnable、Snapping Point、Global Material Property Updater、Nav Controller、Wheel Controller、Wheel Hub Controller、Combat System、Data Store、Timeline Sync |
| 其他 CCK 组件 | Camera Helper：`TakeScreenshot`。Canvas Wrapper：`interactionDistance`、`UpdateColliderForRenderMode`。Input Field Keyboard Handler：`keyboardMode`。Skybox Manipulator：`SkyboxMaterial`、`UseCustomSkyboxMaterial`、`SkyboxMesh`、`UseCustomSkyboxMesh`、`CenterOnEye`、`OriginTransform`、`AlignToWorldSpace`、`LocalPosition`、`LocalRotation`、`LocalScale`。Audio Driver：`SetAudioClip`、`PlaySound`、`PlayNext`、`PlayPrev`、`SelectRandomSound`。Parameter Stream：`CheckUpdate`。Pickup Object：`Drop`、`ResetLocation`、`ResetFlungStatus`、`IsPickupable`、`SetAutoHold`、`ForceRelease`、`ForcePickup`。Attachment：`Attach`、`DeAttach`。Interactable：`CustomTrigger`、`CustomTriggerAtIndex`、`CancelAllDelays`、`CancelDelayAtIndex`。Variable Buffer：`SetValue`。Object Health：`Respawn`、`Down`、`DealDamageManually`。Game Instance Controller：`EnemyScore`、`JoinTeamAutoBalance`、`LeaveTeam`、`OwnScore`、`StartGame`、`ToggleReady`、`TryJoinTeam`。Gun Controller：`GrantMagazineAmmo`、`GrantReserveAmmo`、`Reload`、`Shoot`、`ShootDown`、`ShootUp`。Video Player：`Next`、`Pause`、`Play`、`Previous`、`SetAudioMode`、`SetNetworkSync`、`SetUrl`。Shared Physics Controller：`SetDefaultUseGravity`、`SetDefaultIsKinematic`、`SetDefaultPlayerCollisionMode`。Leg：`SetUseTargetLocation`。上述组件均允许 `enabled` |
| 拾取标记和内容标牌 | Avatar Pickup Marker：`ShowAvatarDetailsPage`、`ChangeAvatar`、`SetGuid`。Spawnable Pickup Marker：`ShowSpawnableDetailsPage`、`SelectSpawnableForSpawn`、`SetGuid`。Content Placard：`SetAvatar`、`SetProp`、`SetWorld`、`SetGroup`、`SetProfile`、`Clear`、`PrimaryAction`、`OpenDetails`（仅世界）。上述组件均允许 `enabled` |
| 仅世界 | [CVR World](/cck/components/cvr-world)：`ApplyMovementSettings`、`SetBaseMovementSpeed`、`SetSprintMultiplier`、`SetStrafeMultiplier`、`SetCrouchMultiplier`、`SetProneMultiplier`、`SetFlyMultiplier`、`SetInAirMovementMultiplier`、`SetJumpHeight`、`SetAirFriction`、`SetGravity`、`SetObjectGravity`、`SetPlayerGravityAlignmentMode`、`SetPlayerGravityCustomAlignmentValue`、`SetPlayerRemotePlayerVisibility`、`SetPlayerPropVisibility`。LTCGI Adapter：`SetGlobalState`、`SetVideoTexture`。`enabled` 适用于 Audio Material Parser、Custom Render Texture Updater 和 Global Shader Updater |
| Realistic Car Controller | `RCC_CarControllerV3`：`enabled`、`CheckGrounded`、`CreateWheelColliders`、`DetachTrailer`、`GearShiftDown`、`GearShiftTo`、`GearShiftUp`、`InitGears`、`KillEngine`、`KillOrStartEngine`、`PreviewSmokeParticle`、`Repair`、`SetCanControl`、`SetExternalControl`、`StartEngine`、`SetBehavior`。`RCC_WheelCollider`：`enabled`、`ApplyBrakeTorque`、`ApplyMotorTorque`、`CreateWheelColliders`、`SetBehavior`。`RCC_Light`、`RCC_Exhaust`：`enabled`、`CreateWheelColliders`、`SetBehavior`。`RCC_TruckTrailer`：`enabled`、`AttachTrailer`、`DetachTrailer`。仪表板类型和 `RCC_TrailerAttachPoint`：`enabled` |
| WASM 脚本（仅脚本版） | 可调用 `public` 修饰的 `WasmBehaviour` 方法，方法须带有 `[ExternallyVisible]` 特性，并且只能无参数或接受一个 `int`、`float`、`string`、`bool` 或 `UnityEngine.Object` 类型的参数。CCK 构建时会将这些调用转换为游戏允许的形式（见 [Unity 事件重新绑定](/wasm/unity-events-rewiring)），仍可设置 `enabled`。 |

少数类型虽位于白名单中，却没有任何允许的调用，包括 Dynamic Bone 和 Magica Cloth 组件、`CanvasRenderer` 和 `PlayerMaterialParser`。TextMeshPro 的文本组件（`TextMeshPro`、`TextMeshProUGUI`）无法作为目标，因此不能通过 Unity Event 设置其文本。TextMeshPro 中仅 `TMP_InputField.text` 支持这种设置方式。

## 动画事件 [#animation-events]

内容加载时，会过滤 Animator 使用的动画片段中的动画事件。只有函数名列在下表中的事件才会保留，并在 Animator 所在 GameObject 的对应组件上执行。其余事件都会从动画片段中移除，因此动画事件无法调用自定义脚本。脚本版中的 WASM 脚本也受此限制，应通过 Unity Event 调用。

| 组件 | 函数名 |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`、`DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`、`DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`、`PlaySound`、`PlayNext`、`PlayPrev`、`SelectRandomSound` |

## 相关内容 [#related]

数量上限见[内容限制](/cck/content-limits)，玩家的过滤设置及加载时的其他处理见[内容过滤](/cck/content-filtering)，各 CCK 组件的详细说明见[组件参考](/cck/components/)。
