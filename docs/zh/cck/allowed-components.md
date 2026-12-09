---
title: "允许使用的组件"
description: "当前版本中 avatar、道具和世界可以包含的 Unity、第三方及 CCK 组件，允许执行的 Unity Event 和动画事件调用，以及其他组件和调用的处理方式。"
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
sourceHash: "0fd1e760b046"
---

游戏为各类内容维护一份组件类型白名单，加载内容时会销毁未列入白名单的组件。如果某个组件在编辑器中正常工作，却在游戏内消失，或正在考虑将仅限世界的组件用于道具或 avatar，可查阅本页。

这些清单取自稳定版 2026.4.0（public，构建版本 27217636）和脚本版（public-scripting，构建版本 27217775）。[组件参考](/cck/components/)中各组件的标记也来自同一清单。每个 avatar 最多 100 个音源等固定上限见[内容限制](/cck/content-limits)。

## 白名单规则 [#how-the-allow-list-works]

`ABI_RC.Core.Util.ContentFiltering.ContentProfiles` 为每个类型保存一条 `ComponentRule`。规则指定允许使用该类型的位置（`AllowedIn`，包括 `Avatars`、`LocalAvatar`、`Props`、`Worlds`，以及菜单 avatar 预览使用的 `AvatarPreview`）、可移除该组件的观看者过滤类别（`Removable`）和适用的数量限制（`Limited`）。游戏据此生成五套规则配置，分别用于其他玩家的 avatar、本地玩家自己的 avatar（通用 avatar 规则加上 `LocalAvatar` 规则）、avatar 预览、道具和世界。

查找时以组件的实际运行时类型为准。已允许类型的子类仍需单独列入白名单，旧版指针子类因此分别列出。自定义脚本不在白名单内，所有自定义 `MonoBehaviour` 都会被移除。引用丢失的脚本会被跳过，不会运行。

过滤器移除某个组件时，也会移除同一 GameObject 上通过 `[RequireComponent]` 声明依赖该组件的其他组件。移除变换组件会销毁整个 GameObject 及其子对象。由于 avatar 不允许使用 `RectTransform`，其中的 UI 对象及其所有下级对象都会被删除。

过滤器会跳过内容根组件，即 avatar 的 `CVRAvatar` 或道具的 `CVRSpawnable`。层级下方额外的 `CVRAvatar` 或 `CVRSpawnable` 会照常接受检查并被移除。

## CCK 组件 [#cck-components]

组件名称链接到对应页面。方括号中的类别表示能够移除该组件的观看者过滤项，详见[观看者过滤类别](#viewer-filter-categories)。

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
| 仅脚本版的 avatar、道具和世界 | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) [脚本]，以及 WASM 运行时类型 `WasmScripting.WasmRuntimeBehaviour` 和 `WasmScripting.WasmVMAnchor` |
| 不允许 | [CVR Action](/cck/components/cvr-action)、[CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper)、[CVR Builder Spawnable](/cck/components/cvr-builder-spawnable)、[CVR Object Library](/cck/components/cvr-object-library)、[CVR Timeline Sync](/cck/components/cvr-timeline-sync)、[CVR Translatable](/cck/components/cvr-translatable)、[CVR Warp Point](/cck/components/cvr-warp-point)、[CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| 仅编辑器（CCK 构建时移除） | [CCK Build Action](/cck/components/build-action)、[CVR Description](/cck/components/cvr-description) |

稳定版没有 `CVRLuaClientBehaviour` 的规则，因此会移除所有 avatar、道具和世界中的 Lua 脚本。此类脚本仅在脚本版运行。

白名单还包含游戏在加载时自行添加的类型，包括指针和触发器转换所得的 `NAK.Contacts.ContactSender`、`ContactReceiver` 和 `ContactAnimator`、用于所有内容的 `Koneko.Sensors.Sensor`，以及用于道具和世界的 `CVRWindZone`。这些类型无需手动添加。

## Unity 组件 [#unity-components]

| 允许使用的位置 | 组件 |
|------------|------------|
| avatar、道具和世界 | `Transform`、`Animator`、`AimConstraint`、`LookAtConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint`、`MeshFilter`、`MeshRenderer`、`SkinnedMeshRenderer`、`LineRenderer`、`TrailRenderer`、`LightProbeProxyVolume`、`Skybox` |
| avatar、道具和世界（受观看者过滤） | `Camera` 和 `Projector` [摄像机]、`Light` [灯光]、`AudioSource` [音频]、`AudioChorusFilter`、`AudioDistortionFilter`、`AudioEchoFilter`、`AudioHighPassFilter`、`AudioLowPassFilter`、`AudioReverbFilter` [音频滤镜]、`ParticleSystem`、`ParticleSystemRenderer`、`ParticleSystemForceField` [粒子]、`BoxCollider`、`CapsuleCollider`、`MeshCollider`、`SphereCollider` [碰撞体] |
| avatar、道具和世界（物理） | `Rigidbody`、`WheelCollider`、`CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`ConstantForce` |
| 道具和世界 | `RectTransform`、`WindZone` [风区]、`NavMeshAgent`、`NavMeshObstacle`、`OffMeshLink` |
| 道具和世界（UI） | `Canvas`、`CanvasGroup`、`CanvasRenderer`、`GraphicRaycaster`、`Button`、`Dropdown`、`Image`、`RawImage`、`InputField`、`Text`、`Toggle`、`Slider`、`Scrollbar`、`ScrollRect`、`Mask`、`RectMask2D`、`LayoutElement`、`HorizontalLayoutGroup`、`VerticalLayoutGroup`、`ContentSizeFitter`、`TextMeshPro`、`TextMeshProUGUI`、`TMP_Dropdown`、`TMP_InputField`、`MPImage` (Modern Procedural UI Kit) |
| 仅世界（渲染） | `BillboardRenderer`、`FlareLayer`、`LensFlare`、`LightProbeGroup`、`LODGroup`、`OcclusionArea`、`OcclusionPortal`、`ReflectionProbe`、`SortingGroup`、`SpriteMask`、`SpriteRenderer`、`SpriteShapeRenderer`、`TextMesh`、`Grid`、`Tilemap`、`TilemapRenderer`、`PostProcessLayer`、`PostProcessVolume`、`VideoPlayer` |
| 仅世界（音频和物理） | `AudioReverbZone`、`ArticulationBody`、`CharacterController`、`Cloth`、`Terrain`、`TerrainCollider`、`Tree`，以及所有 2D 物理类型，包括 `Rigidbody2D`、`BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`CustomCollider2D`、`EdgeCollider2D`、`PolygonCollider2D`、`TilemapCollider2D`、`ConstantForce2D`、`AreaEffector2D`、`BuoyancyEffector2D`、`PlatformEffector2D`、`PointEffector2D`、`SurfaceEffector2D`、`DistanceJoint2D`、`FixedJoint2D`、`FrictionJoint2D`、`HingeJoint2D`、`RelativeJoint2D`、`SliderJoint2D`、`SpringJoint2D`、`TargetJoint2D`、`WheelJoint2D` |
| 仅世界（导航） | `NavMeshLink`、`NavMeshModifier`、`NavMeshModifierVolume`、`NavMeshSurface` |
| 仅世界（UI） | `AspectRatioFitter`、`CanvasScaler`、`EventTrigger`、`GridLayoutGroup`、`Outline`、`Shadow`、`PositionAsUV1`、`Selectable`、`ToggleGroup`、`PhysicsRaycaster`、`Physics2DRaycaster`、`PanelEventHandler`、`PanelRaycaster`、`SVGImage`、`MPImageBasic`、`TextContainer`、`TMP_ScrollbarEventHandler`、`TMP_SelectionCaret`、`TMP_SpriteAnimator`、`TMP_SubMesh`、`TMP_SubMeshUI`，以及游戏中的 `ABI_RC.Core.InteractionSystem.OnPointerEventHandler` |

道具上的 `Canvas` 必须使用 World Space，avatar 和道具上的 `Camera` 必须指定 Target Texture，详见[内容限制](/cck/content-limits)。

## 第三方组件 [#third-party-components]

| 软件包 | avatar、道具和世界 | 道具和世界 | 仅世界 |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` [动态骨骼]、`DynamicBoneCollider`、`DynamicBonePlaneCollider` [动态碰撞体] | | |
| Magica Cloth 1 和 2 | `MagicaCloth`、`MagicaBoneCloth`、`MagicaBoneSpring`、`MagicaMeshCloth`、`MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` [动态骨骼或动态网格]、`MagicaCapsuleCollider`、`MagicaPlaneCollider`、`MagicaSphereCollider` [动态碰撞体] | `MagicaWindZone` [风区] | `MagicaAreaWind`、`MagicaDirectionalWind`、`MagicaAvatar`、`MagicaAvatarParts`、`MagicaPhysicsManager` |
| Final IK | `AimIK`、`BipedIK`、`CCDIK`、`FABRIK`、`FABRIKRoot`、`FullBodyBipedIK`、`GrounderBipedIK`、`GrounderIK`、`IKExecutionOrder`、`LimbIK`、`LookAtIK`、`RotationLimitAngle`、`RotationLimitHinge`、`RotationLimitPolygonal`、`RotationLimitSpline`、`TwistRelaxer`、`VRIK` | | `AimController`、`AimIKJ`、`AimPoser`、`Amplifier`、`ArmIK`、`BodyTilt`、`CCDIKJ`、`EditorIK`、`FBBIKArmBending`、`FBBIKHeadEffector`、`FingerRig`、`GenericPoser`、`GrounderFBBIK`、`GrounderQuadruped`、`GrounderVRIK`、`HandPoser`、`HitReaction`、`HitReactionVRIK`、`IKJBoneParams`、`Inertia`、`InteractionObject`、`InteractionSystem`、`InteractionTarget`、`InteractionTrigger`、`LegIK`、`LookAtController`、`OffsetPose`、`PenetrationAvoidance`、`RagdollUtility`、`Recoil`、`ShoulderRotator`、`TrigonometricIK`、`VRIKLODController`、`VRIKRootController` |
| Steam Audio | `SteamAudioSource` [音频滤镜] | | `SteamAudioAmbisonicSource`、`SteamAudioBakedListener`、`SteamAudioBakedSource`、`SteamAudioDynamicObject`、`SteamAudioGeometry`、`SteamAudioListener`、`SteamAudioProbeBatch`、`SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`、`RCC_DashboardInputs`、`RCC_DashboardObjects`、`RCC_Exhaust`、`RCC_Light`、`RCC_SuspensionArm`、`RCC_TrailerAttachPoint`、`RCC_TruckTrailer`、`RCC_UIDashboardObjects`、`RCC_WheelCollider` | 白名单中的其余 `RCC_` 类型（AI、路径点、仪表板显示和按钮、轮胎痕迹、站点、传送器等） |
| Cinemachine | | | 白名单中的全部 40 种 `Cinemachine` 类型，以及 `GroupWeightManipulator` |
| Gaia | | | Gaia 和 Procedural Worlds 的类型，包括 `GaiaGlobal`、`GaiaSceneLighting`、`GaiaSceneWater`、`GaiaUnderwaterEffects`、`PWSkyPostProcessingManager`、`Spawner`、`Stamper`、`WorldMap` 以及 Kronnect 的 `VolumetricFog` |
| Vegetation Studio Pro | | | `VegetationSystemPro`、`VegetationStudioManager`、`TerrainSystemPro`、`ColliderSystemPro`，遮罩、接触响应、网格地形及烘焙类型，以及 `MapMagicInfiniteTerrain` |
| 环境资源包 | | | Beautify（`Beautify`）、Dynamic Fog and Mist、Volumetric Fog and Mist、Azure Sky（`Azure*` 控制器和 `AzureWeatherZone`）、AQUAS（全部 23 种 `AQUAS_` 类型）、The Vegetation Engine（`TVEManager`、`TVEElement`、`TVEPrefab` 以及 `TVEGlobal*` 类型） |

Magica Cloth 2 的分类取决于布料类型。Bone Cloth 和 Bone Spring 归入动态骨骼，Mesh Cloth 归入动态网格。

## 观看者过滤类别 [#viewer-filter-categories]

每位玩家可以分别为好友和其他玩家选择要从 avatar 和道具中移除哪些类别。这类过滤不适用于世界。玩家强制显示某个 avatar 时，游戏不会对其应用摄像机、灯光、动态骨骼、动态网格、动态碰撞体及脚本类别的过滤。

| 类别 | 移除的内容 |
|----------|-----------------|
| 音频 | `AudioSource` 和 [CVR Particle Sound](/cck/components/cvr-particle-sound)。过滤此类别时也会移除音频滤镜。 |
| 音频滤镜 | 六种 Unity 音频滤镜和 `SteamAudioSource`。 |
| 远距离音频 | Spatial Blend 小于 1 的所有 `AudioSource`。 |
| 粒子 | 粒子系统及其渲染器和力场。 |
| 摄像机 | `Camera`、`Projector` 和上文标为摄像机类别的渲染纹理组件。 |
| 灯光 | `Light` 以及粒子系统的 Lights 模块。 |
| 碰撞体 | 盒形、胶囊、网格和球形碰撞体。对于 avatar，还会移除车轮碰撞体。 |
| 动态骨骼、动态网格、动态碰撞体 | 上文标有相应类别的 Dynamic Bone 和 Magica Cloth 组件。 |
| 移动父级 | [CVR Movement Parent](/cck/components/cvr-movement-parent)。 |
| 视频播放器、风区、流体区域、重力区 | 对应的道具组件。这些类别仅适用于道具。 |
| 脚本 | 保留 Lua 脚本，但不会启动。 |
| 自定义着色器 | 替换材质的着色器，保留组件。 |

## Unity Event 目标 [#unity-event-targets]

加载内容时，游戏会检查以下组件的 UnityEvents 持久调用。[CVR Attachment](/cck/components/cvr-attachment)、[CVR Interactable](/cck/components/cvr-interactable)（Method Call 操作和座位事件）、[CVR Snapping Point](/cck/components/cvr-snapping-point)、[CVR Video Player](/cck/components/cvr-video-player)、[Combat System](/cck/components/combat-system)、[Game Instance Controller](/cck/components/game-instance-controller)、[Object Health](/cck/components/object-health)、uGUI 和 TextMeshPro 控件、`MPImage`、`SVGImage`、`EventTrigger`、`MagicaAvatar`、`MagicaPhysicsManager`、`RCC_UIDashboardObjects`、Final IK 的 `InteractionObject` 与 `VRIK` 脚步事件、Cinemachine 摄像机事件，以及 `AzureTimeController` 均受检查。

只有调用指定了目标、目标的确切类型和方法已列入 `ABI_RC.Core.Util.UnityEventsHelper.AllowedEventFunctions` 对应内容类型的清单，且目标对象位于同一 avatar、道具或世界内时，调用才会保留启用。其他调用的状态会设为 Off，条目仍然保留。下表中的属性均指其设置方法，与 Unity Event 下拉菜单的显示方式一致。加载时，旧的 Rigidbody 名称会升级，`drag` 改为 `linearDamping`，`angularDrag` 改为 `angularDamping`，GameObject 的 `active` 设置方法改为 `SetActive`。

| 目标 | 允许的调用 |
|--------|---------------|
| `GameObject` | `SetActive`、`active`，仅世界可使用 `name` |
| `Transform`、`RectTransform` | `LookAt`、`SetAsFirstSibling`、`SetAsLastSibling`、`SetSiblingIndex`，仅世界可使用 `SetParent` |
| `Animator` | `applyRootMotion`、`enabled`、`feetPivotActive`、`playbackTime`、`speed`、`stabilizeFeet`、`Play`、`PlayInFixedTime`、`ResetTrigger`、`SetTrigger`、`StartPlayback`、`StopPlayback`、`Update`、`WriteDefaultValues` |
| `AudioSource` | `bypassEffects`、`bypassListenerEffects`、`bypassReverbZones`、`clip`、`dopplerLevel`、`enabled`、`ignoreListenerPause`、`ignoreListenerVolume`、`loop`、`maxDistance`、`minDistance`、`mute`、`panStereo`、`pitch`、`playOnAwake`、`priority`、`reverbZoneMix`、`spatialBlend`、`spatialize`、`spatializePostEffects`、`spread`、`time`、`timeSamples`、`volume`、`Pause`、`Play`、`PlayDelayed`、`PlayOneShot`、`Stop`、`UnPause` |
| `ParticleSystem` | `time`、`useAutoRandomSeed`、`Clear`、`Emit`、`Pause`、`Play`、`Simulate`、`Stop`、`TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`、`allowRoll`、`cameraVelocityScale`、`enabled`、`lengthScale`、`material`、`maxParticleSize`、`mesh`、`minParticleSize`、`normalDirection`、`probeAnchor`、`receiveShadows`、`rendererPriority`、`shadowBias`、`sharedMaterial`、`velocityScale` |
| `ParticleSystemForceField` | `endRange`、`gravityFocus`、`length`、`multiplyDragByParticleSize`、`multiplyDragByParticleVelocity`、`startRange`、`vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`、`enabled`、`lightProbeProxyVolumeOverride`、`material`、`probeAnchor`、`receiveShadows`、`rendererPriority`、`sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`、`enabled`、`lightProbeProxyVolumeOverride`、`probeAnchor`、`receiveShadows`、`rendererPriority`、`rootBone`、`sharedMaterial`、`sharedMesh`、`skinnedMotionVectors`、`updateWhenOffscreen` |
| `LineRenderer` | `enabled`、`endWidth`、`loop`、`material`、`probeAnchor`、`receiveShadows`、`sharedMaterial`、`startWidth`、`useWorldSpace`、`widthMultiplier`、`Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`、`autodestruct`、`emitting`、`enabled`、`endWidth`、`material`、`minVertexDistance`、`probeAnchor`、`receiveShadows`、`sharedMaterial`、`startWidth`、`time`、`widthMultiplier`、`Clear` |
| `MeshFilter`、`LightProbeProxyVolume`、`ConstantForce` | `mesh`、`sharedMesh`用于网格过滤器，其他两个组件允许 `enabled` |
| 盒形、球形、胶囊和网格碰撞体 | `enabled`、`isTrigger`、`material`、`sharedMaterial`，另允许球形和胶囊的 `radius`、胶囊的 `height` 和 `direction`，以及网格的 `convex` |
| `WheelCollider` | `brakeTorque`、`enabled`、`forceAppPointDistance`、`isTrigger`、`mass`、`material`、`motorTorque`、`radius`、`sharedMaterial`、`sprungMass`、`steerAngle`、`suspensionDistance`、`wheelDampingRate`、`ResetSprungMasses` |
| `Rigidbody` | `angularDamping`、`detectCollisions`、`linearDamping`、`freezeRotation`、`isKinematic`、`mass`、`maxAngularVelocity`、`maxDepenetrationVelocity`、`sleepThreshold`、`solverIterations`、`solverVelocityIterations`、`useGravity`、`ResetCenterOfMass`、`ResetInertiaTensor`、`SetDensity`、`Sleep`、`WakeUp` |
| 固定、铰链、弹簧、可配置和角色关节 | `autoConfigureConnectedAnchor`、`breakForce`、`breakTorque`、`connectedBody`、`connectedMassScale`、`enableCollision`、`enablePreprocessing`、`massScale`，另允许固定关节的 `connectedAnchor`，铰链关节的 `useLimits`、`useMotor`、`useSpring`，弹簧关节的 `damper`、`maxDistance`、`minDistance`、`spring`、`tolerance`，可配置关节的 `configuredInWorldSpace`、`projectionAngle`、`projectionDistance`、`swapBodies`，以及角色关节的 `enableProjection`、`projectionAngle`、`projectionDistance` |
| `Cloth` | `bendingStiffness`、`collisionMassScale`、`damping`、`enableContinuousCollision`、`enabled`、`friction`、`selfCollisionDistance`、`selfCollisionStiffness`、`sleepThreshold`、`stiffnessFrequency`、`useGravity`、`useTethers`、`useVirtualParticles`、`worldAccelerationScale`、`worldVelocityScale`、`ClearTransformMotion`、`SetEnabledFading` |
| `Terrain` | 29 项设置方法，包括 `enabled`、`detailObjectDensity`、`detailObjectDistance`、`drawInstanced`、`drawTreesAndFoliage`、`treeBillboardDistance`、`treeDistance`、`terrainData`、`treeCrossFadeLength`、`treeMaximumFullLODCount`、`heightmapPixelError`、`heightmapMaximumLOD`、`basemapDistance`、`lightmapIndex`、`realtimeLightmapIndex`、`lightmapScaleOffset`、`realtimeLightmapScaleOffset`、`shadowCastingMode`、`reflectionProbeUsage`、`materialTemplate`、`drawHeightmap`、`allowAutoConnect`、`groupingID`、`patchBoundsMultiplier`、`treeLODBiasMultiplier`、`collectDetailPatches`、`editorRenderFlags`、`preserveTreePrototypeLayers`、`renderingLayerMask` |
| 六种约束 | `constraintActive`、`enabled`、`locked`、`weight`、`RemoveSource`，另允许朝向和注视约束的 `worldUpObject`，以及注视约束的 `roll`、`useUpObject` |
| `NavMeshAgent` | `acceleration`、`agentTypeID`、`angularSpeed`、`areaMask`、`autoBraking`、`autoRepath`、`avoidancePriority`、`baseOffset`、`enabled`、`height`、`isStopped`、`radius`、`speed`、`stoppingDistance`、`updatePosition`、`updateRotation`、`updateUpAxis`、`ResetPath` |
| Final IK | `LookAtIK`、`CCDIK`、`LimbIK`、`FullBodyBipedIK`、`FABRIK`、`FABRIKRoot`: `enabled`、`Disable`、`UpdateSolverExternal`。`VRIK` 还允许 `AutoDetectReferences`、`GuessHandOrientations`。`BipedIK`: `enabled`、`Disable`、`InitiateBipedIK`、`SetSpineWeight`、`SetToDefaults`、`UpdateBipedIK`、`UpdateSolverExternal`。`GrounderIK`、`GrounderBipedIK`: `enabled`、`ResetPosition`。旋转限制允许 `enabled`、`Disable`，多边形限制以外的类型还允许 `SetDefaultLocalRotation`。`TwistRelaxer`: `enabled` |
| `Image` | `alphaHitTestMinimumThreshold`、`enabled`、`fillAmount`、`fillCenter`、`fillClockwise`、`fillOrigin`、`isMaskingGraphic`、`maskable`、`material`、`overrideSprite`、`pixelsPerUnitMultiplier`、`preserveAspect`、`raycastTarget`、`sprite`、`useSpriteMesh`、`CalculateLayoutInputHorizontal`、`CalculateLayoutInputVertical`、`DisableSpriteOptimizations`、`RecalculateClipping`、`RecalculateMasking`、`SetAllDirty`、`SetLayoutDirty`、`SetMaterialDirty`、`SetNativeSize`、`SetVerticesDirty` |
| `Text` | `alignByGeometry`、`enabled`、`font`、`fontSize`、`isMaskingGraphic`、`lineSpacing`、`maskable`、`material`、`raycastTarget`、`resizeTextForBestFit`、`resizeTextMaxSize`、`resizeTextMinSize`、`supportRichText`、`text`，另允许与 `Image` 相同的布局和标记待更新方法，`DisableSpriteOptimizations` 除外 |
| `RawImage` | `enabled`、`isMaskingGraphic`、`maskable`、`material`、`raycastTarget`、`texture`、`RecalculateClipping`、`RecalculateMasking`、`SetAllDirty`、`SetMaterialDirty`、`SetNativeSize`、`SetVerticesDirty` |
| `Canvas`、`GraphicRaycaster`、`CanvasGroup` | Canvas: `enabled`、`normalizedSortingGridSize`、`overridePixelPerfect`、`overrideSorting`、`pixelPerfect`、`planeDistance`、`referencePixelsPerUnit`、`scaleFactor`。Raycaster: `enabled`、`ignoreReversedGraphics`、`blockingObjects`、`blockingMask`。Canvas Group（仅道具和世界）： `enabled`、`alpha`、`interactable`、`blocksRaycasts` |
| `Button`、`Toggle`、`Dropdown` | Button: `enabled`、`image`、`interactable`、`targetGraphic`。Toggle 另允许 `group`、`isOn`、`SetIsOnWithoutNotify`。Dropdown: `alphaFadeSpeed`、`captionImage`、`captionText`、`enabled`、`image`、`interactable`、`itemImage`、`itemText`、`targetGraphic`、`value`、`Hide`、`RefreshShownValue`、`SetValueWithoutNotify`、`Show` |
| 布局 | `ContentSizeFitter`: `enabled`、`SetLayoutHorizontal`、`SetLayoutVertical`。`HorizontalLayoutGroup`、`VerticalLayoutGroup`: 六项 `childControl`、`childForceExpand` 和 `childScale` 设置方法、`enabled`、`spacing` 及四项布局方法 |
| `TMP_InputField` | `enabled`、`text`、`SetTextWithoutNotify`、`ForceLabelUpdate`、`MoveTextEnd`、`MoveTextStart` |
| 仅允许 `enabled` 的 CCK 组件 | Animator Driver、Material Driver、Material Updater、Movement Parent、Face Tracking、Particle Sound、Distance Constrain、Haptic Area Chest、所有指针和触发器组件、Spawnable、Snapping Point、Global Material Property Updater、Nav Controller、Wheel Controller、Wheel Hub Controller、Combat System、Data Store、Timeline Sync |
| 其他 CCK 组件 | Camera Helper: `TakeScreenshot`。Canvas Wrapper: `interactionDistance`、`UpdateColliderForRenderMode`。Input Field Keyboard Handler: `keyboardMode`。Skybox Manipulator: `SkyboxMaterial`、`UseCustomSkyboxMaterial`、`SkyboxMesh`、`UseCustomSkyboxMesh`、`CenterOnEye`、`OriginTransform`、`AlignToWorldSpace`、`LocalPosition`、`LocalRotation`、`LocalScale`。Audio Driver: `SetAudioClip`、`PlaySound`、`PlayNext`、`PlayPrev`、`SelectRandomSound`。Parameter Stream: `CheckUpdate`。Pickup Object: `Drop`、`ResetLocation`、`ResetFlungStatus`、`IsPickupable`、`SetAutoHold`、`ForceRelease`、`ForcePickup`。Attachment: `Attach`、`DeAttach`。Interactable: `CustomTrigger`、`CustomTriggerAtIndex`、`CancelAllDelays`、`CancelDelayAtIndex`。Variable Buffer: `SetValue`。Object Health: `Respawn`、`Down`、`DealDamageManually`。Game Instance Controller: `EnemyScore`、`JoinTeamAutoBalance`、`LeaveTeam`、`OwnScore`、`StartGame`、`ToggleReady`、`TryJoinTeam`。Gun Controller: `GrantMagazineAmmo`、`GrantReserveAmmo`、`Reload`、`Shoot`、`ShootDown`、`ShootUp`。Video Player: `Next`、`Pause`、`Play`、`Previous`、`SetAudioMode`、`SetNetworkSync`、`SetUrl`。Shared Physics Controller: `SetDefaultUseGravity`、`SetDefaultIsKinematic`、`SetDefaultPlayerCollisionMode`。Leg: `SetUseTargetLocation`。这些组件均允许 `enabled` |
| 拾取标记和内容标牌 | Avatar Pickup Marker: `ShowAvatarDetailsPage`、`ChangeAvatar`、`SetGuid`。Spawnable Pickup Marker: `ShowSpawnableDetailsPage`、`SelectSpawnableForSpawn`、`SetGuid`。Content Placard: `SetAvatar`、`SetProp`、`SetWorld`、`SetGroup`、`SetProfile`、`Clear`，仅世界允许 `PrimaryAction`、`OpenDetails`。这些组件均允许 `enabled` |
| 仅世界 | [CVR World](/cck/components/cvr-world): `ApplyMovementSettings`、`SetBaseMovementSpeed`、`SetSprintMultiplier`、`SetStrafeMultiplier`、`SetCrouchMultiplier`、`SetProneMultiplier`、`SetFlyMultiplier`、`SetInAirMovementMultiplier`、`SetJumpHeight`、`SetAirFriction`、`SetGravity`、`SetObjectGravity`、`SetPlayerGravityAlignmentMode`、`SetPlayerGravityCustomAlignmentValue`、`SetPlayerRemotePlayerVisibility`、`SetPlayerPropVisibility`。LTCGI Adapter: `SetGlobalState`、`SetVideoTexture`。Audio Material Parser、Custom Render Texture Updater 和 Global Shader Updater 可使用 `enabled` |
| Realistic Car Controller | `RCC_CarControllerV3`: `enabled`、`CheckGrounded`、`CreateWheelColliders`、`DetachTrailer`、`GearShiftDown`、`GearShiftTo`、`GearShiftUp`、`InitGears`、`KillEngine`、`KillOrStartEngine`、`PreviewSmokeParticle`、`Repair`、`SetCanControl`、`SetExternalControl`、`StartEngine`、`SetBehavior`。`RCC_WheelCollider`: `enabled`、`ApplyBrakeTorque`、`ApplyMotorTorque`、`CreateWheelColliders`、`SetBehavior`。`RCC_Light`、`RCC_Exhaust`: `enabled`、`CreateWheelColliders`、`SetBehavior`。`RCC_TruckTrailer`: `enabled`、`AttachTrailer`、`DetachTrailer`。仪表板类型和 `RCC_TrailerAttachPoint`: `enabled` |
| WASM，仅脚本版 | `WasmRuntimeBehaviour`: `enabled`、`TriggerScriptEvent`，五种带类型的 `TriggerScriptEvent` 变体及五个 `_InternalEvent*Arg` 设置方法，详见 [Unity Events 重连](/wasm/unity-events-rewiring) |

少数类型虽然在清单中，却没有任何允许的调用，包括 Dynamic Bone 和 Magica Cloth 组件、`CanvasRenderer` 和 `PlayerMaterialParser`。TextMeshPro 文本组件（`TextMeshPro`、`TextMeshProUGUI`）不能作为目标，因此无法通过 Unity Event 设置其文本。TextMeshPro 中只有 `TMP_InputField.text` 可以通过此方式设置。

## 动画事件 [#animation-events]

Animator 所用动画片段中的动画事件也会受到过滤。只有函数名列在下表中的事件才会保留，游戏会将其转发给 Animator 所在 GameObject 上的对应组件。

| 组件 | 函数名 |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`、`DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`、`DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`、`PlaySound`、`PlayNext`、`PlayPrev`、`SelectRandomSound` |

## 相关内容 [#related]

相关实现位于 `Assembly-CSharp.dll`，包括 `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`、`ComponentRule`、`AllowedIn`、`Removable`、`Limited`、`ContentPermissions` 和 `ContentFilter`（均属 `ABI_RC.Core.Util.ContentFiltering` 命名空间），以及 `ABI_RC.Core.Util.UnityEventsHelper` 和 `ABI_RC.Core.Util.AnimationEventsHelper`。数量上限见[内容限制](/cck/content-limits)，各 CCK 组件详见[组件参考](/cck/components/)。
